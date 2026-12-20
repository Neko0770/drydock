namespace Drydock.Core.Updates;

/// <summary>Cómo se ha encontrado la app de Drydock que corresponde a un paquete de WinGet.</summary>
public enum PackageMatchKind
{
    /// <summary>No se ha encontrado ninguna app con seguridad.</summary>
    None,

    /// <summary>Por un dato único: clave del registro, código de producto MSI o familia MSIX.</summary>
    Exact,

    /// <summary>Por nombre y editor, cuando solo hay una app que encaje.</summary>
    NameAndPublisher,
}

/// <summary>Qué paquete de WinGet es una app instalada, y qué versión cree WinGet que tiene.</summary>
public sealed record PackageLink(string AppId, string PackageId, string? InstalledVersion);

/// <summary>Una actualización que se puede ofrecer al usuario.</summary>
public sealed record PackageUpdate
{
    public required string PackageId { get; init; }

    public required string CatalogName { get; init; }

    public required string Name { get; init; }

    /// <summary>Versión instalada; <c>null</c> si WinGet no la sabe.</summary>
    public string? InstalledVersion { get; init; }

    public required string AvailableVersion { get; init; }

    /// <summary>WinGet no sabe qué versión hay instalada: puede que haya actualización o no.</summary>
    public bool IsInstalledVersionUnknown => InstalledVersion is null;

    /// <summary>Id de la app de Drydock (<c>InstalledApp.Id</c>), si se ha encontrado.</summary>
    public string? AppId { get; init; }

    public PackageMatchKind MatchKind { get; init; }

    public string? ReleaseNotes { get; init; }

    public string? ReleaseNotesUrl { get; init; }
}
