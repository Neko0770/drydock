using Drydock.Core.Apps;

namespace Drydock.Core.Inventory;

/// <summary>Convierte los datos de un paquete MSIX en una <see cref="InstalledApp"/>, o lo descarta.</summary>
public static class MsixPackageParser
{
    // Texto sin resolver que devuelven algunos paquetes en lugar de su nombre
    private const string UnresolvedResourcePrefix = "ms-resource:";

    private const int MinYear = 1990;

    /// <summary>Devuelve la app, o <c>null</c> si el paquete no es una app que el usuario pueda abrir.</summary>
    public static InstalledApp? Parse(MsixPackageInfo package)
    {
        ArgumentNullException.ThrowIfNull(package);

        if (package.IsFramework || package.IsResourcePackage || package.AppEntries.Count == 0)
        {
            return null; // Dependencias, idiomas o paquetes sin nada que abrir: no son apps para el usuario
        }

        var mainEntry = package.AppEntries[0];

        return new InstalledApp
        {
            Id = $"msix:{package.FamilyName}",
            Name = Readable(package.DisplayName) ?? Readable(mainEntry.DisplayName) ?? package.IdentityName,
            Version = package.Version,
            Publisher = Readable(package.PublisherDisplayName),
            InstallLocation = string.IsNullOrWhiteSpace(package.InstalledPath) ? null : package.InstalledPath,
            InstallDate = package.InstalledDate is { Year: >= MinYear } date ? DateOnly.FromDateTime(date.DateTime) : null,
            Source = AppSource.Msix,
            Scope = InstallScope.User,
            Architecture = package.Architecture,
            IsSystemComponent = package.IsSystem,
            NoRemove = package.IsSystem, // Windows no deja quitar las apps del sistema de esta forma
            PackageFullName = package.FullName,
            AppUserModelId = mainEntry.AppUserModelId,
        };
    }

    private static string? Readable(string? text) =>
        string.IsNullOrWhiteSpace(text) || text.StartsWith(UnresolvedResourcePrefix, StringComparison.OrdinalIgnoreCase)
            ? null
            : text.Trim();
}
