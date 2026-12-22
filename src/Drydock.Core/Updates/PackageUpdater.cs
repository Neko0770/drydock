namespace Drydock.Core.Updates;

/// <summary>Qué hay que actualizar.</summary>
/// <param name="TargetVersion">Versión que se espera instalar (solo informativa: WinGet instala la última).</param>
public sealed record UpdateRequest(string PackageId, string CatalogName, string? TargetVersion);

/// <summary>En qué punto está una actualización.</summary>
public enum UpdateStage
{
    Waiting,
    Downloading,
    Installing,
    Finishing,
}

/// <summary>Progreso de una actualización; <paramref name="Fraction"/> va de 0 a 1 si se conoce.</summary>
/// <param name="BytesDownloaded">Lo que lleva descargado el instalador, si WinGet lo dice (para la gráfica de velocidad).</param>
public sealed record UpdateProgress(UpdateStage Stage, double? Fraction, long? BytesDownloaded = null);

/// <summary>Cómo ha terminado una actualización.</summary>
public enum UpdateOutcome
{
    Completed,
    RebootRequired,
    Cancelled,
    Failed,
}

public sealed record UpdateResult(UpdateOutcome Outcome, string? Message = null);

/// <summary>Actualiza un paquete con WinGet.</summary>
public interface IPackageUpdater
{
    Task<UpdateResult> UpdateAsync(UpdateRequest request, IProgress<UpdateProgress>? progress, CancellationToken cancellationToken = default);
}
