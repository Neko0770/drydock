using System.ComponentModel;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Drydock.App.Localization;
using Drydock.App.Services;
using Drydock.Core.Apps;
using Drydock.Core.Icons;
using Drydock.Core.Inventory;
using Drydock.Core.LastUse;
using Drydock.Core.Leftovers;
using Drydock.Core.SafePoints;
using Drydock.Core.Settings;
using Drydock.Core.Updates;
using Drydock.Windows.Icons;

namespace Drydock.App.ViewModels;

/// <summary>
/// La ventana principal: lista de apps, búsqueda, filtros, detalles, abrir, desinstalar, actualizar e idioma.
/// Lo de las actualizaciones (cola, ignoradas, búsqueda periódica) está en <see cref="UpdatesViewModel"/>.
/// Toda la lógica de verdad está en Core; aquí solo se conecta con la interfaz.
/// </summary>
public partial class MainViewModel : ViewModelBase, IAppItemActions
{
    private readonly IFolderOpener _folderOpener;
    private readonly ILinkOpener _linkOpener;
    private readonly InventoryService _inventory;
    private readonly IAppLauncher _launcher;
    private readonly IAppUninstaller _uninstaller;
    private readonly IFolderSizeCalculator _folderSizes;
    private readonly ISettingsStore _settings;
    private readonly IDialogService _dialogs;
    private readonly IAppIconProvider _icons;
    private readonly SafePointLinks _safePointLinks;
    private readonly RestorePointGuard _restorePoints;
    private readonly ILastUseSource _lastUseSource;
    private readonly IAppExecutables _executables;
    private readonly KnownFolders _folders;
    private readonly TimeProvider _time;
    private IReadOnlyDictionary<string, LastUseInfo> _lastUse = new Dictionary<string, LastUseInfo>();
    private readonly bool _initialized;

    private IReadOnlyList<InstalledApp> _allApps = [];
    private IReadOnlyList<SourceFailure> _failures = [];
    private Dictionary<string, AppItemViewModel> _items = [];
    private CancellationTokenSource? _sizeCalculation;
    private CancellationTokenSource? _iconLoading;

    public MainViewModel(
        InventoryService inventory,
        IAppLauncher launcher,
        IAppUninstaller uninstaller,
        IFolderSizeCalculator folderSizes,
        ISettingsStore settings,
        Localizer localizer,
        IDialogService dialogs,
        UpdatesViewModel updates,
        QuarantineViewModel quarantine,
        IAppIconProvider icons,
        SafePointLinks safePointLinks,
        RestorePointGuard restorePoints,
        HistoryViewModel history,
        ExtrasViewModel extras,
        ILastUseSource lastUseSource,
        IAppExecutables executables,
        KnownFolders folders,
        TimeProvider time,
        IFolderOpener folderOpener,
        ILinkOpener linkOpener,
        ActivityViewModel activity,
        SelfUpdateViewModel selfUpdate,
        AboutViewModel about,
        TutorialViewModel tutorial)
    {
        About = about;
        Tutorial = tutorial;
        Tutorial.Starting += (_, _) =>
        {
            // El tutorial explica la biblioteca y el panel: que se vean
            IsSettingsOpen = false;
            IsDetailsOpen = false;
            IsSidePanelOpen = true;
            About.IsWhatsNewOpen = false;
        };
        SelfUpdate = selfUpdate;
        _folderOpener = folderOpener;
        _linkOpener = linkOpener;
        Activity = activity;
        _lastUseSource = lastUseSource;
        _executables = executables;
        _folders = folders;
        _time = time;
        Extras = extras;
        Extras.StatusChanged += (_, message) => StatusText = message;
        Extras.PreciseLastUseChanged += (_, _) => _ = LoadLastUseAsync();
        Extras.Imported += async (_, _) => await LoadAppsAsync();
        History = history;
        History.StatusChanged += (_, message) => StatusText = message;
        History.Undone += async (_, _) => await LoadAppsAsync();
        _restorePoints = restorePoints;
        _safePointLinks = safePointLinks;
        _icons = icons;
        _inventory = inventory;
        _launcher = launcher;
        _uninstaller = uninstaller;
        _folderSizes = folderSizes;
        _settings = settings;
        _dialogs = dialogs;
        Loc = localizer;
        Updates = updates;
        Updates.UpdatesChanged += (_, _) => ApplyUpdates();
        Updates.QueueRunFinished += OnQueueRunFinished;
        Quarantine = quarantine;
        Quarantine.StatusChanged += (_, message) => StatusText = message;

        SourceChoices =
        [
            new SourceChoice(null, () => Loc.SourceAll),
            new SourceChoice(AppSource.Registry, () => Loc.SourceRegistry),
            new SourceChoice(AppSource.Msix, () => Loc.SourceMsix),
        ];
        SortChoices =
        [
            new SortChoice(AppSortField.Name, () => Loc.SortName),
            new SortChoice(AppSortField.Publisher, () => Loc.SortPublisher),
            new SortChoice(AppSortField.Size, () => Loc.SortSize),
            new SortChoice(AppSortField.InstallDate, () => Loc.SortInstallDate),
            new SortChoice(AppSortField.LastUse, () => Loc.SortLastUse),
        ];
        Languages = SupportedLanguages.All;
        ThemeChoices =
        [
            new ThemeChoice(AppTheme.System, () => Loc.ThemeSystem),
            new ThemeChoice(AppTheme.Light, () => Loc.ThemeLight),
            new ThemeChoice(AppTheme.Dark, () => Loc.ThemeDark),
        ];

        // Cómo se dejó la ventana la última vez: tarjetas o lista, panel abierto o plegado, tema
        var saved = settings.Load();
        IsCardView = !saved.UseListView;
        IsSidePanelOpen = !saved.SidePanelCollapsed;
        SelectedTheme = ThemeChoices.FirstOrDefault(choice => choice.Value == saved.Theme) ?? ThemeChoices[0];

        // Valores iniciales (antes de _initialized, así no se filtra ni se guarda nada todavía)
        SelectedSource = SourceChoices[0];
        SelectedSort = SortChoices[0];
        SelectedLanguage = SupportedLanguages.Find(Loc.Culture.TwoLetterISOLanguageName) ?? SupportedLanguages.All[0];

        _initialized = true;
    }

    /// <summary>Los textos traducidos, para enlazarlos desde la vista (<c>{Binding Loc.SearchLabel}</c>).</summary>
    public Localizer Loc { get; }

    /// <summary>Actualizaciones: cola, ignoradas, búsqueda y ajuste de segundo plano.</summary>
    public UpdatesViewModel Updates { get; }

    /// <summary>Residuos y cuarentena.</summary>
    public QuarantineViewModel Quarantine { get; }

    public HistoryViewModel History { get; }

    public ExtrasViewModel Extras { get; }

    /// <summary>Versión, Novedades, comentarios y enlaces legales.</summary>
    public AboutViewModel About { get; }

    /// <summary>El mini tutorial (sale la primera vez y desde Ajustes).</summary>
    public TutorialViewModel Tutorial { get; }

    /// <summary>Las actualizaciones del propio Drydock.</summary>
    public SelfUpdateViewModel SelfUpdate { get; }

    /// <summary>Velocidad de descarga y discos (panel de la izquierda).</summary>
    public ActivityViewModel Activity { get; }

    public IReadOnlyList<ThemeChoice> ThemeChoices { get; }

    [ObservableProperty]
    public partial ThemeChoice? SelectedTheme { get; set; }

    /// <summary>Las apps se ven en tarjetas (lo predeterminado); si no, en lista.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsListView))]
    public partial bool IsCardView { get; set; }

    public bool IsListView => !IsCardView;

    /// <summary>El panel de acciones de la izquierda está desplegado.</summary>
    [ObservableProperty]
    public partial bool IsSidePanelOpen { get; set; }

    /// <summary>Se ve la página de detalles de <see cref="SelectedApp"/> en lugar de la biblioteca.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsLibraryVisible))]
    [NotifyPropertyChangedFor(nameof(IsDetailsVisible))]
    public partial bool IsDetailsOpen { get; set; }

    public bool IsLibraryVisible => !IsSettingsOpen && !IsDetailsOpen;

    public bool IsDetailsVisible => !IsSettingsOpen && IsDetailsOpen && SelectedApp is not null;

    /// <summary>Pestaña «Todas» (ni solo actualizaciones ni solo olvidadas).</summary>
    public bool IsAllTab
    {
        get => !OnlyWithUpdates && !OnlyForgotten;
        set
        {
            if (value)
            {
                OnlyWithUpdates = false;
                OnlyForgotten = false;
            }
        }
    }

    /// <summary>Cuántos filtros del menú «Filtrar y ordenar» no están como vienen (sale en un circulito).</summary>
    public int ActiveFilterCount => (SelectedSource?.Value is null ? 0 : 1) + (ShowSystemComponents ? 1 : 0);

    public bool HasActiveFilters => ActiveFilterCount > 0;

    /// <summary>No hay ninguna app que enseñar (búsqueda sin resultados, por ejemplo).</summary>
    public bool HasNoApps => Apps.Count == 0 && !IsBusy;

    /// <summary>Cuántas apps hay marcadas para desinstalar en lote.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasChecked))]
    [NotifyPropertyChangedFor(nameof(UninstallCheckedText))]
    public partial int CheckedCount { get; set; }

    public bool HasChecked => CheckedCount > 0;

    /// <summary>Cuántas de las marcadas tienen actualización: entonces «Actualizar todo» pasa a «Actualizar marcadas».</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(UpdateButtonText))]
    [NotifyPropertyChangedFor(nameof(UpdateButtonCount))]
    [NotifyPropertyChangedFor(nameof(CanUpdateSomething))]
    public partial int CheckedUpdateCount { get; set; }

    public string UpdateButtonText => CheckedUpdateCount > 0 ? Loc.Format(Loc.UpdateCheckedFormat, CheckedUpdateCount) : Loc.UpdateAll;

    public int UpdateButtonCount => CheckedUpdateCount > 0 ? CheckedUpdateCount : Updates.AvailableCount;

    public bool CanUpdateSomething => CheckedUpdateCount > 0 || Updates.HasUpdates;

    /// <summary>«Actualizar todo» o, si hay marcadas con actualización, solo esas (las marcadas sin actualización se ignoran).</summary>
    [RelayCommand]
    private Task UpdateAllOrCheckedAsync()
    {
        var chosen = _items.Values.Where(item => item.IsChecked && item.Update is not null).Select(item => item.Update!).ToList();
        return chosen.Count > 0 ? Updates.UpdateManyAsync(chosen) : Updates.UpdateAllCommand.ExecuteAsync(null);
    }

    private void RefreshCheckedCounts()
    {
        CheckedCount = _items.Values.Count(item => item.IsChecked);
        CheckedUpdateCount = _items.Values.Count(item => item.IsChecked && item.Update is not null);
        OnPropertyChanged(nameof(UpdateButtonCount));
        OnPropertyChanged(nameof(CanUpdateSomething));
    }

    public string UninstallCheckedText => Loc.Format(Loc.UninstallCheckedFormat, CheckedCount);

    public IReadOnlyList<SourceChoice> SourceChoices { get; }

    public IReadOnlyList<SortChoice> SortChoices { get; }

    public IReadOnlyList<LanguageOption> Languages { get; }

    /// <summary>Las apps que se ven ahora (ya buscadas, filtradas y ordenadas).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNoApps))]
    public partial IReadOnlyList<AppItemViewModel> Apps { get; set; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelection))]
    [NotifyPropertyChangedFor(nameof(IsDetailsVisible))]
    [NotifyCanExecuteChangedFor(nameof(OpenCommand))]
    [NotifyCanExecuteChangedFor(nameof(UninstallCommand))]
    [NotifyCanExecuteChangedFor(nameof(UpdateSelectedCommand))]
    [NotifyCanExecuteChangedFor(nameof(SkipVersionCommand))]
    [NotifyCanExecuteChangedFor(nameof(NeverUpdateCommand))]
    public partial AppItemViewModel? SelectedApp { get; set; }

    public bool HasSelection => SelectedApp is not null;

    [ObservableProperty]
    public partial string SearchText { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ActiveFilterCount))]
    [NotifyPropertyChangedFor(nameof(HasActiveFilters))]
    public partial bool ShowSystemComponents { get; set; }

    /// <summary>Ver solo las apps que tienen actualización.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsAllTab))]
    public partial bool OnlyWithUpdates { get; set; }

    /// <summary>Ver solo las olvidadas (sin usar en 90 días), las que más ocupan primero.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsAllTab))]
    public partial bool OnlyForgotten { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ActiveFilterCount))]
    [NotifyPropertyChangedFor(nameof(HasActiveFilters))]
    public partial SourceChoice? SelectedSource { get; set; }

    [ObservableProperty]
    public partial SortChoice? SelectedSort { get; set; }

    [ObservableProperty]
    public partial bool SortDescending { get; set; }

    [ObservableProperty]
    public partial LanguageOption? SelectedLanguage { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RefreshCommand))]
    [NotifyCanExecuteChangedFor(nameof(UninstallCommand))]
    [NotifyPropertyChangedFor(nameof(HasNoApps))]
    public partial bool IsBusy { get; set; }

    [ObservableProperty]
    public partial string StatusText { get; set; } = string.Empty;

    partial void OnSearchTextChanged(string value) => ApplyFilter();

    partial void OnSelectedSourceChanged(SourceChoice? value) => ApplyFilter();

    partial void OnSelectedSortChanged(SortChoice? value) => ApplyFilter();

    partial void OnSortDescendingChanged(bool value) => ApplyFilter();

    // Las pestañas de arriba: «Actualizaciones» y «Olvidadas» no van juntas
    partial void OnOnlyWithUpdatesChanged(bool value)
    {
        if (value)
        {
            OnlyForgotten = false;
        }

        ApplyFilter();
    }

    partial void OnOnlyForgottenChanged(bool value)
    {
        if (value)
        {
            OnlyWithUpdates = false;
        }

        ApplyFilter();
    }

    partial void OnSelectedAppChanged(AppItemViewModel? value)
    {
        if (value is null)
        {
            IsDetailsOpen = false; // La app ya no está (por ejemplo, se acaba de desinstalar)
        }
    }

    partial void OnSelectedThemeChanged(ThemeChoice? value)
    {
        if (value is null)
        {
            return;
        }

        ThemeService.Apply(value.Value);
        if (_initialized)
        {
            SaveSettings(settings => settings with { Theme = value.Value });
        }
    }

    partial void OnIsCardViewChanged(bool value)
    {
        if (_initialized)
        {
            SaveSettings(settings => settings with { UseListView = !value });
        }
    }

    partial void OnIsSidePanelOpenChanged(bool value)
    {
        if (_initialized)
        {
            SaveSettings(settings => settings with { SidePanelCollapsed = !value });
        }
    }

    [RelayCommand]
    private void ShowCards() => IsCardView = true;

    [RelayCommand]
    private void ShowList() => IsCardView = false;

    [RelayCommand]
    private void ToggleSidePanel() => IsSidePanelOpen = !IsSidePanelOpen;

    [RelayCommand]
    private void CloseDetails() => IsDetailsOpen = false;

    [RelayCommand]
    private void ClearChecked()
    {
        foreach (var item in _items.Values)
        {
            item.IsChecked = false;
        }
    }

    /// <summary>Abre los ajustes y se coloca en el historial (desde «Recientes» → «Ver todo»).</summary>
    [RelayCommand]
    private void OpenSettings() => IsSettingsOpen = true;

    // --- Lo que piden las tarjetas, las filas y la página de detalles (IAppItemActions) ---

    public bool CanLaunch(InstalledApp app) => _launcher.CanLaunch(app);

    public void OpenDetails(AppItemViewModel item)
    {
        SelectedApp = item;
        IsSettingsOpen = false;
        IsDetailsOpen = true;
    }

    public void Launch(AppItemViewModel item)
    {
        try
        {
            _launcher.Launch(item.App);
        }
        catch (Exception exception) when (exception is Win32Exception or InvalidOperationException or FileNotFoundException)
        {
            StatusText = Loc.Format(Loc.OpenFailedFormat, item.Name, exception.Message);
        }
    }

    public void OpenFolder(AppItemViewModel item)
    {
        if (item.App.InstallLocation is not { } folder || !_folderOpener.OpenFolder(folder))
        {
            StatusText = Loc.Format(Loc.OpenFolderFailedFormat, item.Name);
        }
    }

    public void OpenWebsite(AppItemViewModel item)
    {
        if (!_linkOpener.Open(AppLinks.DownloadPage(item.App)))
        {
            StatusText = Loc.Format(Loc.OpenWebsiteFailedFormat, item.Name);
        }
    }

    public Task UninstallAsync(AppItemViewModel item) => UninstallAppAsync(item);

    public Task UpdateAsync(AppItemViewModel item) =>
        item.Update is { } update ? Updates.RequestUpdateAsync(update) : Task.CompletedTask;

    partial void OnShowSystemComponentsChanged(bool value)
    {
        ApplyFilter();
        StartSizeCalculation(); // Los componentes que ahora se ven también necesitan su tamaño
    }

    partial void OnSelectedLanguageChanged(LanguageOption? value)
    {
        if (!_initialized || value is null)
        {
            return;
        }

        Loc.SetLanguage(value.Code);
        SaveLanguage(value.Code);

        // Los textos que no salen directamente de Loc hay que pedir que se vuelvan a leer
        foreach (var item in _items.Values)
        {
            item.RefreshTexts();
        }

        foreach (var choice in SourceChoices.Cast<Choice>().Concat(SortChoices))
        {
            choice.RefreshText();
        }

        Updates.RefreshTexts();
        Activity.RefreshTexts();
        SelfUpdate.RefreshTexts();
        About.RefreshTexts();
        Tutorial.RefreshTexts();
        foreach (var choice in ThemeChoices)
        {
            choice.RefreshText();
        }

        Quarantine.RefreshTexts();
        History.RefreshTexts();
        Extras.RefreshTexts();
        OnPropertyChanged(nameof(SettingsButtonText));
        OnPropertyChanged(nameof(UninstallCheckedText));
        OnPropertyChanged(nameof(UpdateButtonText));

        UpdateStatus();
    }

    /// <summary>Primera carga: la lista de apps y, después, la búsqueda de actualizaciones (que necesita la lista).</summary>
    public async Task StartAsync()
    {
        try
        {
            await LoadAppsAsync();

            // La primera vez, el tutorial; si Drydock se acaba de actualizar, las Novedades
            Tutorial.StartIfFirstTime();
            About.CheckAfterUpdate(); // También apunta la versión actual para la próxima vez
            if (Tutorial.IsOpen)
            {
                About.IsWhatsNewOpen = false; // Primero el tutorial
            }

            await Quarantine.StartAsync();
            await History.StartAsync();
            await Extras.StartAsync();
            _ = SelfUpdate.StartAsync(); // En segundo plano: no hace esperar a nada
            await Updates.StartAsync(() => _allApps);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            StatusText = exception.Message; // Que un fallo al arrancar se vea, en vez de perderse
        }
    }

    /// <summary>La vista de ajustes está abierta (en lugar de la lista).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SettingsButtonText))]
    [NotifyPropertyChangedFor(nameof(IsLibraryVisible))]
    [NotifyPropertyChangedFor(nameof(IsDetailsVisible))]
    public partial bool IsSettingsOpen { get; set; }

    public string SettingsButtonText => IsSettingsOpen ? Loc.Back : Loc.Settings;

    [RelayCommand]
    private void ToggleSettings() => IsSettingsOpen = !IsSettingsOpen;

    private bool CanRefresh() => !IsBusy;

    [RelayCommand(CanExecute = nameof(CanRefresh))]
    private Task RefreshAsync() => LoadAppsAsync();

    private bool CanOpen() => SelectedApp is { } item && _launcher.CanLaunch(item.App);

    [RelayCommand(CanExecute = nameof(CanOpen))]
    private void Open()
    {
        if (SelectedApp is { } item)
        {
            Launch(item);
        }
    }

    private bool CanUninstall() => !IsBusy && SelectedApp is { } item && _uninstaller.CanUninstall(item.App);

    [RelayCommand(CanExecute = nameof(CanUninstall))]
    private Task UninstallAsync() => SelectedApp is { } item ? UninstallAppAsync(item) : Task.CompletedTask;

    private async Task UninstallAppAsync(AppItemViewModel item)
    {
        if (IsBusy || !_uninstaller.CanUninstall(item.App))
        {
            return;
        }

        // Acción peligrosa: siempre se pregunta antes
        var confirmed = await _dialogs.ConfirmAsync(
            Loc.ConfirmUninstallTitle,
            Loc.Format(Loc.ConfirmUninstallMessageFormat, item.Name),
            Loc.Uninstall,
            Loc.Cancel);
        if (!confirmed)
        {
            return;
        }

        IsBusy = true;
        StatusText = Loc.Format(Loc.UninstallingFormat, item.Name);
        UninstallResult result;
        try
        {
            result = await _uninstaller.UninstallAsync(item.App);
        }
        finally
        {
            IsBusy = false;
        }

        await LoadAppsAsync(); // La lista ha cambiado: se vuelve a leer
        Activity.RefreshDisks();
        StatusText = DescribeUninstall(item.Name, result);

        // Si se desinstaló de verdad, se buscan sus residuos
        if (result.Outcome is UninstallOutcome.Completed or UninstallOutcome.RebootRequired)
        {
            await Quarantine.CleanUpAsync([item.App], _allApps);
        }
    }

    [RelayCommand]
    private async Task UninstallCheckedAsync()
    {
        var apps = _items.Values.Where(item => item.IsChecked).Select(item => item.App).OrderBy(app => app.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
        if (apps.Count == 0)
        {
            return;
        }

        var names = string.Join("\n", apps.Take(15).Select(app => $"• {app.Name}")) + (apps.Count > 15 ? "\n…" : string.Empty);
        var confirmed = await _dialogs.ConfirmAsync(
            Loc.ConfirmUninstallTitle,
            Loc.Format(Loc.ConfirmBatchUninstallMessageFormat, apps.Count, names),
            Loc.Uninstall,
            Loc.Cancel);
        if (!confirmed)
        {
            return;
        }

        IsBusy = true;
        IReadOnlyList<BatchUninstallResult> results;
        try
        {
            // Solo para lotes de verdad: con una app, el punto seguro ya basta y Windows tarda en crear el de restauración
            if (apps.Count >= RestorePointGuard.MinimumBatchSize)
            {
                StatusText = Loc.CreatingRestorePoint;
                ShowRestorePoint(await _restorePoints.BeforeBatchAsync(Loc.Format(Loc.RestorePointUninstallFormat, apps.Count)));
            }

            var progress = new Progress<BatchUninstallProgress>(step => StatusText = Loc.Format(Loc.BatchUninstallingFormat, step.Number, step.Total, step.App.Name));
            results = await new UninstallBatch(_uninstaller).RunAsync(apps, progress);
        }
        finally
        {
            IsBusy = false;
        }

        await LoadAppsAsync();
        Activity.RefreshDisks();
        var uninstalled = UninstallBatch.Uninstalled(results);
        StatusText = Loc.Format(Loc.BatchDoneFormat, uninstalled.Count, apps.Count);
        await Quarantine.CleanUpAsync(uninstalled, _allApps);
    }

    private bool CanUpdateSelected() => SelectedApp?.Update is not null;

    [RelayCommand(CanExecute = nameof(CanUpdateSelected))]
    private Task UpdateSelectedAsync() =>
        SelectedApp?.Update is { } update ? Updates.RequestUpdateAsync(update) : Task.CompletedTask;

    [RelayCommand(CanExecute = nameof(CanUpdateSelected))]
    private Task SkipVersionAsync() =>
        SelectedApp?.Update is { } update ? Updates.SkipVersionAsync(update) : Task.CompletedTask;

    [RelayCommand(CanExecute = nameof(CanUpdateSelected))]
    private Task NeverUpdateAsync() =>
        SelectedApp?.Update is { } update ? Updates.NeverUpdateAsync(update) : Task.CompletedTask;

    // Al terminar la cola, las versiones han cambiado: se vuelven a leer las apps y las actualizaciones
    private async void OnQueueRunFinished(object? sender, EventArgs e)
    {
        try
        {
            await LoadAppsAsync();
            Activity.RefreshDisks();
            await Updates.CheckNowAsync();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            StatusText = exception.Message;
        }
    }

    // Pone a cada app su actualización (si la tiene) según lo último que encontró WinGet
    private void AssignUpdates()
    {
        var byApp = Updates.Available
            .Where(update => update.AppId is not null)
            .GroupBy(update => update.AppId!)
            .ToDictionary(group => group.Key, group => group.First());

        foreach (var item in _items.Values)
        {
            item.Update = byApp.GetValueOrDefault(item.App.Id);
        }
    }

    private void ApplyUpdates()
    {
        AssignUpdates();
        RefreshCheckedCounts();
        ApplyFilter();
        UpdateSelectedCommand.NotifyCanExecuteChanged();
        SkipVersionCommand.NotifyCanExecuteChanged();
        NeverUpdateCommand.NotifyCanExecuteChanged();
    }

    private async Task LoadAppsAsync()
    {
        IsBusy = true;
        StatusText = Loc.StatusLoading;
        try
        {
            var result = await _inventory.LoadAsync();
            _allApps = result.Apps;
            _safePointLinks.SetApps(result.Apps);
            _failures = result.Failures;

            // Se reaprovechan las apps que no han cambiado, para no perder los tamaños ya calculados
            var previous = _items;
            _items = result.Apps.ToDictionary(
                app => app.Id,
                app => previous.TryGetValue(app.Id, out var known) && known.App == app ? known : CreateItem(app));
            AssignUpdates();
            RefreshCheckedCounts();
        }
        finally
        {
            IsBusy = false;
        }

        ApplyFilter();
        StartSizeCalculation();
        StartIconLoading();
        _ = LoadLastUseAsync();
    }

    // El último uso se lee aparte, sin hacer esperar a la lista (en modo preciso puede salir un UAC la primera vez)
    private async Task LoadLastUseAsync()
    {
        try
        {
            var apps = _allApps;
            var signals = await _lastUseSource.ReadAsync(_settings.Load().PreciseLastUse);
            var lastUse = await Task.Run(() => LastUseResolver.Resolve(apps, signals, _executables.NamesOf, _folders));
            _lastUse = lastUse;
            foreach (var item in _items.Values)
            {
                item.LastUse = lastUse.GetValueOrDefault(item.App.Id);
            }

            if (OnlyForgotten || SelectedSort?.Value == AppSortField.LastUse)
            {
                ApplyFilter();
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // Sin último uso: la lista funciona igual
        }
    }

    private const int IconSize = 96;

    private void StartIconLoading()
    {
        _iconLoading?.Cancel();
        _iconLoading?.Dispose();
        _iconLoading = new CancellationTokenSource();
        _ = LoadIconsAsync(_iconLoading.Token);
    }

    // Lee los iconos en segundo plano, primero los de las apps que se ven
    private async Task LoadIconsAsync(CancellationToken cancellationToken)
    {
        var pending = Apps.Concat(_items.Values).Distinct().Where(item => !item.IconRequested).ToList();
        foreach (var item in pending)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                return;
            }

            item.IconRequested = true;
            try
            {
                // 96 px: en las tarjetas se ve grande y tiene que verse nítido
                if (await _icons.GetIconPngAsync(item.App, IconSize, cancellationToken) is { Length: > 0 } png)
                {
                    using var stream = new MemoryStream(png);
                    item.Icon = new Bitmap(stream);
                    item.SetIconColor(await Task.Run(() => IconColors.FromPng(png), cancellationToken));
                }
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                // Sin icono: se queda la inicial
            }
        }
    }

    // Cada app de la lista avisa cuando se marca o desmarca para desinstalar en lote
    private AppItemViewModel CreateItem(InstalledApp app)
    {
        var item = new AppItemViewModel(app, Loc, this);
        item.SetIconColor(null); // El color de la inicial, hasta que se lea el icono
        item.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(AppItemViewModel.IsChecked))
            {
                RefreshCheckedCounts();
            }
        };
        return item;
    }

    private void ApplyFilter()
    {
        if (!_initialized)
        {
            return;
        }

        var filter = new AppFilter
        {
            SearchText = SearchText,
            IncludeSystemComponents = ShowSystemComponents,
            Source = SelectedSource?.Value,
            SortBy = SelectedSort?.Value ?? AppSortField.Name,
            Descending = SortDescending,
            OnlyForgotten = OnlyForgotten,
        };

        var visible = AppQuery.Apply(
            _allApps,
            filter,
            app => _items.TryGetValue(app.Id, out var item) ? item.SizeBytes : app.EstimatedSizeBytes,
            app => _lastUse.GetValueOrDefault(app.Id),
            _time.GetUtcNow());

        if (OnlyWithUpdates)
        {
            visible = visible.Where(app => _items[app.Id].HasUpdate).ToList();
        }

        // Al cambiar la lista, la selección se pierde: se recupera si la app sigue a la vista
        var selected = SelectedApp;
        Apps = visible.Select(app => _items[app.Id]).ToList();
        SelectedApp = selected is not null && Apps.Contains(selected) ? selected : null;

        UpdateStatus();
    }

    private void StartSizeCalculation()
    {
        _sizeCalculation?.Cancel();
        _sizeCalculation?.Dispose();
        _sizeCalculation = new CancellationTokenSource();
        _ = CalculateSizesAsync(_sizeCalculation.Token);
    }

    // Calcula el tamaño real de cada carpeta en segundo plano, de una en una para no saturar el disco
    private async Task CalculateSizesAsync(CancellationToken cancellationToken)
    {
        var windowsFolder = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        var pending = Apps.Concat(_items.Values) // Primero las que se ven
            .Distinct()
            .Where(item => item.RealSizeBytes is null)
            .Where(item => ShowSystemComponents || !item.IsSystemComponent)
            .Where(item => SizeMeasurement.IsWorthMeasuring(item.App.InstallLocation, windowsFolder))
            .ToList();

        foreach (var item in pending)
        {
            item.IsCalculatingSize = true;
        }

        try
        {
            foreach (var item in pending)
            {
                if (item.App.InstallLocation is { } folder)
                {
                    item.RealSizeBytes = await TryCalculateAsync(folder, cancellationToken);
                }

                item.IsCalculatingSize = false;
            }
        }
        catch (OperationCanceledException)
        {
            return; // Se ha vuelto a cargar la lista: este cálculo ya no sirve
        }
        finally
        {
            foreach (var item in pending)
            {
                item.IsCalculatingSize = false;
            }
        }

        if (SelectedSort?.Value == AppSortField.Size)
        {
            ApplyFilter(); // Con los tamaños reales, el orden puede cambiar
        }
    }

    private async Task<long?> TryCalculateAsync(string folder, CancellationToken cancellationToken)
    {
        try
        {
            return await _folderSizes.CalculateAsync(folder, cancellationToken);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException)
        {
            return null; // Una carpeta rara no debe parar el resto
        }
    }

    private void UpdateStatus()
    {
        var status = Loc.Format(Loc.StatusCountFormat, Apps.Count, _allApps.Count);
        if (_failures.Count > 0)
        {
            status += " " + Loc.Format(Loc.StatusSourceFailedFormat, string.Join(", ", _failures.Select(failure => failure.SourceName)));
        }

        StatusText = status;
    }

    private void SaveLanguage(string languageCode) => SaveSettings(settings => settings with { Language = languageCode });

    private void SaveSettings(Func<AppSettings, AppSettings> change)
    {
        try
        {
            _settings.Save(change(_settings.Load()));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // No poder guardar un ajuste no es grave: se aplica igual, solo que no se recordará
        }
    }

    private void ShowRestorePoint(RestorePointResult? result)
    {
        if (result is { Created: false })
        {
            StatusText = result.Cancelled ? Loc.RestorePointCancelled : Loc.Format(Loc.RestorePointFailedFormat, result.Error ?? "?");
        }
    }

    private string DescribeUninstall(string name, UninstallResult result) => result.Outcome switch
    {
        UninstallOutcome.Completed => Loc.Format(Loc.UninstallCompletedFormat, name),
        UninstallOutcome.RebootRequired => Loc.Format(Loc.UninstallRebootFormat, name),
        UninstallOutcome.Cancelled => Loc.Format(Loc.UninstallCancelledFormat, name),
        _ => Loc.Format(Loc.UninstallFailedFormat, name, result.ExitCode?.ToString(Loc.Culture) ?? result.ErrorMessage ?? "?"),
    };
}
