using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Drydock.App.Localization;
using Drydock.App.Services;
using Drydock.Core.PackageList;
using Drydock.Core.SafePoints;
using Drydock.Core.Settings;
using Drydock.Core.Startup;
using Drydock.Core.Updates;

namespace Drydock.App.ViewModels;

/// <summary>Un programa que arranca con Windows, con su interruptor.</summary>
public sealed partial class StartupItemViewModel : ViewModelBase
{
    private readonly ExtrasViewModel _owner;
    private bool _quiet = true;

    public StartupItemViewModel(StartupEntry entry, Localizer loc, ExtrasViewModel owner)
    {
        Entry = entry;
        Loc = loc;
        _owner = owner;
        IsEnabled = entry.Enabled;
        _quiet = false;
    }

    public StartupEntry Entry { get; }

    public Localizer Loc { get; }

    public string Name => Entry.Name;

    public string Details => Loc.Format(Loc.StartupDetailsFormat, LocationText, Entry.Command ?? string.Empty);

    [ObservableProperty]
    public partial bool IsEnabled { get; set; }

    private string LocationText => Entry.Location switch
    {
        StartupLocation.UserRun => Loc.StartupUserRun,
        StartupLocation.MachineRun or StartupLocation.MachineRun32 => Loc.StartupMachineRun,
        StartupLocation.UserFolder => Loc.StartupUserFolder,
        _ => Loc.StartupCommonFolder,
    };

    /// <summary>Si el cambio no se pudo hacer, el interruptor vuelve a como estaba sin volver a pedirlo.</summary>
    public void Revert(bool value)
    {
        _quiet = true;
        IsEnabled = value;
        _quiet = false;
    }

    partial void OnIsEnabledChanged(bool value)
    {
        if (!_quiet)
        {
            _ = _owner.SetEnabledAsync(this, value);
        }
    }
}

/// <summary>
/// Los extras de la F5 en Ajustes: último uso preciso, inicio de Windows (solo activar y desactivar) y exportar o importar la lista de apps.
/// Las reglas están en Core (<see cref="StartupRules"/>, <see cref="PackageListFile"/>).
/// </summary>
public sealed partial class ExtrasViewModel : ViewModelBase
{
    private readonly IStartupManager _startup;
    private readonly IPackageInstaller _installer;
    private readonly SafePointLinks _links;
    private readonly ISettingsStore _settings;
    private readonly IDialogService _dialogs;
    private readonly TimeProvider _time;
    private readonly bool _initialized;

    public ExtrasViewModel(IStartupManager startup, IPackageInstaller installer, SafePointLinks links, ISettingsStore settings, IDialogService dialogs, Localizer localizer, TimeProvider time)
    {
        _startup = startup;
        _installer = installer;
        _links = links;
        _settings = settings;
        _dialogs = dialogs;
        _time = time;
        Loc = localizer;
        PreciseLastUse = settings.Load().PreciseLastUse;
        _initialized = true;
    }

    /// <summary>Mensajes para la barra de estado.</summary>
    public event EventHandler<string>? StatusChanged;

    /// <summary>Ha cambiado el ajuste del último uso preciso: hay que volver a leerlo.</summary>
    public event EventHandler? PreciseLastUseChanged;

    /// <summary>Se han instalado apps de una lista: la lista de apps ha cambiado.</summary>
    public event EventHandler? Imported;

    public Localizer Loc { get; }

    [ObservableProperty]
    public partial bool PreciseLastUse { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasStartupItems))]
    public partial IReadOnlyList<StartupItemViewModel> StartupItems { get; set; } = [];

    public bool HasStartupItems => StartupItems.Count > 0;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ExportCommand), nameof(ImportCommand))]
    public partial bool IsBusy { get; set; }

    partial void OnPreciseLastUseChanged(bool value)
    {
        if (!_initialized)
        {
            return;
        }

        try
        {
            _settings.Save(_settings.Load() with { PreciseLastUse = value });
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // Se aplica igual; solo que no se recordará
        }

        PreciseLastUseChanged?.Invoke(this, EventArgs.Empty);
    }

    public Task StartAsync() => LoadStartupAsync();

    public void RefreshTexts() => _ = LoadStartupAsync();

    public async Task SetEnabledAsync(StartupItemViewModel item, bool enable)
    {
        var result = await _startup.SetEnabledAsync(item.Entry, enable);
        if (result.Succeeded)
        {
            StatusChanged?.Invoke(this, Loc.Format(enable ? Loc.StartupEnabledFormat : Loc.StartupDisabledFormat, item.Name));
            return;
        }

        item.Revert(!enable);
        StatusChanged?.Invoke(this, result.Cancelled ? Loc.StartupAdminCancelled : Loc.Format(Loc.StartupFailedFormat, item.Name, result.Error ?? "?"));
    }

    private bool CanUseList() => !IsBusy;

    [RelayCommand(CanExecute = nameof(CanUseList))]
    private async Task ExportAsync()
    {
        var packages = PackageListFile.FromLinks(_links.All, includeVersions: false);
        if (packages.Count == 0)
        {
            StatusChanged?.Invoke(this, Loc.ExportNothing);
            return;
        }

        if (await _dialogs.PickSaveFileAsync(Loc.ExportTitle, "drydock-apps.json") is not { } path)
        {
            return;
        }

        try
        {
            await File.WriteAllTextAsync(path, PackageListFile.Write(packages, _time.GetUtcNow()));
            StatusChanged?.Invoke(this, Loc.Format(Loc.ExportDoneFormat, packages.Count));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            StatusChanged?.Invoke(this, Loc.Format(Loc.ListFileFailedFormat, exception.Message));
        }
    }

    [RelayCommand(CanExecute = nameof(CanUseList))]
    private async Task ImportAsync()
    {
        if (await _dialogs.PickOpenFileAsync(Loc.ImportTitle) is not { } path)
        {
            return;
        }

        IReadOnlyList<ListedPackage> missing;
        try
        {
            missing = PackageListFile.Missing(PackageListFile.Read(await File.ReadAllTextAsync(path)), _links.All);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            StatusChanged?.Invoke(this, Loc.Format(Loc.ListFileFailedFormat, exception.Message));
            return;
        }

        if (missing.Count == 0)
        {
            StatusChanged?.Invoke(this, Loc.ImportNothing);
            return;
        }

        var names = string.Join("\n", missing.Take(20).Select(package => "• " + package.PackageId)) + (missing.Count > 20 ? "\n…" : string.Empty);
        if (!await _dialogs.ConfirmAsync(Loc.ImportTitle, Loc.Format(Loc.ConfirmImportFormat, missing.Count), Loc.ImportInstall, Loc.Cancel, names))
        {
            return;
        }

        IsBusy = true;
        var installed = 0;
        try
        {
            for (var index = 0; index < missing.Count; index++)
            {
                StatusChanged?.Invoke(this, Loc.Format(Loc.ImportingFormat, index + 1, missing.Count, missing[index].PackageId));
                var result = await _installer.InstallAsync(missing[index]);
                if (result.Outcome is UpdateOutcome.Completed or UpdateOutcome.RebootRequired)
                {
                    installed++;
                }
            }
        }
        finally
        {
            IsBusy = false;
        }

        StatusChanged?.Invoke(this, Loc.Format(Loc.ImportDoneFormat, installed, missing.Count));
        Imported?.Invoke(this, EventArgs.Empty);
    }

    private async Task LoadStartupAsync()
    {
        var entries = await _startup.ReadAsync();
        StartupItems = entries
            .OrderBy(entry => entry.Name, StringComparer.CurrentCultureIgnoreCase)
            .Select(entry => new StartupItemViewModel(entry, Loc, this))
            .ToList();
    }
}
