using Drydock.Core.Updates;
using Microsoft.Management.Deployment;

namespace Drydock.Windows.WinGet;

/// <summary>Traduce el instalador con el que se instaló una app (como lo escribe WinGet) a las opciones de WinGet.</summary>
internal static class WinGetInstallerChoice
{
    /// <summary>Lo que WinGet dice del paquete instalado: tipo de instalador y para quién.</summary>
    public static (string? InstallerType, string? Scope) Read(PackageVersionInfo installed)
    {
        return (Get(installed, PackageVersionMetadataField.InstallerType), Get(installed, PackageVersionMetadataField.InstalledScope));
    }

    public static void Apply(InstallerChoice? choice, Action<PackageInstallerType> setType, Action<PackageInstallScope> setScope)
    {
        if (choice is null)
        {
            return;
        }

        if (TypeOf(choice.InstallerType) is { } type)
        {
            setType(type);
        }

        if (ScopeOf(choice.Scope) is { } scope)
        {
            setScope(scope);
        }
    }

    private static PackageInstallerType? TypeOf(string? text) => text?.Trim().ToLowerInvariant() switch
    {
        "exe" => PackageInstallerType.Exe,
        "msi" => PackageInstallerType.Msi,
        "wix" => PackageInstallerType.Wix,
        "nullsoft" => PackageInstallerType.Nullsoft,
        "inno" => PackageInstallerType.Inno,
        "burn" => PackageInstallerType.Burn,
        "portable" => PackageInstallerType.Portable,
        "zip" => PackageInstallerType.Zip,
        "msix" or "appx" => PackageInstallerType.Msix,
        _ => null,
    };

    private static PackageInstallScope? ScopeOf(string? text) => text?.Trim().ToLowerInvariant() switch
    {
        "user" => PackageInstallScope.User,
        "machine" => PackageInstallScope.System,
        _ => null,
    };

    private static string? Get(PackageVersionInfo installed, PackageVersionMetadataField field)
    {
        try
        {
            var value = installed.GetMetadata(field);
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }
        catch (System.Runtime.InteropServices.COMException)
        {
            return null; // Versiones antiguas de WinGet no tienen todos los campos
        }
    }
}
