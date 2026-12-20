using CommunityToolkit.Mvvm.Input;
using Drydock.App.Localization;
using Drydock.Core.Updates;

namespace Drydock.App.ViewModels;

/// <summary>Una actualización ignorada (versión saltada o «no actualizar nunca»), con su botón para deshacerlo.</summary>
public sealed partial class IgnoredRuleViewModel(UpdateRule rule, Localizer loc, UpdatesViewModel owner) : ViewModelBase
{
    public string Name => rule.PackageName;

    /// <summary>Textos traducidos, para los botones de la plantilla.</summary>
    public Localizer Loc => loc;

    public string Description => rule.Kind == UpdateRuleKind.NeverUpdate
        ? loc.IgnoredNever
        : loc.Format(loc.IgnoredSkipFormat, rule.Version ?? "?");

    [RelayCommand]
    private Task StopIgnoringAsync() => owner.StopIgnoringAsync(rule.PackageId);
}
