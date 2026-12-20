using Drydock.Core.Text;

namespace Drydock.Core.Tests.Text;

public class TextNormalizerTests
{
    [Theory]
    [InlineData("Café", "cafe")]
    [InlineData("ÀÉÎÕÜ", "aeiou")]
    [InlineData("Español", "espanol")]
    [InlineData("  Hola   Mundo  ", "hola mundo")]
    [InlineData("Microsoft\tVisual C++", "microsoft visual c++")]
    [InlineData(null, "")]
    [InlineData("   ", "")]
    public void Normalize_IgnoresCaseAccentsAndExtraSpaces(string? text, string expected)
    {
        Assert.Equal(expected, TextNormalizer.Normalize(text));
    }
}
