using System.Buffers.Binary;
using System.Text.Json;
using System.Text.Json.Serialization;
using Drydock.Core.LastUse;
using Drydock.Core.Quarantine;
using Drydock.Core.Startup;

namespace Drydock.Windows.Elevation;

/// <summary>
/// Lo que la app pide al helper elevado: una lista de operaciones de cuarentena y, si hace falta,
/// un punto de restauración de Windows. Nada más.
/// </summary>
/// <param name="LastUseSid">Si no es null, leer también el último uso preciso (Prefetch y el BAM de este usuario).</param>
/// <param name="StartupChange">Activar o desactivar un programa de inicio de toda la máquina.</param>
public sealed record ElevationRequest(List<QuarantineOperation> Operations, string? RestorePointDescription = null, string? LastUseSid = null, StartupChange? StartupChange = null);

/// <summary>Lo que contesta el helper: el resultado de cada operación.</summary>
public sealed record ElevationResponse(List<QuarantineOperationResult> Results, bool? RestorePointCreated = null, string? RestorePointError = null, List<LastUseSignal>? LastUse = null, string? StartupError = null);

/// <summary>
/// Mensajes por la tubería (named pipe): 4 bytes con la longitud y luego el JSON.
/// Hay un límite de tamaño para que un mensaje raro no pueda llenar la memoria.
/// </summary>
public static class PipeMessages
{
    public const string PipePrefix = "Drydock-";
    private const int MaxMessageBytes = 4 * 1024 * 1024;

    public static Task WriteRequestAsync(Stream stream, ElevationRequest request, CancellationToken cancellationToken = default) =>
        WriteAsync(stream, JsonSerializer.SerializeToUtf8Bytes(request, ElevationJsonContext.Default.ElevationRequest), cancellationToken);

    public static Task WriteResponseAsync(Stream stream, ElevationResponse response, CancellationToken cancellationToken = default) =>
        WriteAsync(stream, JsonSerializer.SerializeToUtf8Bytes(response, ElevationJsonContext.Default.ElevationResponse), cancellationToken);

    public static async Task<ElevationRequest?> ReadRequestAsync(Stream stream, CancellationToken cancellationToken = default) =>
        JsonSerializer.Deserialize(await ReadAsync(stream, cancellationToken), ElevationJsonContext.Default.ElevationRequest);

    public static async Task<ElevationResponse?> ReadResponseAsync(Stream stream, CancellationToken cancellationToken = default) =>
        JsonSerializer.Deserialize(await ReadAsync(stream, cancellationToken), ElevationJsonContext.Default.ElevationResponse);

    private static async Task WriteAsync(Stream stream, byte[] payload, CancellationToken cancellationToken)
    {
        var length = new byte[4];
        BinaryPrimitives.WriteInt32LittleEndian(length, payload.Length);
        await stream.WriteAsync(length, cancellationToken);
        await stream.WriteAsync(payload, cancellationToken);
        await stream.FlushAsync(cancellationToken);
    }

    private static async Task<byte[]> ReadAsync(Stream stream, CancellationToken cancellationToken)
    {
        var lengthBytes = new byte[4];
        await stream.ReadExactlyAsync(lengthBytes, cancellationToken);
        var length = BinaryPrimitives.ReadInt32LittleEndian(lengthBytes);
        if (length is <= 0 or > MaxMessageBytes)
        {
            throw new InvalidDataException("Mensaje de tamaño no válido.");
        }

        var payload = new byte[length];
        await stream.ReadExactlyAsync(payload, cancellationToken);
        return payload;
    }
}

[JsonSourceGenerationOptions(UseStringEnumConverter = true)]
[JsonSerializable(typeof(ElevationRequest))]
[JsonSerializable(typeof(ElevationResponse))]
internal sealed partial class ElevationJsonContext : JsonSerializerContext
{
}
