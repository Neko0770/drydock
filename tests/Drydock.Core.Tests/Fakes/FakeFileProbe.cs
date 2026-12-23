using Drydock.Core.Actions;

namespace Drydock.Core.Tests.Fakes;

/// <summary>Disco falso: solo existen los archivos que le digas.</summary>
internal sealed class FakeFileProbe(params string[] existingFiles) : IFileProbe
{
    public bool FileExists(string path) => existingFiles.Contains(path, StringComparer.OrdinalIgnoreCase);

    public IReadOnlyList<string> GetExecutables(string folder) => existingFiles
        .Where(file => file.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
        .Where(file => string.Equals(file[..file.LastIndexOf('\\')], folder, StringComparison.OrdinalIgnoreCase))
        .ToList();

    public IReadOnlyList<string> GetStartMenuShortcuts() => existingFiles
        .Where(file => file.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase))
        .ToList();
}
