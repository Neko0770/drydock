using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Drydock.App.Localization;
using Drydock.App.Services;
using Drydock.Core.SafePoints;
using Drydock.Core.Settings;
using Drydock.Core.Text;

namespace Drydock.App.ViewModels;

/// <summary>Una línea del historial en Ajustes, con su botón «Deshacer» si se puede.</summary>
public sealed partial class HistoryEntryViewModel(HistoryEntry entry, bool canUndo, Localizer loc, HistoryViewModel owner) : ViewModelBase
{
    public Localizer Loc => loc;

    public string AppName => entry.AppName;

    public bool CanUndo => canUndo;

    public string Details
    {
        get
        {
            var when = entry.At.ToLocalTime().ToString("g", loc.Culture);
            var text = entry.Action switch
            {
                HistoryAction.Uninstall => loc.Format(loc.HistoryUninstallFormat, entry.FromVersion ?? "?", when),
                HistoryAction.Update => loc.Format(loc.HistoryUpdateFormat, entry.FromVersion ?? "?", entry.ToVersion ?? "?", when),
                _ => loc.Format(loc.HistoryUndoFormat, entry.ToVersion ?? "?", when),
            };

            text += entry.Outcome switch
            {
                HistoryOutcome.Failed => " · " + loc.HistoryFailed,
                HistoryOutcome.Cancelled => " · " + loc.HistoryCancelled,
                _ => string.Empty,
            };

            if (entry.Undone)
            {
                text += " · " + loc.HistoryUndone;
            }
            else if (entry.Action != HistoryAction.Undo && entry.Outcome is HistoryOutcome.Completed or HistoryOutcome.RebootRequired && entry.SafePoint is null)
            {
                text += " · " + loc.HistoryNoSafePoint;
            }

            return text;
        }
    }

    [RelayCommand]
    private Task UndoAsync() => owner.UndoAsync(entry);
}

/// <summary>
/// El historial de acciones en Ajustes: deshacer, el punto de restauración de Windows antes de los lotes
/// y lo que ocupan los puntos seguros. Las reglas están en Core (<see cref="UndoRules"/>, <see cref="SafePointService"/>).
/// </summary>
public sealed partial class HistoryViewModel : ViewModelBase
{
    private readonly SafePointService _safePoints;
    private readonly ISettingsStore _settings;
    private readonly IDialogService _dialogs;
    private readonly TimeProvider _time;
    private readonly bool _initialized;
    private long _totalBytes;

    public HistoryViewModel(SafePointService safePoints, ISettingsStore settings, IDialogService dialogs, Localizer localizer, TimeProvider time)
    {
        _safePoints = safePoints;
        _settings = settings;
        _dialogs = dialogs;
        _time = time;
        Loc = localizer;
        RestorePointBeforeBatches = settings.Load().CreateRestorePointBeforeBatches;
        _safePoints.HistoryChanged += (_, _) => Dispatcher.UIThread.Post(() => _ = LoadAsync());

        // Que se vea en qué se va el tiempo: primero el punto seguro y después la desinstalación
        _safePoints.Progress += (_, progress) => Dispatcher.UIThread.Post(() =>
        {
            if (progress.Stage == SafePointStage.Saving)
            {
                StatusChanged?.Invoke(this, Loc.Format(Loc.SavingSafePointFormat, progress.AppName));
            }
            else if (progress.Reason == SafePointReason.Uninstall)
            {
                StatusChanged?.Invoke(this, Loc.Format(Loc.UninstallingFormat, progress.AppName));
            }
        });
        _initialized = true;
    }

    /// <summary>Mensajes para la barra de estado.</summary>
    public event EventHandler<string>? StatusChanged;

    /// <summary>Se ha deshecho algo: la lista de apps ha cambiado.</summary>
    public event EventHandler? Undone;

    public Localizer Loc { get; }

    [ObservableProperty]
    public partial bool RestorePointBeforeBatches { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasEntries))]
    public partial IReadOnlyList<HistoryEntryViewModel> Entries { get; set; } = [];

    public bool HasEntries => Entries.Count > 0;

    public string SpaceText => Loc.Format(Loc.SafePointsSpaceFormat, ByteSizeFormatter.Format(_totalBytes, Loc.Culture));

    partial void OnRestorePointBeforeBatchesChanged(bool value)
    {
        if (!_initialized)
        {
            return;
        }

        try
        {
            _settings.Save(_settings.Load() with { CreateRestorePointBeforeBatches = value });
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // Se aplica igual; solo que no se recordará
        }
    }

    /// <summary>Al arrancar: borra los puntos seguros caducados (el mismo tiempo que la cuarentena) y carga el historial.</summary>
    public async Task StartAsync()
    {
        try
        {
            await _safePoints.PurgeExpiredAsync(Retention);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            StatusChanged?.Invoke(this, Loc.Format(Loc.HistoryLoadFailedFormat, exception.Message));
        }

        await LoadAsync();
    }

    public async Task UndoAsync(HistoryEntry entry)
    {
        if (entry.SafePoint is not { } point)
        {
            return;
        }

        var assessment = UndoRules.Assess(point);
        var level = assessment.Level == UndoLevel.Full ? Loc.UndoLevelFull : Loc.UndoLevelPartial;
        var limits = string.Join("\n", assessment.Limits.Select(limit => "• " + LimitText(limit)));
        var confirmed = await _dialogs.ConfirmAsync(
            Loc.ConfirmUndoTitle,
            Loc.Format(Loc.ConfirmUndoMessageFormat, entry.AppName, level),
            Loc.Undo,
            Loc.Cancel,
            limits.Length > 0 ? limits : null);
        if (!confirmed)
        {
            return;
        }

        StatusChanged?.Invoke(this, Loc.Format(Loc.UndoingFormat, entry.AppName));
        var result = await _safePoints.UndoAsync(entry.Id, Retention);
        StatusChanged?.Invoke(this, result.Outcome switch
        {
            HistoryOutcome.Failed when entry.Action == HistoryAction.Uninstall && result.Reinstall != ReinstallOutcome.Cancelled && result.Restored > 0
                => Loc.Format(Loc.UndoNotReinstalledFormat, entry.AppName),
            HistoryOutcome.Completed when result.Reinstall == ReinstallOutcome.CompletedLatest => Loc.Format(Loc.UndoLatestFormat, entry.AppName),
            HistoryOutcome.Completed when result.FailedRestores == 0 => Loc.Format(Loc.UndoDoneFormat, entry.AppName, result.Restored),
            HistoryOutcome.Completed => Loc.Format(Loc.UndoPartlyFormat, entry.AppName, result.Restored, result.FailedRestores),
            HistoryOutcome.RebootRequired => Loc.Format(Loc.UndoRebootFormat, entry.AppName),
            HistoryOutcome.Cancelled => Loc.Format(Loc.UndoCancelledFormat, entry.AppName),
            _ => Loc.Format(Loc.UndoFailedFormat, entry.AppName),
        });
        Undone?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Al cambiar de idioma.</summary>
    public void RefreshTexts()
    {
        OnPropertyChanged(nameof(SpaceText));
        _ = LoadAsync();
    }

    private int? Retention => _settings.Load().QuarantineRetentionDays;

    private string LimitText(UndoLimit limit) => limit switch
    {
        UndoLimit.UnknownVersion => Loc.UndoLimitUnknownVersion,
        UndoLimit.InstallerNotSaved => Loc.UndoLimitInstallerNotSaved,
        UndoLimit.CannotReinstall => Loc.UndoLimitCannotReinstall,
        UndoLimit.MsixNoOldVersions => Loc.UndoLimitMsix,
        UndoLimit.NoConfigurationSaved => Loc.UndoLimitNoConfiguration,
        _ => Loc.UndoLimitMachineConfiguration,
    };

    private async Task LoadAsync()
    {
        try
        {
            var entries = await _safePoints.LoadHistoryAsync();
            var now = _time.GetUtcNow();
            var retention = Retention;
            Entries = entries.Select(entry => new HistoryEntryViewModel(entry, UndoRules.CanUndo(entry, now, retention), Loc, this)).ToList();
            _totalBytes = await _safePoints.TotalBytesAsync();
            OnPropertyChanged(nameof(SpaceText));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            StatusChanged?.Invoke(this, Loc.Format(Loc.HistoryLoadFailedFormat, exception.Message));
        }
    }
}
