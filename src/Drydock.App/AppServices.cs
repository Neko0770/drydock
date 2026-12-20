using Drydock.App.Localization;
using Drydock.App.Services;
using Drydock.App.ViewModels;
using Drydock.Core.Actions;
using Drydock.Core.Apps;
using Drydock.Core.Inventory;
using Drydock.Core.Notifications;
using Drydock.Core.Settings;
using Drydock.Core.Updates;
using Drydock.Data.Database;
using Drydock.Data.Settings;
using Drydock.Data.Updates;
using Drydock.Windows.Apps;
using Drydock.Windows.Inventory;
using Drydock.Windows.Notifications;
using Drydock.Windows.WinGet;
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
        services.AddSingleton<ILinkOpener, ShellLinkOpener>();

        // Base de datos local: se abre (y se pone al día) una vez al arrancar
        var createContext = DrydockDatabase.Open(DrydockDatabase.DefaultPath);
        services.AddSingleton<IUpdateQueueStore>(_ => new SqliteUpdateQueueStore(createContext));
        services.AddSingleton<IUpdateRuleStore>(_ => new SqliteUpdateRuleStore(createContext));

        // Actualizaciones con WinGet
        services.AddSingleton<IPackageCatalog, WinGetPackageCatalog>();
        services.AddSingleton<IPackageUpdater, WinGetPackageUpdater>();
        services.AddSingleton<UpdateCheckService>();
        services.AddSingleton<UpdateQueue>();
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<UpdateCheckScheduler>();
        services.AddSingleton<INotifier, WindowsToastNotifier>();

        // Ajustes e idioma
        services.AddSingleton<ISettingsStore>(_ => JsonSettingsStore.CreateDefault());
        services.AddSingleton<Localizer>();

        // Interfaz
        services.AddSingleton<IDialogService, DialogService>();
        services.AddSingleton<UpdatesViewModel>();
        services.AddTransient<MainViewModel>();

        return services.BuildServiceProvider();
    }
}
