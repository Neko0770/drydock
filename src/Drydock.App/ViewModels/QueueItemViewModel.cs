using CommunityToolkit.Mvvm.Input;
using Drydock.App.Localization;
using Drydock.Core.Updates;

namespace Drydock.App.ViewModels;

/// <summary>Un elemento de la cola tal como se enseña, con sus botones (subir, bajar, quitar, reintentar).</summary>
public sealed partial class QueueItemViewModel(UpdateQueueItem item, Localizer loc, UpdatesViewModel owner) : ViewModelBase
{
    public UpdateQueueItem Item { get; } = item;

    /// <summary>Textos traducidos, para los botones de la plantilla.</summary>
    public Localizer Loc => loc;

    public string Name => Item.Name;

    public string Version => Item.TargetVersion ?? string.Empty;

    /// <summary>Estado y, si falló, el motivo.</summary>
    public string StateText
    {
        get
        {
            var state = Item.State switch
            {
                UpdateQueueState.Pending => loc.StatePending,
                UpdateQueueState.Running => loc.StateRunning,
                UpdateQueueState.Completed => loc.StateCompleted,
                UpdateQueueState.RebootRequired => loc.StateRebootRequired,
                UpdateQueueState.Failed => loc.StateFailed,
                _ => loc.StateCancelled,
            };
            return string.IsNullOrWhiteSpace(Item.Message) ? state : $"{state}: {Item.Message}";
        }
    }

    public bool CanMove => Item.State == UpdateQueueState.Pending;

    public bool CanRemove => Item.State != UpdateQueueState.Running;

    public bool CanRetry => Item.State is UpdateQueueState.Failed or UpdateQueueState.Cancelled;

    [RelayCommand]
    private Task MoveUpAsync() => owner.MoveAsync(Item.Id, -1);

    [RelayCommand]
    private Task MoveDownAsync() => owner.MoveAsync(Item.Id, 1);

    [RelayCommand]
    private Task RemoveAsync() => owner.RemoveAsync(Item.Id);

    [RelayCommand]
    private Task RetryAsync() => owner.RetryAsync(Item.Id);
}
