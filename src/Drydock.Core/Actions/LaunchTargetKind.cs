namespace Drydock.Core.Actions;

/// <summary>Cómo se abre una app.</summary>
public enum LaunchTargetKind
{
    /// <summary>Ejecutando su <c>.exe</c>.</summary>
    Executable,

    /// <summary>Pidiéndole a Windows que la abra por su identificador (apps MSIX).</summary>
    AppUserModelId,
}
