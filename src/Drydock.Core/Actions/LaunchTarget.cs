namespace Drydock.Core.Actions;

/// <summary>Qué hay que lanzar para abrir una app.</summary>
/// <param name="Kind">Cómo se abre.</param>
/// <param name="Value">Ruta del <c>.exe</c> o identificador de la app, según <paramref name="Kind"/>.</param>
public sealed record LaunchTarget(LaunchTargetKind Kind, string Value);
