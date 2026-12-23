using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Drydock.App.Localization;
using Drydock.App.Services;
using Drydock.Core.Apps;
using Drydock.Core.Notifications;
using Drydock.Core.SafePoints;
using Drydock.Core.Settings;
using Drydock.Core.Updates;

namespace Drydock.App.ViewModels;

/// <summary>
/// Todo lo de las actualizaciones: buscarlas (al arrancar y cada cierto tiempo), la cola, las ignoradas,
/// los avisos y el ajuste de seguir en segundo plano. Las reglas de verdad están en Core
/// (<see cref="UpdateCheckService"/>, <see cref="UpdateQueue"/>…); aquí solo se conectan con la interfaz.
/// </summary>
public sealed partial class UpdatesViewModel : ViewModelBase
{
    private const int MaxNamesInMessages = 15;

    private readonly UpdateCheckService _checker;
    private readonly UpdateQueue _queue;
    private readonly IUpdateRuleStore _rules;
    private readonly UpdateCheckScheduler _scheduler;
    private readonly INotifier _notifier;
    private readonly ISettingsStore _settings;
    private readonly IDialogService _dialogs;
    private readonly ILinkOpener _links;
    private readonly SafePointLinks _safePointLinks;
    private readonly RestorePointGuard _restorePoints;
    private readonly UpdateNotificationTracker _alreadyNotified = new();
    private readonly SemaphoreSlim _checking = new(1, 1);
    private readonly bool _initialized;
    private Func<IReadOnlyList<InstalledApp>> _apps = () => [];
    private int _packagesRead;

    public UpdatesViewModel(
        UpdateCheckService checker,
        UpdateQueue queue,
        IUpdateRuleStore rules,
        UpdateCheckScheduler scheduler,
        INotifier notifier,
        ISettingsStore settings,
        Localizer localizer,
        IDialogService dialogs,
        ILinkOpener links,
        SafePointLinks safePointLinks,
        RestorePointGuard restorePoints)
    {
        _restorePoints = restorePoints;
        _safePointLinks = safePointLinks;
        _checker = checker;
        _queue = queue;
        _rules = rules;
        _scheduler = scheduler;
        _notifier = notifier;
        _settings = settings;
        _dialogs = dialogs;
        _links = links;
        Loc = localizer;

        // La cola avisa desde otro hilo: la interfaz solo se toca desde el suyo
        _queue.Changed += (_, _) => Dispatcher.UIThread.Post(RefreshQueue);
        _queue.ProgressChanged += (_, progress) => Dispatcher.UIThread.Post(() => ShowProgress(progress));

        var saved = settings.Load();
        RunInBackground = saved.RunInBackground;
        var hours = Math.Clamp(saved.UpdateCheckIntervalHours, 1, 168);
        SelectedIntervalHours = IntervalOptions.Contains(hours) ? hours : 6;
        _initialized = true;
    }

    /// <summary>Han cambiado las actualizaciones disponibles.</summary>
    public event EventHandler? UpdatesChanged;

    /// <summary>La cola ha terminado de procesar lo que tenía pendiente (hay que volver a leer las apps).</summary>
    public event EventHandler? QueueRunFinished;

    public Localizer Loc { get; }

    /// <summary>La ventana está delante: si no lo está, se avisa con notificaciones de Windows.</summary>
    public bool IsWindowActive { get; set; } = true;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(UpdateAllCommand))]
    [NotifyPropertyChangedFor(nameof(HasUpdates))]
    [NotifyPropertyChangedFor(nameof(AvailableCount))]
    public partial IReadOnlyList<PackageUpdate> Available { get; set; } = [];

    /// <summary>Hay alguna actualización (el botón «Actualizar todo» solo sale entonces).</summary>
    public bool HasUpdates => Available.Count > 0;

    /// <summary>Cuántas actualizaciones hay (para la pestaña de arriba).</summary>
    public int AvailableCount => Available.Count;

    /// <summary>Opciones del ajuste «Buscar actualizaciones cada…», en horas.</summary>
    public IReadOnlyList<int> IntervalOptions { get; } = [1, 3, 6, 12, 24, 168];

    /// <summary>Cada cuántas horas se buscan actualizaciones. Se guarda y se aplica al momento.</summary>
    [ObservableProperty]
    public partial int SelectedIntervalHours { get; set; }

    partial void OnSelectedIntervalHoursChanged(int value)
    {
        if (!_initialized)
        {
            return;
        }

        try
        {
            _settings.Save(_settings.Load() with { UpdateCheckIntervalHours = value });
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // Se aplica igual; solo que no se recordará
        }

        _ = StartSchedulerAsync(); // Vuelve a empezar con el intervalo nuevo
    }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CheckNowCommand))]
    public partial bool IsChecking { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusTip))]
    public partial string StatusText { get; set; } = string.Empty;

    /// <summary>El motivo completo cuando falla la búsqueda (abajo solo cabe un texto corto; esto sale al pasar el ratón).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusTip))]
    [NotifyPropertyChangedFor(nameof(HasStatusError))]
    public partial string? StatusDetail { get; set; }

    public bool HasStatusError => StatusDetail is not null;

    public string StatusTip => StatusDetail is { } detail ? $"{StatusText}{Environment.NewLine}{detail}" : StatusText;

    [ObservableProperty]
    public partial bool IsWinGetMissing { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasQueueItems))]
    [NotifyPropertyChangedFor(nameof(QueueCount))]
    public partial IReadOnlyList<QueueItemViewModel> QueueItems { get; set; } = [];

    public bool HasQueueItems => QueueItems.Count > 0;

    /// <summary>Cuántas hay en la cola (para la pestaña «Descargas» de abajo).</summary>
    public int QueueCount => QueueItems.Count;

    /// <summary>La app que se está actualizando ahora, para la línea de descarga de abajo.</summary>
    [ObservableProperty]
    public partial string CurrentName { get; set; } = string.Empty;

    /// <summary>Cada aviso de progreso de WinGet (el panel de la izquierda calcula con él la velocidad).</summary>
    public event EventHandler<UpdateProgress>? ProgressReported;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasIgnored))]
    public partial IReadOnlyList<IgnoredRuleViewModel> Ignored { get; set; } = [];

    public bool HasIgnored => Ignored.Count > 0;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PauseText))]
    [NotifyCanExecuteChangedFor(nameof(TogglePauseCommand))]
    [NotifyPropertyChangedFor(nameof(ShowPauseButton))]
    public partial bool IsPaused { get; set; }

    /// <summary>Queda algo en la cola por actualizar (si no, «Pausar» no tiene nada que pausar).</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(TogglePauseCommand))]
    [NotifyPropertyChangedFor(nameof(ShowPauseButton))]
    public partial bool HasPendingItems { get; set; }

    /// <summary>«Pausar» solo sale si hay algo que pausar (o está en pausa).</summary>
    public bool ShowPauseButton => IsPaused || HasPendingItems;

    public string PauseText => IsPaused ? Loc.QueueResume : Loc.QueuePause;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CancelCurrentCommand))]
    public partial bool IsUpdating { get; set; }

    [ObservableProperty]
    public partial string ProgressText { get; set; } = string.Empty;

    /// <summary>Progreso de la actualización en curso, de 0 a 100.</summary>
    [ObservableProperty]
    public partial double ProgressValue { get; set; }

    [ObservableProperty]
    public partial bool IsProgressIndeterminate { get; set; }

    /// <summary>Seguir en la bandeja al cerrar la ventana (por defecto no). Se guarda al cambiarlo.</summary>
    [ObservableProperty]
    public partial bool RunInBackground { get; set; }

    partial void OnRunInBackgroundChanged(bool value)
    {
        if (!_initialized)
        {
            return;
        }

        try
        {
            _settings.Save(_settings.Load() with { RunInBackground = value });
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // Se aplica igual; solo que no se recordará
        }
    }

    /// <summary>
    /// Arranca: carga la cola guardada y las ignoradas, y empieza a buscar actualizaciones (ahora y cada X horas).
    /// Si quedaron actualizaciones pendientes de la vez anterior, la cola empieza en pausa: no se instala nada sin que el usuario lo vea.
    /// </summary>
    public async Task StartAsync(Func<IReadOnlyList<InstalledApp>> apps)
    {
        _apps = apps;
        try
        {
            await _queue.LoadAsync();
            if (_queue.Items.Any(item => item.State == UpdateQueueState.Pending))
            {
                _queue.Pause();
            }

            RefreshQueue();
            await LoadIgnoredAsync();
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Sin cola ni ignoradas se puede seguir buscando actualizaciones: se avisa y se sigue
            StatusText = Loc.Format(Loc.StatusStartFailedFormat, exception.Message);
        }

        await StartSchedulerAsync();
    }

    private Task StartSchedulerAsync() => _scheduler.StartAsync(
        TimeSpan.FromHours(SelectedIntervalHours),
        cancellationToken => Dispatcher.UIThread.InvokeAsync(() => CheckAsync(notify: true, cancellationToken)));

    public Task CheckNowAsync() => CheckAsync(notify: false, CancellationToken.None);

    private bool CanCheckNow() => !IsChecking;

    [RelayCommand(CanExecute = nameof(CanCheckNow))]
    private Task CheckNow() => CheckNowAsync();

    /// <summary>Pide confirmación (con las notas de versión) y añade la actualización a la cola.</summary>
    public async Task RequestUpdateAsync(PackageUpdate update)
    {
        var confirmed = await _dialogs.ConfirmAsync(
            Loc.ConfirmUpdateTitle,
            Loc.Format(Loc.ConfirmUpdateMessageFormat, update.Name, update.InstalledVersion ?? Loc.Unknown, update.AvailableVersion),
            Loc.Update,
            Loc.Cancel,
            ReleaseNotesText(update));
        if (confirmed)
        {
            await EnqueueAsync([update]);
        }
    }

    private bool CanUpdateAll() => Available.Count > 0;

    /// <summary>
    /// «Actualizar todo»: todas menos las que conviene mirar antes (cambio de versión principal o de rama de un
    /// entorno de programación, ver <see cref="UpdateCaution"/>). Esas se instalan una a una o marcándolas.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanUpdateAll))]
    private Task UpdateAllAsync()
    {
        var safe = UpdateCaution.Safe(Available);
        return UpdateManyAsync(safe, Available.Count - safe.Count);
    }

    /// <summary>Actualiza varias a la vez (todas o las marcadas), con una sola confirmación y un punto de restauración.</summary>
    public async Task UpdateManyAsync(IReadOnlyList<PackageUpdate> updates, int skippedForCaution = 0)
    {
        if (updates.Count == 0)
        {
            StatusText = Loc.Format(Loc.UpdateAllOnlyCautionFormat, skippedForCaution);
            return;
        }

        var names = string.Join("\n", updates.Take(MaxNamesInMessages).Select(update => $"• {update.Name} → {update.AvailableVersion}"));
        if (updates.Count > MaxNamesInMessages)
        {
            names += "\n…";
        }

        var message = Loc.Format(Loc.ConfirmUpdateAllMessageFormat, updates.Count, names);
        if (skippedForCaution > 0)
        {
            message += "\n\n" + Loc.Format(Loc.UpdateAllSkippedFormat, skippedForCaution);
        }

        var confirmed = await _dialogs.ConfirmAsync(
            Loc.ConfirmUpdateTitle,
            message,
            Loc.Update,
            Loc.Cancel);
        if (confirmed)
        {
            if (updates.Count >= RestorePointGuard.MinimumBatchSize)
            {
                StatusText = Loc.CreatingRestorePoint;
                if (await _restorePoints.BeforeBatchAsync(Loc.Format(Loc.RestorePointUpdateFormat, updates.Count)) is { Created: false } restorePoint)
                {
                    StatusText = restorePoint.Cancelled ? Loc.RestorePointCancelled : Loc.Format(Loc.RestorePointFailedFormat, restorePoint.Error ?? "?");
                }
            }

            await EnqueueAsync(updates);
        }
    }

    /// <summary>Salta la versión nueva de un paquete: se volverá a ofrecer cuando salga otra.</summary>
    public async Task SkipVersionAsync(PackageUpdate update)
    {
        var confirmed = await _dialogs.ConfirmAsync(
            Loc.ConfirmSkipTitle,
            Loc.Format(Loc.ConfirmSkipMessageFormat, update.Name, update.AvailableVersion),
            Loc.SkipVersion,
            Loc.Cancel);
        if (confirmed)
        {
            await IgnoreAsync(new UpdateRule(update.PackageId, update.Name, UpdateRuleKind.SkipVersion, update.AvailableVersion));
        }
    }

    /// <summary>No volver a ofrecer actualizaciones de un paquete (hasta que se quite la regla).</summary>
    public async Task NeverUpdateAsync(PackageUpdate update)
    {
        var confirmed = await _dialogs.ConfirmAsync(
            Loc.ConfirmNeverTitle,
            Loc.Format(Loc.ConfirmNeverMessageFormat, update.Name),
            Loc.NeverUpdate,
            Loc.Cancel);
        if (confirmed)
        {
            await IgnoreAsync(new UpdateRule(update.PackageId, update.Name, UpdateRuleKind.NeverUpdate));
        }
    }

    public async Task StopIgnoringAsync(string packageId)
    {
        await _rules.RemoveAsync(packageId);
        await LoadIgnoredAsync();
        await CheckNowAsync(); // Puede que vuelva a haber actualización
    }

    [RelayCommand]
    private void InstallWinGet() => _links.Open(UpdateCheckService.AppInstallerStoreUri);

    // Pausar solo si queda algo por hacer; reanudar siempre que esté en pausa
    private bool CanTogglePause() => IsPaused || HasPendingItems;

    [RelayCommand(CanExecute = nameof(CanTogglePause))]
    private Task TogglePauseAsync()
    {
        if (!IsPaused)
        {
            _queue.Pause();
            return Task.CompletedTask;
        }

        return RunQueueAsync(_queue.ResumeAsync);
    }

    private bool CanCancelCurrent() => IsUpdating;

    [RelayCommand(CanExecute = nameof(CanCancelCurrent))]
    private void CancelCurrent() => _queue.CancelCurrent();

    [RelayCommand]
    private Task ClearFinishedAsync() => _queue.ClearFinishedAsync();

    public Task MoveAsync(Guid id, int offset) => _queue.MoveAsync(id, offset);

    public Task RemoveAsync(Guid id) => _queue.RemoveAsync(id);

    public async Task RetryAsync(Guid id)
    {
        await _queue.RetryAsync(id);
        if (!IsPaused)
        {
            await RunQueueAsync(_queue.StartAsync);
        }
    }

    private async Task CheckAsync(bool notify, CancellationToken cancellationToken)
    {
        if (!await _checking.WaitAsync(0, cancellationToken))
        {
            return; // Ya se está buscando
        }

        try
        {
            IsChecking = true;
            StatusDetail = null;
            StatusText = Loc.StatusCheckingUpdates;

            var result = await _checker.CheckAsync(_apps(), cancellationToken);
            IsWinGetMissing = result.Status == WinGetReadStatus.NotInstalled;
            Available = result.Updates;
            _safePointLinks.SetLinks(result.Links ?? []); // Para poder volver a instalar las apps desde sus puntos seguros
            _packagesRead = result.PackagesRead;
            StatusText = result.Status switch
            {
                WinGetReadStatus.Ok => Loc.Format(Loc.StatusUpdatesFormat, result.Updates.Count, result.PackagesRead),
                WinGetReadStatus.NotInstalled => Loc.StatusWinGetMissing,
                _ => Loc.StatusWinGetFailedShort,
            };
            if (result.Status is not (WinGetReadStatus.Ok or WinGetReadStatus.NotInstalled))
            {
                StatusDetail = result.ErrorMessage ?? "?";
                CrashLog.WriteMessage("Buscar actualizaciones con WinGet", StatusDetail);
            }
            UpdatesChanged?.Invoke(this, EventArgs.Empty);

            // Solo se avisa de lo nuevo, y solo si el usuario no está mirando la ventana
            var fresh = _alreadyNotified.TakeNew(result.Updates);
            if (notify && fresh.Count > 0 && !IsWindowActive)
            {
                _notifier.Show(
                    Loc.NotifyUpdatesTitle,
                    Loc.Format(Loc.NotifyUpdatesMessageFormat, fresh.Count, string.Join(", ", fresh.Take(5).Select(update => update.Name))));
            }
        }
        catch (OperationCanceledException)
        {
            // Se cierra la app
        }
        catch (Exception exception)
        {
            StatusText = Loc.StatusWinGetFailedShort; // Nunca un fallo silencioso
            StatusDetail = exception.Message;
            CrashLog.WriteMessage("Buscar actualizaciones con WinGet", exception.ToString());
        }
        finally
        {
            IsChecking = false;
            _checking.Release();
        }
    }

    private async Task EnqueueAsync(IReadOnlyList<PackageUpdate> updates)
    {
        var added = new List<string>();
        foreach (var update in updates)
        {
            if (await _queue.EnqueueAsync(update))
            {
                added.Add(update.Name);
            }
            else if (updates.Count == 1)
            {
                StatusText = Loc.Format(Loc.QueueAlreadyFormat, update.Name);
            }
        }

        if (added.Count == 1)
        {
            StatusText = Loc.Format(Loc.QueueAddedFormat, added[0]);
        }

        if (added.Count > 0 && !IsPaused)
        {
            await RunQueueAsync(_queue.StartAsync);
        }
    }

    // Procesa la cola y, al terminar, avisa y pide volver a leer las apps
    private async Task RunQueueAsync(Func<Task> start)
    {
        if (_queue.IsRunning)
        {
            await start(); // Ya estaba en marcha: lo nuevo lo coge el mismo recorrido
            return;
        }

        var pending = _queue.Items.Where(item => item.State == UpdateQueueState.Pending).Select(item => item.Id).ToHashSet();
        await start();

        var done = _queue.Items.Where(item => pending.Contains(item.Id) && item.IsFinished).ToList();
        if (done.Count == 0)
        {
            return;
        }

        if (!IsWindowActive)
        {
            var ok = done.Count(item => item.State is UpdateQueueState.Completed or UpdateQueueState.RebootRequired);
            _notifier.Show(Loc.NotifyQueueTitle, Loc.Format(Loc.NotifyQueueMessageFormat, ok, done.Count - ok));
        }

        QueueRunFinished?.Invoke(this, EventArgs.Empty);
    }

    private async Task IgnoreAsync(UpdateRule rule)
    {
        await _rules.SaveAsync(rule);
        await LoadIgnoredAsync();

        // No hace falta preguntar otra vez a WinGet: basta con quitarla de la lista
        Available = Available.Where(update => !string.Equals(update.PackageId, rule.PackageId, StringComparison.OrdinalIgnoreCase)).ToList();
        StatusText = Loc.Format(Loc.StatusUpdatesFormat, Available.Count, _packagesRead);
        UpdatesChanged?.Invoke(this, EventArgs.Empty);
    }

    private async Task LoadIgnoredAsync()
    {
        var rules = await _rules.LoadAsync();
        Ignored = rules.Select(rule => new IgnoredRuleViewModel(rule, Loc, this)).ToList();
    }

    private void RefreshQueue()
    {
        var items = _queue.Items;
        QueueItems = items.Select(item => new QueueItemViewModel(item, Loc, this)).ToList();
        IsPaused = _queue.IsPaused;
        IsUpdating = items.Any(item => item.State == UpdateQueueState.Running);
        CurrentName = items.FirstOrDefault(item => item.State == UpdateQueueState.Running)?.Name ?? string.Empty;
        HasPendingItems = items.Any(item => item.State is UpdateQueueState.Pending or UpdateQueueState.Running);
        if (!IsUpdating)
        {
            ProgressText = string.Empty;
            ProgressValue = 0;
            IsProgressIndeterminate = false;
        }
    }

    private void ShowProgress(UpdateProgress progress)
    {
        ProgressText = progress.Stage switch
        {
            UpdateStage.Downloading => Loc.StageDownloading,
            UpdateStage.Installing => Loc.StageInstalling,
            UpdateStage.Finishing => Loc.StageFinishing,
            _ => Loc.StageWaiting,
        };
        IsProgressIndeterminate = progress.Fraction is null;
        ProgressValue = (progress.Fraction ?? 0) * 100;
        ProgressReported?.Invoke(this, progress);
    }

    private string ReleaseNotesText(PackageUpdate update)
    {
        var text = $"{Loc.ReleaseNotesLabel}\n\n{update.ReleaseNotes ?? Loc.NoReleaseNotes}";
        return update.ReleaseNotesUrl is { } url && LinkPolicy.IsSafe(url)
            ? text + "\n\n" + Loc.Format(Loc.ReleaseNotesLinkFormat, url)
            : text;
    }

    /// <summary>Al cambiar de idioma, los textos que no salen directamente de Loc.</summary>
    public void RefreshTexts()
    {
        OnPropertyChanged(nameof(PauseText));
        RefreshQueue();
        _ = LoadIgnoredAsync();
    }
}
