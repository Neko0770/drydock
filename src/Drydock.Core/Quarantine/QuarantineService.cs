using Drydock.Core.Leftovers;

namespace Drydock.Core.Quarantine;

/// <summary>Resultado de mover, restaurar o borrar.</summary>
/// <param name="Simulated">Modo simulación: no se ha tocado nada; <paramref name="Results"/> dice qué se haría.</param>
public sealed record QuarantineOutcome(bool Simulated, IReadOnlyList<QuarantineOperationResult> Results)
{
    public int Succeeded => Results.Count(result => result.Succeeded);

    public IReadOnlyList<QuarantineOperationResult> Failed => Results.Where(result => !result.Succeeded).ToList();

    /// <summary>El usuario no dio el permiso de administrador para una parte.</summary>
    public bool AdminCancelled => Results.Any(result => result.Cancelled);

    /// <summary>Cuántas operaciones necesitan (o necesitarían) administrador.</summary>
    public int NeedingAdmin { get; init; }
}

/// <summary>
/// La cuarentena: mueve residuos a un sitio del que se pueden restaurar, los restaura y borra lo caducado.
/// Lo que necesita administrador va al helper elevado en un solo lote (un solo UAC); el resto se hace en la app.
/// </summary>
public sealed class QuarantineService(
    IQuarantineOperations local,
    IQuarantineOperations elevated,
    IQuarantineStore store,
    QuarantineRoots roots,
    KnownFolders folders,
    TimeProvider time)
{
    public Task<IReadOnlyList<QuarantineEntry>> LoadAsync(CancellationToken cancellationToken = default) => store.LoadAsync(cancellationToken);

    /// <summary>Mueve a la cuarentena los residuos elegidos (o, en simulación, solo dice qué se haría).</summary>
    public async Task<QuarantineOutcome> QuarantineAsync(string appName, IReadOnlyList<Leftover> leftovers, bool simulate, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(leftovers);

        var entryId = Guid.NewGuid();
        var planned = leftovers
            .Where(leftover => !IsProtected(leftover)) // Doble comprobación: el escáner ya los quitó
            .Select((leftover, index) =>
            {
                var admin = QuarantineRules.NeedsAdmin(leftover.Kind, leftover.Path, folders);
                var stored = QuarantineRules.StoredPathFor(admin ? roots.Machine : roots.User, entryId, index, leftover.Kind);
                return (Leftover: leftover, Admin: admin, Operation: new QuarantineOperation(QuarantineAction.Quarantine, leftover.Kind, leftover.Path, stored));
            })
            .ToList();

        var needingAdmin = planned.Count(item => item.Admin);
        if (simulate)
        {
            return new QuarantineOutcome(true, planned.Select(item => new QuarantineOperationResult(item.Operation, true)).ToList()) { NeedingAdmin = needingAdmin };
        }

        var results = await RunAsync(planned.Select(item => (item.Operation, item.Admin)).ToList(), cancellationToken).ConfigureAwait(false);

        // En la lista solo entra lo que se movió de verdad
        var moved = planned
            .Where(item => results.Any(result => result.Succeeded && result.Operation == item.Operation))
            .Select(item => new QuarantinedItem(item.Leftover.Kind, item.Leftover.Path, item.Operation.StoredPath, item.Admin, item.Leftover.SizeBytes))
            .ToList();
        if (moved.Count > 0)
        {
            var entries = await store.LoadAsync(cancellationToken).ConfigureAwait(false);
            await store.SaveAsync([.. entries, new QuarantineEntry(entryId, appName, time.GetUtcNow(), moved)], cancellationToken).ConfigureAwait(false);
        }

        return new QuarantineOutcome(false, results) { NeedingAdmin = needingAdmin };
    }

    /// <summary>Devuelve todo lo de una entrada a su sitio. Lo que no se pueda restaurar se queda en la cuarentena.</summary>
    public Task<QuarantineOutcome> RestoreAsync(Guid entryId, CancellationToken cancellationToken = default) =>
        ProcessEntryAsync(entryId, QuarantineAction.Restore, cancellationToken);

    /// <summary>Borra para siempre lo de una entrada.</summary>
    public Task<QuarantineOutcome> PurgeAsync(Guid entryId, CancellationToken cancellationToken = default) =>
        ProcessEntryAsync(entryId, QuarantineAction.Purge, cancellationToken);

    /// <summary>Borra para siempre lo que ya ha pasado el tiempo elegido. Lo que necesitaría administrador se deja para cuando se pida a mano.</summary>
    public async Task<int> PurgeExpiredAsync(int? retentionDays, CancellationToken cancellationToken = default)
    {
        var now = time.GetUtcNow();
        var expired = (await store.LoadAsync(cancellationToken).ConfigureAwait(false))
            .Where(entry => QuarantineRules.IsExpired(entry, now, retentionDays) && entry.Items.All(item => !item.RequiresAdmin))
            .ToList();

        var purged = 0;
        foreach (var entry in expired)
        {
            var outcome = await PurgeAsync(entry.Id, cancellationToken).ConfigureAwait(false);
            purged += outcome.Succeeded;
        }

        return purged;
    }

    private async Task<QuarantineOutcome> ProcessEntryAsync(Guid entryId, QuarantineAction action, CancellationToken cancellationToken)
    {
        var entries = (await store.LoadAsync(cancellationToken).ConfigureAwait(false)).ToList();
        var entry = entries.FirstOrDefault(existing => existing.Id == entryId);
        if (entry is null)
        {
            return new QuarantineOutcome(false, []);
        }

        var operations = entry.Items
            .Select(item => (Item: item, Operation: new QuarantineOperation(action, item.Kind, item.OriginalPath, item.StoredPath)))
            .ToList();
        var results = await RunAsync(operations.Select(pair => (pair.Operation, pair.Item.RequiresAdmin)).ToList(), cancellationToken).ConfigureAwait(false);

        var remaining = operations
            .Where(pair => !results.Any(result => result.Succeeded && result.Operation == pair.Operation))
            .Select(pair => pair.Item)
            .ToList();
        entries.Remove(entry);
        if (remaining.Count > 0)
        {
            entries.Add(entry with { Items = remaining });
        }

        await store.SaveAsync(entries.OrderBy(existing => existing.CreatedAt).ToList(), cancellationToken).ConfigureAwait(false);
        return new QuarantineOutcome(false, results) { NeedingAdmin = operations.Count(pair => pair.Item.RequiresAdmin) };
    }

    // Primero lo del usuario (sin UAC) y luego, en un solo lote, lo que necesita administrador
    private async Task<List<QuarantineOperationResult>> RunAsync(IReadOnlyList<(QuarantineOperation Operation, bool Admin)> operations, CancellationToken cancellationToken)
    {
        var results = new List<QuarantineOperationResult>();
        var userOperations = operations.Where(item => !item.Admin).Select(item => item.Operation).ToList();
        var adminOperations = operations.Where(item => item.Admin).Select(item => item.Operation).ToList();

        if (userOperations.Count > 0)
        {
            results.AddRange(await local.ExecuteAsync(userOperations, cancellationToken).ConfigureAwait(false));
        }

        if (adminOperations.Count > 0)
        {
            results.AddRange(await elevated.ExecuteAsync(adminOperations, cancellationToken).ConfigureAwait(false));
        }

        return results;
    }

    private bool IsProtected(Leftover leftover) => leftover.Kind == LeftoverKind.RegistryKey
        ? ProtectedPaths.IsProtectedRegistryKey(leftover.Path)
        : ProtectedPaths.IsProtectedPath(leftover.Path, folders);
}
