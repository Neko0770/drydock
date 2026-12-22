using System.Diagnostics;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using Drydock.App.Localization;
using Drydock.App.Services;
using Drydock.App.ViewModels;
using Drydock.App.Views;
using Drydock.Core.Settings;
using Drydock.Data.Settings;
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
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            // El tema se pone antes de nada, para que la pantalla de inicio ya salga con sus colores
            ApplySavedTheme();

            // Primero la pantalla de inicio; lo pesado (base de datos, servicios) se prepara mientras el pato camina
            var splash = new SplashWindow();
            desktop.MainWindow = splash;
            Dispatcher.UIThread.Post(() => _ = StartAsync(desktop, splash), DispatcherPriority.Background);
        }

        base.OnFrameworkInitializationCompleted();
    }

    // Si se abre Drydock otra vez, el segundo se cierra y avisa: aquí se trae la ventana delante
    private static void ListenForSecondInstance(Window window)
    {
        if (Program.ShowSignal is not { } signal)
        {
            return;
        }

        var listener = new Thread(() =>
        {
            try
            {
                while (signal.WaitOne())
                {
                    Dispatcher.UIThread.Post(() =>
                    {
                        window.Show();
                        if (window.WindowState == WindowState.Minimized)
                        {
                            window.WindowState = WindowState.Normal;
                        }

                        window.Activate();
                    });
                }
            }
            catch (ObjectDisposedException)
            {
                // Drydock se está cerrando
            }
        })
        {
            IsBackground = true,
            Name = "Drydock: segunda instancia",
        };
        listener.Start();
    }

        private static void ApplySavedTheme()
    {
        try
        {
            ThemeService.Apply(JsonSettingsStore.CreateDefault().Load().Theme);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // Sin ajustes: el tema de Windows
        }
    }

        private async Task StartAsync(IClassicDesktopStyleApplicationLifetime desktop, SplashWindow splash)
    {
        var started = Stopwatch.StartNew();
        ServiceProvider services;
        try
        {
            services = await Task.Run(AppServices.Build);
        }
        catch (Exception exception)
        {
            splash.ShowError(exception.Message); // Por ejemplo, si falta la migración de la base de datos
            return;
        }

        // Idioma: el que eligió el usuario; si no, el del sistema; si Drydock no lo tiene, inglés
        var settings = services.GetRequiredService<ISettingsStore>().Load();
        var language = SupportedLanguages.Resolve(settings.Language, CultureInfo.CurrentUICulture);
        var localizer = services.GetRequiredService<Localizer>();
        localizer.SetLanguage(language);

        var viewModel = services.GetRequiredService<MainViewModel>();
        var window = new MainWindow { DataContext = viewModel };

        // Si la ventana no está delante, los avisos van por notificaciones de Windows
        window.Activated += (_, _) => viewModel.Updates.IsWindowActive = true;
        window.Deactivated += (_, _) => viewModel.Updates.IsWindowActive = false;

        SetUpTray(desktop, window, viewModel.Updates, localizer);
        ListenForSecondInstance(window);

        // La lista y las actualizaciones se cargan en segundo plano
        _ = viewModel.StartAsync();

        // Que el pato se vea al menos un momento, aunque todo vaya muy rápido
        var minimum = TimeSpan.FromMilliseconds(1600) - started.Elapsed;
        if (minimum > TimeSpan.Zero)
        {
            await Task.Delay(minimum);
        }

        desktop.MainWindow = window;
        window.Show();
        splash.Close();

        // Al cerrar la app se liberan los servicios (y se para la búsqueda periódica)
        desktop.Exit += (_, _) =>
        {
            viewModel.SelfUpdate.ApplyPendingOnExit(); // Si hay una versión nueva descargada, se instala ahora
            services.Dispose();
        };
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
