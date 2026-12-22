using Avalonia.Platform.Storage;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Layout;
using Avalonia.Media;

namespace Drydock.App.Services;

/// <summary>Diálogos con ventanas de Avalonia, abiertos sobre la ventana principal.</summary>
public sealed class DialogService : IDialogService
{
    public async Task<bool> ConfirmAsync(string title, string message, string confirmText, string cancelText, string? details = null)
    {
        if (Application.Current?.ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime { MainWindow: { } owner })
        {
            return false; // Sin ventana principal no se puede preguntar: ante la duda, no se hace nada
        }

        var dialog = new Window
        {
            Title = title,
            Width = details is null ? 440 : 560,
            SizeToContent = SizeToContent.Height,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
        };

        // Por seguridad, Enter y Escape cancelan: para confirmar hay que pulsar el botón a propósito
        var cancel = new Button { Content = cancelText, IsDefault = true, IsCancel = true };
        var confirm = new Button { Content = confirmText };
        cancel.Click += (_, _) => dialog.Close(false);
        confirm.Click += (_, _) => dialog.Close(true);

        var content = new StackPanel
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

        if (details is not null)
        {
            // Encima de los botones, con su propia barra si es largo
            content.Children.Insert(1, new ScrollViewer
            {
                MaxHeight = 320,
                Content = new SelectableTextBlock { Text = details, TextWrapping = TextWrapping.Wrap },
            });
        }

        dialog.Content = content;

        // Cerrar con la X también cuenta como cancelar (devuelve false)
        return await dialog.ShowDialog<bool>(owner);
    }

    public async Task<IReadOnlyList<Drydock.Core.Leftovers.Leftover>?> ChooseLeftoversAsync(ViewModels.LeftoversViewModel leftovers)
    {
        if (Application.Current?.ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime { MainWindow: { } owner })
        {
            return null;
        }

        var window = new Views.LeftoversWindow { DataContext = leftovers };
        return await window.ShowDialog<bool>(owner) ? leftovers.Selected : null;
    }

    public async Task<string?> PickSaveFileAsync(string title, string suggestedName)
    {
        if (Application.Current?.ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime { MainWindow: { } owner })
        {
            return null;
        }

        var file = await owner.StorageProvider.SaveFilePickerAsync(new Avalonia.Platform.Storage.FilePickerSaveOptions
        {
            Title = title,
            SuggestedFileName = suggestedName,
            DefaultExtension = "json",
            FileTypeChoices = [JsonFiles],
        });
        return file?.TryGetLocalPath();
    }

    public async Task<string?> PickOpenFileAsync(string title)
    {
        if (Application.Current?.ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime { MainWindow: { } owner })
        {
            return null;
        }

        var files = await owner.StorageProvider.OpenFilePickerAsync(new Avalonia.Platform.Storage.FilePickerOpenOptions
        {
            Title = title,
            AllowMultiple = false,
            FileTypeFilter = [JsonFiles],
        });
        return files.Count > 0 ? files[0].TryGetLocalPath() : null;
    }

    private static readonly Avalonia.Platform.Storage.FilePickerFileType JsonFiles = new("JSON") { Patterns = ["*.json"] };
}
