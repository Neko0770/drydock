namespace Drydock.Core.Inventory;

/// <summary>
/// Una subclave de <c>Uninstall</c> del registro tal cual, sin interpretar.
/// La rellena <c>Drydock.Windows</c>; Core decide qué significa (ver <see cref="UninstallEntryParser"/>).
/// </summary>
public sealed record RawUninstallEntry
{
    public required RegistryLocation Location { get; init; }

    /// <summary>Nombre de la subclave (por ejemplo, <c>{GUID}</c> o <c>7-Zip</c>).</summary>
    public required string KeyName { get; init; }

    /// <summary>Valores de la subclave: texto (<see cref="string"/>), DWORD (<see cref="int"/>) o QWORD (<see cref="long"/>).</summary>
    public required IReadOnlyDictionary<string, object?> Values { get; init; }
}
