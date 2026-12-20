using System.ComponentModel;
using System.Diagnostics;
using System.IO.Pipes;
using Drydock.Core.Quarantine;

namespace Drydock.Windows.Elevation;

/// <summary>
/// Manda un lote de operaciones al helper elevado (<c>Drydock.Elevator</c>): lo arranca como administrador
/// (un solo UAC por lote), le pasa las operaciones por una tubería con nombre aleatorio y espera la respuesta.
/// La interfaz nunca se ejecuta como administrador.
/// </summary>
public sealed class ElevatedQuarantineOperations : IQuarantineOperations
{
    private const int ErrorCancelled = 1223; // El usuario dijo «No» al UAC

    public async Task<IReadOnlyList<QuarantineOperationResult>> ExecuteAsync(IReadOnlyList<QuarantineOperation> operations, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(operations);
        if (operations.Count == 0)
        {
            return [];
        }

        var pipeName = PipeMessages.PipePrefix + Guid.NewGuid().ToString("N");
        await using var server = new NamedPipeServerStream(pipeName, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous);

        try
        {
            StartHelper(pipeName);
        }
        catch (Win32Exception exception) when (exception.NativeErrorCode == ErrorCancelled)
        {
            return operations.Select(operation => new QuarantineOperationResult(operation, false, Cancelled: true)).ToList();
        }
        catch (Exception exception) when (exception is Win32Exception or FileNotFoundException or InvalidOperationException)
        {
            return Failed(operations, exception.Message);
        }

        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromMinutes(5)); // Si el helper no contesta, no se espera para siempre
            await server.WaitForConnectionAsync(timeout.Token);
            await PipeMessages.WriteRequestAsync(server, new ElevationRequest([.. operations]), timeout.Token);
            var response = await PipeMessages.ReadResponseAsync(server, timeout.Token);
            return response?.Results ?? Failed(operations, "El helper no contestó.");
        }
        catch (Exception exception) when (exception is IOException or OperationCanceledException or InvalidDataException or System.Text.Json.JsonException)
        {
            return Failed(operations, exception.Message);
        }
    }

    private static void StartHelper(string pipeName)
    {
        var folder = AppContext.BaseDirectory;
        var exe = Path.Combine(folder, "Drydock.Elevator.exe");
        var dll = Path.Combine(folder, "Drydock.Elevator.dll");

        var start = File.Exists(exe)
            ? new ProcessStartInfo(exe)
            : File.Exists(dll) ? new ProcessStartInfo("dotnet") : throw new FileNotFoundException("No se encuentra Drydock.Elevator.");
        if (!File.Exists(exe))
        {
            start.ArgumentList.Add(dll);
        }

        start.ArgumentList.Add("--pipe");
        start.ArgumentList.Add(pipeName);
        start.UseShellExecute = true;   // Necesario para pedir permisos
        start.Verb = "runas";           // Esto es lo que enseña el UAC
        start.WindowStyle = ProcessWindowStyle.Hidden;
        using var process = Process.Start(start);
    }

    private static List<QuarantineOperationResult> Failed(IReadOnlyList<QuarantineOperation> operations, string error) =>
        operations.Select(operation => new QuarantineOperationResult(operation, false, error)).ToList();
}
