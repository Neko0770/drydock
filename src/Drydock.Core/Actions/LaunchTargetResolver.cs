using System.Text.RegularExpressions;
using Drydock.Core.Apps;
using Drydock.Core.Text;

namespace Drydock.Core.Actions;

/// <summary>
/// Averigua qué ejecutable abre una app. El registro no lo dice directamente,
/// así que se deduce del icono y de los <c>.exe</c> de su carpeta.
/// </summary>
public static partial class LaunchTargetResolver
{
    // Ejecutables que nunca son "la app": desinstaladores, instaladores, actualizadores…
    private static readonly string[] NotTheAppWords = ["unins", "uninst", "setup", "install", "update", "crash", "helper"];

    /// <summary>Devuelve qué lanzar, o <c>null</c> si no se puede saber con seguridad.</summary>
    public static LaunchTarget? Resolve(InstalledApp app, IFileProbe files)
    {
        ArgumentNullException.ThrowIfNull(app);
        ArgumentNullException.ThrowIfNull(files);

        if (!string.IsNullOrWhiteSpace(app.AppUserModelId))
        {
            return new LaunchTarget(LaunchTargetKind.AppUserModelId, app.AppUserModelId);
        }

        // 1. El icono de la app suele ser su propio .exe
        var fromIcon = ExecutableFromIcon(app.DisplayIcon);
        if (fromIcon is not null && IsCandidate(fromIcon) && files.FileExists(fromIcon))
        {
            return new LaunchTarget(LaunchTargetKind.Executable, fromIcon);
        }

        // 2. Si no, los .exe de su carpeta; 3. y si tampoco, su acceso directo del menú Inicio
        if (app.InstallLocation is null)
        {
            return FromStartMenu(app, files);
        }

        var candidates = files.GetExecutables(app.InstallLocation).Where(IsCandidate).ToList();
        if (candidates.Count == 1)
        {
            return new LaunchTarget(LaunchTargetKind.Executable, candidates[0]);
        }

        // Varios .exe: el que se parezca al nombre de la app (por ejemplo, "Code.exe" en "Visual Studio Code")
        var appName = Compact(app.Name);
        var match = candidates
            .Select(path => (Path: path, Stem: Compact(FileStem(path))))
            .Where(candidate => candidate.Stem.Length >= 3 && appName.Contains(candidate.Stem, StringComparison.Ordinal))
            .OrderByDescending(candidate => candidate.Stem.Length)
            .Select(candidate => candidate.Path)
            .FirstOrDefault();

        return match is null ? FromStartMenu(app, files) : new LaunchTarget(LaunchTargetKind.Executable, match);
    }

    /// <summary>
    /// El acceso directo del menú Inicio que se llama como la app (sin mayúsculas, tildes ni símbolos):
    /// primero el que se llama igual; si no, el nombre más largo contenido en el de la app (al menos 4 letras).
    /// </summary>
    private static LaunchTarget? FromStartMenu(InstalledApp app, IFileProbe files)
    {
        var appName = Compact(app.Name);
        if (appName.Length < 3)
        {
            return null;
        }

        var shortcuts = files.GetStartMenuShortcuts()
            .Where(IsCandidate)
            .Select(path => (Path: path, Stem: Compact(FileStem(path))))
            .Where(shortcut => shortcut.Stem.Length > 0)
            .ToList();

        var exact = shortcuts.FirstOrDefault(shortcut => shortcut.Stem == appName).Path;
        var match = exact ?? shortcuts
            .Where(shortcut => shortcut.Stem.Length >= 4 && appName.Contains(shortcut.Stem, StringComparison.Ordinal))
            .OrderByDescending(shortcut => shortcut.Stem.Length)
            .Select(shortcut => shortcut.Path)
            .FirstOrDefault();

        return match is null ? null : new LaunchTarget(LaunchTargetKind.Shortcut, match);
    }

    // "C:\App\app.exe,0" o "\"C:\App\app.exe\"" → "C:\App\app.exe"; si no es un .exe, nada
    private static string? ExecutableFromIcon(string? displayIcon)
    {
        if (string.IsNullOrWhiteSpace(displayIcon))
        {
            return null;
        }

        var path = IconIndexSuffix().Replace(displayIcon.Trim(), string.Empty).Trim().Trim('"').Trim();
        return path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? path : null;
    }

    private static bool IsCandidate(string executablePath)
    {
        var stem = FileStem(executablePath).ToLowerInvariant();
        return !NotTheAppWords.Any(word => stem.Contains(word, StringComparison.Ordinal));
    }

    // Nombre del archivo sin carpeta ni extensión, con rutas de Windows aunque el código corra en otro sistema
    private static string FileStem(string path)
    {
        var name = path[(path.LastIndexOfAny(['\\', '/']) + 1)..];
        var dot = name.LastIndexOf('.');
        return dot > 0 ? name[..dot] : name;
    }

    // Sin mayúsculas, tildes ni nada que no sea letra o número: "Visual Studio Code" → "visualstudiocode"
    private static string Compact(string text) =>
        new(TextNormalizer.Normalize(text).Where(char.IsLetterOrDigit).ToArray());

    [GeneratedRegex(@",\s*-?\d+$", RegexOptions.CultureInvariant)]
    private static partial Regex IconIndexSuffix();
}
