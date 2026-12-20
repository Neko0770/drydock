using Drydock.App.Localization;
using Drydock.App.Services;
using Drydock.App.ViewModels;
using Drydock.Core.Actions;
using Drydock.Core.Apps;
using Drydock.Core.Inventory;
using Drydock.Core.Settings;
using Drydock.Data.Settings;
using Drydock.Windows.Apps;
using Drydock.Windows.Inventory;
using Microsoft.Extensions.DependencyInjection;

namespace Drydock.App;

/// <summary>
/// Punto de composición: el único sitio donde se decide qué pieza real va detrás de cada interfaz.
/// El resto del código pide lo que necesita por el constructor y no sabe de dónde sale.
/// </summary>
internal static class AppServices
{
    public static ServiceProvider Build()
    {
        var services = new ServiceCollection();

        // Fuentes de apps: InventoryService recibe todas las que haya registradas
        services.AddSingleton<IAppSource, RegistryAppSource>();
        services.AddSingleton<IAppSource, MsixAppSource>();
        services.AddSingleton<InventoryService>();

        // Acciones sobre las apps
        services.AddSingleton<IFileProbe, FileProbe>();
        services.AddSingleton<IAppLauncher, AppLauncher>();
        services.AddSingleton<IAppUninstaller, AppUninstaller>();
        services.AddSingleton<IFolderSizeCalculator, FolderSizeCalculator>();

        // Ajustes e idioma
        services.AddSingleton<ISettingsStore>(_ => JsonSettingsStore.CreateDefault());
        services.AddSingleton<Localizer>();

        // Interfaz
        services.AddSingleton<IDialogService, DialogService>();
        services.AddTransient<MainViewModel>();

        return services.BuildServiceProvider();
    }
}
