using Drydock.Core.Apps;

namespace Drydock.App.ViewModels;

/// <summary>Opción del filtro de origen; <c>null</c> = todos los orígenes.</summary>
public sealed class SourceChoice(AppSource? value, Func<string> label) : Choice(label)
{
    public AppSource? Value { get; } = value;
}
