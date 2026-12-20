namespace Drydock.Core.Settings;

/// <summary>Las preferencias del usuario que se guardan entre sesiones.</summary>
public sealed record AppSettings
{
    /// <summary>Idioma elegido (<c>en</c>, <c>es</c>, <c>ca</c>); <c>null</c> = el del sistema.</summary>
    public string? Language { get; init; }
}
