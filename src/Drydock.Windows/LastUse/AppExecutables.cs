using System.Collections.Concurrent;
using System.Security;
using Drydock.Core.Apps;
using Drydock.Core.LastUse;

namespace Drydock.Windows.LastUse;

/// <summary>Los .exe de la carpeta de cada app (y de sus subcarpetas directas), para cruzar con Prefetch. Se guardan en memoria.</summary>
public sealed class AppExecutables : IAppExecutables
{
    private const int MaxFiles = 200;
    private static readonly EnumerationOptions Options = new() { IgnoreInaccessible = true, AttributesToSkip = FileAttributes.ReparsePoint, RecurseSubdirectories = true, MaxRecursionDepth = 1 };
    private readonly ConcurrentDictionary<string, IReadOnlyCollection<string>> _cache = new(StringComparer.Ordinal);

    public IReadOnlyCollection<string> NamesOf(InstalledApp app)
    {
        ArgumentNullException.ThrowIfNull(app);
        return _cache.GetOrAdd(app.Id, _ => Read(app.InstallLocation));
    }

    private static IReadOnlyCollection<string> Read(string? folder)
    {
        if (string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder))
        {
            return [];
        }

        try
        {
            return Directory.EnumerateFiles(folder, "*.exe", Options).Take(MaxFiles).Select(Path.GetFileName).OfType<string>().ToHashSet(StringComparer.OrdinalIgnoreCase);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or SecurityException)
        {
            return [];
        }
    }
}
