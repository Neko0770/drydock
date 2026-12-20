namespace Drydock.Core.Inventory;

/// <summary>Una fuente de apps que no se pudo leer.</summary>
/// <param name="SourceName">Nombre de la fuente (por ejemplo, "Registro").</param>
/// <param name="Message">Mensaje técnico del error.</param>
public sealed record SourceFailure(string SourceName, string Message);
