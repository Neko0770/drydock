using System.Runtime.InteropServices;
using Drydock.Core.Updates;
using Microsoft.Management.Deployment;

namespace Drydock.Windows.WinGet;

/// <summary>
/// Actualiza un paquete con la API COM de WinGet (lo mismo que <c>winget upgrade --id</c>).
/// El instalador de cada app hace el trabajo: si necesita admin, Windows enseña su UAC.
/// Qué significa el resultado lo decide <see cref="UpdateResults"/> en Core.
/// </summary>
public sealed class WinGetPackageUpdater : IPackageUpdater
{
    public Task<UpdateResult> UpdateAsync(UpdateRequest request, IProgress<UpdateProgress>? progress, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        return Task.Run(() => RunAsync(request, progress, cancellationToken), cancellationToken);
    }

    private static async Task<UpdateResult> RunAsync(UpdateRequest request, IProgress<UpdateProgress>? progress, CancellationToken cancellationToken)
    {
        try
        {
            var manager = WinGetFactory.CreatePackageManager();
            var catalog = await WinGetSession.ConnectInstalledAsync(manager, cancellationToken);
            var package = await WinGetSession.FindInstalledAsync(catalog, request.PackageId, cancellationToken);
            if (package is null)
            {
                return new UpdateResult(UpdateOutcome.Failed, $"WinGet ya no encuentra {request.PackageId}.");
            }

            var options = WinGetFactory.CreateInstallOptions();
            options.PackageInstallMode = PackageInstallMode.Silent;
            options.AcceptPackageAgreements = true;      // El usuario lo acepta en la confirmación de Drydock
            options.AllowUpgradeToUnknownVersion = true; // Para las apps de versión desconocida (decisión de Angel: se ofrecen)

            var result = await manager.UpgradePackageAsync(package, options)
                .AsTask(cancellationToken, new ProgressAdapter(progress));

            return UpdateResults.Interpret(new RawUpdateResult(
                result.Status == InstallResultStatus.Ok,
                result.RebootRequired,
                result.Status.ToString(),
                result.InstallerErrorCode,
                result.ExtendedErrorCode?.Message));
        }
        catch (OperationCanceledException)
        {
            return new UpdateResult(UpdateOutcome.Cancelled);
        }
        catch (Exception exception) when (exception is COMException or InvalidOperationException)
        {
            return new UpdateResult(UpdateOutcome.Failed, exception.Message);
        }
    }

    // Traduce el progreso de WinGet al de Drydock
    private sealed class ProgressAdapter(IProgress<UpdateProgress>? target) : IProgress<InstallProgress>
    {
        public void Report(InstallProgress value) => target?.Report(value.State switch
        {
            PackageInstallProgressState.Downloading => new UpdateProgress(UpdateStage.Downloading, value.DownloadProgress),
            PackageInstallProgressState.Installing => new UpdateProgress(UpdateStage.Installing, value.InstallationProgress > 0 ? value.InstallationProgress : null),
            PackageInstallProgressState.PostInstall or PackageInstallProgressState.Finished => new UpdateProgress(UpdateStage.Finishing, null),
            _ => new UpdateProgress(UpdateStage.Waiting, null),
        });
    }
}
