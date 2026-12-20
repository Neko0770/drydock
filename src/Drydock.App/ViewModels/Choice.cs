using CommunityToolkit.Mvvm.ComponentModel;

namespace Drydock.App.ViewModels;

/// <summary>
/// Una opción de un desplegable con su texto traducido. Al cambiar de idioma,
/// <see cref="RefreshText"/> avisa a la interfaz de que el texto ha cambiado.
/// </summary>
public class Choice(Func<string> label) : ObservableObject
{
    public string Label => label();

    public void RefreshText() => OnPropertyChanged(nameof(Label));
}
