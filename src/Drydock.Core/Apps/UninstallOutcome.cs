namespace Drydock.Core.Apps;

/// <summary>Cómo terminó una desinstalación.</summary>
public enum UninstallOutcome
{
    Completed,

    /// <summary>Terminó, pero Windows necesita reiniciar para acabar.</summary>
    RebootRequired,

    /// <summary>El usuario la canceló (por ejemplo, dijo que no al aviso de permisos de Windows).</summary>
    Cancelled,

    Failed,
}
