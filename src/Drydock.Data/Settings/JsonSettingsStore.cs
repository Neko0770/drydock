using System.Text.Json;
using System.Text.Json.Serialization;
using Drydock.Core.Settings;

namespace Drydock.Data.Settings;

/// <summary>Guarda las preferencias en un archivo JSON (por defecto, en <c>%LocalAppData%\Drydock\settings.json</c>).</summary>
public sealed class JsonSettingsStore(string filePath) : ISettingsStore
{
    /// <summary>El archivo de siempre, en la carpeta de datos locales del usuario.</summary>
    public static JsonSettingsStore CreateDefault() => new(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Drydock",
        "settings.json"));

    public AppSettings Load()
    {
        try
        {
            if (!File.Exists(filePath))
            {
                return new AppSettings();
            }

            using var stream = File.OpenRead(filePath);
            return JsonSerializer.Deserialize(stream, SettingsJsonContext.Default.AppSettings) ?? new AppSettings();
        }
        catch (Exception exception) when (exception is JsonException or IOException or UnauthorizedAccessException)
        {
            return new AppSettings(); // Un archivo roto no debe impedir abrir la app: se empieza con lo de por defecto
        }
    }

    public void Save(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        var folder = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrEmpty(folder))
        {
            Directory.CreateDirectory(folder);
        }

        // Se escribe en un archivo aparte y luego se cambia de golpe: si algo falla a mitad, el bueno no se pierde
        var temporaryPath = filePath + ".tmp";
        using (var stream = File.Create(temporaryPath))
        {
            JsonSerializer.Serialize(stream, settings, SettingsJsonContext.Default.AppSettings);
        }

        File.Move(temporaryPath, filePath, overwrite: true);
    }
}

/// <summary>
/// El código para leer y escribir el JSON se genera al compilar (más rápido y sin reflexión,
/// lo que deja la puerta abierta a Native AOT).
/// </summary>
[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(AppSettings))]
internal sealed partial class SettingsJsonContext : JsonSerializerContext
{
}
