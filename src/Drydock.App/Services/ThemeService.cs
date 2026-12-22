using Avalonia;
using Avalonia.Styling;
using Drydock.Core.Settings;

namespace Drydock.App.Services;

/// <summary>
/// Cambia el tema de toda la app al momento. Los colores de cada tema (el claro con los colores del pato
/// y el oscuro) están en <c>App.axaml</c>, en <c>ThemeDictionaries</c>.
/// </summary>
public static class ThemeService
{
    public static void Apply(AppTheme theme)
    {
        if (Application.Current is { } app)
        {
            app.RequestedThemeVariant = theme switch
            {
                AppTheme.Light => ThemeVariant.Light,
                AppTheme.Dark => ThemeVariant.Dark,
                _ => ThemeVariant.Default, // El de Windows
            };
        }
    }
}
