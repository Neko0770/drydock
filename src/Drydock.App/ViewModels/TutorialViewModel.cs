using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Drydock.App.Localization;
using Drydock.Core.Settings;

namespace Drydock.App.ViewModels;

/// <summary>Un paso del tutorial: qué parte de la ventana se resalta (por su <c>x:Name</c>) y qué se explica.</summary>
/// <param name="Target">El nombre del control que se resalta; <c>null</c> = ninguno (el cuadro sale en el centro).</param>
public sealed record TutorialStep(string? Target, Func<string> Title, Func<string> Text);

/// <summary>
/// El mini tutorial: resalta una parte de la ventana (el resto se desenfoca y oscurece) con un cuadro de texto,
/// «Siguiente» y una X para salir. Sale solo la primera vez y se puede volver a ver desde Ajustes.
/// Dónde se dibuja el resalte lo calcula la vista (<c>TutorialLayer</c>).
/// </summary>
public sealed partial class TutorialViewModel : ViewModelBase
{
    private readonly ISettingsStore _settings;
    private readonly IReadOnlyList<TutorialStep> _steps;

    public TutorialViewModel(Localizer localizer, ISettingsStore settings)
    {
        Loc = localizer;
        _settings = settings;
        _steps =
        [
            new(null, () => Loc.TutorialWelcomeTitle, () => Loc.TutorialWelcomeText),
            new("LibraryTabs", () => Loc.TutorialTabsTitle, () => Loc.TutorialTabsText),
            new("LibraryToolbar", () => Loc.TutorialToolbarTitle, () => Loc.TutorialToolbarText),
            new("LibraryContent", () => Loc.TutorialAppsTitle, () => Loc.TutorialAppsText),
            new("SideActions", () => Loc.TutorialActionsTitle, () => Loc.TutorialActionsText),
            new("SideActivity", () => Loc.TutorialActivityTitle, () => Loc.TutorialActivityText),
            new("BottomBarRoot", () => Loc.TutorialBottomTitle, () => Loc.TutorialBottomText),
            new("SettingsButton", () => Loc.TutorialSettingsTitle, () => Loc.TutorialSettingsText),
            new(null, () => Loc.TutorialDoneTitle, () => Loc.TutorialDoneText),
        ];
    }

    public Localizer Loc { get; }

    /// <summary>El tutorial va a empezar: la ventana se pone como hace falta (biblioteca a la vista, panel abierto).</summary>
    public event EventHandler? Starting;

    [ObservableProperty]
    public partial bool IsOpen { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Title))]
    [NotifyPropertyChangedFor(nameof(Text))]
    [NotifyPropertyChangedFor(nameof(Target))]
    [NotifyPropertyChangedFor(nameof(StepText))]
    [NotifyPropertyChangedFor(nameof(IsFirst))]
    [NotifyPropertyChangedFor(nameof(IsLast))]
    [NotifyPropertyChangedFor(nameof(NextText))]
    public partial int Index { get; set; }

    public string Title => _steps[Index].Title();

    public string Text => _steps[Index].Text();

    /// <summary>El control que se resalta en este paso.</summary>
    public string? Target => _steps[Index].Target;

    public string StepText => $"{Index + 1} / {_steps.Count}";

    public bool IsFirst => Index == 0;

    public bool IsLast => Index == _steps.Count - 1;

    public string NextText => IsLast ? Loc.TutorialFinish : Loc.TutorialNext;

    /// <summary>La primera vez que se abre Drydock.</summary>
    public void StartIfFirstTime()
    {
        if (!_settings.Load().TutorialSeen)
        {
            Start();
        }
    }

    [RelayCommand]
    private void Start()
    {
        Starting?.Invoke(this, EventArgs.Empty);
        Index = 0;
        IsOpen = true;
    }

    [RelayCommand]
    private void Next()
    {
        if (IsLast)
        {
            Close();
        }
        else
        {
            Index++;
        }
    }

    [RelayCommand]
    private void Back()
    {
        if (!IsFirst)
        {
            Index--;
        }
    }

    [RelayCommand]
    private void Close()
    {
        IsOpen = false;
        try
        {
            _settings.Save(_settings.Load() with { TutorialSeen = true });
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // Si no se guarda, volverá a salir la próxima vez: no es grave
        }
    }

    /// <summary>Al cambiar de idioma.</summary>
    public void RefreshTexts()
    {
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(Text));
        OnPropertyChanged(nameof(NextText));
    }
}
