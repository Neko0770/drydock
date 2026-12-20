namespace Drydock.Core.SafePoints;

/// <summary>Cómo terminó volver a instalar la versión de un punto seguro.</summary>
public enum ReinstallOutcome
{
    Completed,
    RebootRequired,

    /// <summary>El usuario dijo que no (por ejemplo, al UAC del instalador).</summary>
    Cancelled,

    Failed,

    /// <summary>No hay con qué: ni instalador guardado ni esa versión en WinGet.</summary>
    NotPossible,
}

/// <summary>Vuelve a instalar la versión que había: con WinGet o, si ya no está, con el instalador guardado.</summary>
public interface IAppReinstaller
{
    Task<ReinstallOutcome> ReinstallAsync(SafePoint point, CancellationToken cancellationToken = default);
}
