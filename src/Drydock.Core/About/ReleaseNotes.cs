using System.Text.RegularExpressions;

namespace Drydock.Core.About;

/// <summary>Qué tipo de línea es dentro de las notas de una versión.</summary>
public enum NoteBlockKind
{
    Heading,
    Bullet,
    Paragraph,
}

/// <summary>Un trozo de las notas: un título, un punto de una lista o un párrafo.</summary>
public sealed record NoteBlock(NoteBlockKind Kind, string Text);

/// <summary>Las notas de una versión de Drydock, para la vista «Novedades».</summary>
public sealed record ReleaseNotesEntry(string Version, IReadOnlyList<NoteBlock> Blocks)
{
    /// <summary>La versión con la que se ordenan (las que no se entienden, al final).</summary>
    public System.Version? SortVersion => System.Version.TryParse(Version, out var parsed) ? parsed : null;
}

/// <summary>
/// Lee las notas de versión (<c>docs/notas-version/X.Y.Z.md</c>, Markdown sencillo) para enseñarlas dentro de la app.
/// Solo entiende lo que se usa en las notas: títulos (#), listas (- o *), párrafos y **negrita** o `código` (se quitan las marcas).
/// Los comentarios (como la marca de obligatoria) no se enseñan.
/// </summary>
public static partial class ReleaseNotes
{
    public static ReleaseNotesEntry Parse(string version, string markdown)
    {
        ArgumentNullException.ThrowIfNull(version);
        ArgumentNullException.ThrowIfNull(markdown);

        var text = HtmlComment().Replace(markdown, string.Empty);
        var blocks = new List<NoteBlock>();
        var paragraph = new List<string>();

        void FlushParagraph()
        {
            if (paragraph.Count > 0)
            {
                blocks.Add(new NoteBlock(NoteBlockKind.Paragraph, string.Join(' ', paragraph)));
                paragraph.Clear();
            }
        }

        foreach (var raw in text.Replace("\r", string.Empty, StringComparison.Ordinal).Split('\n'))
        {
            var line = raw.Trim();
            if (line.Length == 0)
            {
                FlushParagraph();
            }
            else if (line.StartsWith('#'))
            {
                FlushParagraph();
                blocks.Add(new NoteBlock(NoteBlockKind.Heading, Clean(line.TrimStart('#'))));
            }
            else if (line.StartsWith("- ", StringComparison.Ordinal) || line.StartsWith("* ", StringComparison.Ordinal))
            {
                FlushParagraph();
                blocks.Add(new NoteBlock(NoteBlockKind.Bullet, Clean(line[2..])));
            }
            else
            {
                paragraph.Add(Clean(line));
            }
        }

        FlushParagraph();
        return new ReleaseNotesEntry(version, blocks);
    }

    /// <summary>De la más nueva a la más vieja.</summary>
    public static IReadOnlyList<ReleaseNotesEntry> Newest(IEnumerable<ReleaseNotesEntry> entries) =>
        [.. entries.OrderByDescending(entry => entry.SortVersion ?? new System.Version(0, 0))];

    /// <summary>
    /// Hay que enseñar «Novedades» al arrancar: Drydock se ha actualizado desde la última vez
    /// (no la primera vez que se abre, porque entonces sale el tutorial).
    /// </summary>
    public static bool ShouldShowAfterUpdate(string? lastSeenVersion, string currentVersion) =>
        lastSeenVersion is not null
        && System.Version.TryParse(lastSeenVersion, out var seen)
        && System.Version.TryParse(currentVersion, out var current)
        && current > seen;

    private static string Clean(string text) => Markup().Replace(text.Trim(), string.Empty);

    [GeneratedRegex("<!--.*?-->", RegexOptions.Singleline)]
    private static partial Regex HtmlComment();

    [GeneratedRegex(@"\*\*|`|__")]
    private static partial Regex Markup();
}
