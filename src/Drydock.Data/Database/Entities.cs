using Drydock.Core.Updates;

namespace Drydock.Data.Database;

/// <summary>Una fila de la tabla <c>QueueItems</c>: un <see cref="UpdateQueueItem"/> con su posición en la cola.</summary>
public sealed class QueueItemEntity
{
    public Guid Id { get; set; }

    /// <summary>Orden en la cola (0 = el primero).</summary>
    public int Position { get; set; }

    public string PackageId { get; set; } = string.Empty;

    public string CatalogName { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string? TargetVersion { get; set; }

    public UpdateQueueState State { get; set; }

    public string? Message { get; set; }

    public int Attempts { get; set; }

    public static QueueItemEntity From(UpdateQueueItem item, int position) => new()
    {
        Id = item.Id,
        Position = position,
        PackageId = item.PackageId,
        CatalogName = item.CatalogName,
        Name = item.Name,
        TargetVersion = item.TargetVersion,
        State = item.State,
        Message = item.Message,
        Attempts = item.Attempts,
    };

    public UpdateQueueItem ToItem() => new()
    {
        Id = Id,
        PackageId = PackageId,
        CatalogName = CatalogName,
        Name = Name,
        TargetVersion = TargetVersion,
        State = State,
        Message = Message,
        Attempts = Attempts,
    };
}

/// <summary>Una fila de la tabla <c>UpdateRules</c>: la regla de un paquete.</summary>
public sealed class UpdateRuleEntity
{
    public string PackageId { get; set; } = string.Empty;

    public string PackageName { get; set; } = string.Empty;

    public UpdateRuleKind Kind { get; set; }

    public string? Version { get; set; }

    public static UpdateRuleEntity From(UpdateRule rule) => new()
    {
        PackageId = rule.PackageId,
        PackageName = rule.PackageName,
        Kind = rule.Kind,
        Version = rule.Version,
    };

    public UpdateRule ToRule() => new(PackageId, PackageName, Kind, Version);
}
