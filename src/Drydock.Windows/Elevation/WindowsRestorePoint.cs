using System.ComponentModel;
using System.Diagnostics;

namespace Drydock.Windows.Elevation;

/// <summary>
/// Crea un punto de restauración de Windows con <c>Checkpoint-Computer</c> (Windows PowerShell). Solo funciona como
/// administrador: lo llama el helper elevado. Drydock no cambia los límites de Windows (uno cada 24 horas y el espacio
/// reservado): si ya hay uno reciente, Windows no crea otro y los antiguos los borra él solo.
/// </summary>
public static class WindowsRestorePoint
{
    public static async Task<(bool Created, string? Error)> CreateAsync(string description, CancellationToken cancellationToken)
    {
        // La descripción va en una variable de entorno, nunca dentro del comando: así no se puede colar nada
        var start = new ProcessStartInfo("powershell.exe")
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardError = true,
            RedirectStandardOutput = true,
        };
        start.ArgumentList.Add("-NoProfile");
        start.ArgumentList.Add("-NonInteractive");
        start.ArgumentList.Add("-Command");
        start.ArgumentList.Add("Checkpoint-Computer -Description $env:DRYDOCK_RESTORE_POINT -RestorePointType MODIFY_SETTINGS -ErrorAction Stop");
        start.Environment["DRYDOCK_RESTORE_POINT"] = description;

        try
        {
            using var process = Process.Start(start);
            if (process is null)
            {
                return (false, "No se pudo iniciar PowerShell.");
            }

            var error = await process.StandardError.ReadToEndAsync(cancellationToken);
            await process.WaitForExitAsync(cancellationToken);
            return process.ExitCode == 0 ? (true, null) : (false, error.Trim());
        }
        catch (Exception exception) when (exception is Win32Exception or IOException or InvalidOperationException)
        {
            return (false, exception.Message);
        }
    }
}
