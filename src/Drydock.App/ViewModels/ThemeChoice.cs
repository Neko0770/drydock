using Drydock.Core.Settings;

namespace Drydock.App.ViewModels;

/// <summary>Opción del desplegable de tema.</summary>
public sealed class ThemeChoice(AppTheme value, Func<string> label) : Choice(label)
{
    public AppTheme Value { get; } = value;
}
