using Drydock.Core.Leftovers;

namespace Drydock.Core.Quarantine;

/// <summary>Las reglas de la cuarentena: cuánto se guarda, qué necesita administrador y qué operaciones son válidas.</summary>
public static class QuarantineRules
{
    /// <summary>Opciones de «Guardar la cuarentena» en días; <c>null</c> = siempre (decisión de Angel).</summary>
    public static readonly IReadOnlyList<int?> RetentionOptions = [1, 3, 7, 15, 30, 90, null];

    public const int DefaultRetentionDays = 7;

    /// <summary>Lo que está dentro de la carpeta del usuario o en <c>HKCU</c> se puede mover sin administrador; el resto, no.</summary>
    public static bool NeedsAdmin(LeftoverKind kind, string path, KnownFolders folders)
    {
        ArgumentNullException.ThrowIfNull(path);
        ArgumentNullException.ThrowIfNull(folders);

        if (kind == LeftoverKind.RegistryKey)
        {
            return !path.TrimStart().StartsWith(@"HKCU\", StringComparison.OrdinalIgnoreCase)
                && !path.TrimStart().StartsWith(@"HKEY_CURRENT_USER\", StringComparison.OrdinalIgnoreCase);
        }

        return !IsInside(path, folders.UserProfile);
    }

    /// <summary>¿Ha pasado ya el tiempo que se guarda? Con <c>null</c> días, nunca caduca.</summary>
    public static bool IsExpired(QuarantineEntry entry, DateTimeOffset now, int? retentionDays)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return retentionDays is { } days && now - entry.CreatedAt >= TimeSpan.FromDays(days);
    }

    /// <summary>Dónde se guarda el elemento número <paramref name="index"/> de una entrada.</summary>
    public static string StoredPathFor(string root, Guid entryId, int index, LeftoverKind kind) =>
        $@"{root.TrimEnd('\\', '/')}\{entryId:N}\{index}{(kind == LeftoverKind.RegistryKey ? ".reg" : string.Empty)}";

    /// <summary>
    /// ¿Se puede hacer esta operación? El helper elevado lo comprueba con cada una antes de tocar nada:
    /// lo original no puede estar protegido y lo guardado tiene que estar dentro de su carpeta de cuarentena.
    /// Devuelve el motivo si no se puede, o <c>null</c> si se puede.
    /// </summary>
    public static string? Validate(QuarantineOperation operation, string storeRoot, KnownFolders folders)
    {
        ArgumentNullException.ThrowIfNull(operation);

        var originalProtected = operation.Kind == LeftoverKind.RegistryKey
            ? ProtectedPaths.IsProtectedRegistryKey(operation.OriginalPath)
            : ProtectedPaths.IsProtectedPath(operation.OriginalPath, folders);
        if (originalProtected)
        {
            return "La ruta original está protegida.";
        }

        if (!IsSafeChild(operation.StoredPath, storeRoot))
        {
            return "Lo guardado no está dentro de la carpeta de la cuarentena.";
        }

        return null;
    }

    private static bool IsInside(string path, string folder)
    {
        var cleanPath = Clean(path);
        var cleanFolder = Clean(folder);
        return cleanFolder.Length > 0 && cleanPath.StartsWith(cleanFolder + @"\", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsSafeChild(string path, string root) =>
        IsInside(path, root) && !Clean(path).Split('\\').Any(part => part is "." or ".." || part.Length == 0);

    private static string Clean(string? path) => (path ?? string.Empty).Trim().Replace('/', '\\').TrimEnd('\\');
}
