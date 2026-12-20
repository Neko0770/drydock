using System.Security;
using Drydock.Core.Apps;
using Drydock.Core.Leftovers;
using Microsoft.Win32;

namespace Drydock.Windows.Leftovers;

/// <summary>
/// Lee del disco y del registro todo lo que podría ser un residuo: la carpeta de instalación, la entrada de «Aplicaciones»,
/// las carpetas de primer y segundo nivel de Program Files, ProgramData y AppData, y las claves de primer y segundo nivel
/// de SOFTWARE. Solo lee y devuelve datos crudos: qué es un residuo lo decide <see cref="LeftoverScanner"/> en Core.
/// </summary>
public sealed class LeftoverCandidateReader : ILeftoverCandidateSource
{
    private const int MaxChildren = 200; // Para no eternizarse en carpetas enormes

    private static readonly EnumerationOptions Options = new()
    {
        IgnoreInaccessible = true,
        AttributesToSkip = FileAttributes.ReparsePoint, // No seguir enlaces: podrían llevar a cualquier sitio
    };

    private readonly IReadOnlyList<RegistryRoot> _registryRoots;

    public LeftoverCandidateReader()
        : this(WindowsKnownFolders.Read(), RegistryRoot.Defaults)
    {
    }

    internal LeftoverCandidateReader(KnownFolders folders, IReadOnlyList<RegistryRoot> registryRoots)
    {
        Folders = folders;
        _registryRoots = registryRoots;
    }

    public KnownFolders Folders { get; }

    public Task<IReadOnlyList<LeftoverCandidate>> ReadAsync(InstalledApp app, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(app);
        return Task.Run<IReadOnlyList<LeftoverCandidate>>(() => Read(app, cancellationToken), cancellationToken);
    }

    private List<LeftoverCandidate> Read(InstalledApp app, CancellationToken cancellationToken)
    {
        var candidates = new List<LeftoverCandidate>();

        if (!string.IsNullOrWhiteSpace(app.InstallLocation) && Directory.Exists(app.InstallLocation))
        {
            candidates.Add(new LeftoverCandidate(LeftoverKind.Folder, app.InstallLocation, Path.GetFileName(app.InstallLocation.TrimEnd('\\', '/')), LeftoverLocation.InstallFolder));
        }

        if (UninstallEntry(app) is { } entry)
        {
            candidates.Add(entry);
        }

        (string? Root, LeftoverLocation Location)[] folderRoots =
        [
            (Folders.ProgramFiles, LeftoverLocation.ProgramFiles),
            (Folders.ProgramFilesX86, LeftoverLocation.ProgramFiles),
            (Folders.ProgramData, LeftoverLocation.ProgramData),
            (Folders.AppDataRoaming, LeftoverLocation.AppDataRoaming),
            (Folders.AppDataLocal, LeftoverLocation.AppDataLocal),
        ];
        foreach (var (root, location) in folderRoots.DistinctBy(pair => pair.Root, StringComparer.OrdinalIgnoreCase))
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!string.IsNullOrWhiteSpace(root))
            {
                AddFolders(candidates, root, location);
            }
        }

        foreach (var root in _registryRoots)
        {
            cancellationToken.ThrowIfCancellationRequested();
            AddKeys(candidates, root);
        }

        return candidates;
    }

    // Carpetas de primer nivel (con lo que tienen dentro) y de segundo nivel
    private static void AddFolders(List<LeftoverCandidate> candidates, string root, LeftoverLocation location)
    {
        foreach (var folder in SafeDirectories(root))
        {
            var children = SafeEntries(folder);
            candidates.Add(new LeftoverCandidate(LeftoverKind.Folder, folder, Path.GetFileName(folder), location, ChildNames: children));

            foreach (var child in SafeDirectories(folder).Take(MaxChildren))
            {
                candidates.Add(new LeftoverCandidate(LeftoverKind.Folder, child, Path.GetFileName(child), location));
            }
        }
    }

    // Claves de primer nivel (con sus subclaves) y de segundo nivel
    private static void AddKeys(List<LeftoverCandidate> candidates, RegistryRoot root)
    {
        try
        {
            using var baseKey = RegistryKey.OpenBaseKey(root.Hive, root.View);
            using var parent = baseKey.OpenSubKey(root.KeyPath);
            if (parent is null)
            {
                return;
            }

            foreach (var name in parent.GetSubKeyNames())
            {
                using var key = parent.OpenSubKey(name);
                var children = key?.GetSubKeyNames().Take(MaxChildren).ToArray() ?? [];
                var path = $@"{root.DisplayPath}\{name}";
                candidates.Add(new LeftoverCandidate(LeftoverKind.RegistryKey, path, name, LeftoverLocation.RegistrySoftware, ChildNames: children));

                foreach (var child in children)
                {
                    candidates.Add(new LeftoverCandidate(LeftoverKind.RegistryKey, $@"{path}\{child}", child, LeftoverLocation.RegistrySoftware));
                }
            }
        }
        catch (Exception exception) when (exception is SecurityException or UnauthorizedAccessException or IOException)
        {
            // Una zona sin permiso no impide leer las demás
        }
    }

    // La entrada de «Aplicaciones» de la app, si sigue existiendo (registry:HKLM64:<clave> → su ruta)
    private static LeftoverCandidate? UninstallEntry(InstalledApp app)
    {
        var parts = app.Id.Split(':', 3);
        if (parts.Length != 3 || parts[0] != "registry")
        {
            return null;
        }

        var (hive, view, path, display) = parts[1] switch
        {
            "HKLM64" => (RegistryHive.LocalMachine, RegistryView.Registry64, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall", @"HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall"),
            "HKLM32" => (RegistryHive.LocalMachine, RegistryView.Registry32, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall", @"HKLM\SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall"),
            "HKCU" => (RegistryHive.CurrentUser, RegistryView.Default, @"Software\Microsoft\Windows\CurrentVersion\Uninstall", @"HKCU\Software\Microsoft\Windows\CurrentVersion\Uninstall"),
            _ => (default(RegistryHive), default(RegistryView), string.Empty, string.Empty),
        };
        if (path.Length == 0)
        {
            return null;
        }

        try
        {
            using var baseKey = RegistryKey.OpenBaseKey(hive, view);
            using var key = baseKey.OpenSubKey($@"{path}\{parts[2]}");
            return key is null ? null : new LeftoverCandidate(LeftoverKind.RegistryKey, $@"{display}\{parts[2]}", parts[2], LeftoverLocation.UninstallEntry);
        }
        catch (Exception exception) when (exception is SecurityException or UnauthorizedAccessException or IOException)
        {
            return null;
        }
    }

    private static IEnumerable<string> SafeDirectories(string folder)
    {
        try
        {
            return Directory.EnumerateDirectories(folder, "*", Options).ToList();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or SecurityException)
        {
            return [];
        }
    }

    private static string[] SafeEntries(string folder)
    {
        try
        {
            return Directory.EnumerateFileSystemEntries(folder, "*", Options).Take(MaxChildren).Select(Path.GetFileName).OfType<string>().ToArray();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or SecurityException)
        {
            return [];
        }
    }
}

/// <summary>Una zona del registro donde buscar claves de apps, y cómo se escribe su ruta para Drydock.</summary>
internal sealed record RegistryRoot(RegistryHive Hive, RegistryView View, string KeyPath, string DisplayPath)
{
    public static readonly IReadOnlyList<RegistryRoot> Defaults =
    [
        new(RegistryHive.LocalMachine, RegistryView.Registry64, "SOFTWARE", @"HKLM\SOFTWARE"),
        new(RegistryHive.LocalMachine, RegistryView.Registry64, @"SOFTWARE\WOW6432Node", @"HKLM\SOFTWARE\WOW6432Node"),
        new(RegistryHive.CurrentUser, RegistryView.Default, "Software", @"HKCU\Software"),
    ];
}
