using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Drydock.Core.SafePoints;
using Microsoft.Management.Deployment;

namespace Drydock.Windows.WinGet;

/// <summary>
/// Vuelve a instalar la versión de un punto seguro. Primero con WinGet (lo mismo que <c>winget install --id --version --force</c>,
/// que comprueba el instalador); si esa versión ya no está en el catálogo, abre el instalador guardado para que el usuario lo siga.
/// </summary>
public sealed class WinGetReinstaller(string safePointsRoot) : IAppReinstaller
{
    private const int ErrorCancelled = 1223;                  // El usuario dijo que no al UAC
    private static readonly int[] RebootCodes = [3010, 1641]; // Códigos de salida típicos de «reinicia para terminar»

    public Task<ReinstallOutcome> ReinstallAsync(SafePoint point, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(point);
        return Task.Run(() => RunAsync(point, cancellationToken), cancellationToken);
    }

    private async Task<ReinstallOutcome> RunAsync(SafePoint point, CancellationToken cancellationToken)
    {
        if (point.WinGetPackageId is { } packageId && point.Version is { } version
            && await WithWinGetAsync(packageId, version, cancellationToken) is { } outcome)
        {
            return outcome;
        }

        return await WithSavedInstallerAsync(point, cancellationToken);
    }

    // null = WinGet no tiene esa versión (o no responde): se prueba con el instalador guardado
    private static async Task<ReinstallOutcome?> WithWinGetAsync(string packageId, string version, CancellationToken cancellationToken)
    {
        try
        {
            var manager = WinGetFactory.CreatePackageManager();
            var catalog = WinGetSession.ConnectAll(manager, cancellationToken);
            if (WinGetSession.FindById(catalog, packageId) is not { } package || WinGetSession.FindVersion(package, version) is not { } versionId)
            {
                return null;
            }

            var options = WinGetFactory.CreateInstallOptions();
            options.PackageVersionId = versionId;
            options.PackageInstallMode = PackageInstallMode.Silent;
            options.AcceptPackageAgreements = true; // El usuario lo acepta al confirmar «Deshacer»
            options.Force = true;                   // Para volver a una versión anterior a la que hay instalada

            var result = await manager.InstallPackageAsync(package, options).AsTask(cancellationToken);
            if (result.Status != InstallResultStatus.Ok)
            {
                return result.InstallerErrorCode == ErrorCancelled ? ReinstallOutcome.Cancelled : ReinstallOutcome.Failed;
            }

            return result.RebootRequired ? ReinstallOutcome.RebootRequired : ReinstallOutcome.Completed;
        }
        catch (Exception exception) when (exception is COMException or InvalidOperationException)
        {
            WinGetErrorLog.Write("volver a instalar", exception);
            return null;
        }
    }

    private async Task<ReinstallOutcome> WithSavedInstallerAsync(SafePoint point, CancellationToken cancellationToken)
    {
        var installer = point.Items.FirstOrDefault(item => item.Kind == SafePointItemKind.Installer)?.StoredPath;
        if (installer is null || !IsInsideStore(installer) || !File.Exists(installer))
        {
            return ReinstallOutcome.NotPossible;
        }

        try
        {
            // Se abre con su interfaz normal: cada instalador tiene sus propias opciones silenciosas
            using var process = Process.Start(new ProcessStartInfo(installer) { UseShellExecute = true });
            if (process is null)
            {
                return ReinstallOutcome.Failed;
            }

            await process.WaitForExitAsync(cancellationToken);
            return process.ExitCode switch
            {
                0 => ReinstallOutcome.Completed,
                ErrorCancelled => ReinstallOutcome.Cancelled,
                var code when RebootCodes.Contains(code) => ReinstallOutcome.RebootRequired,
                _ => ReinstallOutcome.Failed,
            };
        }
        catch (Win32Exception exception) when (exception.NativeErrorCode == ErrorCancelled)
        {
            return ReinstallOutcome.Cancelled;
        }
        catch (Exception exception) when (exception is Win32Exception or IOException)
        {
            return ReinstallOutcome.Failed;
        }
    }

    // Solo se ejecuta lo que está dentro de la carpeta de los puntos seguros, aunque el historial diga otra cosa
    private bool IsInsideStore(string path)
    {
        var full = Path.GetFullPath(path);
        var root = Path.GetFullPath(safePointsRoot).TrimEnd('\\') + "\\";
        return full.StartsWith(root, StringComparison.OrdinalIgnoreCase);
    }
}
