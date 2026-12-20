using Drydock.Core.Apps;

namespace Drydock.Core.Inventory;

/// <summary>Lee todas las fuentes de apps y las junta en un único inventario.</summary>
public sealed class InventoryService
{
    private readonly IReadOnlyList<IAppSource> _sources;

    public InventoryService(IEnumerable<IAppSource> sources)
    {
        ArgumentNullException.ThrowIfNull(sources);
        _sources = sources.ToList();
    }

    /// <summary>
    /// Lee todas las fuentes a la vez. Si una falla, se apunta el error y se sigue con las demás:
    /// que falle la Store no debe dejarte sin la lista de programas.
    /// </summary>
    public async Task<InventoryResult> LoadAsync(CancellationToken cancellationToken = default)
    {
        var reads = await Task.WhenAll(_sources.Select(source => ReadAsync(source, cancellationToken))).ConfigureAwait(false);

        var apps = AppInventory.Merge(reads.SelectMany(read => read.Apps));
        var failures = reads.Select(read => read.Failure).OfType<SourceFailure>().ToList();
        return new InventoryResult(apps, failures);
    }

    private static async Task<SourceRead> ReadAsync(IAppSource source, CancellationToken cancellationToken)
    {
        try
        {
            var apps = await source.GetInstalledAppsAsync(cancellationToken).ConfigureAwait(false);
            return new SourceRead(apps, null);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw; // Cancelar no es un fallo de la fuente: se cancela todo
        }
        catch (Exception exception) // Cualquier otro error de una fuente se apunta y no tumba a las demás
        {
            return new SourceRead([], new SourceFailure(source.Name, exception.Message));
        }
    }

    private sealed record SourceRead(IReadOnlyList<InstalledApp> Apps, SourceFailure? Failure);
}
