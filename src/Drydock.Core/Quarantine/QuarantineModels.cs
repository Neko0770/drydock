using Drydock.Core.Leftovers;

namespace Drydock.Core.Quarantine;

/// <summary>Algo que está en la cuarentena: de dónde salió y dónde está guardado.</summary>
/// <param name="StoredPath">Carpeta o archivo dentro de la cuarentena (las claves del registro se guardan exportadas en un <c>.reg</c>).</param>
/// <param name="RequiresAdmin">Moverlo o restaurarlo necesita permisos de administrador (lo hace el helper elevado).</param>
public sealed record QuarantinedItem(LeftoverKind Kind, string OriginalPath, string StoredPath, bool RequiresAdmin, long? SizeBytes = null);

/// <summary>Lo que se quitó de una app de una vez.</summary>
public sealed record QuarantineEntry(Guid Id, string AppName, DateTimeOffset CreatedAt, IReadOnlyList<QuarantinedItem> Items);

/// <summary>Dónde se guarda la lista de lo que hay en la cuarentena.</summary>
public interface IQuarantineStore
{
    Task<IReadOnlyList<QuarantineEntry>> LoadAsync(CancellationToken cancellationToken = default);

    Task SaveAsync(IReadOnlyList<QuarantineEntry> entries, CancellationToken cancellationToken = default);
}

/// <summary>Las dos carpetas de la cuarentena: la del usuario y la de la máquina (solo para administradores).</summary>
public sealed record QuarantineRoots(string User, string Machine);

public enum QuarantineAction
{
    /// <summary>Mover de su sitio a la cuarentena.</summary>
    Quarantine,

    /// <summary>Devolver de la cuarentena a su sitio.</summary>
    Restore,

    /// <summary>Borrar de la cuarentena para siempre.</summary>
    Purge,
}

/// <summary>Una operación sobre el disco o el registro. Es lo único que puede pedir Drydock al helper elevado.</summary>
public sealed record QuarantineOperation(QuarantineAction Action, LeftoverKind Kind, string OriginalPath, string StoredPath);

/// <param name="Cancelled">El usuario no dio el permiso de administrador: no se ha tocado nada.</param>
public sealed record QuarantineOperationResult(QuarantineOperation Operation, bool Succeeded, string? Error = null, bool Cancelled = false);

/// <summary>Ejecuta operaciones de cuarentena: sin permisos de admin (en la app) o con ellos (en el helper elevado).</summary>
public interface IQuarantineOperations
{
    Task<IReadOnlyList<QuarantineOperationResult>> ExecuteAsync(IReadOnlyList<QuarantineOperation> operations, CancellationToken cancellationToken = default);
}
