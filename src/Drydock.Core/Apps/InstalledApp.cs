namespace Drydock.Core.Apps;

/// <summary>
/// Una app instalada en el PC, venga de donde venga (registro o paquete MSIX).
/// Es inmutable: si algo cambia, se vuelve a leer la app.
/// </summary>
public sealed record InstalledApp
{
    /// <summary>Identificador estable dentro de Drydock, por ejemplo <c>registry:HKLM64:{GUID}</c> o <c>msix:Familia_xxx</c>.</summary>
    public required string Id { get; init; }

    public required string Name { get; init; }

    public string? Version { get; init; }

    public string? Publisher { get; init; }

    /// <summary>Carpeta donde está instalada, si se conoce.</summary>
    public string? InstallLocation { get; init; }

    public DateOnly? InstallDate { get; init; }

    /// <summary>Tamaño que declara la propia app. Puede faltar o no ser exacto: el real se calcula aparte.</summary>
    public long? EstimatedSizeBytes { get; init; }

    public required AppSource Source { get; init; }

    public required InstallScope Scope { get; init; }

    public AppArchitecture Architecture { get; init; } = AppArchitecture.Unknown;

    /// <summary>Componentes que Windows no enseña en "Aplicaciones" (dependencias, partes de otras apps…). Se ocultan por defecto.</summary>
    public bool IsSystemComponent { get; init; }

    /// <summary>La app pide que no se desinstale desde fuera (por ejemplo, apps del sistema).</summary>
    public bool NoRemove { get; init; }

    // --- Datos solo de las apps del registro ---

    /// <summary>Comando del desinstalador oficial, tal cual está en el registro.</summary>
    public string? UninstallCommand { get; init; }

    /// <summary>Comando de desinstalación silenciosa, si la app lo ofrece.</summary>
    public string? QuietUninstallCommand { get; init; }

    /// <summary>Icono declarado por la app (ruta, a veces con comillas o con ",0" al final).</summary>
    public string? DisplayIcon { get; init; }

    /// <summary>Código de producto de Windows Installer (<c>{GUID}</c>) si la app se instaló con un MSI.</summary>
    public string? WindowsInstallerProductCode { get; init; }

    /// <summary>Página de actualizaciones o descargas que declara la app (<c>URLUpdateInfo</c>).</summary>
    public string? UpdateInfoUrl { get; init; }

    /// <summary>Página web de la app (<c>URLInfoAbout</c>).</summary>
    public string? AboutUrl { get; init; }

    /// <summary>Página de ayuda o soporte (<c>HelpLink</c>).</summary>
    public string? HelpUrl { get; init; }

    // --- Datos solo de las apps MSIX (Microsoft Store) ---

    /// <summary>Nombre completo del paquete: se usa para desinstalarlo.</summary>
    public string? PackageFullName { get; init; }

    /// <summary>Identificador de la app para Windows (AUMID): se usa para abrirla.</summary>
    public string? AppUserModelId { get; init; }
}
