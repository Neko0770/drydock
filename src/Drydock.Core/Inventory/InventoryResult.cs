using Drydock.Core.Apps;

namespace Drydock.Core.Inventory;

/// <summary>Lo que devuelve una lectura del inventario: las apps y las fuentes que fallaron.</summary>
public sealed record InventoryResult(IReadOnlyList<InstalledApp> Apps, IReadOnlyList<SourceFailure> Failures);
