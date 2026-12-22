using System.Security;
using Drydock.Core.LastUse;

namespace Drydock.Windows.LastUse;

/// <summary>
/// Lee <c>C:\Windows\Prefetch</c>: Windows guarda un archivo por programa (<c>BLENDER.EXE-1A2B3C4D.pf</c>) y lo vuelve a escribir
/// cada vez que se ejecuta. Basta con el nombre y la fecha de modificación; no hace falta abrirlos. Solo se puede leer como administrador.
/// </summary>
public static class PrefetchReader
{
    public static IReadOnlyList<LastUseSignal> Read()
    {
        var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Prefetch");
        var signals = new List<LastUseSignal>();
        try
        {
            foreach (var file in new DirectoryInfo(folder).EnumerateFiles("*.pf"))
            {
                if (ExecutableName(file.Name) is { } exe)
                {
                    signals.Add(new LastUseSignal(LastUseSource.Prefetch, LastUseKeyKind.ExecutableName, exe, new DateTimeOffset(file.LastWriteTimeUtc, TimeSpan.Zero)));
                }
            }
        }
        catch (Exception exception) when (exception is SecurityException or UnauthorizedAccessException or IOException)
        {
            // Sin permiso (no es administrador) o no existe: sin Prefetch
        }

        return signals;
    }

    // «BLENDER.EXE-1A2B3C4D.pf» → «BLENDER.EXE»
    internal static string? ExecutableName(string fileName)
    {
        var dash = fileName.LastIndexOf('-');
        var name = dash > 0 ? fileName[..dash] : null;
        return name is not null && name.EndsWith(".EXE", StringComparison.OrdinalIgnoreCase) ? name : null;
    }
}
