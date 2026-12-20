using Drydock.Core.Apps;
using Drydock.Core.Updates;

namespace Drydock.Core.SafePoints;

/// <summary>
/// Envuelve el desinstalador: antes de desinstalar guarda un punto seguro y después lo apunta en el historial.
/// Así vale para desinstalar una app y para los lotes sin cambiar <see cref="UninstallBatch"/>.
/// </summary>
public sealed class SafePointUninstaller(IAppUninstaller inner, SafePointService safePoints) : IAppUninstaller
{
    public bool CanUninstall(InstalledApp app) => inner.CanUninstall(app);

    public async Task<UninstallResult> UninstallAsync(InstalledApp app, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(app);
        var pending = await safePoints.PrepareAsync(app, SafePointReason.Uninstall, cancellationToken).ConfigureAwait(false);
        var result = await inner.UninstallAsync(app, cancellationToken).ConfigureAwait(false);
        var point = await pending.FinishAsync().ConfigureAwait(false);
        await safePoints.RecordAsync(HistoryAction.Uninstall, app.Name, app.Version, null, OutcomeOf(result.Outcome), point, CancellationToken.None).ConfigureAwait(false);
        return result;
    }

    private static HistoryOutcome OutcomeOf(UninstallOutcome outcome) => outcome switch
    {
        UninstallOutcome.Completed => HistoryOutcome.Completed,
        UninstallOutcome.RebootRequired => HistoryOutcome.RebootRequired,
        UninstallOutcome.Cancelled => HistoryOutcome.Cancelled,
        _ => HistoryOutcome.Failed,
    };
}

/// <summary>Envuelve el actualizador de WinGet: punto seguro antes de cada actualización de la cola y línea en el historial.</summary>
public sealed class SafePointUpdater(IPackageUpdater inner, SafePointService safePoints) : IPackageUpdater
{
    public async Task<UpdateResult> UpdateAsync(UpdateRequest request, IProgress<UpdateProgress>? progress, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var app = safePoints.Links.AppFor(request.PackageId);
        var pending = app is null ? null : await safePoints.PrepareAsync(app, SafePointReason.Update, cancellationToken).ConfigureAwait(false);
        var result = await inner.UpdateAsync(request, progress, cancellationToken).ConfigureAwait(false);
        var point = pending is null ? null : await pending.FinishAsync().ConfigureAwait(false);
        var outcome = result.Outcome switch
        {
            UpdateOutcome.Completed => HistoryOutcome.Completed,
            UpdateOutcome.RebootRequired => HistoryOutcome.RebootRequired,
            UpdateOutcome.Cancelled => HistoryOutcome.Cancelled,
            _ => HistoryOutcome.Failed,
        };
        await safePoints.RecordAsync(HistoryAction.Update, app?.Name ?? request.PackageId, point?.Version ?? app?.Version, request.TargetVersion, outcome, point, CancellationToken.None).ConfigureAwait(false);
        return result;
    }
}
