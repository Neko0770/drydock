using Drydock.Core.Updates;

namespace Drydock.Core.Tests.Fakes;

/// <summary>Catálogo de WinGet inventado: devuelve lo que se le diga o lanza el error que se le diga.</summary>
internal sealed class FakePackageCatalog(WinGetReadResult? result = null, Exception? error = null) : IPackageCatalog
{
    public Task<WinGetReadResult> GetInstalledPackagesAsync(CancellationToken cancellationToken = default) =>
        error is not null ? Task.FromException<WinGetReadResult>(error) : Task.FromResult(result ?? new WinGetReadResult(WinGetReadStatus.Ok, []));
}

/// <summary>Reglas guardadas en memoria.</summary>
internal sealed class FakeRuleStore(params UpdateRule[] rules) : IUpdateRuleStore
{
    public List<UpdateRule> Rules { get; } = [.. rules];

    public Task<IReadOnlyList<UpdateRule>> LoadAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<UpdateRule>>([.. Rules]);

    public Task SaveAsync(UpdateRule rule, CancellationToken cancellationToken = default)
    {
        Rules.RemoveAll(existing => existing.PackageId == rule.PackageId);
        Rules.Add(rule);
        return Task.CompletedTask;
    }

    public Task RemoveAsync(string packageId, CancellationToken cancellationToken = default)
    {
        Rules.RemoveAll(existing => existing.PackageId == packageId);
        return Task.CompletedTask;
    }
}

/// <summary>Cola guardada en memoria; cuenta cuántas veces se ha guardado.</summary>
internal sealed class FakeQueueStore(params UpdateQueueItem[] items) : IUpdateQueueStore
{
    public IReadOnlyList<UpdateQueueItem> Saved { get; private set; } = items;

    public int SaveCount { get; private set; }

    public Task<IReadOnlyList<UpdateQueueItem>> LoadAsync(CancellationToken cancellationToken = default) => Task.FromResult(Saved);

    public Task SaveAsync(IReadOnlyList<UpdateQueueItem> items, CancellationToken cancellationToken = default)
    {
        Saved = [.. items];
        SaveCount++;
        return Task.CompletedTask;
    }
}
