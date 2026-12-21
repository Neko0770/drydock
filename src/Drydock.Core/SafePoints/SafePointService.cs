using Drydock.Core.Apps;
using Drydock.Core.Leftovers;
using Drydock.Core.Updates;

namespace Drydock.Core.SafePoints;

/// <summary>En qué va el punto seguro de una acción.</summary>
public enum SafePointStage
{
    Saving,

    /// <summary>Ya está la configuración: empieza la desinstalación o la actualización (el instalador sigue bajando).</summary>
    Running,
}

public sealed record SafePointProgress(string AppName, SafePointReason Reason, SafePointStage Stage);

/// <summary>Un punto seguro con la configuración ya copiada y el instalador quizá todavía descargándose.</summary>
public sealed class PendingSafePoint(SafePoint? point, Task<SafePointItem?> installer)
{
    /// <summary>Espera al instalador y devuelve el punto seguro entero (o <c>null</c> si no se pudo crear).</summary>
    public async Task<SafePoint?> FinishAsync()
    {
        var item = await installer.ConfigureAwait(false);
        return point is null || item is null ? point : point with { Items = [.. point.Items, item] };
    }
}

/// <summary>Cómo ha ido deshacer: el resultado general, el de volver a instalar y cuánta configuración se devolvió.</summary>
public sealed record UndoResult(HistoryOutcome Outcome, ReinstallOutcome Reinstall, int Restored, int FailedRestores)
{
    /// <summary>La app ha vuelto a instalarse (en su versión o en la última).</summary>
    public bool Reinstalled => Reinstall is ReinstallOutcome.Completed or ReinstallOutcome.CompletedLatest or ReinstallOutcome.RebootRequired;
}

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
    /// Punto seguro completo de una vez (configuración e instalador). Las acciones usan <see cref="PrepareAsync"/>
    /// para no esperar a la descarga del instalador.
    /// </summary>
    public async Task<SafePoint?> CreateAsync(InstalledApp app, SafePointReason reason, CancellationToken cancellationToken = default) =>
        await (await PrepareAsync(app, reason, cancellationToken).ConfigureAwait(false)).FinishAsync().ConfigureAwait(false);

    /// <summary>
    /// Copia ya la configuración de la app (es rápido) y empieza a descargar el instalador de su versión en segundo plano:
    /// la desinstalación o la actualización no tienen que esperar a la descarga, porque WinGet la saca del catálogo,
    /// no de la app instalada. Si algo falla, el punto seguro queda en <c>null</c>: la acción sigue, pero no se podrá deshacer.
    /// </summary>
    public async Task<PendingSafePoint> PrepareAsync(InstalledApp app, SafePointReason reason, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(app);
        Progress?.Invoke(this, new SafePointProgress(app.Name, reason, SafePointStage.Saving));
        var id = Guid.NewGuid();
        try
        {
            var found = await candidates.ReadAsync(app, cancellationToken).ConfigureAwait(false);
            var installed = links.Apps.Count > 0 ? links.Apps : [app];
            var plan = SafePointPlanner.Plan(app, found, installed, candidates.Folders);
            var items = await files.CopyAsync(id, plan.Copies, cancellationToken).ConfigureAwait(false);

            // La versión que conoce WinGet es la que sabe descargar (a veces no se escribe igual que en el registro)
            var package = app.Source == AppSource.Msix ? null : links.PackageFor(app);
            var version = package?.InstalledVersion ?? app.Version;
            var installer = package is not null && !string.IsNullOrWhiteSpace(version)
                ? DownloadAsync(package.PackageId, version, Path.Combine(files.FolderFor(id), "installer"), package.Installer)
                : Task.FromResult<SafePointItem?>(null);

            var point = new SafePoint(id, app.Id, app.Name, version, package?.PackageId, app.Source == AppSource.Msix, reason, time.GetUtcNow(), items, plan.SkippedMachineItems, package?.Installer);
            return new PendingSafePoint(point, installer);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            await TryDeleteAsync(id).ConfigureAwait(false);
            return new PendingSafePoint(null, Task.FromResult<SafePointItem?>(null));
        }
        finally
        {
            Progress?.Invoke(this, new SafePointProgress(app.Name, reason, SafePointStage.Running));
        }
    }

    /// <summary>En qué va: guardando el punto seguro o ya haciendo la acción.</summary>
    public event EventHandler<SafePointProgress>? Progress;

    // Nunca lanza: si la descarga falla, simplemente no hay instalador guardado
    private async Task<SafePointItem?> DownloadAsync(string packageId, string version, string folder, InstallerChoice? installer)
    {
        try
        {
            return await downloader.DownloadAsync(packageId, version, folder, installer).ConfigureAwait(false) is { } installer
                ? new SafePointItem(SafePointItemKind.Installer, Path.GetFileName(installer), installer, RequiresAdmin: false)
                : null;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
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

        var reinstalled = reinstall is ReinstallOutcome.Completed or ReinstallOutcome.CompletedLatest or ReinstallOutcome.RebootRequired;
        var outcome = reinstall switch
        {
            ReinstallOutcome.RebootRequired => HistoryOutcome.RebootRequired,

            // Deshacer una desinstalación sin que vuelva la app no es deshacerla, aunque vuelva su configuración
            _ when entry.Action == HistoryAction.Uninstall && !reinstalled => HistoryOutcome.Failed,
            ReinstallOutcome.Failed when succeeded == 0 => HistoryOutcome.Failed,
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
