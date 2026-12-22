using System.Runtime.InteropServices;
using Drydock.Core.PackageList;
using Drydock.Core.Updates;
using Microsoft.Management.Deployment;

namespace Drydock.Windows.WinGet;

/// <summary>Instala un paquete de una lista importada con WinGet (como <c>winget install --id</c>), en su última versión o en la de la lista.</summary>
public sealed class WinGetPackageInstaller : IPackageInstaller
{
    public Task<UpdateResult> InstallAsync(ListedPackage package, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(package);
        return Task.Run(() => RunAsync(package, cancellationToken), cancellationToken);
    }

    private static async Task<UpdateResult> RunAsync(ListedPackage listed, CancellationToken cancellationToken)
    {
        try
        {
            var manager = WinGetFactory.CreatePackageManager();
            var catalog = WinGetSession.ConnectAll(manager, cancellationToken);
            if (WinGetSession.FindById(catalog, listed.PackageId) is not { } package)
            {
                return new UpdateResult(UpdateOutcome.Failed, $"WinGet no encuentra {listed.PackageId}.");
            }

            var options = WinGetFactory.CreateInstallOptions();
            if (listed.Version is { } version && WinGetSession.FindVersion(package, version) is { } versionId)
            {
                options.PackageVersionId = versionId; // Si esa versión ya no está, se instala la última
            }

            options.PackageInstallMode = PackageInstallMode.Silent;
            options.AcceptPackageAgreements = true; // El usuario lo acepta al confirmar la importación

            var result = await manager.InstallPackageAsync(package, options).AsTask(cancellationToken);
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
}
