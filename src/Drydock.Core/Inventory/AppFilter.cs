using Drydock.Core.Apps;

namespace Drydock.Core.Inventory;

/// <summary>Qué apps enseñar y en qué orden.</summary>
public sealed record AppFilter
{
    /// <summary>Texto a buscar en el nombre y el editor. Todas las palabras tienen que aparecer.</summary>
    public string? SearchText { get; init; }

    /// <summary>Enseñar también los componentes que Windows oculta en "Aplicaciones".</summary>
    public bool IncludeSystemComponents { get; init; }

    /// <summary>Solo apps de esta fuente; <c>null</c> = todas.</summary>
    public AppSource? Source { get; init; }

    /// <summary>Solo apps de este ámbito; <c>null</c> = todos.</summary>
    public InstallScope? Scope { get; init; }

    public AppSortField SortBy { get; init; } = AppSortField.Name;

    public bool Descending { get; init; }

    /// <summary>Solo las apps olvidadas (sin usar en 90 días o más); se ordenan por lo que ocupan, de más a menos.</summary>
    public bool OnlyForgotten { get; init; }
}
