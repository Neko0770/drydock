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

/// <summary>Qué paquete de WinGet es una app instalada, qué versión cree WinGet que tiene y cómo se instaló.</summary>
/// <param name="Installer">El tipo de instalador y para quién: al volver a instalarla hay que usar el mismo, o sale otra app.</param>
/// <param name="CatalogName">El catálogo de WinGet del que viene (<c>winget</c>, <c>msstore</c>…).</param>
public sealed record PackageLink(string AppId, string PackageId, string? InstalledVersion, InstallerChoice? Installer = null, string? CatalogName = null);

/// <summary>
/// Qué instalador de un paquete hay que usar. Un paquete de WinGet puede tener varios (por ejemplo, 7-Zip tiene un .exe y un .msi):
/// cada uno registra la app a su manera, y con otro distinto aparece como una app diferente.
/// </summary>
/// <param name="InstallerType">Como lo escribe WinGet: <c>exe</c>, <c>msi</c>, <c>wix</c>, <c>nullsoft</c>, <c>inno</c>, <c>burn</c>…</param>
/// <param name="Scope"><c>user</c> o <c>machine</c>.</param>
public sealed record InstallerChoice(string? InstallerType, string? Scope);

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
