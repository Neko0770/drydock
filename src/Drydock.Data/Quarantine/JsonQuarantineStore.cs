using System.Text.Json;
using System.Text.Json.Serialization;
using Drydock.Core.Quarantine;

namespace Drydock.Data.Quarantine;

/// <summary>
/// Guarda la lista de la cuarentena en un JSON (por defecto, <c>%LocalAppData%\Drydock\quarantine.json</c>).
/// Escribe en un archivo aparte y luego lo cambia de golpe, como los ajustes: nunca queda a medias.
/// </summary>
public sealed class JsonQuarantineStore(string filePath) : IQuarantineStore
{
    public static JsonQuarantineStore CreateDefault() => new(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Drydock",
        "quarantine.json"));

    public async Task<IReadOnlyList<QuarantineEntry>> LoadAsync(CancellationToken cancellationToken = default)
    {
        if (!File.Exists(filePath))
        {
            return [];
        }

        // Si el archivo está roto se lanza el error: perder la lista sería perder la forma de restaurar
        await using var stream = File.OpenRead(filePath);
        return await JsonSerializer.DeserializeAsync(stream, QuarantineJsonContext.Default.ListQuarantineEntry, cancellationToken) ?? [];
    }

    public async Task SaveAsync(IReadOnlyList<QuarantineEntry> entries, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entries);

        if (Path.GetDirectoryName(filePath) is { Length: > 0 } folder)
        {
            Directory.CreateDirectory(folder);
        }

        var temporaryPath = filePath + ".tmp";
        await using (var stream = File.Create(temporaryPath))
        {
            await JsonSerializer.SerializeAsync(stream, entries.ToList(), QuarantineJsonContext.Default.ListQuarantineEntry, cancellationToken);
        }

        File.Move(temporaryPath, filePath, overwrite: true);
    }
}

[JsonSourceGenerationOptions(WriteIndented = true, UseStringEnumConverter = true)]
[JsonSerializable(typeof(List<QuarantineEntry>))]
internal sealed partial class QuarantineJsonContext : JsonSerializerContext
{
}
