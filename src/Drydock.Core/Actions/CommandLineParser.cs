namespace Drydock.Core.Actions;

/// <summary>Separa un comando del registro en programa y argumentos, aunque venga mal escrito.</summary>
public static class CommandLineParser
{
    private const string ExeExtension = ".exe";

    /// <summary>
    /// Separa el comando. Entiende rutas entre comillas (<c>"C:\Program Files\App\unins000.exe" /SILENT</c>)
    /// y también rutas con espacios sin comillas, que son muy habituales (<c>C:\Program Files\App\uninstall.exe /S</c>).
    /// Devuelve <c>null</c> si no hay comando.
    /// </summary>
    public static CommandLine? Split(string? commandLine)
    {
        var text = commandLine?.Trim();
        if (string.IsNullOrEmpty(text))
        {
            return null;
        }

        if (text[0] == '"')
        {
            var closingQuote = text.IndexOf('"', 1);
            return closingQuote < 0
                ? new CommandLine(text[1..].Trim(), string.Empty)
                : new CommandLine(text[1..closingQuote].Trim(), text[(closingQuote + 1)..].Trim());
        }

        // Sin comillas: el programa acaba donde termina el primer ".exe" (seguido de espacio o del final)
        var exeEnd = FindEndOfExe(text);
        if (exeEnd > 0)
        {
            return new CommandLine(text[..exeEnd], text[exeEnd..].Trim());
        }

        // Ni comillas ni ".exe": el programa es la primera palabra
        var firstSpace = text.IndexOfAny([' ', '\t']);
        return firstSpace < 0
            ? new CommandLine(text, string.Empty)
            : new CommandLine(text[..firstSpace], text[(firstSpace + 1)..].Trim());
    }

    private static int FindEndOfExe(string text)
    {
        var searchFrom = 0;
        while (true)
        {
            var index = text.IndexOf(ExeExtension, searchFrom, StringComparison.OrdinalIgnoreCase);
            if (index < 0)
            {
                return -1;
            }

            var end = index + ExeExtension.Length;
            if (end == text.Length || char.IsWhiteSpace(text[end]) || text[end] == '"')
            {
                return end;
            }

            searchFrom = end; // Por ejemplo, "app.exes\..." no es el final del programa: seguir buscando
        }
    }
}
