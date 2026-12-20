using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Drydock.Core.Actions;
using Drydock.Core.Apps;
using Windows.Management.Deployment;

namespace Drydock.Windows.Apps;

/// <summary>
/// Desinstala apps con su desinstalador oficial. En esta fase Drydock no borra nada por su cuenta:
/// la limpieza de residuos llega en la F3.
/// </summary>
public sealed class AppUninstaller : IAppUninstaller
{
    // El usuario dijo que no al aviso de permisos de Windows (UAC)
    private const int ErrorCancelled = 1223;

    public bool CanUninstall(InstalledApp app)
    {
        ArgumentNullException.ThrowIfNull(app);

        if (app.NoRemove)
        {
            return false;
        }

        return app.Source == AppSource.Msix
            ? !string.IsNullOrEmpty(app.PackageFullName)
            : UninstallCommandBuilder.Build(app) is not null;
    }

    public Task<UninstallResult> UninstallAsync(InstalledApp app, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(app);

        if (!CanUninstall(app))
        {
            throw new InvalidOperationException($"'{app.Name}' cannot be uninstalled from Drydock.");
        }

        return app is { Source: AppSource.Msix, PackageFullName: { } packageFullName }
            ? RemovePackageAsync(packageFullName, cancellationToken)
            : RunUninstallerAsync(app, cancellationToken);
    }

    private static async Task<UninstallResult> RemovePackageAsync(string packageFullName, CancellationToken cancellationToken)
    {
        try
        {
            // Las apps MSIX del usuario se quitan sin permisos de administrador
            var result = await new PackageManager().RemovePackageAsync(packageFullName).AsTask(cancellationToken).ConfigureAwait(false);
            return result.ExtendedErrorCode is null
                ? new UninstallResult(UninstallOutcome.Completed)
                : new UninstallResult(UninstallOutcome.Failed, result.ExtendedErrorCode.HResult, result.ErrorText);
        }
        catch (Exception exception) when (exception is COMException or UnauthorizedAccessException or ArgumentException)
        {
            return new UninstallResult(UninstallOutcome.Failed, exception.HResult, exception.Message);
        }
    }

    private static async Task<UninstallResult> RunUninstallerAsync(InstalledApp app, CancellationToken cancellationToken)
    {
        var command = UninstallCommandBuilder.Build(app)
            ?? throw new InvalidOperationException($"'{app.Name}' has no uninstall command.");

        // Algunos comandos usan variables como %ProgramFiles%; el registro no siempre las expande
        var startInfo = new ProcessStartInfo(
            Environment.ExpandEnvironmentVariables(command.FileName),
            Environment.ExpandEnvironmentVariables(command.Arguments))
        {
            // Con UseShellExecute, si el desinstalador necesita permisos, Windows enseña su aviso (UAC)
            UseShellExecute = true,
        };

        Process? process;
        try
        {
            process = Process.Start(startInfo);
        }
        catch (Win32Exception exception) when (exception.NativeErrorCode == ErrorCancelled)
        {
            return new UninstallResult(UninstallOutcome.Cancelled);
        }
        catch (Win32Exception exception)
        {
            return new UninstallResult(UninstallOutcome.Failed, exception.NativeErrorCode, exception.Message);
        }

        if (process is null)
        {
            // Windows reutilizó un proceso que ya estaba abierto: no hay código de salida que esperar
            return new UninstallResult(UninstallOutcome.Completed);
        }

        using (process)
        {
            await process.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
            return new UninstallResult(UninstallExitCodes.Interpret(process.ExitCode, command.IsWindowsInstaller), process.ExitCode);
        }
    }
}
