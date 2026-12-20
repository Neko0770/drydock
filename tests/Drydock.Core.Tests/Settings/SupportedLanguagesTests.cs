using System.Globalization;
using Drydock.Core.Settings;

namespace Drydock.Core.Tests.Settings;

public class SupportedLanguagesTests
{
    [Theory]
    [InlineData("ca", "es-ES", "ca")]
    [InlineData("ES", "en-US", "es")]
    [InlineData("fr", "es-ES", "es")]
    [InlineData(null, "es-ES", "es")]
    [InlineData(null, "ca-ES", "ca")]
    [InlineData(null, "en-GB", "en")]
    [InlineData(null, "fr-FR", "en")]
    public void Resolve_PrefersTheSavedLanguage_ThenTheSystemOne_ThenEnglish(string? saved, string system, string expected)
    {
        Assert.Equal(expected, SupportedLanguages.Resolve(saved, CultureInfo.GetCultureInfo(system)));
    }

    [Fact]
    public void All_HasEnglishSpanishAndCatalan()
    {
        Assert.Equal(new[] { "en", "es", "ca" }, SupportedLanguages.All.Select(language => language.Code));
    }
}
