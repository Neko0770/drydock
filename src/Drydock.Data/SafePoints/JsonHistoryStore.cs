using System.Text.Json;
using System.Text.Json.Serialization;
using Drydock.Core.SafePoints;

namespace Drydock.Data.SafePoints;

/// <summary>
/// Guarda el historial de acciones (con sus puntos seguros) en <c>%LocalAppData%\Drydock\history.json</c>.
/// Como la cuarentena: se escribe en un archivo aparte y luego se cambia de golpe.
/// </summary>
public sealed class JsonHistoryStore(string filePath) : IActionHistoryStore
{
    public static JsonHistoryStore CreateDefault() => new(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Drydock",
        "history.json"));

    public async Task<IReadOnlyList<HistoryEntry>> LoadAsync(CancellationToken cancellationToken = default)
    {
        if (!File.Exists(filePath))
        {
            return [];
        }

        // Si el archivo está roto se lanza el error: perderlo sería perder la forma de deshacer
        await using var stream = File.OpenRead(filePath);
        return await JsonSerializer.DeserializeAsync(stream, HistoryJsonContext.Default.ListHistoryEntry, cancellationToken) ?? [];
    }

    public async Task SaveAsync(IReadOnlyList<HistoryEntry> entries, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entries);
        if (Path.GetDirectoryName(filePath) is { Length: > 0 } folder)
        {
            Directory.CreateDirectory(folder);
        }

        var temporaryPath = filePath + ".tmp";
        await using (var stream = File.Create(temporaryPath))
        {
            await JsonSerializer.SerializeAsync(stream, entries.ToList(), HistoryJsonContext.Default.ListHistoryEntry, cancellationToken);
        }

        File.Move(temporaryPath, filePath, overwrite: true);
    }
}

[JsonSourceGenerationOptions(WriteIndented = true, UseStringEnumConverter = true)]
[JsonSerializable(typeof(List<HistoryEntry>))]
internal sealed partial class HistoryJsonContext : JsonSerializerContext
{
}
