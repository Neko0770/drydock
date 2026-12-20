using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Drydock.App.Localization;
using Drydock.Core.Leftovers;

namespace Drydock.App.ViewModels;

/// <summary>
/// La ventana de residuos de una app: lo de confianza alta marcado, lo de media sin marcar
/// y lo de baja escondido tras «Ver más» (decisión de Angel). La ventana devuelve lo marcado.
/// </summary>
public sealed partial class LeftoversViewModel : ViewModelBase
{
    private readonly IReadOnlyList<LeftoverItemViewModel> _all;

    public LeftoversViewModel(string appName, IReadOnlyList<Leftover> leftovers, KnownFolders folders, Localizer loc, bool simulation)
    {
        Loc = loc;
        Title = loc.Format(loc.LeftoversTitleFormat, appName);
        Intro = loc.Format(loc.LeftoversIntroFormat, appName);
        IsSimulation = simulation;
        _all = leftovers.Select(leftover => LeftoverItemViewModel.Create(leftover, folders, loc)).ToList();
        LowCount = _all.Count(item => item.IsLow);
        Items = _all.Where(item => !item.IsLow).ToList();
    }

    public Localizer Loc { get; }

    public string Title { get; }

    public string Intro { get; }

    /// <summary>En modo simulación el botón dice «Simular» y no se toca nada.</summary>
    public bool IsSimulation { get; }

    public string ConfirmText => IsSimulation ? Loc.Simulate : Loc.MoveToQuarantine;

    public int LowCount { get; }

    public bool HasLow => LowCount > 0;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowMoreText))]
    public partial bool ShowLow { get; set; }

    public string ShowMoreText => ShowLow ? Loc.ShowLess : Loc.Format(Loc.ShowMoreFormat, LowCount);

    [ObservableProperty]
    public partial IReadOnlyList<LeftoverItemViewModel> Items { get; set; }

    partial void OnShowLowChanged(bool value) =>
        Items = value ? _all : _all.Where(item => !item.IsLow).ToList();

    [RelayCommand]
    private void ToggleShowLow() => ShowLow = !ShowLow;

    /// <summary>Lo marcado (los de baja confianza solo si se han enseñado y marcado).</summary>
    public IReadOnlyList<Leftover> Selected => _all.Where(item => item.IsChecked && (!item.IsLow || ShowLow)).Select(item => item.Leftover).ToList();
}
