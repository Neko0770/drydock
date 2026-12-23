using System.Diagnostics;
using Drydock.Core.Actions;
using Drydock.Core.Apps;

namespace Drydock.Windows.Apps;

/// <summary>Abre apps: ejecuta su <c>.exe</c> o le pide a Windows que abra la app MSIX.</summary>
public sealed class AppLauncher(IFileProbe files) : IAppLauncher
{
    public bool CanLaunch(InstalledApp app) => LaunchTargetResolver.Resolve(app, files) is not null;

    public void Launch(InstalledApp app)
    {
        var target = LaunchTargetResolver.Resolve(app, files)
            ?? throw new InvalidOperationException($"Drydock does not know how to open '{app.Name}'.");

        var startInfo = target.Kind switch
        {
            LaunchTargetKind.Executable => new ProcessStartInfo(target.Value)
            {
                UseShellExecute = true,
                // Muchas apps esperan arrancar desde su propia carpeta
                WorkingDirectory = Path.GetDirectoryName(target.Value) ?? string.Empty,
            },
            // Así abre el menú Inicio las apps MSIX
            LaunchTargetKind.AppUserModelId => new ProcessStartInfo("explorer.exe", $@"shell:AppsFolder\{target.Value}")
            {
                UseShellExecute = true,
            },
            // Windows abre el acceso directo como si se le diera doble clic
            LaunchTargetKind.Shortcut => new ProcessStartInfo(target.Value) { UseShellExecute = true },
            _ => throw new InvalidOperationException($"Unknown launch target kind: {target.Kind}."),
        };

        using var process = Process.Start(startInfo);
    }
}
