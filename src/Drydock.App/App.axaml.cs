using System.Globalization;
using Avalonia;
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
        services.GetRequiredService<Localizer>().SetLanguage(language);

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var viewModel = services.GetRequiredService<MainViewModel>();
            desktop.MainWindow = new MainWindow { DataContext = viewModel };

            // La lista se carga en segundo plano: la ventana se abre al momento
            viewModel.RefreshCommand.Execute(null);

            // Al cerrar la app se liberan los servicios
            desktop.Exit += (_, _) => services.Dispose();
        }

        base.OnFrameworkInitializationCompleted();
    }
}
