using Drydock.Core.Inventory;

namespace Drydock.App.ViewModels;

/// <summary>Opción del desplegable de orden.</summary>
public sealed class SortChoice(AppSortField value, Func<string> label) : Choice(label)
{
    public AppSortField Value { get; } = value;
}
