using Drydock.Core.Actions;

namespace Drydock.Windows.Apps;

/// <summary>Las consultas al disco que necesita Core para decidir qué abrir.</summary>
public sealed class FileProbe : IFileProbe
{
    // El menú Inicio se lee una sola vez por sesión: se mira para muchas apps seguidas
    private readonly Lazy<IReadOnlyList<string>> _startMenu = new(ReadStartMenu);

    public IReadOnlyList<string> GetStartMenuShortcuts() => _startMenu.Value;

    private static IReadOnlyList<string> ReadStartMenu()
    {
        var shortcuts = new List<string>();
        foreach (var folder in new[] { Environment.GetFolderPath(Environment.SpecialFolder.Programs), Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms) })
        {
            try
            {
                if (Directory.Exists(folder))
                {
                    shortcuts.AddRange(Directory.EnumerateFiles(folder, "*.lnk", new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true }));
                }
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                // Una carpeta rara no impide mirar la otra
            }
        }

        return shortcuts;
    }

    public bool FileExists(string path) => File.Exists(path);

    public IReadOnlyList<string> GetExecutables(string folder)
    {
        try
        {
            return Directory.Exists(folder) ? Directory.GetFiles(folder, "*.exe", SearchOption.TopDirectoryOnly) : [];
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return []; // Sin permiso para mirar la carpeta: simplemente no se sabrá qué abrir
        }
    }
}
