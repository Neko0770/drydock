using System.ComponentModel;
using System.Security;
using Drydock.Core.Leftovers;
using Drydock.Core.SafePoints;
using Drydock.Windows.Quarantine;

namespace Drydock.Windows.SafePoints;

/// <summary>
/// Guarda los puntos seguros en <c>%LocalAppData%\Drydock\SafePoints\&lt;id&gt;</c>: copia carpetas y archivos y exporta
/// claves de <c>HKCU</c> con <c>reg.exe</c>. Nunca mueve ni borra el original. Antes de devolver algo comprueba
/// <see cref="UndoRules.ValidateRestore"/>.
/// </summary>
public sealed class SafePointFiles(string root, KnownFolders folders) : ISafePointFiles
{
    public static string DefaultRoot => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Drydock", "SafePoints");

    public string FolderFor(Guid pointId) => Path.Combine(root, pointId.ToString("N"));

    public Task<IReadOnlyList<SafePointItem>> CopyAsync(Guid pointId, IReadOnlyList<PlannedCopy> copies, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(copies);
        return Task.Run<IReadOnlyList<SafePointItem>>(() =>
        {
            var folder = FolderFor(pointId);
            Directory.CreateDirectory(folder);
            var items = new List<SafePointItem>();
            for (var index = 0; index < copies.Count; index++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var copy = copies[index];
                var stored = Path.Combine(folder, index.ToString(System.Globalization.CultureInfo.InvariantCulture) + (copy.Kind == SafePointItemKind.RegistryKey ? ".reg" : string.Empty));
                try
                {
                    switch (copy.Kind)
                    {
                        case SafePointItemKind.Folder:
                            CopyDirectory(copy.Path, stored);
                            break;
                        case SafePointItemKind.File:
                            File.Copy(copy.Path, stored);
                            break;
                        case SafePointItemKind.RegistryKey:
                            RegExe.Run("export", copy.Path, stored, "/y");
                            break;
                        default:
                            continue;
                    }

                    items.Add(new SafePointItem(copy.Kind, copy.Path, stored, RequiresAdmin: false, copy.SizeBytes));
                }
                catch (Exception exception) when (IsExpected(exception))
                {
                    // Si algo no se puede copiar (en uso, sin permiso), el punto seguro sigue con lo demás
                }
            }

            return items;
        }, cancellationToken);
    }

    public Task<IReadOnlyList<SafePointRestoreResult>> RestoreAsync(IReadOnlyList<SafePointItem> items, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(items);
        return Task.Run<IReadOnlyList<SafePointRestoreResult>>(() => items
            .Where(item => item.Kind != SafePointItemKind.Installer)
            .Select(item =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (UndoRules.ValidateRestore(item, root, folders) is { } reason)
                {
                    return new SafePointRestoreResult(item, false, reason);
                }

                try
                {
                    switch (item.Kind)
                    {
                        case SafePointItemKind.Folder:
                            CopyDirectory(item.StoredPath, item.OriginalPath, overwrite: true);
                            break;
                        case SafePointItemKind.File:
                            File.Copy(item.StoredPath, item.OriginalPath, overwrite: true);
                            break;
                        default:
                            RegExe.Run("import", item.StoredPath);
                            break;
                    }

                    return new SafePointRestoreResult(item, true);
                }
                catch (Exception exception) when (IsExpected(exception))
                {
                    return new SafePointRestoreResult(item, false, exception.Message);
                }
            })
            .ToList(), cancellationToken);
    }

    public Task DeleteAsync(Guid pointId, CancellationToken cancellationToken = default) => Task.Run(() =>
    {
        var folder = FolderFor(pointId);
        if (Directory.Exists(folder))
        {
            Directory.Delete(folder, recursive: true);
        }
    }, cancellationToken);

    public Task<long> TotalBytesAsync(CancellationToken cancellationToken = default) => Task.Run(() =>
        Directory.Exists(root)
            ? new DirectoryInfo(root).EnumerateFiles("*", new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = FileAttributes.ReparsePoint, IgnoreInaccessible = true }).Sum(file => file.Length)
            : 0L, cancellationToken);

    private static bool IsExpected(Exception exception) =>
        exception is IOException or UnauthorizedAccessException or SecurityException or InvalidOperationException or Win32Exception;

    // Copia una carpeta entera; los enlaces (reparse points) no se siguen, para no salirse de la carpeta de la app
    private static void CopyDirectory(string from, string to, bool overwrite = false)
    {
        Directory.CreateDirectory(to);
        foreach (var file in Directory.EnumerateFiles(from))
        {
            File.Copy(file, Path.Combine(to, Path.GetFileName(file)), overwrite);
        }

        foreach (var folder in Directory.EnumerateDirectories(from, "*", new EnumerationOptions { AttributesToSkip = FileAttributes.ReparsePoint }))
        {
            CopyDirectory(folder, Path.Combine(to, Path.GetFileName(folder)), overwrite);
        }
    }
}
