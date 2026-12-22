using Drydock.Core.Apps;
using Drydock.Core.Text;

namespace Drydock.Core.Updates;

/// <summary>
/// Decide qué actualizaciones se ofrecen: las que WinGet ve, las de versión instalada desconocida
/// (se enseñan como «puede que haya actualización») y quita las que el usuario ha decidido saltar o no hacer nunca.
/// </summary>
public static class UpdateFinder
{
    public static IReadOnlyList<PackageUpdate> Find(
        IReadOnlyList<InstalledApp> apps,
        IReadOnlyList<WinGetPackageInfo> packages,
        IReadOnlyList<UpdateRule> rules)
    {
        ArgumentNullException.ThrowIfNull(apps);
        ArgumentNullException.ThrowIfNull(packages);
        ArgumentNullException.ThrowIfNull(rules);

        var matcher = new PackageMatcher(apps);
        var rulesByPackage = rules
            .GroupBy(rule => rule.PackageId, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.Last(), StringComparer.OrdinalIgnoreCase);

        var updates = new List<PackageUpdate>();
        foreach (var package in packages.DistinctBy(package => package.Id, StringComparer.OrdinalIgnoreCase))
        {
            if (string.IsNullOrWhiteSpace(package.AvailableVersion))
            {
                continue; // Sin versión en el catálogo no hay nada que ofrecer
            }

            var installed = KnownVersion(package.InstalledVersion);
            var hasUpdate = installed is null || package.IsUpdateAvailable;
            if (!hasUpdate || IsBlocked(rulesByPackage, package))
            {
                continue;
            }

            var (app, kind) = matcher.Find(package);
            updates.Add(new PackageUpdate
            {
                PackageId = package.Id,
                CatalogName = package.CatalogName,
                Name = app?.Name ?? package.Name,
                InstalledVersion = installed,
                AvailableVersion = package.AvailableVersion.Trim(),
                AppId = app?.Id,
                MatchKind = kind,
                ReleaseNotes = string.IsNullOrWhiteSpace(package.ReleaseNotes) ? null : package.ReleaseNotes.Trim(),
                ReleaseNotesUrl = string.IsNullOrWhiteSpace(package.ReleaseNotesUrl) ? null : package.ReleaseNotesUrl.Trim(),
            });
        }

        return updates.OrderBy(update => TextNormalizer.Normalize(update.Name), StringComparer.Ordinal).ToList();
    }

    /// <summary>
    /// Qué paquete de WinGet es cada app, tenga actualización o no (lo usan los puntos seguros para poder volver a instalarla).
    /// Solo los cruces seguros (<see cref="PackageMatcher"/>).
    /// </summary>
    public static IReadOnlyList<PackageLink> Links(IReadOnlyList<InstalledApp> apps, IReadOnlyList<WinGetPackageInfo> packages)
    {
        ArgumentNullException.ThrowIfNull(apps);
        ArgumentNullException.ThrowIfNull(packages);

        var matcher = new PackageMatcher(apps);
        return packages
            .DistinctBy(package => package.Id, StringComparer.OrdinalIgnoreCase)
            .Select(package => (package, match: matcher.Find(package)))
            .Where(pair => pair.match.App is not null && pair.match.Kind != PackageMatchKind.None)
            .Select(pair => new PackageLink(
                pair.match.App!.Id,
                pair.package.Id,
                KnownVersion(pair.package.InstalledVersion),
                pair.package.InstallerType is null && pair.package.InstalledScope is null ? null : new InstallerChoice(pair.package.InstallerType, pair.package.InstalledScope),
                pair.package.CatalogName))
            .ToList();
    }

    /// <summary>La versión instalada, o <c>null</c> si WinGet no la sabe ("Unknown" o vacía).</summary>
    public static string? KnownVersion(string? version) =>
        string.IsNullOrWhiteSpace(version) || version.Trim().Equals("Unknown", StringComparison.OrdinalIgnoreCase)
            ? null
            : version.Trim();

    private static bool IsBlocked(Dictionary<string, UpdateRule> rules, WinGetPackageInfo package)
    {
        if (!rules.TryGetValue(package.Id, out var rule))
        {
            return false;
        }

        return rule.Kind switch
        {
            UpdateRuleKind.NeverUpdate => true,
            UpdateRuleKind.SkipVersion => string.Equals(rule.Version?.Trim(), package.AvailableVersion?.Trim(), StringComparison.OrdinalIgnoreCase),
            _ => false,
        };
    }
}
