using Drydock.Core.Actions;

namespace Drydock.Windows.Apps;

/// <summary>Las consultas al disco que necesita Core para decidir qué abrir.</summary>
public sealed class FileProbe : IFileProbe
{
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
