using Drydock.Core.About;

namespace Drydock.Core.Tests.About;

public class ReleaseNotesTests
{
    [Fact]
    public void Reads_headings_bullets_and_paragraphs()
    {
        var notes = ReleaseNotes.Parse("0.2.0", """
            Primera línea
            del párrafo.

            ## Novedades
            - Tarjetas **nuevas**.
            * Modo `oscuro`.

            <!-- drydock:obligatoria -->
            """);

        Assert.Equal(
            new[]
            {
                new NoteBlock(NoteBlockKind.Paragraph, "Primera línea del párrafo."),
                new NoteBlock(NoteBlockKind.Heading, "Novedades"),
                new NoteBlock(NoteBlockKind.Bullet, "Tarjetas nuevas."),
                new NoteBlock(NoteBlockKind.Bullet, "Modo oscuro."),
            },
            notes.Blocks);
    }

    [Fact]
    public void Newest_first()
    {
        var entries = new[] { "0.2.0", "0.10.0", "0.1.0" }.Select(version => new ReleaseNotesEntry(version, []));

        Assert.Equal(new[] { "0.10.0", "0.2.0", "0.1.0" }, ReleaseNotes.Newest(entries).Select(entry => entry.Version));
    }

    [Theory]
    [InlineData("0.1.0", "0.2.0", true)]
    [InlineData("0.2.0", "0.2.0", false)]
    [InlineData(null, "0.2.0", false)]
    public void What_is_new_shows_only_after_an_update(string? lastSeen, string current, bool show) =>
        Assert.Equal(show, ReleaseNotes.ShouldShowAfterUpdate(lastSeen, current));
}
