namespace Drydock.Core.Updates;

/// <summary>Estado de un elemento de la cola.</summary>
public enum UpdateQueueState
{
    Pending,
    Running,
    Completed,
    RebootRequired,
    Failed,
    Cancelled,
}

/// <summary>Una actualización en la cola. Es inmutable: cada cambio de estado crea una copia.</summary>
public sealed record UpdateQueueItem
{
    public required Guid Id { get; init; }

    public required string PackageId { get; init; }

    public required string CatalogName { get; init; }

    public required string Name { get; init; }

    public string? TargetVersion { get; init; }

    public UpdateQueueState State { get; init; } = UpdateQueueState.Pending;

    /// <summary>Mensaje del último intento (error del instalador, por ejemplo).</summary>
    public string? Message { get; init; }

    /// <summary>Veces que se ha intentado.</summary>
    public int Attempts { get; init; }

    /// <summary>Ya no se va a hacer nada más con él (salvo reintentar).</summary>
    public bool IsFinished => State is UpdateQueueState.Completed or UpdateQueueState.RebootRequired
        or UpdateQueueState.Failed or UpdateQueueState.Cancelled;
}

/// <summary>Dónde se guarda la cola, para que siga ahí al volver a abrir Drydock.</summary>
public interface IUpdateQueueStore
{
    /// <summary>Lee la cola en su orden.</summary>
    Task<IReadOnlyList<UpdateQueueItem>> LoadAsync(CancellationToken cancellationToken = default);

    /// <summary>Guarda la cola entera, en su orden.</summary>
    Task SaveAsync(IReadOnlyList<UpdateQueueItem> items, CancellationToken cancellationToken = default);
}
