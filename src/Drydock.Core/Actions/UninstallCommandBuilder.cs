using System.Text.RegularExpressions;
using Drydock.Core.Apps;

namespace Drydock.Core.Actions;

/// <summary>Decide qué comando hay que lanzar para desinstalar una app del registro.</summary>
public static partial class UninstallCommandBuilder
{
    /// <summary>
    /// Devuelve el comando del desinstalador oficial, o <c>null</c> si no hay forma de desinstalarla así
    /// (las apps MSIX se desinstalan de otra manera).
    /// </summary>
    public static CommandLine? Build(InstalledApp app)
    {
        ArgumentNullException.ThrowIfNull(app);

        if (app.Source != AppSource.Registry)
        {
            return null;
        }

        if (app.WindowsInstallerProductCode is { } productCode)
        {
            return RemoveWithWindowsInstaller(productCode);
        }

        if (app.UninstallCommand is null)
        {
            return null;
        }

        // Muchos MSI guardan "MsiExec.exe /I{GUID}", que abre el asistente para "modificar".
        // Con /X se pide directamente quitarla.
        var msiexec = MsiexecWithProductCode().Match(app.UninstallCommand);
        if (msiexec.Success)
        {
            return RemoveWithWindowsInstaller(msiexec.Groups["code"].Value);
        }

        return CommandLineParser.Split(app.UninstallCommand);
    }

    private static CommandLine RemoveWithWindowsInstaller(string productCode) =>
        new("msiexec.exe", $"/x {productCode.ToUpperInvariant()}");

    [GeneratedRegex(@"msiexec(\.exe)?""?\s+/[ix]\s*(?<code>\{[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}\})", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex MsiexecWithProductCode();
}
