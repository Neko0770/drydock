using Drydock.App.Localization;
using Drydock.App.Services;
using Drydock.App.ViewModels;
using Drydock.Core.Actions;
using Drydock.Core.Apps;
using Drydock.Core.Icons;
using Drydock.Core.Inventory;
using Drydock.Core.Leftovers;
using Drydock.Core.LastUse;
using Drydock.Core.Notifications;
using Drydock.Core.Quarantine;
using Drydock.Core.PackageList;
using Drydock.Core.SafePoints;
using Drydock.Core.SelfUpdate;
using Drydock.Core.Startup;
using Drydock.Core.Shortcuts;
using Drydock.Core.Settings;
using Drydock.Core.Updates;
using Drydock.Data.Database;
using Drydock.Data.LastUse;
using Drydock.Data.Quarantine;
using Drydock.Data.SafePoints;
using Drydock.Data.Settings;
using Drydock.Data.Updates;
using Drydock.Windows.Apps;
using Drydock.Windows.Elevation;
using Drydock.Windows.Icons;
using Drydock.Windows.Inventory;
using Drydock.Windows.LastUse;
using Drydock.Windows.Leftovers;
using Drydock.Windows.Notifications;
using Drydock.Windows.Quarantine;
using Drydock.Windows.SafePoints;
using Drydock.Windows.SelfUpdate;
using Drydock.Windows.Shortcuts;
using Drydock.Windows.Startup;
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
        services.AddSingleton<ILaunchLog>(_ => JsonLaunchLog.CreateDefault());
        services.AddSingleton<IAppLauncher>(provider => new LoggingLauncher(
            new AppLauncher(provider.GetRequiredService<IFileProbe>()),
            provider.GetRequiredService<ILaunchLog>(),
            provider.GetRequiredService<TimeProvider>()));
        services.AddSingleton<IFolderSizeCalculator, FolderSizeCalculator>();
        services.AddSingleton<ILinkOpener, ShellLinkOpener>();
        services.AddSingleton<IFolderOpener, ExplorerFolderOpener>();
        services.AddSingleton<ISelfUpdater, VelopackSelfUpdater>();
        services.AddSingleton<IAppIconProvider, AppIconProvider>();

        // Base de datos local: se abre (y se pone al día) una vez al arrancar
        var createContext = DrydockDatabase.Open(DrydockDatabase.DefaultPath);
        services.AddSingleton<IUpdateQueueStore>(_ => new SqliteUpdateQueueStore(createContext));
        services.AddSingleton<IUpdateRuleStore>(_ => new SqliteUpdateRuleStore(createContext));

        // Actualizaciones con WinGet
        services.AddSingleton<IPackageCatalog, WinGetPackageCatalog>();
        services.AddSingleton<UpdateCheckService>();
        services.AddSingleton<UpdateQueue>();
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<UpdateCheckScheduler>();
        services.AddSingleton<INotifier, WindowsToastNotifier>();

        // Residuos y cuarentena: lo del usuario se hace en la app; lo que necesita admin, en el helper elevado
        var folders = WindowsKnownFolders.Read();
        var roots = QuarantineFolders.Default;
        services.AddSingleton(folders);
        services.AddSingleton<ILeftoverCandidateSource>(_ => new LeftoverCandidateReader());
        services.AddSingleton<IQuarantineStore>(_ => JsonQuarantineStore.CreateDefault());
        services.AddSingleton(provider => new QuarantineService(
            new LocalQuarantineOperations(roots.User, folders),
            new ElevatedQuarantineOperations(),
            provider.GetRequiredService<IQuarantineStore>(),
            roots,
            folders,
            provider.GetRequiredService<TimeProvider>()));

        // Puntos seguros e historial: el desinstalador y el actualizador van envueltos para guardar uno antes de cada acción
        services.AddSingleton<SafePointLinks>();
        services.AddSingleton<ISafePointFiles>(_ => new SafePointFiles(SafePointFiles.DefaultRoot, folders));
        services.AddSingleton<IInstallerDownloader, WinGetInstallerDownloader>();
        services.AddSingleton<IActionHistoryStore>(_ => JsonHistoryStore.CreateDefault());
        services.AddSingleton<IAppReinstaller>(_ => new WinGetReinstaller(SafePointFiles.DefaultRoot));
        services.AddSingleton<SafePointService>();
        services.AddSingleton<ElevatedQuarantineOperations>();
        services.AddSingleton<IRestorePointCreator>(provider => provider.GetRequiredService<ElevatedQuarantineOperations>());
        services.AddSingleton<RestorePointGuard>();
        services.AddSingleton<IAppUninstaller>(provider => new SafePointUninstaller(new AppUninstaller(), provider.GetRequiredService<SafePointService>()));
        services.AddSingleton<IDesktopShortcuts, DesktopShortcuts>();
        services.AddSingleton<IPackageUpdater>(provider => new SafePointUpdater(
            new ShortcutKeepingUpdater(new WinGetPackageUpdater(), provider.GetRequiredService<IDesktopShortcuts>(), provider.GetRequiredService<SafePointLinks>()),
            provider.GetRequiredService<SafePointService>()));

        // Último uso, inicio de Windows y lista de apps (F5)
        services.AddSingleton<ILastUseSource>(provider => new WindowsLastUseSource(provider.GetRequiredService<ILaunchLog>(), provider.GetRequiredService<ElevatedQuarantineOperations>()));
        services.AddSingleton<IAppExecutables, AppExecutables>();
        services.AddSingleton<IStartupManager, StartupManager>();
        services.AddSingleton<IPackageInstaller, WinGetPackageInstaller>();

        // Ajustes e idioma
        services.AddSingleton<ISettingsStore>(_ => JsonSettingsStore.CreateDefault());
        services.AddSingleton<Localizer>();

        // Interfaz
        services.AddSingleton<IDialogService, DialogService>();
        services.AddSingleton<UpdatesViewModel>();
        services.AddSingleton<QuarantineViewModel>();
        services.AddSingleton<HistoryViewModel>();
        services.AddSingleton<ExtrasViewModel>();
        services.AddSingleton<ActivityViewModel>();
        services.AddSingleton<SelfUpdateViewModel>();
        services.AddSingleton<AboutViewModel>();
        services.AddSingleton<TutorialViewModel>();
        services.AddTransient<MainViewModel>();

        return services.BuildServiceProvider();
    }
}
