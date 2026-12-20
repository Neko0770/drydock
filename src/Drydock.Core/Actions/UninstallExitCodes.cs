using Drydock.Core.Apps;

namespace Drydock.Core.Actions;

/// <summary>Traduce el código de salida de un desinstalador a un resultado.</summary>
public static class UninstallExitCodes
{
    // Códigos de Windows Installer (msiexec): https://learn.microsoft.com/windows/win32/msi/error-codes
    private const int MsiUserCancelled = 1602;
    private const int MsiUnknownProduct = 1605;
    private const int MsiRebootInitiated = 1641;
    private const int MsiRebootRequired = 3010;

    public static UninstallOutcome Interpret(int exitCode, bool isWindowsInstaller)
    {
        if (exitCode == 0)
        {
            return UninstallOutcome.Completed;
        }

        if (!isWindowsInstaller)
        {
            return UninstallOutcome.Failed; // Cada desinstalador usa sus códigos: lo único seguro es que 0 es éxito
        }

        return exitCode switch
        {
            MsiUserCancelled => UninstallOutcome.Cancelled,
            MsiUnknownProduct => UninstallOutcome.Completed, // Ya no estaba instalada: no queda nada que quitar
            MsiRebootRequired or MsiRebootInitiated => UninstallOutcome.RebootRequired,
            _ => UninstallOutcome.Failed,
        };
    }
}
