using Drydock.Core.Updates;
using Drydock.Data.Database;
using Microsoft.EntityFrameworkCore;

namespace Drydock.Data.Updates;

/// <summary>Guarda las reglas del usuario (saltar una versión, no actualizar nunca) en la base de datos.</summary>
public sealed class SqliteUpdateRuleStore(Func<DrydockDbContext> createContext) : IUpdateRuleStore
{
    public async Task<IReadOnlyList<UpdateRule>> LoadAsync(CancellationToken cancellationToken = default)
    {
        await using var context = createContext();
        var rows = await context.UpdateRules.AsNoTracking().OrderBy(row => row.PackageName).ToListAsync(cancellationToken);
        return rows.Select(row => row.ToRule()).ToList();
    }

    public async Task SaveAsync(UpdateRule rule, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(rule);

        await using var context = createContext();
        var existing = await context.UpdateRules.FindAsync([rule.PackageId], cancellationToken);
        if (existing is null)
        {
            context.UpdateRules.Add(UpdateRuleEntity.From(rule));
        }
        else
        {
            existing.PackageName = rule.PackageName;
            existing.Kind = rule.Kind;
            existing.Version = rule.Version;
        }

        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task RemoveAsync(string packageId, CancellationToken cancellationToken = default)
    {
        await using var context = createContext();
        await context.UpdateRules.Where(row => row.PackageId == packageId).ExecuteDeleteAsync(cancellationToken);
    }
}
