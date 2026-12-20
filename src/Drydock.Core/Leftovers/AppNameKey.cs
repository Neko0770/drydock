using System.Text;
using System.Text.RegularExpressions;
using Drydock.Core.Text;

namespace Drydock.Core.Leftovers;

/// <summary>
/// Convierte un nombre en una «llave» para comparar carpetas y claves con el nombre de la app:
/// sin mayúsculas, tildes, versiones, arquitectura, lo que va entre paréntesis ni separadores.
/// «Mozilla Firefox 120.0 (x64 es-ES)» y la carpeta «Mozilla-Firefox» dan la misma llave: «mozillafirefox».
/// </summary>
public static partial class AppNameKey
{
    private static readonly HashSet<string> Noise = ["x64", "x86", "arm64", "64-bit", "32-bit", "64bit", "32bit", "win64", "win32"];

    public static string Of(string? name)
    {
        var text = TextNormalizer.Normalize(name);
        text = Parentheses().Replace(text, " ");

        var key = new StringBuilder();
        foreach (var word in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (Noise.Contains(word) || VersionLike().IsMatch(word))
            {
                continue;
            }

            foreach (var character in word)
            {
                if (char.IsLetterOrDigit(character))
                {
                    key.Append(character);
                }
            }
        }

        return key.ToString();
    }

    [GeneratedRegex(@"\([^)]*\)|\[[^\]]*\]")]
    private static partial Regex Parentheses();

    [GeneratedRegex(@"^v?\d+([.\-_]\d+)*$")]
    private static partial Regex VersionLike();
}
