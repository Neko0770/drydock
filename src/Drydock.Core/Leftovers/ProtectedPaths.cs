namespace Drydock.Core.Leftovers;

/// <summary>
/// Lo que Drydock no toca nunca, diga lo que diga el escáner: es la última barrera antes de mover algo a la cuarentena.
/// Ante cualquier duda (ruta rara, relativa, con «..»), la respuesta es «protegido».
/// </summary>
public static class ProtectedPaths
{
    // Carpetas dentro de Program Files que son de Windows o compartidas por muchas apps
    private static readonly string[] SharedProgramFilesFolders = ["Common Files", "WindowsApps", "Windows Defender", "Windows NT", "Windows Mail", "Windows Media Player", "Windows Photo Viewer", "Windows Sidebar", "Internet Explorer", "ModifiableWindowsApps"];

    // Claves que son contenedores de todo: se puede quitar algo de dentro, nunca la clave entera
    private static readonly string[] ContainerKeys =
    [
        @"HKLM\SOFTWARE",
        @"HKLM\SOFTWARE\WOW6432Node",
        @"HKLM\SOFTWARE\Classes",
        @"HKLM\SOFTWARE\Microsoft",
        @"HKLM\SOFTWARE\Policies",
        @"HKLM\SOFTWARE\WOW6432Node\Microsoft",
        @"HKCU\Software",
        @"HKCU\Software\Classes",
        @"HKCU\Software\Microsoft",
        @"HKCU\Software\Policies",
    ];

    // Zonas de Windows: no se toca nada de dentro, salvo las entradas de «Aplicaciones»
    private static readonly string[] SystemKeyTrees =
    [
        @"HKLM\SYSTEM",
        @"HKLM\SOFTWARE\Microsoft\Windows",
        @"HKLM\SOFTWARE\Microsoft\Windows NT",
        @"HKLM\SOFTWARE\WOW6432Node\Microsoft\Windows",
        @"HKCU\Software\Microsoft\Windows",
        @"HKCU\Software\Microsoft\Windows NT",
    ];

    private static readonly string[] UninstallKeys =
    [
        @"HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall",
        @"HKLM\SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall",
        @"HKCU\Software\Microsoft\Windows\CurrentVersion\Uninstall",
    ];

    /// <summary>¿Está prohibido tocar esta carpeta o archivo?</summary>
    public static bool IsProtectedPath(string? path, KnownFolders folders)
    {
        ArgumentNullException.ThrowIfNull(folders);

        if (Normalize(path) is not { } target)
        {
            return true; // Vacía, relativa o con «..»: no se sabe adónde apunta
        }

        if (target.Length <= 3)
        {
            return true; // Raíz de una unidad (C:\)
        }

        var windows = Normalize(folders.Windows);
        if (windows is not null && IsSameOrInside(target, windows))
        {
            return true;
        }

        // Las carpetas importantes en sí (no lo que tienen dentro)
        string?[] roots =
        [
            folders.ProgramFiles, folders.ProgramFilesX86, folders.ProgramData, folders.UserProfile,
            folders.AppDataRoaming, folders.AppDataLocal, Parent(folders.UserProfile), .. folders.UserLibraries,
        ];
        if (roots.Select(Normalize).Any(root => root is not null && root == target))
        {
            return true;
        }

        // Carpetas compartidas de Program Files y todo lo que tienen dentro
        foreach (var programFiles in new[] { folders.ProgramFiles, folders.ProgramFilesX86 }.Select(Normalize).OfType<string>())
        {
            if (SharedProgramFilesFolders.Any(shared => IsSameOrInside(target, programFiles + @"\" + shared.ToUpperInvariant())))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>¿Está prohibido tocar esta clave del registro?</summary>
    public static bool IsProtectedRegistryKey(string? key)
    {
        if (NormalizeKey(key) is not { } target)
        {
            return true;
        }

        // Solo se puede tocar algo dentro de SOFTWARE (máquina o usuario)
        if (!IsInside(target, @"HKLM\SOFTWARE") && !IsInside(target, @"HKCU\SOFTWARE"))
        {
            return true;
        }

        if (ContainerKeys.Any(container => NormalizeKey(container) == target))
        {
            return true;
        }

        // Una entrada de «Aplicaciones» (justo un nivel por debajo de Uninstall) sí se puede quitar
        if (UninstallKeys.Select(NormalizeKey).Any(uninstall => uninstall is not null && IsDirectChild(target, uninstall)))
        {
            return false;
        }

        return SystemKeyTrees.Select(NormalizeKey).Any(tree => tree is not null && IsSameOrInside(target, tree));
    }

    // C:/Program Files/X/ → C:\PROGRAM FILES\X (mayúsculas: Windows no las distingue). Null si no es una ruta absoluta segura.
    private static string? Normalize(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return null;
        }

        var text = path.Trim().Replace('/', '\\').TrimEnd('\\').ToUpperInvariant();
        if (text.Length < 2 || !char.IsAsciiLetter(text[0]) || text[1] != ':')
        {
            return null;
        }

        if (text.Length == 2)
        {
            return text + @"\";
        }

        if (text[2] != '\\' || text.Split('\\').Any(part => part is "." or ".." || part.Length == 0 && text.Length > 3))
        {
            return null;
        }

        return text;
    }

    private static string? NormalizeKey(string? key)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            return null;
        }

        var text = key.Trim().Replace('/', '\\').TrimEnd('\\').ToUpperInvariant();
        text = text.StartsWith(@"HKEY_LOCAL_MACHINE\", StringComparison.Ordinal) ? @"HKLM\" + text[19..]
            : text.StartsWith(@"HKEY_CURRENT_USER\", StringComparison.Ordinal) ? @"HKCU\" + text[18..]
            : text;
        return text.Split('\\').Any(part => part.Length == 0) ? null : text;
    }

    private static bool IsSameOrInside(string path, string folder) => path == folder || IsInside(path, folder);

    private static bool IsInside(string path, string folder) =>
        path.StartsWith(folder.ToUpperInvariant() + @"\", StringComparison.Ordinal);

    private static bool IsDirectChild(string path, string folder) =>
        IsInside(path, folder) && !path[(folder.Length + 1)..].Contains('\\', StringComparison.Ordinal);

    private static string? Parent(string? path)
    {
        var normalized = Normalize(path);
        var separator = normalized?.LastIndexOf('\\') ?? -1;
        return separator > 2 ? normalized![..separator] : null;
    }
}
