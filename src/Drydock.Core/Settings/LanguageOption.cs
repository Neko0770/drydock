namespace Drydock.Core.Settings;

/// <summary>Un idioma de la app.</summary>
/// <param name="Code">Código del idioma (<c>es</c>).</param>
/// <param name="NativeName">Nombre en su propio idioma (<c>Español</c>), para que cada cual encuentre el suyo.</param>
public sealed record LanguageOption(string Code, string NativeName);
