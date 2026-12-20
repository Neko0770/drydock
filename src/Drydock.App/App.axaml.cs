using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Drydock.App.Localization;
using Drydock.App.ViewModels;
using Drydock.App.Views;
using Drydock.Core.Settings;
using Microsoft.Extensions.DependencyInjection;

namespace Drydock.App;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        var services = AppServices.Build();

        // Idioma: el que eligió el usuario; si no, el del sistema; si Drydock no lo tiene, inglés
        var settings = services.GetRequiredService<ISettingsStore>().Load();
        var language = SupportedLanguages.Resolve(settings.Language, CultureInfo.CurrentUICulture);
        var localizer = services.GetRequiredService<Localizer>();
        localizer.SetLanguage(language);

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var viewModel = services.GetRequiredService<MainViewModel>();
            var window = new MainWindow { DataContext = viewModel };
            desktop.MainWindow = window;

            // Si la ventana no está delante, los avisos van por notificaciones de Windows
            window.Activated += (_, _) => viewModel.Updates.IsWindowActive = true;
            window.Deactivated += (_, _) => viewModel.Updates.IsWindowActive = false;

            SetUpTray(desktop, window, viewModel.Updates, localizer);

            // La lista y las actualizaciones se cargan en segundo plano: la ventana se abre al momento
            _ = viewModel.StartAsync();

            // Al cerrar la app se liberan los servicios (y se para la búsqueda periódica)
            desktop.Exit += (_, _) => services.Dispose();
        }

        base.OnFrameworkInitializationCompleted();
    }

    /// <summary>
    /// Icono en la bandeja del sistema. Solo se ve si el usuario eligió seguir en segundo plano:
    /// entonces cerrar la ventana solo la esconde, y para salir de verdad está «Salir» en el menú del icono.
    /// </summary>
    private void SetUpTray(IClassicDesktopStyleApplicationLifetime desktop, Window window, UpdatesViewModel updates, Localizer loc)
    {
        var exiting = false;
        var open = new NativeMenuItem();
        var exit = new NativeMenuItem();
        void SetTexts()
        {
            open.Header = loc.TrayOpen;
            exit.Header = loc.TrayExit;
        }

        void ShowWindow()
        {
            window.Show();
            window.WindowState = WindowState.Normal;
            window.Activate();
        }

        SetTexts();
        loc.PropertyChanged += (_, _) => SetTexts();
        open.Click += (_, _) => ShowWindow();
        exit.Click += (_, _) =>
        {
            exiting = true;
            desktop.Shutdown();
        };

        var menu = new NativeMenu();
        menu.Items.Add(open);
        menu.Items.Add(exit);

        var tray = new TrayIcon
        {
            Icon = window.Icon,
            ToolTipText = "Drydock",
            Menu = menu,
            IsVisible = updates.RunInBackground,
        };
        tray.Clicked += (_, _) => ShowWindow();
        TrayIcon.SetIcons(this, [tray]);

        updates.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(UpdatesViewModel.RunInBackground))
            {
                tray.IsVisible = updates.RunInBackground;
            }
        };

        // Con el segundo plano activado, la X esconde la ventana (salvo si Windows se apaga o se eligió «Salir»)
        window.Closing += (_, e) =>
        {
            if (updates.RunInBackground && !exiting && e.CloseReason != WindowCloseReason.OSShutdown)
            {
                e.Cancel = true;
                window.Hide();
            }
        };
    }
}
