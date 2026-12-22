using Drydock.Core.Apps;
using Drydock.Core.LastUse;
using Drydock.Core.Text;

namespace Drydock.Core.Inventory;

/// <summary>Aplica una búsqueda, unos filtros y un orden a la lista de apps.</summary>
public static class AppQuery
{
    /// <summary>
    /// Devuelve las apps que cumplen el filtro, ordenadas.
    /// </summary>
    /// <param name="apps">Todas las apps.</param>
    /// <param name="filter">Búsqueda, filtros y orden.</param>
    /// <param name="sizeOf">
    /// Cómo saber el tamaño de cada app para ordenar. Por defecto, el que declara la app;
    /// la interfaz pasa el tamaño real cuando ya lo ha calculado.
    /// </param>
    /// <param name="lastUseOf">El último uso de cada app, si se sabe (para ordenar y para las olvidadas).</param>
    /// <param name="now">Para saber qué apps están olvidadas.</param>
    public static IReadOnlyList<InstalledApp> Apply(
        IEnumerable<InstalledApp> apps,
        AppFilter filter,
        Func<InstalledApp, long?>? sizeOf = null,
        Func<InstalledApp, LastUseInfo?>? lastUseOf = null,
        DateTimeOffset? now = null)
    {
        ArgumentNullException.ThrowIfNull(apps);
        ArgumentNullException.ThrowIfNull(filter);

        var size = sizeOf ?? (app => app.EstimatedSizeBytes);
        var lastUse = lastUseOf ?? (_ => null);
        var terms = TextNormalizer.Normalize(filter.SearchText).Split(' ', StringSplitOptions.RemoveEmptyEntries);

        var visible = apps
            .Where(app => filter.IncludeSystemComponents || !app.IsSystemComponent)
            .Where(app => filter.Source is null || app.Source == filter.Source)
            .Where(app => filter.Scope is null || app.Scope == filter.Scope)
            .Where(app => MatchesAll(app, terms));

        // Olvidadas: lo que más espacio liberaría primero (decisión del plan), sin mirar el orden elegido
        if (filter.OnlyForgotten)
        {
            var today = now ?? DateTimeOffset.UtcNow;
            return ByValue(visible.Where(app => LastUseResolver.IsForgotten(lastUse(app), today)), size, descending: true).ToList();
        }

        return Sort(visible, filter, size, lastUse).ToList();
    }

    // "micro visual" encuentra "Microsoft Visual C++": cada palabra tiene que aparecer en el nombre o el editor
    private static bool MatchesAll(InstalledApp app, string[] terms)
    {
        if (terms.Length == 0)
        {
            return true;
        }

        var text = TextNormalizer.Normalize($"{app.Name} {app.Publisher}");
        return terms.All(term => text.Contains(term, StringComparison.Ordinal));
    }

    private static IOrderedEnumerable<InstalledApp> Sort(IEnumerable<InstalledApp> apps, AppFilter filter, Func<InstalledApp, long?> size, Func<InstalledApp, LastUseInfo?> lastUse) => filter.SortBy switch
    {
        AppSortField.Name => ByName(apps, filter.Descending),
        AppSortField.Publisher => ByText(apps, app => app.Publisher, filter.Descending),
        AppSortField.Size => ByValue(apps, size, filter.Descending),
        AppSortField.InstallDate => ByValue(apps, app => app.InstallDate, filter.Descending),
        AppSortField.LastUse => ByValue(apps, app => lastUse(app)?.When, filter.Descending),
        _ => throw new ArgumentOutOfRangeException(nameof(filter), filter.SortBy, null),
    };

    private static IOrderedEnumerable<InstalledApp> ByName(IEnumerable<InstalledApp> apps, bool descending)
    {
        var ordered = descending
            ? apps.OrderByDescending(NormalizedName, StringComparer.Ordinal)
            : apps.OrderBy(NormalizedName, StringComparer.Ordinal);
        return ordered.ThenBy(app => app.Id, StringComparer.Ordinal);
    }

    // Los valores que faltan (sin editor) van siempre al final, se ordene hacia arriba o hacia abajo
    private static IOrderedEnumerable<InstalledApp> ByText(IEnumerable<InstalledApp> apps, Func<InstalledApp, string?> text, bool descending)
    {
        var withValueFirst = apps.OrderBy(app => string.IsNullOrWhiteSpace(text(app)));
        var ordered = descending
            ? withValueFirst.ThenByDescending(app => TextNormalizer.Normalize(text(app)), StringComparer.Ordinal)
            : withValueFirst.ThenBy(app => TextNormalizer.Normalize(text(app)), StringComparer.Ordinal);
        return ordered.ThenBy(NormalizedName, StringComparer.Ordinal);
    }

    // Igual con los números y las fechas: lo que no se sabe (tamaño sin calcular, sin fecha) va al final
    private static IOrderedEnumerable<InstalledApp> ByValue<TValue>(IEnumerable<InstalledApp> apps, Func<InstalledApp, TValue?> value, bool descending)
        where TValue : struct
    {
        var withValueFirst = apps.OrderBy(app => value(app) is null);
        var ordered = descending
            ? withValueFirst.ThenByDescending(value)
            : withValueFirst.ThenBy(value);
        return ordered.ThenBy(NormalizedName, StringComparer.Ordinal);
    }

    private static string NormalizedName(InstalledApp app) => TextNormalizer.Normalize(app.Name);
}
