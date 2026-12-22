using Avalonia.Media;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using Drydock.App.Localization;
using Drydock.Core.Apps;
using Drydock.Core.LastUse;
using Drydock.Core.Text;
using Drydock.Core.Updates;

namespace Drydock.App.ViewModels;

/// <summary>Una app tal como se enseña en la lista y en el panel de detalles.</summary>
public sealed partial class AppItemViewModel(InstalledApp app, Localizer loc) : ObservableObject
{
    public InstalledApp App { get; } = app;

    public string Name => App.Name;

    // Colores para la inicial cuando la app no tiene icono (siempre el mismo para la misma app)
    private static readonly Color[] AvatarColors =
    [
        Color.Parse("#2563EB"), Color.Parse("#7C3AED"), Color.Parse("#DB2777"), Color.Parse("#DC2626"),
        Color.Parse("#EA580C"), Color.Parse("#CA8A04"), Color.Parse("#16A34A"), Color.Parse("#0891B2"),
    ];

    /// <summary>El icono de la app, cuando ya se ha leído.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasIcon))]
    public partial Bitmap? Icon { get; set; }

    public bool HasIcon => Icon is not null;

    /// <summary>Se ha intentado leer el icono (tenga o no).</summary>
    public bool IconRequested { get; set; }

    /// <summary>La primera letra del nombre, para cuando no hay icono.</summary>
    public string Initial => App.Name.Trim() is { Length: > 0 } name ? char.ToUpperInvariant(name[0]).ToString() : "?";

    public IBrush AvatarBrush => new SolidColorBrush(AvatarColors[(int)((uint)StableHash(App.Name) % (uint)AvatarColors.Length)]);

    /// <summary>Versión y editor en una línea, para la lista.</summary>
    public string Subtitle => App.Version is { Length: > 0 } version ? $"{Publisher} · {version}" : Publisher;

    private static int StableHash(string text)
    {
        var hash = 17;
        foreach (var character in text)
        {
            hash = unchecked((hash * 31) + character);
        }

        return hash;
    }

    public bool IsSystemComponent => App.IsSystemComponent;

    public string Publisher => App.Publisher ?? loc.Unknown;

    public string Version => App.Version ?? loc.Unknown;

    public string InstallDateText => App.InstallDate?.ToString("d", loc.Culture) ?? loc.Unknown;

    /// <summary>Último uso conocido (aproximado) y de qué fuente sale.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(LastUseText))]
    public partial LastUseInfo? LastUse { get; set; }

    public string LastUseText
    {
        get
        {
            if (LastUse is not { } use)
            {
                return loc.LastUseUnknown;
            }

            var days = (int)Math.Floor((DateTimeOffset.UtcNow - use.When).TotalDays);
            var when = days switch
            {
                <= 0 => loc.LastUseToday,
                1 => loc.LastUseYesterday,
                _ => loc.Format(loc.LastUseDaysFormat, days),
            };
            var source = use.Source switch
            {
                LastUseSource.Drydock => loc.LastUseSourceDrydock,
                LastUseSource.UserAssist => loc.LastUseSourceUserAssist,
                LastUseSource.Bam => loc.LastUseSourceBam,
                _ => loc.LastUseSourcePrefetch,
            };
            return loc.Format(loc.LastUseFormat, when, source);
        }
    }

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
        OnPropertyChanged(nameof(Subtitle));
        OnPropertyChanged(nameof(Version));
        OnPropertyChanged(nameof(InstallDateText));
        OnPropertyChanged(nameof(LastUseText));
        OnPropertyChanged(nameof(Location));
        OnPropertyChanged(nameof(SourceText));
        OnPropertyChanged(nameof(ScopeText));
        OnPropertyChanged(nameof(SizeText));
        OnPropertyChanged(nameof(UpdateText));
        OnPropertyChanged(nameof(UpdateBadge));
    }
}
