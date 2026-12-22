namespace Drydock.Core.Inventory;

/// <summary>Por qué campo se ordena la lista de apps.</summary>
public enum AppSortField
{
    Name,
    Publisher,
    Size,
    InstallDate,

    /// <summary>Último uso (aproximado): lo que no se sabe va al final.</summary>
    LastUse,
}
