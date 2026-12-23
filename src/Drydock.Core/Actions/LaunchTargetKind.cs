namespace Drydock.Core.Actions;

/// <summary>Cómo se abre una app.</summary>
public enum LaunchTargetKind
{
    /// <summary>Ejecutando su <c>.exe</c>.</summary>
    Executable,

    /// <summary>Pidiéndole a Windows que la abra por su identificador (apps MSIX).</summary>
    AppUserModelId,

    /// <summary>Abriendo su acceso directo del menú Inicio (apps que no dicen dónde está su .exe, como las de Adobe).</summary>
    Shortcut,
}
