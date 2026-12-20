namespace Drydock.Core.Updates;

/// <summary>Qué ha decidido el usuario sobre las actualizaciones de un paquete.</summary>
public enum UpdateRuleKind
{
    /// <summary>Saltar solo esta versión: si sale otra más nueva, se vuelve a ofrecer.</summary>
    SkipVersion,

    /// <summary>No actualizar nunca este paquete (hasta que el usuario quite la regla).</summary>
    NeverUpdate,
}

/// <summary>Una regla del usuario para un paquete. Hay como mucho una por paquete.</summary>
/// <param name="Version">La versión que se salta (solo con <see cref="UpdateRuleKind.SkipVersion"/>).</param>
public sealed record UpdateRule(string PackageId, string PackageName, UpdateRuleKind Kind, string? Version = null);

/// <summary>Dónde se guardan las reglas.</summary>
public interface IUpdateRuleStore
{
    Task<IReadOnlyList<UpdateRule>> LoadAsync(CancellationToken cancellationToken = default);

    /// <summary>Guarda la regla de un paquete; si ya tenía una, la sustituye.</summary>
    Task SaveAsync(UpdateRule rule, CancellationToken cancellationToken = default);

    Task RemoveAsync(string packageId, CancellationToken cancellationToken = default);
}
