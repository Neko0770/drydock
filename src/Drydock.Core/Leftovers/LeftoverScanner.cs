using Drydock.Core.Apps;

namespace Drydock.Core.Leftovers;

/// <summary>
/// Decide qué candidatos son residuos de la app desinstalada y con qué confianza.
/// Tres reglas de seguridad van antes que todo: nunca lo protegido (<see cref="ProtectedPaths"/>),
/// nunca lo que también parece de otra app que sigue instalada y nunca nombres demasiado cortos para estar seguro.
/// </summary>
public static class LeftoverScanner
{
    private const int MinimumKeyLength = 3; // «QQ» o «7z» darían demasiados falsos positivos
    private const int MinimumPartialKeyLength = 5;

    /// <param name="app">La app tal como era antes de desinstalarla.</param>
    /// <param name="candidates">Lo que hay en el disco y en el registro (lo lee Drydock.Windows).</param>
    /// <param name="stillInstalled">Las apps que siguen instaladas después de desinstalar.</param>
    public static IReadOnlyList<Leftover> Scan(
        InstalledApp app,
        IReadOnlyList<LeftoverCandidate> candidates,
        IReadOnlyList<InstalledApp> stillInstalled,
        KnownFolders folders)
    {
        ArgumentNullException.ThrowIfNull(app);
        ArgumentNullException.ThrowIfNull(candidates);
        ArgumentNullException.ThrowIfNull(stillInstalled);

        var appKey = AppNameKey.Of(app.Name);
        var publisherKey = AppNameKey.Of(app.Publisher);
        var others = stillInstalled.Where(other => other.Id != app.Id).ToList();
        var otherKeys = others.Select(other => AppNameKey.Of(other.Name)).Where(key => key.Length > 0).ToHashSet();

        var leftovers = new List<Leftover>();
        foreach (var candidate in candidates)
        {
            if (IsProtected(candidate, folders) || BelongsToAnotherApp(candidate, others, otherKeys))
            {
                continue;
            }

            if (Judge(candidate, app, appKey, publisherKey, otherKeys) is { } verdict)
            {
                leftovers.Add(new Leftover(candidate.Kind, candidate.Path, verdict.Confidence, verdict.Reason, candidate.SizeBytes));
            }
        }

        return leftovers
            .DistinctBy(leftover => leftover.Path, StringComparer.OrdinalIgnoreCase)
            .OrderByDescending(leftover => leftover.Confidence)
            .ThenBy(leftover => leftover.Path, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static (LeftoverConfidence Confidence, LeftoverReason Reason)? Judge(
        LeftoverCandidate candidate, InstalledApp app, string appKey, string publisherKey, HashSet<string> otherKeys)
    {
        // Lo más seguro: lo que la propia app decía que era suyo y sigue ahí
        if (candidate.Location == LeftoverLocation.InstallFolder && SamePath(candidate.Path, app.InstallLocation))
        {
            return (LeftoverConfidence.High, LeftoverReason.InstallFolderStillExists);
        }

        if (candidate.Location == LeftoverLocation.UninstallEntry)
        {
            return (LeftoverConfidence.High, LeftoverReason.UninstallEntryStillExists);
        }

        if (appKey.Length < MinimumKeyLength)
        {
            return null;
        }

        var key = AppNameKey.Of(candidate.Name);
        if (key == appKey)
        {
            return (LeftoverConfidence.Medium, LeftoverReason.NamedAfterApp);
        }

        // Carpeta o clave del editor: solo si dentro no queda nada más que lo de esta app
        if (publisherKey.Length >= MinimumKeyLength && key == publisherKey && candidate.ChildNames is { } children)
        {
            var onlyThisApp = children.All(child => AppNameKey.Of(child) is var childKey && (childKey == appKey || childKey.Length == 0));
            return onlyThisApp ? (LeftoverConfidence.Medium, LeftoverReason.NamedAfterPublisher) : null;
        }

        // Parecido (uno contiene al otro): puede ser, pero no se marca por defecto
        if (key.Length >= MinimumPartialKeyLength && appKey.Length >= MinimumPartialKeyLength
            && (key.Contains(appKey, StringComparison.Ordinal) || appKey.Contains(key, StringComparison.Ordinal))
            && !otherKeys.Any(other => other.Contains(key, StringComparison.Ordinal) || key.Contains(other, StringComparison.Ordinal)))
        {
            return (LeftoverConfidence.Low, LeftoverReason.NamedAfterApp);
        }

        return null;
    }

    private static bool IsProtected(LeftoverCandidate candidate, KnownFolders folders) => candidate.Kind == LeftoverKind.RegistryKey
        ? ProtectedPaths.IsProtectedRegistryKey(candidate.Path)
        : ProtectedPaths.IsProtectedPath(candidate.Path, folders);

    // Si otra app instalada se llama igual o vive dentro de esa carpeta, no es un residuo: es de ella
    private static bool BelongsToAnotherApp(LeftoverCandidate candidate, IReadOnlyList<InstalledApp> others, HashSet<string> otherKeys)
    {
        if (candidate.Kind == LeftoverKind.RegistryKey && candidate.Location == LeftoverLocation.UninstallEntry)
        {
            return false;
        }

        if (otherKeys.Contains(AppNameKey.Of(candidate.Name)))
        {
            return true;
        }

        if (candidate.ChildNames is { } children && children.Any(child => otherKeys.Contains(AppNameKey.Of(child))))
        {
            return true;
        }

        return candidate.Kind != LeftoverKind.RegistryKey
            && others.Any(other => other.InstallLocation is { } location && (SamePath(location, candidate.Path) || IsInside(location, candidate.Path)));
    }

    private static bool SamePath(string? a, string? b) =>
        a is not null && b is not null && string.Equals(Clean(a), Clean(b), StringComparison.OrdinalIgnoreCase);

    private static bool IsInside(string path, string folder) =>
        Clean(path).StartsWith(Clean(folder) + @"\", StringComparison.OrdinalIgnoreCase);

    private static string Clean(string path) => path.Trim().Replace('/', '\\').TrimEnd('\\');
}
