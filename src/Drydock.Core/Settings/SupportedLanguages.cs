using System.Globalization;

namespace Drydock.Core.Settings;

/// <summary>Los idiomas de Drydock y cómo se elige con cuál arrancar.</summary>
public static class SupportedLanguages
{
    /// <summary>Si el idioma del sistema no está entre los de Drydock, se usa este.</summary>
    public const string Fallback = "en";

    public static IReadOnlyList<LanguageOption> All { get; } =
    [
        new("en", "English"),
        new("es", "Español"),
        new("ca", "Català"),
    ];

    /// <summary>
    /// Elige el idioma: el que eligió el usuario si es válido; si no, el del sistema si Drydock lo tiene;
    /// si tampoco, inglés.
    /// </summary>
    public static string Resolve(string? savedCode, CultureInfo systemCulture)
    {
        ArgumentNullException.ThrowIfNull(systemCulture);

        return Find(savedCode)?.Code
            ?? Find(systemCulture.TwoLetterISOLanguageName)?.Code
            ?? Fallback;
    }

    public static LanguageOption? Find(string? code) =>
        All.FirstOrDefault(language => string.Equals(language.Code, code, StringComparison.OrdinalIgnoreCase));
}
