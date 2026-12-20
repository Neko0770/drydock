using Drydock.Core.Apps;
using Drydock.Core.Text;

namespace Drydock.Core.Inventory;

/// <summary>Junta las apps de todas las fuentes en una sola lista, sin duplicados y ordenada.</summary>
public static class AppInventory
{
    /// <summary>Une las apps, quita los duplicados y las ordena por nombre (sin distinguir mayúsculas ni tildes).</summary>
    public static IReadOnlyList<InstalledApp> Merge(IEnumerable<InstalledApp> apps)
    {
        ArgumentNullException.ThrowIfNull(apps);

        return apps
            .GroupBy(app => app.Id, StringComparer.OrdinalIgnoreCase)
            .Select(sameId => sameId.First())
            .GroupBy(DuplicateKey, StringComparer.Ordinal)
            .Select(PickBest)
            .OrderBy(app => TextNormalizer.Normalize(app.Name), StringComparer.Ordinal)
            .ThenBy(app => app.Id, StringComparer.Ordinal)
            .ToList();
    }

    // Dos entradas son la misma app si vienen de la misma fuente y coinciden nombre, versión, editor y carpeta.
    // Si cambia la carpeta o la versión, son instalaciones distintas (por ejemplo, una para todos y otra solo para ti).
    // Nunca se mezclan fuentes distintas: un MSIX y un programa clásico con el mismo nombre se quedan los dos.
    private static string DuplicateKey(InstalledApp app) => string.Join(
        '|',
        app.Source,
        TextNormalizer.Normalize(app.Name),
        TextNormalizer.Normalize(app.Version),
        TextNormalizer.Normalize(app.Publisher),
        TextNormalizer.Normalize(app.InstallLocation));

    // De varias entradas de la misma app, se queda la más completa.
    private static InstalledApp PickBest(IEnumerable<InstalledApp> duplicates) => duplicates
        .OrderBy(app => app.IsSystemComponent)
        .ThenBy(app => app.InstallLocation is null)
        .ThenBy(app => app.EstimatedSizeBytes is null)
        .ThenBy(app => app.Scope != InstallScope.Machine)
        .ThenBy(app => app.Id, StringComparer.Ordinal)
        .First();
}
