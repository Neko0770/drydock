using Drydock.Core.Quarantine;

namespace Drydock.Core.Tests.Fakes;

/// <summary>Operaciones de cuarentena inventadas: apuntan lo que se pide y fallan lo que se diga.</summary>
internal sealed class FakeQuarantineOperations : IQuarantineOperations
{
    public List<QuarantineOperation> Received { get; } = [];

    public HashSet<string> FailPaths { get; } = new(StringComparer.OrdinalIgnoreCase);

    public bool CancelAll { get; set; }

    public Task<IReadOnlyList<QuarantineOperationResult>> ExecuteAsync(IReadOnlyList<QuarantineOperation> operations, CancellationToken cancellationToken = default)
    {
        Received.AddRange(operations);
        IReadOnlyList<QuarantineOperationResult> results = operations
            .Select(operation => CancelAll
                ? new QuarantineOperationResult(operation, false, Cancelled: true)
                : new QuarantineOperationResult(operation, !FailPaths.Contains(operation.OriginalPath), FailPaths.Contains(operation.OriginalPath) ? "falla" : null))
            .ToList();
        return Task.FromResult(results);
    }
}

internal sealed class FakeQuarantineStore : IQuarantineStore
{
    public List<QuarantineEntry> Entries { get; } = [];

    public Task<IReadOnlyList<QuarantineEntry>> LoadAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<QuarantineEntry>>([.. Entries]);

    public Task SaveAsync(IReadOnlyList<QuarantineEntry> entries, CancellationToken cancellationToken = default)
    {
        Entries.Clear();
        Entries.AddRange(entries);
        return Task.CompletedTask;
    }
}
