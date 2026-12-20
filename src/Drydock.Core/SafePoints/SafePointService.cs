using Drydock.Core.Apps;
using Drydock.Core.Leftovers;

namespace Drydock.Core.SafePoints;

/// <summary>Cómo ha ido deshacer: el resultado general, el de volver a instalar y cuánta configuración se devolvió.</summary>
public sealed record UndoResult(HistoryOutcome Outcome, ReinstallOutcome Reinstall, int Restored, int FailedRestores);

/// <summary>
/// Crea los puntos seguros, apunta cada acción en el historial y, más adelante, deshace y borra lo caducado.
/// Las decisiones son de <see cref="SafePointPlanner"/> y <see cref="UndoRules"/>; aquí solo se coordinan las piezas.
/// </summary>
public sealed class SafePointService(
    ILeftoverCandidateSource candidates,
    ISafePointFiles files,
    IInstallerDownloader downloader,
    IActionHistoryStore history,
    SafePointLinks links,
    IAppReinstaller reinstaller,
    TimeProvider time)
{
    /// <summary>Cuántas líneas se guardan en el historial como mucho (las más antiguas se van).</summary>
    public const int MaxHistoryEntries = 500;

    private readonly SemaphoreSlim _lock = new(1, 1);

    /// <summary>Ha cambiado el historial.</summary>
    public event EventHandler? HistoryChanged;

    public SafePointLinks Links => links;

    /// <summary>
    /// Copia la configuración de la app y, si viene de WinGet, descarga el instalador de su versión.
    /// Si algo falla devuelve <c>null</c>: la acción sigue, pero no se podrá deshacer.
    /// </summary>
    public async Task<SafePoint?> CreateAsync(InstalledApp app, SafePointReason reason, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(app);
        var id = Guid.NewGuid();
        try
        {
            var found = await candidates.ReadAsync(app, cancellationToken).ConfigureAwait(false);
            var installed = links.Apps.Count > 0 ? links.Apps : [app];
            var plan = SafePointPlanner.Plan(app, found, installed, candidates.Folders);
            var items = (await files.CopyAsync(id, plan.Copies, cancellationToken).ConfigureAwait(false)).ToList();

            // La versión que conoce WinGet es la que sabe descargar (a veces no se escribe igual que en el registro)
            var package = app.Source == AppSource.Msix ? null : links.PackageFor(app);
            var version = package?.InstalledVersion ?? app.Version;
            if (package is not null && !string.IsNullOrWhiteSpace(version))
            {
                var folder = Path.Combine(files.FolderFor(id), "installer");
                if (await downloader.DownloadAsync(package.PackageId, version, folder, cancellationToken).ConfigureAwait(false) is { } installer)
                {
                    items.Add(new SafePointItem(SafePointItemKind.Installer, Path.GetFileName(installer), installer, RequiresAdmin: false));
                }
            }

            return new SafePoint(id, app.Id, app.Name, version, package?.PackageId, app.Source == AppSource.Msix, reason, time.GetUtcNow(), items, plan.SkippedMachineItems);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            await TryDeleteAsync(id).ConfigureAwait(false);
            return null;
        }
    }

    /// <summary>
    /// Apunta una acción en el historial. Si no salió bien, su punto seguro no sirve para nada y se borra.
    /// </summary>
    public async Task<HistoryEntry> RecordAsync(HistoryAction action, string appName, string? fromVersion, string? toVersion, HistoryOutcome outcome, SafePoint? point, CancellationToken cancellationToken = default)
    {
        if (point is not null && outcome is HistoryOutcome.Cancelled or HistoryOutcome.Failed)
        {
            await TryDeleteAsync(point.Id).ConfigureAwait(false);
            point = null;
        }

        var entry = new HistoryEntry(Guid.NewGuid(), time.GetUtcNow(), action, appName, fromVersion, toVersion, outcome, point);
        await ChangeAsync(entries => [entry, .. entries.Take(MaxHistoryEntries - 1)], cancellationToken).ConfigureAwait(false);
        return entry;
    }

    /// <summary>
    /// Deshace una desinstalación o una actualización: vuelve a instalar la versión que había (si se puede)
    /// y después pone encima su configuración. La línea queda marcada como deshecha y se apunta el «deshacer».
    /// </summary>
    public async Task<UndoResult> UndoAsync(Guid entryId, int? retentionDays, CancellationToken cancellationToken = default)
    {
        var entries = await LoadHistoryAsync(cancellationToken).ConfigureAwait(false);
        var entry = entries.FirstOrDefault(candidate => candidate.Id == entryId);
        if (entry?.SafePoint is not { } point || !UndoRules.CanUndo(entry, time.GetUtcNow(), retentionDays))
        {
            return new UndoResult(HistoryOutcome.Failed, ReinstallOutcome.NotPossible, 0, 0);
        }

        var reinstall = UndoRules.NeedsReinstall(point)
            ? await reinstaller.ReinstallAsync(point, cancellationToken).ConfigureAwait(false)
            : ReinstallOutcome.NotPossible;

        // Si el usuario canceló el instalador, no se toca la configuración: se queda todo como estaba
        if (reinstall == ReinstallOutcome.Cancelled)
        {
            return new UndoResult(HistoryOutcome.Cancelled, reinstall, 0, 0);
        }

        var restored = await files.RestoreAsync(point.Items, cancellationToken).ConfigureAwait(false);
        var succeeded = restored.Count(result => result.Succeeded);
        var failed = restored.Count - succeeded;

        var outcome = (reinstall, failed) switch
        {
            (ReinstallOutcome.Failed, _) when succeeded == 0 => HistoryOutcome.Failed,
            (ReinstallOutcome.RebootRequired, _) => HistoryOutcome.RebootRequired,
            _ => HistoryOutcome.Completed,
        };

        await ChangeAsync(list => list.Select(item => item.Id == entryId ? item with { Undone = true } : item).ToList(), cancellationToken).ConfigureAwait(false);
        await RecordAsync(HistoryAction.Undo, entry.AppName, entry.ToVersion, point.Version, outcome, null, cancellationToken).ConfigureAwait(false);
        return new UndoResult(outcome, reinstall, succeeded, failed);
    }

    /// <summary>
    /// Borra los puntos seguros caducados (el mismo tiempo que la cuarentena). La línea del historial se queda,
    /// pero ya sin punto seguro: se ve qué pasó, aunque ya no se pueda deshacer. Devuelve cuántos se han borrado.
    /// </summary>
    public async Task<int> PurgeExpiredAsync(int? retentionDays, CancellationToken cancellationToken = default)
    {
        var now = time.GetUtcNow();
        var expired = (await LoadHistoryAsync(cancellationToken).ConfigureAwait(false))
            .Where(entry => entry.SafePoint is { } point && UndoRules.IsExpired(point, now, retentionDays))
            .ToList();
        if (expired.Count == 0)
        {
            return 0;
        }

        foreach (var entry in expired)
        {
            await TryDeleteAsync(entry.SafePoint!.Id).ConfigureAwait(false);
        }

        var ids = expired.Select(entry => entry.Id).ToHashSet();
        await ChangeAsync(list => list.Select(entry => ids.Contains(entry.Id) ? entry with { SafePoint = null } : entry).ToList(), cancellationToken).ConfigureAwait(false);
        return expired.Count;
    }

    /// <summary>El historial, lo más reciente primero.</summary>
    public async Task<IReadOnlyList<HistoryEntry>> LoadHistoryAsync(CancellationToken cancellationToken = default)
    {
        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            return (await history.LoadAsync(cancellationToken).ConfigureAwait(false)).OrderByDescending(entry => entry.At).ToList();
        }
        finally
        {
            _lock.Release();
        }
    }

    /// <summary>Lo que ocupan todos los puntos seguros.</summary>
    public Task<long> TotalBytesAsync(CancellationToken cancellationToken = default) => files.TotalBytesAsync(cancellationToken);

    private async Task ChangeAsync(Func<IReadOnlyList<HistoryEntry>, IReadOnlyList<HistoryEntry>> change, CancellationToken cancellationToken)
    {
        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var entries = await history.LoadAsync(cancellationToken).ConfigureAwait(false);
            await history.SaveAsync(change(entries.OrderByDescending(entry => entry.At).ToList()), cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _lock.Release();
        }

        HistoryChanged?.Invoke(this, EventArgs.Empty);
    }

    private async Task TryDeleteAsync(Guid id)
    {
        try
        {
            await files.DeleteAsync(id).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // Se borrará al caducar
        }
    }
}
