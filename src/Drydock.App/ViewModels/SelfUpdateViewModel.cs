using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Drydock.App.Localization;
using Drydock.App.Services;
using Drydock.Core.SelfUpdate;
using Drydock.Core.Settings;

namespace Drydock.App.ViewModels;

/// <summary>
/// Las actualizaciones del propio Drydock: busca al arrancar y cada 12 horas. Con «actualizar automáticamente»
/// (o si la versión es obligatoria) la descarga sola y la instala al cerrar; si no, avisa y el usuario elige.
/// Las reglas están en Core (<see cref="SelfUpdateRules"/>); la descarga la hace Velopack.
/// </summary>
public sealed partial class SelfUpdateViewModel : ViewModelBase, IDisposable
{
    private static readonly TimeSpan FirstCheckDelay = TimeSpan.FromSeconds(8);
    private static readonly TimeSpan CheckInterval = TimeSpan.FromHours(12);

    private readonly ISelfUpdater _updater;
    private readonly ISettingsStore _settings;
    private readonly DispatcherTimer _timer = new() { Interval = CheckInterval };
    private readonly bool _initialized;
    private SelfUpdateInfo? _found;
    private bool _downloaded;

    public SelfUpdateViewModel(ISelfUpdater updater, ISettingsStore settings, Localizer localizer)
    {
        _updater = updater;
        _settings = settings;
        Loc = localizer;
        AutoUpdate = settings.Load().AutoUpdateDrydock;
        _timer.Tick += async (_, _) => await CheckAsync();
        _initialized = true;
        RefreshTexts();
    }

    public Localizer Loc { get; }

    /// <summary>Se puede actualizar (es la versión instalada o la portable, no la de Rider).</summary>
    public bool IsInstalled => _updater.IsInstalled;

    public string VersionText => _updater.CurrentVersion is { } version
        ? Loc.Format(Loc.SelfUpdateVersionFormat, version)
        : Loc.SelfUpdateDevVersion;

    [ObservableProperty]
    public partial bool AutoUpdate { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CheckNowCommand))]
    [NotifyCanExecuteChangedFor(nameof(InstallNowCommand))]
    public partial bool IsWorking { get; set; }

    /// <summary>Cómo va: buscando, al día, descargando…</summary>
    [ObservableProperty]
    public partial string StatusText { get; set; } = string.Empty;

    /// <summary>Hay una versión nueva y el usuario tiene que decidir (sale el aviso con «Actualizar y reiniciar»).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNotice))]
    public partial bool IsWaitingForUser { get; set; }

    /// <summary>La versión nueva ya está descargada: se instalará al cerrar (o con «Reiniciar ahora»).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNotice))]
    public partial bool IsReadyOnExit { get; set; }

    public bool HasNotice => IsWaitingForUser || IsReadyOnExit;

    /// <summary>El texto del aviso del panel de la izquierda.</summary>
    [ObservableProperty]
    public partial string NoticeText { get; set; } = string.Empty;

    partial void OnAutoUpdateChanged(bool value)
    {
        if (!_initialized)
        {
            return;
        }

        try
        {
            _settings.Save(_settings.Load() with { AutoUpdateDrydock = value });
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // No poder guardarlo no es grave: vale para esta sesión
        }

        // Si había una versión esperando y ahora es automático, se descarga ya
        if (value && IsWaitingForUser && _found is { } update)
        {
            _ = DownloadInBackgroundAsync(update);
        }
    }

    /// <summary>Primera búsqueda un poco después de arrancar (para no competir con la carga de la lista).</summary>
    public async Task StartAsync()
    {
        if (!IsInstalled)
        {
            return;
        }

        await Task.Delay(FirstCheckDelay);
        await CheckAsync();
        _timer.Start();
    }

    /// <summary>Al cerrar Drydock: si hay una versión descargada, se instala ahora (sin volver a abrirlo).</summary>
    public void ApplyPendingOnExit()
    {
        if (!_downloaded)
        {
            return;
        }

        try
        {
            _updater.ApplyOnExit();
        }
        catch (Exception exception) when (exception is InvalidOperationException or IOException)
        {
            // Se instalará la próxima vez
        }
    }

    public void Dispose() => _timer.Stop();

    private bool CanCheckNow() => IsInstalled && !IsWorking;

    [RelayCommand(CanExecute = nameof(CanCheckNow))]
    private Task CheckNowAsync() => CheckAsync();

    private bool CanInstallNow() => !IsWorking && _found is not null;

    /// <summary>«Actualizar y reiniciar» / «Reiniciar ahora»: descarga si hace falta, instala y vuelve a abrir Drydock.</summary>
    [RelayCommand(CanExecute = nameof(CanInstallNow))]
    private async Task InstallNowAsync()
    {
        if (_found is not { } update)
        {
            return;
        }

        if (!_downloaded && !await DownloadAsync(update))
        {
            return;
        }

        try
        {
            _updater.ApplyAndRestart();
        }
        catch (Exception exception) when (exception is InvalidOperationException or IOException)
        {
            StatusText = Loc.Format(Loc.SelfUpdateFailedFormat, exception.Message);
        }
    }

    private async Task CheckAsync()
    {
        if (!IsInstalled || IsWorking || _downloaded)
        {
            return;
        }

        IsWorking = true;
        StatusText = Loc.SelfUpdateChecking;
        SelfUpdateInfo? update;
        try
        {
            update = await _updater.CheckAsync();
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            StatusText = Loc.Format(Loc.SelfUpdateFailedFormat, exception.Message); // Sin internet, GitHub caído…
            CrashLog.WriteMessage("Buscar versión nueva de Drydock", exception.ToString());
            return;
        }
        finally
        {
            IsWorking = false;
        }

        _found = update;
        InstallNowCommand.NotifyCanExecuteChanged();
        if (update is null)
        {
            StatusText = Loc.SelfUpdateUpToDate;
            return;
        }

        if (SelfUpdateRules.Decide(AutoUpdate, update) == SelfUpdateAction.InstallInBackground)
        {
            await DownloadInBackgroundAsync(update);
        }
        else
        {
            IsWaitingForUser = true;
            NoticeText = Loc.Format(Loc.SelfUpdateAvailableFormat, update.Version);
            StatusText = NoticeText;
        }
    }

    private async Task DownloadInBackgroundAsync(SelfUpdateInfo update)
    {
        if (await DownloadAsync(update))
        {
            IsWaitingForUser = false;
            IsReadyOnExit = true;
            NoticeText = Loc.Format(update.IsMandatory ? Loc.SelfUpdateMandatoryFormat : Loc.SelfUpdateReadyFormat, update.Version);
            StatusText = NoticeText;
        }
    }

    private async Task<bool> DownloadAsync(SelfUpdateInfo update)
    {
        IsWorking = true;
        try
        {
            var progress = new Progress<int>(percent => StatusText = Loc.Format(Loc.SelfUpdateDownloadingFormat, update.Version, percent));
            await _updater.DownloadAsync(progress);
            _downloaded = true;
            return true;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            StatusText = Loc.Format(Loc.SelfUpdateFailedFormat, exception.Message);
            CrashLog.WriteMessage("Descargar la versión nueva de Drydock", exception.ToString());
            return false;
        }
        finally
        {
            IsWorking = false;
        }
    }

    /// <summary>Al cambiar de idioma.</summary>
    public void RefreshTexts()
    {
        OnPropertyChanged(nameof(VersionText));
        if (!IsInstalled)
        {
            StatusText = Loc.SelfUpdateDevHelp;
        }
    }
}
