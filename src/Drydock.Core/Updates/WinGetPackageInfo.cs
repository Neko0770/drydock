namespace Drydock.Core.Updates;

/// <summary>
/// Un paquete instalado tal como lo ve WinGet, con los datos crudos que lee <c>Drydock.Windows</c>.
/// Qué app de Drydock es y si cuenta como actualización lo decide Core (<see cref="PackageMatcher"/> y <see cref="UpdateFinder"/>).
/// </summary>
public sealed record WinGetPackageInfo
{
    /// <summary>Identificador de WinGet, por ejemplo <c>Mozilla.Firefox</c>.</summary>
    public required string Id { get; init; }

    public required string Name { get; init; }

    /// <summary>Catálogo de donde vendría la versión nueva (<c>winget</c>, <c>msstore</c>…).</summary>
    public required string CatalogName { get; init; }

    public string? Publisher { get; init; }

    /// <summary>Versión instalada según WinGet. Puede ser <c>Unknown</c> o faltar.</summary>
    public string? InstalledVersion { get; init; }

    /// <summary>Versión más nueva disponible en el catálogo.</summary>
    public string? AvailableVersion { get; init; }

    /// <summary>WinGet dice que hay una versión más nueva que la instalada.</summary>
    public bool IsUpdateAvailable { get; init; }

    /// <summary>Códigos de producto del paquete instalado: el nombre de su clave del registro (o el <c>{GUID}</c> de su MSI).</summary>
    public IReadOnlyList<string> ProductCodes { get; init; } = [];

    /// <summary>Familias de paquete MSIX, si es una app de la Store.</summary>
    public IReadOnlyList<string> PackageFamilyNames { get; init; } = [];

    /// <summary>Notas de la versión nueva, si el manifiesto las trae.</summary>
    public string? ReleaseNotes { get; init; }

    public string? ReleaseNotesUrl { get; init; }

    /// <summary>Con qué tipo de instalador se instaló (<c>exe</c>, <c>msi</c>, <c>nullsoft</c>…), si WinGet lo sabe.</summary>
    public string? InstallerType { get; init; }

    /// <summary>Para quién se instaló (<c>user</c> o <c>machine</c>), si WinGet lo sabe.</summary>
    public string? InstalledScope { get; init; }
}
