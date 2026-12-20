using Drydock.Core.Apps;

namespace Drydock.Core.Inventory;

/// <summary>
/// Los datos de un paquete MSIX tal cual, sin interpretar.
/// Los rellena <c>Drydock.Windows</c>; Core decide si es una app (ver <see cref="MsixPackageParser"/>).
/// </summary>
public sealed record MsixPackageInfo
{
    /// <summary>Nombre completo del paquete (incluye versión y arquitectura): sirve para desinstalarlo.</summary>
    public required string FullName { get; init; }

    /// <summary>Nombre de familia: no cambia entre versiones, así que sirve de identificador estable.</summary>
    public required string FamilyName { get; init; }

    /// <summary>Nombre técnico del paquete (por ejemplo, <c>Microsoft.WindowsCalculator</c>).</summary>
    public required string IdentityName { get; init; }

    public string? DisplayName { get; init; }

    public string? PublisherDisplayName { get; init; }

    public string? Version { get; init; }

    public string? InstalledPath { get; init; }

    public DateTimeOffset? InstalledDate { get; init; }

    public AppArchitecture Architecture { get; init; } = AppArchitecture.Unknown;

    /// <summary>Es una dependencia que usan otras apps (por ejemplo, un runtime).</summary>
    public bool IsFramework { get; init; }

    /// <summary>Es un paquete de idioma o de recursos de otra app.</summary>
    public bool IsResourcePackage { get; init; }

    /// <summary>Viene con Windows (firmado por el sistema).</summary>
    public bool IsSystem { get; init; }

    public IReadOnlyList<MsixAppEntry> AppEntries { get; init; } = [];
}
