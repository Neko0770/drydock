using System.Text.Json;
using Drydock.Core.LastUse;

namespace Drydock.Data.LastUse;

/// <summary>Cuándo abrió Drydock cada app, en <c>%LocalAppData%\Drydock\launches.json</c> (id de la app → fecha).</summary>
public sealed class JsonLaunchLog(string filePath) : ILaunchLog
{
    private readonly Lock _lock = new();

    public static JsonLaunchLog CreateDefault() => new(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Drydock",
        "launches.json"));

    public void Record(string appId, DateTimeOffset when)
    {
        ArgumentNullException.ThrowIfNull(appId);
        lock (_lock)
        {
            var entries = new Dictionary<string, DateTimeOffset>(Read(), StringComparer.Ordinal) { [appId] = when };
            if (Path.GetDirectoryName(filePath) is { Length: > 0 } folder)
            {
                Directory.CreateDirectory(folder);
            }

            var temporaryPath = filePath + ".tmp";
            File.WriteAllText(temporaryPath, JsonSerializer.Serialize(entries, LaunchJsonContext.Default.DictionaryStringDateTimeOffset));
            File.Move(temporaryPath, filePath, overwrite: true);
        }
    }

    public IReadOnlyDictionary<string, DateTimeOffset> Read()
    {
        try
        {
            return File.Exists(filePath)
                ? JsonSerializer.Deserialize(File.ReadAllText(filePath), LaunchJsonContext.Default.DictionaryStringDateTimeOffset) ?? new Dictionary<string, DateTimeOffset>()
                : new Dictionary<string, DateTimeOffset>();
        }
        catch (JsonException)
        {
            return new Dictionary<string, DateTimeOffset>(); // Solo es una ayuda: si se rompe, se empieza de cero
        }
    }
}

[System.Text.Json.Serialization.JsonSerializable(typeof(Dictionary<string, DateTimeOffset>))]
internal sealed partial class LaunchJsonContext : System.Text.Json.Serialization.JsonSerializerContext
{
}
