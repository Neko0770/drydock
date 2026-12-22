using Drydock.Core.Apps;
using Drydock.Core.Leftovers;

namespace Drydock.Core.LastUse;

/// <summary>
/// Decide el último uso de cada app a partir de las señales de Windows y de Drydock: se queda con la más reciente
/// de las que son seguro de esa app. Mejor no saberlo que dar el de otra app.
/// </summary>
public static class LastUseResolver
{
    /// <summary>Días sin usar para que una app cuente como olvidada.</summary>
    public const int ForgottenAfterDays = 90;

    // Ejecutables con nombres que tienen muchas apps: con solo el nombre (Prefetch) no se sabe de cuál son
    private static readonly HashSet<string> GenericNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "setup.exe", "install.exe", "installer.exe", "uninstall.exe", "uninst.exe", "unins000.exe", "unins001.exe",
        "update.exe", "updater.exe", "launcher.exe", "helper.exe", "crashpad_handler.exe", "crashreporter.exe",
        "elevate.exe", "notification_helper.exe", "maintenanceservice.exe", "service.exe", "app.exe", "main.exe",
    };

    /// <param name="apps">Las apps instaladas.</param>
    /// <param name="signals">Lo que han leído las fuentes.</param>
    /// <param name="executablesOf">Los nombres de los .exe de cada app (solo hace falta para Prefetch).</param>
    /// <param name="folders">Para no dar por buena una app cuya «carpeta» es, por ejemplo, Program Files entera.</param>
    public static IReadOnlyDictionary<string, LastUseInfo> Resolve(
        IReadOnlyList<InstalledApp> apps,
        IReadOnlyList<LastUseSignal> signals,
        Func<InstalledApp, IReadOnlyCollection<string>> executablesOf,
        KnownFolders folders)
    {
        ArgumentNullException.ThrowIfNull(apps);
        ArgumentNullException.ThrowIfNull(signals);
        ArgumentNullException.ThrowIfNull(executablesOf);
        ArgumentNullException.ThrowIfNull(folders);

        var result = new Dictionary<string, LastUseInfo>(StringComparer.Ordinal);
        void Offer(InstalledApp app, LastUseSignal signal)
        {
            if (!result.TryGetValue(app.Id, out var current) || signal.When > current.When)
            {
                result[app.Id] = new LastUseInfo(signal.When, signal.Source);
            }
        }

        var byId = apps.ToDictionary(app => app.Id, StringComparer.Ordinal);
        var byAumid = apps.Where(app => !string.IsNullOrWhiteSpace(app.AppUserModelId))
            .GroupBy(app => app.AppUserModelId!, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.OrdinalIgnoreCase);
        var withFolder = apps
            .Where(app => UsableFolder(app.InstallLocation, folders) is not null)
            .Select(app => (App: app, Folder: UsableFolder(app.InstallLocation, folders)!))
            .OrderByDescending(pair => pair.Folder.Length) // La carpeta más concreta gana (Office dentro de Microsoft…)
            .ToList();
        var byExeName = BuildExeIndex(apps, executablesOf, signals);

        foreach (var signal in signals)
        {
            switch (signal.KeyKind)
            {
                case LastUseKeyKind.AppId when byId.TryGetValue(signal.Key, out var app):
                    Offer(app, signal);
                    break;
                case LastUseKeyKind.AppUserModelId when byAumid.TryGetValue(signal.Key, out var msix):
                    Offer(msix, signal);
                    break;
                case LastUseKeyKind.ExecutablePath:
                    var path = Clean(signal.Key);
                    var owner = withFolder.FirstOrDefault(pair => path.StartsWith(pair.Folder + @"\", StringComparison.OrdinalIgnoreCase));
                    if (owner.App is not null)
                    {
                        Offer(owner.App, signal);
                    }

                    break;
                case LastUseKeyKind.ExecutableName when byExeName.TryGetValue(signal.Key, out var named):
                    Offer(named, signal);
                    break;
            }
        }

        return result;
    }

    /// <summary>Lleva <see cref="ForgottenAfterDays"/> días o más sin usarse. Si no se sabe, no cuenta como olvidada.</summary>
    public static bool IsForgotten(LastUseInfo? lastUse, DateTimeOffset now) =>
        lastUse is not null && now - lastUse.When >= TimeSpan.FromDays(ForgottenAfterDays);

    // Nombre de .exe → app, solo si es de una única app y no es un nombre genérico
    private static Dictionary<string, InstalledApp> BuildExeIndex(
        IReadOnlyList<InstalledApp> apps,
        Func<InstalledApp, IReadOnlyCollection<string>> executablesOf,
        IReadOnlyList<LastUseSignal> signals)
    {
        if (!signals.Any(signal => signal.KeyKind == LastUseKeyKind.ExecutableName))
        {
            return new Dictionary<string, InstalledApp>(StringComparer.OrdinalIgnoreCase); // Sin Prefetch no hace falta mirar el disco
        }

        return apps
            .SelectMany(app => executablesOf(app).Select(name => (Name: name, App: app)))
            .Where(pair => !GenericNames.Contains(pair.Name))
            .GroupBy(pair => pair.Name, StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Select(pair => pair.App.Id).Distinct().Count() == 1)
            .ToDictionary(group => group.Key, group => group.First().App, StringComparer.OrdinalIgnoreCase);
    }

    // La carpeta de instalación, si sirve para saber que un .exe es de esa app (no vale Program Files entera, ni nada protegido)
    private static string? UsableFolder(string? folder, KnownFolders folders)
    {
        if (string.IsNullOrWhiteSpace(folder))
        {
            return null;
        }

        var clean = Clean(folder);
        return clean.Length <= 3 || ProtectedPaths.IsProtectedPath(clean, folders) ? null : clean;
    }

    private static string Clean(string path) => path.Trim().Trim('"').Replace('/', '\\').TrimEnd('\\');
}
