using System.Runtime.InteropServices;
using Drydock.Core.Apps;
using Drydock.Core.Shortcuts;

namespace Drydock.Windows.Shortcuts;

/// <summary>
/// Accesos directos del escritorio (el del usuario y el público). Se leen y se crean con el objeto COM <c>WScript.Shell</c>
/// de Windows. Si el que desaparece estaba en el escritorio público (necesitaría administrador), se crea en el del usuario.
/// </summary>
public sealed class DesktopShortcuts : IDesktopShortcuts
{
    private static readonly string BackupRoot = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Drydock", "Shortcuts");

    public Task<IReadOnlyList<ShortcutSnapshot>> SnapshotAsync(InstalledApp app, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(app);
        return Task.Run<IReadOnlyList<ShortcutSnapshot>>(() =>
        {
            if (string.IsNullOrWhiteSpace(app.InstallLocation) || !Directory.Exists(app.InstallLocation))
            {
                return [];
            }

            var folder = app.InstallLocation.TrimEnd('\\') + @"\";
            var snapshots = new List<ShortcutSnapshot>();
            foreach (var link in DesktopLinks())
            {
                if (Read(link) is not { } shortcut || !shortcut.Target.StartsWith(folder, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                Directory.CreateDirectory(BackupRoot);
                var backup = Path.Combine(BackupRoot, Guid.NewGuid().ToString("N") + ".lnk");
                File.Copy(link, backup);
                snapshots.Add(new ShortcutSnapshot(link, shortcut.Target, shortcut.Arguments, backup, Path.GetDirectoryName(app.InstallLocation.TrimEnd('\\'))));
            }

            return snapshots;
        }, cancellationToken);
    }

    public Task<int> RestoreMissingAsync(IReadOnlyList<ShortcutSnapshot> snapshots, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(snapshots);
        return Task.Run(() =>
        {
            var restored = 0;
            foreach (var snapshot in snapshots)
            {
                try
                {
                    if (!File.Exists(snapshot.LinkPath) && Restore(snapshot))
                    {
                        restored++;
                    }
                }
                catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or COMException)
                {
                    // Si no se puede, se sigue con los demás
                }
                finally
                {
                    TryDelete(snapshot.BackupPath);
                }
            }

            return restored;
        }, cancellationToken);
    }

    private static bool Restore(ShortcutSnapshot snapshot)
    {
        var userDesktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        var linkPath = IsInside(snapshot.LinkPath, userDesktop) ? snapshot.LinkPath : Path.Combine(userDesktop, Path.GetFileName(snapshot.LinkPath));

        // La misma app sigue en su sitio: basta con el acceso directo de antes
        if (File.Exists(snapshot.TargetPath))
        {
            File.Copy(snapshot.BackupPath, linkPath, overwrite: false);
            return true;
        }

        // La versión nueva está en otra carpeta (Blender 5.2 → Blender 5.3): el mismo .exe, el más nuevo
        if (FindNewTarget(snapshot) is not { } target)
        {
            return false;
        }

        Create(linkPath, target, snapshot.Arguments);
        return true;
    }

    private static string? FindNewTarget(ShortcutSnapshot snapshot)
    {
        if (snapshot.SearchRoot is not { } root || !Directory.Exists(root))
        {
            return null;
        }

        var options = new EnumerationOptions { RecurseSubdirectories = true, MaxRecursionDepth = 2, IgnoreInaccessible = true, AttributesToSkip = FileAttributes.ReparsePoint };
        return Directory.EnumerateFiles(root, Path.GetFileName(snapshot.TargetPath), options)
            .OrderByDescending(File.GetLastWriteTimeUtc)
            .FirstOrDefault();
    }

    private static IEnumerable<string> DesktopLinks()
    {
        foreach (var desktop in new[] { Environment.SpecialFolder.DesktopDirectory, Environment.SpecialFolder.CommonDesktopDirectory }.Select(Environment.GetFolderPath))
        {
            if (desktop.Length == 0 || !Directory.Exists(desktop))
            {
                continue;
            }

            foreach (var link in Directory.EnumerateFiles(desktop, "*.lnk"))
            {
                yield return link;
            }
        }
    }

    private static (string Target, string? Arguments)? Read(string link)
    {
        try
        {
            dynamic shortcut = Shell().CreateShortcut(link);
            string target = shortcut.TargetPath;
            string arguments = shortcut.Arguments;
            return string.IsNullOrWhiteSpace(target) ? null : (target, string.IsNullOrWhiteSpace(arguments) ? null : arguments);
        }
        catch (COMException)
        {
            return null;
        }
    }

    private static void Create(string linkPath, string target, string? arguments)
    {
        dynamic shortcut = Shell().CreateShortcut(linkPath);
        shortcut.TargetPath = target;
        shortcut.WorkingDirectory = Path.GetDirectoryName(target) ?? string.Empty;
        shortcut.Arguments = arguments ?? string.Empty;
        shortcut.IconLocation = target + ",0";
        shortcut.Save();
    }

    private static dynamic Shell() =>
        Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell") ?? throw new COMException("WScript.Shell no está disponible."))
        ?? throw new COMException("WScript.Shell no está disponible.");

    private static bool IsInside(string path, string folder) =>
        folder.Length > 0 && path.StartsWith(folder.TrimEnd('\\') + @"\", StringComparison.OrdinalIgnoreCase);

    private static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
        }
    }
}
