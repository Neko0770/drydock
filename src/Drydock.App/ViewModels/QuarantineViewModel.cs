using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Drydock.App.Localization;
using Drydock.App.Services;
using Drydock.Core.Apps;
using Drydock.Core.Leftovers;
using Drydock.Core.Quarantine;
using Drydock.Core.SafePoints;
using Drydock.Core.Settings;

namespace Drydock.App.ViewModels;

/// <summary>Una opción de «Guardar la cuarentena»; <c>null</c> días = siempre.</summary>
public sealed class RetentionChoice(int? days, Func<string> label) : Choice(label)
{
    public int? Days { get; } = days;
}

/// <summary>Una entrada de la cuarentena en Ajustes, con Restaurar y Borrar ya.</summary>
public sealed partial class QuarantineEntryViewModel(QuarantineEntry entry, Localizer loc, QuarantineViewModel owner) : ViewModelBase
{
    public Localizer Loc => loc;

    public string AppName => entry.AppName;

    public string Details => loc.Format(loc.QuarantineEntryFormat, entry.Items.Count, entry.CreatedAt.ToLocalTime().ToString("g", loc.Culture));

    [RelayCommand]
    private Task RestoreAsync() => owner.RestoreAsync(entry);

    [RelayCommand]
    private Task DeleteAsync() => owner.DeleteAsync(entry);
}

/// <summary>
/// Residuos y cuarentena en la interfaz: buscar residuos tras desinstalar, enseñarlos, moverlos (o simular),
/// la lista de la cuarentena en Ajustes, cuánto se guarda y borrar lo caducado al arrancar.
/// Las reglas están en Core (<see cref="LeftoverScanner"/>, <see cref="QuarantineService"/>).
/// </summary>
public sealed partial class QuarantineViewModel : ViewModelBase
{
    private readonly ILeftoverCandidateSource _candidates;
    private readonly QuarantineService _quarantine;
    private readonly ISettingsStore _settings;
    private readonly IDialogService _dialogs;
    private readonly bool _initialized;

    public QuarantineViewModel(ILeftoverCandidateSource candidates, QuarantineService quarantine, ISettingsStore settings, IDialogService dialogs, Localizer localizer)
    {
        _candidates = candidates;
        _quarantine = quarantine;
        _settings = settings;
        _dialogs = dialogs;
        Loc = localizer;

        RetentionChoices = QuarantineRules.RetentionOptions
            .Select(days => new RetentionChoice(days, () => days switch
            {
                null => Loc.RetentionForever,
                1 => Loc.RetentionOneDay,
                _ => Loc.Format(Loc.RetentionDaysFormat, days),
            }))
            .ToList();

        var saved = settings.Load();
        SelectedRetention = RetentionChoices.FirstOrDefault(choice => choice.Days == saved.QuarantineRetentionDays)
            ?? RetentionChoices.First(choice => choice.Days == QuarantineRules.DefaultRetentionDays);
        SimulationMode = saved.SimulationMode;
        _initialized = true;
    }

    /// <summary>Mensajes para la barra de estado.</summary>
    public event EventHandler<string>? StatusChanged;

    public Localizer Loc { get; }

    public IReadOnlyList<RetentionChoice> RetentionChoices { get; }

    [ObservableProperty]
    public partial RetentionChoice SelectedRetention { get; set; }

    [ObservableProperty]
    public partial bool SimulationMode { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasEntries))]
    public partial IReadOnlyList<QuarantineEntryViewModel> Entries { get; set; } = [];

    public bool HasEntries => Entries.Count > 0;

    partial void OnSelectedRetentionChanged(RetentionChoice value) => Save(settings => settings with { QuarantineRetentionDays = value.Days });

    partial void OnSimulationModeChanged(bool value) => Save(settings => settings with { SimulationMode = value });

    /// <summary>Al arrancar: borra lo que ha caducado y carga la lista.</summary>
    public async Task StartAsync()
    {
        try
        {
            await _quarantine.PurgeExpiredAsync(SelectedRetention.Days);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            StatusChanged?.Invoke(this, Loc.Format(Loc.QuarantineLoadFailedFormat, exception.Message));
        }

        await LoadAsync();
    }

    /// <summary>
    /// Después de desinstalar: busca los residuos de cada app (solo si ya no aparece como instalada),
    /// los enseña y mueve a la cuarentena lo que el usuario marque.
    /// </summary>
    public async Task CleanUpAsync(IReadOnlyList<InstalledApp> uninstalled, IReadOnlyList<InstalledApp> stillInstalled)
    {
        foreach (var app in uninstalled)
        {
            if (stillInstalled.Any(other => other.Id == app.Id))
            {
                StatusChanged?.Invoke(this, Loc.Format(Loc.StillInstalledFormat, app.Name));
                continue; // Puede que el desinstalador no haya terminado: no se toca nada
            }

            StatusChanged?.Invoke(this, Loc.ScanningLeftovers);
            var candidates = await _candidates.ReadAsync(app);
            var leftovers = LeftoverScanner.Scan(app, candidates, stillInstalled, _candidates.Folders);
            if (leftovers.Count == 0)
            {
                StatusChanged?.Invoke(this, Loc.Format(Loc.LeftoversNoneFormat, app.Name));
                continue;
            }

            var choice = new LeftoversViewModel(app.Name, leftovers, _candidates.Folders, Loc, SimulationMode);
            var selected = await _dialogs.ChooseLeftoversAsync(choice);
            if (selected is not { Count: > 0 })
            {
                continue;
            }

            var outcome = await _quarantine.QuarantineAsync(app.Name, selected, SimulationMode);
            StatusChanged?.Invoke(this, Describe(outcome, Loc.QuarantineDoneFormat, Loc.QuarantineFailedFormat));
        }

        await LoadAsync();
    }

    /// <summary>Lo de la cuarentena que viene de una desinstalación (para sacarlo al deshacerla).</summary>
    public async Task<IReadOnlyList<QuarantineEntry>> FindForUndoAsync(HistoryEntry uninstall)
    {
        try
        {
            return UndoRules.QuarantineFor(uninstall, await _quarantine.LoadAsync());
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            return [];
        }
    }

    /// <summary>Saca de la cuarentena varias entradas de una vez (al deshacer una desinstalación).</summary>
    public async Task RestoreForUndoAsync(IReadOnlyList<QuarantineEntry> entries)
    {
        foreach (var entry in entries)
        {
            var outcome = await _quarantine.RestoreAsync(entry.Id);
            StatusChanged?.Invoke(this, Describe(outcome, Loc.RestoreDoneFormat, Loc.RestoreFailedFormat));
        }

        await LoadAsync();
    }

    public async Task RestoreAsync(QuarantineEntry entry)
    {
        var outcome = await _quarantine.RestoreAsync(entry.Id);
        StatusChanged?.Invoke(this, Describe(outcome, Loc.RestoreDoneFormat, Loc.RestoreFailedFormat));
        await LoadAsync();
    }

    public async Task DeleteAsync(QuarantineEntry entry)
    {
        var confirmed = await _dialogs.ConfirmAsync(
            Loc.ConfirmDeleteQuarantineTitle,
            Loc.Format(Loc.ConfirmDeleteQuarantineMessageFormat, entry.AppName),
            Loc.DeleteNow,
            Loc.Cancel);
        if (!confirmed)
        {
            return;
        }

        var outcome = await _quarantine.PurgeAsync(entry.Id);
        StatusChanged?.Invoke(this, Describe(outcome, Loc.DeleteDoneFormat, Loc.QuarantineFailedFormat));
        await LoadAsync();
    }

    /// <summary>Al cambiar de idioma.</summary>
    public void RefreshTexts()
    {
        foreach (var choice in RetentionChoices)
        {
            choice.RefreshText();
        }

        _ = LoadAsync();
    }

    private async Task LoadAsync()
    {
        try
        {
            var entries = await _quarantine.LoadAsync();
            Entries = entries.OrderByDescending(entry => entry.CreatedAt).Select(entry => new QuarantineEntryViewModel(entry, Loc, this)).ToList();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            StatusChanged?.Invoke(this, Loc.Format(Loc.QuarantineLoadFailedFormat, exception.Message));
        }
    }

    private string Describe(QuarantineOutcome outcome, string doneFormat, string failedFormat)
    {
        if (outcome.Simulated)
        {
            return Loc.Format(Loc.SimulationDoneFormat, outcome.Succeeded, outcome.NeedingAdmin);
        }

        var text = Loc.Format(doneFormat, outcome.Succeeded);
        if (outcome.AdminCancelled)
        {
            text += " " + Loc.QuarantineAdminCancelled;
        }
        else if (outcome.Failed.Count > 0)
        {
            text += " " + Loc.Format(failedFormat, outcome.Failed.Count, outcome.Failed[0].Error ?? "?");
        }

        return text;
    }

    private void Save(Func<AppSettings, AppSettings> change)
    {
        if (!_initialized)
        {
            return;
        }

        try
        {
            _settings.Save(change(_settings.Load()));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // Se aplica igual; solo que no se recordará
        }
    }
}
