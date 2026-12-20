namespace Drydock.Core.SafePoints;

/// <summary>Cómo ha ido devolver una cosa del punto seguro a su sitio.</summary>
public sealed record SafePointRestoreResult(SafePointItem Item, bool Succeeded, string? Error = null);

/// <summary>
/// Copia la configuración de una app al punto seguro, la devuelve a su sitio y borra los puntos caducados.
/// Lo hace <c>Drydock.Windows</c>; qué se copia lo decide <see cref="SafePointPlanner"/>.
/// </summary>
public interface ISafePointFiles
{
    /// <summary>Carpeta donde se guarda todo lo de un punto seguro (también el instalador).</summary>
    string FolderFor(Guid pointId);

    /// <summary>Copia (nunca mueve) lo planeado. Lo que no se pueda copiar se salta y no sale en la lista.</summary>
    Task<IReadOnlyList<SafePointItem>> CopyAsync(Guid pointId, IReadOnlyList<PlannedCopy> copies, CancellationToken cancellationToken = default);

    /// <summary>Vuelve a poner la configuración en su sitio, por encima de la que haya.</summary>
    Task<IReadOnlyList<SafePointRestoreResult>> RestoreAsync(IReadOnlyList<SafePointItem> items, CancellationToken cancellationToken = default);

    /// <summary>Borra para siempre la carpeta de un punto seguro.</summary>
    Task DeleteAsync(Guid pointId, CancellationToken cancellationToken = default);

    /// <summary>Lo que ocupan todos los puntos seguros.</summary>
    Task<long> TotalBytesAsync(CancellationToken cancellationToken = default);
}
