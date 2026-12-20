namespace Drydock.Core.Apps;

/// <summary>Para quién está instalada la app.</summary>
public enum InstallScope
{
    /// <summary>Para todos los usuarios del PC.</summary>
    Machine,

    /// <summary>Solo para el usuario actual.</summary>
    User,
}
