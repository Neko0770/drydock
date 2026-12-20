using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Layout;
using Avalonia.Media;

namespace Drydock.App.Services;

/// <summary>Diálogos con ventanas de Avalonia, abiertos sobre la ventana principal.</summary>
public sealed class DialogService : IDialogService
{
    public async Task<bool> ConfirmAsync(string title, string message, string confirmText, string cancelText)
    {
        if (Application.Current?.ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime { MainWindow: { } owner })
        {
            return false; // Sin ventana principal no se puede preguntar: ante la duda, no se hace nada
        }

        var dialog = new Window
        {
            Title = title,
            Width = 440,
            SizeToContent = SizeToContent.Height,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
        };

        // Por seguridad, Enter y Escape cancelan: para confirmar hay que pulsar el botón a propósito
        var cancel = new Button { Content = cancelText, IsDefault = true, IsCancel = true };
        var confirm = new Button { Content = confirmText };
        cancel.Click += (_, _) => dialog.Close(false);
        confirm.Click += (_, _) => dialog.Close(true);

        dialog.Content = new StackPanel
        {
            Margin = new Thickness(20),
            Spacing = 20,
            Children =
            {
                new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap },
                new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    Spacing = 8,
                    Children = { cancel, confirm },
                },
            },
        };

        // Cerrar con la X también cuenta como cancelar (devuelve false)
        return await dialog.ShowDialog<bool>(owner);
    }
}
