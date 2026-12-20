using Drydock.Core.Updates;
using Drydock.Data.Database;
using Microsoft.EntityFrameworkCore;

namespace Drydock.Data.Updates;

/// <summary>Guarda la cola de actualizaciones en la base de datos, en su orden.</summary>
public sealed class SqliteUpdateQueueStore(Func<DrydockDbContext> createContext) : IUpdateQueueStore
{
    public async Task<IReadOnlyList<UpdateQueueItem>> LoadAsync(CancellationToken cancellationToken = default)
    {
        await using var context = createContext();
        var rows = await context.QueueItems.AsNoTracking().OrderBy(row => row.Position).ToListAsync(cancellationToken);
        return rows.Select(row => row.ToItem()).ToList();
    }

    public async Task SaveAsync(IReadOnlyList<UpdateQueueItem> items, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(items);

        // La cola es pequeña: se sustituye entera, dentro de una transacción (o todo o nada)
        await using var context = createContext();
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        await context.QueueItems.ExecuteDeleteAsync(cancellationToken);
        context.QueueItems.AddRange(items.Select(QueueItemEntity.From));
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
}
