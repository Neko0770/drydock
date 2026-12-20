using CommunityToolkit.Mvvm.ComponentModel;
using Drydock.App.Localization;
using Drydock.Core.Leftovers;
using Drydock.Core.Quarantine;

namespace Drydock.App.ViewModels;

/// <summary>Un residuo en la ventana de residuos, con su casilla.</summary>
public sealed partial class LeftoverItemViewModel(Leftover leftover, bool needsAdmin, Localizer loc) : ViewModelBase
{
    public Leftover Leftover { get; } = leftover;

    public string Path => Leftover.Path;

    /// <summary>Lo de confianza baja se esconde tras «Ver más».</summary>
    public bool IsLow => Leftover.Confidence == LeftoverConfidence.Low;

    /// <summary>Tipo, confianza, motivo y si necesita administrador, en una línea.</summary>
    public string Details
    {
        get
        {
            var kind = Leftover.Kind switch
            {
                LeftoverKind.Folder => loc.KindFolder,
                LeftoverKind.File => loc.KindFile,
                _ => loc.KindRegistry,
            };
            var confidence = Leftover.Confidence switch
            {
                LeftoverConfidence.High => loc.ConfidenceHigh,
                LeftoverConfidence.Medium => loc.ConfidenceMedium,
                _ => loc.ConfidenceLow,
            };
            var reason = Leftover.Reason switch
            {
                LeftoverReason.InstallFolderStillExists => loc.ReasonInstallFolder,
                LeftoverReason.UninstallEntryStillExists => loc.ReasonUninstallEntry,
                LeftoverReason.NamedAfterPublisher => loc.ReasonNamedAfterPublisher,
                _ => loc.ReasonNamedAfterApp,
            };
            var text = $"{kind} · {confidence} · {reason}";
            return needsAdmin ? $"{text} · {loc.NeedsAdmin}" : text;
        }
    }

    /// <summary>Marcado por defecto solo lo de confianza alta (decisión de Angel).</summary>
    [ObservableProperty]
    public partial bool IsChecked { get; set; } = leftover.Confidence == LeftoverConfidence.High;

    public static LeftoverItemViewModel Create(Leftover leftover, KnownFolders folders, Localizer loc) =>
        new(leftover, QuarantineRules.NeedsAdmin(leftover.Kind, leftover.Path, folders), loc);
}
