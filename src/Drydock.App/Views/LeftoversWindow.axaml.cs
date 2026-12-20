using Avalonia.Controls;

namespace Drydock.App.Views;

/// <summary>Ventana de residuos: devuelve <c>true</c> si el usuario confirma (lo marcado está en el ViewModel).</summary>
public partial class LeftoversWindow : Window
{
    public LeftoversWindow()
    {
        InitializeComponent();
        CancelButton.Click += (_, _) => Close(false);
        ConfirmButton.Click += (_, _) => Close(true);
    }
}
