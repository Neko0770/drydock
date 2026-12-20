using System.ComponentModel;
using System.Diagnostics;
using System.Security;
using Drydock.Core.Leftovers;
using Drydock.Core.Quarantine;

namespace Drydock.Windows.Quarantine;

/// <summary>
/// Hace de verdad las operaciones de cuarentena en este proceso: mover carpetas y archivos, exportar y borrar claves
/// del registro (con <c>reg.exe</c>) y devolverlo todo. Antes de cada operación comprueba
/// <see cref="QuarantineRules.Validate"/>: lo usan la app (carpeta del usuario) y el helper elevado (carpeta de la máquina).
/// </summary>
public sealed class LocalQuarantineOperations(string storeRoot, KnownFolders folders) : IQuarantineOperations
{
    public Task<IReadOnlyList<QuarantineOperationResult>> ExecuteAsync(IReadOnlyList<QuarantineOperation> operations, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(operations);
        return Task.Run<IReadOnlyList<QuarantineOperationResult>>(() => operations.Select(operation => Execute(operation, cancellationToken)).ToList(), cancellationToken);
    }

    private QuarantineOperationResult Execute(QuarantineOperation operation, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (QuarantineRules.Validate(operation, storeRoot, folders) is { } reason)
        {
            return new QuarantineOperationResult(operation, false, reason);
        }

        try
        {
            switch (operation.Action, operation.Kind)
            {
                case (QuarantineAction.Quarantine, LeftoverKind.RegistryKey):
                    QuarantineKey(operation);
                    break;
                case (QuarantineAction.Quarantine, _):
                    Move(operation.OriginalPath, operation.StoredPath, operation.Kind);
                    break;
                case (QuarantineAction.Restore, LeftoverKind.RegistryKey):
                    RestoreKey(operation);
                    break;
                case (QuarantineAction.Restore, _):
                    if (Exists(operation.OriginalPath))
                    {
                        return new QuarantineOperationResult(operation, false, "Ya hay algo en la ruta original: no se sobrescribe.");
                    }

                    Move(operation.StoredPath, operation.OriginalPath, operation.Kind);
                    break;
                default:
                    Purge(operation.StoredPath);
                    break;
            }

            return new QuarantineOperationResult(operation, true);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or SecurityException or InvalidOperationException or Win32Exception)
        {
            return new QuarantineOperationResult(operation, false, exception.Message);
        }
    }

    private static void Move(string from, string to, LeftoverKind kind)
    {
        if (Path.GetDirectoryName(to) is { Length: > 0 } parent)
        {
            Directory.CreateDirectory(parent);
        }

        if (kind == LeftoverKind.File)
        {
            File.Move(from, to);
            return;
        }

        try
        {
            Directory.Move(from, to);
        }
        catch (IOException) when (!SameVolume(from, to))
        {
            // Directory.Move no cruza de disco (D:\ → C:\): se copia y luego se borra el original
            CopyDirectory(from, to);
            Directory.Delete(from, recursive: true);
        }
    }

    private static void QuarantineKey(QuarantineOperation operation)
    {
        var key = RegistryPath.Parse(operation.OriginalPath) ?? throw new InvalidOperationException("Ruta del registro no válida.");
        if (Path.GetDirectoryName(operation.StoredPath) is { Length: > 0 } parent)
        {
            Directory.CreateDirectory(parent);
        }

        // Primero se exporta; solo si el archivo existe se borra la clave
        RunReg("export", operation.OriginalPath, operation.StoredPath, "/y");
        if (!File.Exists(operation.StoredPath))
        {
            throw new InvalidOperationException("No se pudo exportar la clave.");
        }

        key.DeleteTree();
    }

    private static void RestoreKey(QuarantineOperation operation)
    {
        var key = RegistryPath.Parse(operation.OriginalPath) ?? throw new InvalidOperationException("Ruta del registro no válida.");
        if (key.Exists())
        {
            throw new InvalidOperationException("La clave ya existe: no se sobrescribe.");
        }

        RunReg("import", operation.StoredPath);
        File.Delete(operation.StoredPath);
    }

    private static void Purge(string stored)
    {
        if (Directory.Exists(stored))
        {
            Directory.Delete(stored, recursive: true);
        }
        else if (File.Exists(stored))
        {
            File.Delete(stored);
        }

        // Si la carpeta de la entrada se queda vacía, también se quita
        if (Path.GetDirectoryName(stored) is { } entryFolder && Directory.Exists(entryFolder) && !Directory.EnumerateFileSystemEntries(entryFolder).Any())
        {
            Directory.Delete(entryFolder);
        }
    }

    private static void RunReg(params string[] arguments)
    {
        var start = new ProcessStartInfo("reg.exe") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true, RedirectStandardOutput = true };
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        using var process = Process.Start(start) ?? throw new InvalidOperationException("No se pudo iniciar reg.exe.");
        var error = process.StandardError.ReadToEnd();
        process.WaitForExit();
        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException($"reg.exe {arguments[0]}: {error.Trim()}");
        }
    }

    private static bool Exists(string path) => Directory.Exists(path) || File.Exists(path);

    private static bool SameVolume(string a, string b) =>
        string.Equals(Path.GetPathRoot(Path.GetFullPath(a)), Path.GetPathRoot(Path.GetFullPath(b)), StringComparison.OrdinalIgnoreCase);

    private static void CopyDirectory(string from, string to)
    {
        Directory.CreateDirectory(to);
        foreach (var file in Directory.EnumerateFiles(from))
        {
            File.Copy(file, Path.Combine(to, Path.GetFileName(file)));
        }

        foreach (var folder in Directory.EnumerateDirectories(from, "*", new EnumerationOptions { AttributesToSkip = FileAttributes.ReparsePoint }))
        {
            CopyDirectory(folder, Path.Combine(to, Path.GetFileName(folder)));
        }
    }
}
