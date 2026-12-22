using System.ComponentModel;
using System.Diagnostics;
using System.IO.Pipes;
using Drydock.Core.LastUse;
using Drydock.Core.Quarantine;
using Drydock.Core.Startup;
using Drydock.Core.SafePoints;

namespace Drydock.Windows.Elevation;

/// <summary>
/// Manda un lote de operaciones al helper elevado (<c>Drydock.Elevator</c>): lo arranca como administrador
/// (un solo UAC por lote), le pasa las operaciones por una tubería con nombre aleatorio y espera la respuesta.
/// La interfaz nunca se ejecuta como administrador.
/// </summary>
public sealed class ElevatedQuarantineOperations : IQuarantineOperations, IRestorePointCreator
{
    /// <summary>Activa o desactiva un programa de inicio de toda la máquina (un UAC).</summary>
    public async Task<StartupChangeResult> ChangeStartupAsync(StartupChange change, CancellationToken cancellationToken = default)
    {
        var (response, cancelled, error) = await SendAsync(new ElevationRequest([], StartupChange: change), cancellationToken);
        if (cancelled)
        {
            return new StartupChangeResult(false, Cancelled: true);
        }

        return response is null
            ? new StartupChangeResult(false, Error: error ?? "El helper no contestó.")
            : new StartupChangeResult(response.StartupError is null, Error: response.StartupError);
    }

    /// <summary>Lee como administrador el último uso preciso (Prefetch y BAM). <c>null</c> si el usuario dijo que no al UAC o falló.</summary>
    public async Task<IReadOnlyList<LastUseSignal>?> ReadLastUseAsync(string sid, CancellationToken cancellationToken = default)
    {
        var (response, _, _) = await SendAsync(new ElevationRequest([], LastUseSid: sid), cancellationToken);
        return response?.LastUse;
    }

    private const int ErrorCancelled = 1223; // El usuario dijo «No» al UAC

    public async Task<IReadOnlyList<QuarantineOperationResult>> ExecuteAsync(IReadOnlyList<QuarantineOperation> operations, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(operations);
        if (operations.Count == 0)
        {
            return [];
        }

        var (response, cancelled, error) = await SendAsync(new ElevationRequest([.. operations]), cancellationToken);
        if (cancelled)
        {
            return operations.Select(operation => new QuarantineOperationResult(operation, false, Cancelled: true)).ToList();
        }

        return response?.Results ?? Failed(operations, error ?? "El helper no contestó.");
    }

    /// <summary>Pide al helper un punto de restauración de Windows (un UAC).</summary>
    public async Task<RestorePointResult> CreateAsync(string description, CancellationToken cancellationToken = default)
    {
        var request = new ElevationRequest([], RestorePointRules.CleanDescription(description));
        var (response, cancelled, error) = await SendAsync(request, cancellationToken);
        if (cancelled)
        {
            return new RestorePointResult(false, Cancelled: true);
        }

        return response is null
            ? new RestorePointResult(false, Error: error ?? "El helper no contestó.")
            : new RestorePointResult(response.RestorePointCreated == true, Error: response.RestorePointError);
    }

    // Arranca el helper como administrador (un UAC), le manda la petición y espera la respuesta
    private static async Task<(ElevationResponse? Response, bool Cancelled, string? Error)> SendAsync(ElevationRequest request, CancellationToken cancellationToken)
    {
        var pipeName = PipeMessages.PipePrefix + Guid.NewGuid().ToString("N");
        await using var server = new NamedPipeServerStream(pipeName, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous);

        try
        {
            StartHelper(pipeName);
        }
        catch (Win32Exception exception) when (exception.NativeErrorCode == ErrorCancelled)
        {
            return (null, true, null);
        }
        catch (Exception exception) when (exception is Win32Exception or FileNotFoundException or InvalidOperationException)
        {
            return (null, false, exception.Message);
        }

        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromMinutes(5)); // Si el helper no contesta, no se espera para siempre
            await server.WaitForConnectionAsync(timeout.Token);
            await PipeMessages.WriteRequestAsync(server, request, timeout.Token);
            return (await PipeMessages.ReadResponseAsync(server, timeout.Token), false, null);
        }
        catch (Exception exception) when (exception is IOException or OperationCanceledException or InvalidDataException or System.Text.Json.JsonException)
        {
            return (null, false, exception.Message);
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
