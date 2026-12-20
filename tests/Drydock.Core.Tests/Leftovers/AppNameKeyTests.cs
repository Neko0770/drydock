using Drydock.Core.Leftovers;

namespace Drydock.Core.Tests.Leftovers;

public class AppNameKeyTests
{
    [Theory]
    [InlineData("Mozilla Firefox 120.0 (x64 es-ES)", "mozillafirefox")]
    [InlineData("Mozilla-Firefox", "mozillafirefox")]
    [InlineData("Notepad++ v8.6.2 64-bit", "notepad")]
    [InlineData("Café Player [Beta]", "cafeplayer")]
    [InlineData("  ", "")]
    [InlineData(null, "")]
    public void Removes_versions_architecture_and_separators(string? name, string expected)
    {
        Assert.Equal(expected, AppNameKey.Of(name));
    }
}
