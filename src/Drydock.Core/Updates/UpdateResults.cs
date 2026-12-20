namespace Drydock.Core.Updates;

/// <summary>Resultado crudo de WinGet tras actualizar un paquete, tal cual lo da la API.</summary>
/// <param name="Succeeded">WinGet dice que todo fue bien.</param>
/// <param name="StatusName">Nombre del estado de WinGet (para el mensaje de error).</param>
/// <param name="InstallerErrorCode">Código de salida del instalador (0 si no hubo).</param>
public sealed record RawUpdateResult(bool Succeeded, bool RebootRequired, string StatusName, uint InstallerErrorCode, string? ErrorMessage = null);

/// <summary>Traduce el resultado de WinGet a lo que entiende Drydock.</summary>
public static class UpdateResults
{
    private const uint Cancelled = 1223;          // ERROR_CANCELLED: el usuario dijo «No» al UAC
    private const uint MsiUserCancelled = 1602;   // El usuario canceló el instalador MSI
    private const uint MsiRebootRequired = 3010;  // Hecho, pero hay que reiniciar
    private const uint MsiRebootInitiated = 1641; // Hecho y el instalador ya pidió reiniciar

    public static UpdateResult Interpret(RawUpdateResult raw)
    {
        ArgumentNullException.ThrowIfNull(raw);

        if (raw.Succeeded)
        {
            return new UpdateResult(raw.RebootRequired ? UpdateOutcome.RebootRequired : UpdateOutcome.Completed);
        }

        return raw.InstallerErrorCode switch
        {
            Cancelled or MsiUserCancelled => new UpdateResult(UpdateOutcome.Cancelled),
            MsiRebootRequired or MsiRebootInitiated => new UpdateResult(UpdateOutcome.RebootRequired),
            0 => new UpdateResult(UpdateOutcome.Failed, raw.ErrorMessage ?? raw.StatusName),
            var code => new UpdateResult(UpdateOutcome.Failed, $"{raw.StatusName} ({code})"),
        };
    }
}
