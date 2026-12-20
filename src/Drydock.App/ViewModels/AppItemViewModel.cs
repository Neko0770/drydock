using CommunityToolkit.Mvvm.ComponentModel;
using Drydock.App.Localization;
using Drydock.Core.Apps;
using Drydock.Core.Text;
using Drydock.Core.Updates;

namespace Drydock.App.ViewModels;

/// <summary>Una app tal como se enseña en la lista y en el panel de detalles.</summary>
public sealed partial class AppItemViewModel(InstalledApp app, Localizer loc) : ObservableObject
{
    public InstalledApp App { get; } = app;

    public string Name => App.Name;

    public bool IsSystemComponent => App.IsSystemComponent;

    public string Publisher => App.Publisher ?? loc.Unknown;

    public string Version => App.Version ?? loc.Unknown;

    public string InstallDateText => App.InstallDate?.ToString("d", loc.Culture) ?? loc.Unknown;

    public string Location => App.InstallLocation ?? loc.Unknown;

    public string SourceText => App.Source == AppSource.Msix ? loc.SourceMsix : loc.SourceRegistry;

    public string ScopeText => App.Scope == InstallScope.Machine ? loc.ScopeMachine : loc.ScopeUser;

    /// <summary>Tamaño real de la carpeta, cuando ya se ha calculado.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SizeBytes))]
    [NotifyPropertyChangedFor(nameof(SizeText))]
    public partial long? RealSizeBytes { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SizeText))]
    public partial bool IsCalculatingSize { get; set; }

    /// <summary>El tamaño real si ya se sabe; si no, el que declara la app.</summary>
    public long? SizeBytes => RealSizeBytes ?? App.EstimatedSizeBytes;

    public string SizeText => SizeBytes switch
    {
        { } bytes => ByteSizeFormatter.Format(bytes, loc.Culture),
        null when IsCalculatingSize => loc.Calculating,
        null => loc.Unknown,
    };

    /// <summary>Marcada para desinstalar en lote.</summary>
    [ObservableProperty]
    public partial bool IsChecked { get; set; }

    /// <summary>La actualización disponible para esta app, si WinGet tiene una.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasUpdate))]
    [NotifyPropertyChangedFor(nameof(UpdateText))]
    [NotifyPropertyChangedFor(nameof(UpdateBadge))]
    public partial PackageUpdate? Update { get; set; }

    public bool HasUpdate => Update is not null;

    /// <summary>La versión nueva, avisando si no se sabe la instalada.</summary>
    public string UpdateText => Update is not { } update
        ? string.Empty
        : update.IsInstalledVersionUnknown ? loc.Format(loc.UnknownVersionUpdateFormat, update.AvailableVersion) : update.AvailableVersion;

    /// <summary>Texto corto para la lista.</summary>
    public string UpdateBadge => Update is null ? string.Empty : loc.Format(loc.UpdateBadgeFormat, Update.AvailableVersion);

    /// <summary>Vuelve a leer los textos traducidos (al cambiar de idioma).</summary>
    public void RefreshTexts()
    {
        OnPropertyChanged(nameof(Publisher));
        OnPropertyChanged(nameof(Version));
        OnPropertyChanged(nameof(InstallDateText));
        OnPropertyChanged(nameof(Location));
        OnPropertyChanged(nameof(SourceText));
        OnPropertyChanged(nameof(ScopeText));
        OnPropertyChanged(nameof(SizeText));
        OnPropertyChanged(nameof(UpdateText));
        OnPropertyChanged(nameof(UpdateBadge));
    }
}
