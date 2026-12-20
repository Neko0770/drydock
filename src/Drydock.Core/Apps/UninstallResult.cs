namespace Drydock.Core.Apps;

/// <summary>Resultado de una desinstalación.</summary>
/// <param name="Outcome">Cómo terminó.</param>
/// <param name="ExitCode">Código de salida del desinstalador, si se conoce.</param>
/// <param name="ErrorMessage">Mensaje de error técnico, si falló.</param>
public sealed record UninstallResult(UninstallOutcome Outcome, int? ExitCode = null, string? ErrorMessage = null);
