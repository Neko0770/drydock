namespace Drydock.Core.Inventory;

/// <summary>Una app que se puede abrir dentro de un paquete MSIX (un paquete puede tener varias).</summary>
/// <param name="AppUserModelId">Identificador con el que Windows la abre (AUMID).</param>
/// <param name="DisplayName">Nombre que enseña Windows, si lo tiene.</param>
public sealed record MsixAppEntry(string AppUserModelId, string? DisplayName);
