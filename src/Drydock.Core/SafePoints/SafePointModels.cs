using Drydock.Core.Updates;

namespace Drydock.Core.SafePoints;

/// <summary>Qué iba a hacer Drydock cuando guardó el punto seguro.</summary>
public enum SafePointReason
{
    Uninstall,
    Update,
}

/// <summary>Qué tipo de cosa hay guardada en un punto seguro.</summary>
public enum SafePointItemKind
{
    /// <summary>Carpeta de configuración (por ejemplo, en AppData).</summary>
    Folder,

    File,

    /// <summary>Clave del registro, guardada exportada en un <c>.reg</c>.</summary>
    RegistryKey,

    /// <summary>El instalador de la versión que había, para poder volver a instalarla.</summary>
    Installer,
}

/// <summary>Algo copiado en el punto seguro. El original no se toca: es una copia.</summary>
/// <param name="RequiresAdmin">Volver a ponerlo en su sitio necesita administrador (lo hace el helper elevado).</param>
public sealed record SafePointItem(SafePointItemKind Kind, string OriginalPath, string StoredPath, bool RequiresAdmin, long? SizeBytes = null);

/// <summary>Lo que guardó Drydock de una app justo antes de desinstalarla o actualizarla.</summary>
/// <param name="Version">La versión que había; sin ella no se sabe a qué volver.</param>
/// <param name="WinGetPackageId">Su paquete de WinGet, si lo tiene: sirve para volver a descargar esa versión.</param>
/// <param name="IsMsix">Es un paquete MSIX (Store): Windows no deja instalar versiones anteriores.</param>
/// <param name="Installer">Con qué instalador estaba instalada: al volver a instalarla se usa el mismo.</param>
/// <param name="SkippedMachineItems">Configuración de toda la máquina (ProgramData, HKLM) que no se ha copiado: ver <see cref="SafePointPlanner"/>.</param>
public sealed record SafePoint(
    Guid Id,
    string AppId,
    string AppName,
    string? Version,
    string? WinGetPackageId,
    bool IsMsix,
    SafePointReason Reason,
    DateTimeOffset CreatedAt,
    IReadOnlyList<SafePointItem> Items,
    int SkippedMachineItems = 0,
    InstallerChoice? Installer = null);

/// <summary>Hasta dónde se puede deshacer.</summary>
public enum UndoLevel
{
    /// <summary>Nada: no hay forma de volver a como estaba.</summary>
    None,

    /// <summary>Una parte (por ejemplo, la configuración pero no la versión).</summary>
    Partial,

    /// <summary>Se puede volver a la versión que había y con su configuración.</summary>
    Full,
}

/// <summary>Por qué no se puede deshacer del todo (la interfaz lo traduce y lo enseña antes de deshacer).</summary>
public enum UndoLimit
{
    /// <summary>No se sabe qué versión había.</summary>
    UnknownVersion,

    /// <summary>No se guardó el instalador; habrá que descargarlo con WinGet y puede que esa versión ya no esté.</summary>
    InstallerNotSaved,

    /// <summary>No hay instalador ni paquete de WinGet: no se puede volver a instalar.</summary>
    CannotReinstall,

    /// <summary>Es un paquete MSIX: Windows no deja volver a una versión anterior.</summary>
    MsixNoOldVersions,

    /// <summary>No se guardó ninguna configuración (la app no tenía, o no se encontró).</summary>
    NoConfigurationSaved,

    /// <summary>La configuración de toda la máquina (ProgramData, HKLM) no se guarda; la vuelve a crear el instalador.</summary>
    MachineConfigurationNotSaved,
}

/// <summary>Lo que se podrá deshacer de un punto seguro y por qué no más.</summary>
public sealed record UndoAssessment(UndoLevel Level, IReadOnlyList<UndoLimit> Limits);
