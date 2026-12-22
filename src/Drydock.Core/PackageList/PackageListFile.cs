using System.Text.Json;
using System.Text.Json.Serialization;
using Drydock.Core.Updates;

namespace Drydock.Core.PackageList;

/// <summary>Un paquete de la lista (lo que se exporta y se importa).</summary>
public sealed record ListedPackage(string PackageId, string CatalogName, string? Version = null);

/// <summary>
/// La lista de apps en el mismo formato que <c>winget export</c> (esquema 2.0): así se puede importar con
/// <c>winget import</c> en otro PC, y Drydock también importa las listas de WinGet.
/// </summary>
public static class PackageListFile
{
    public const string Schema = "https://aka.ms/winget-packages.schema.2.0.json";

    // Los dos catálogos de WinGet que vienen de serie, tal como los escribe winget export
    private static readonly Dictionary<string, SourceDetails> KnownSources = new(StringComparer.OrdinalIgnoreCase)
    {
        ["winget"] = new("https://cdn.winget.microsoft.com/cache", "Microsoft.Winget.Source_8wekyb3d8bbwe", "winget", "Microsoft.PreIndexed.Package"),
        ["msstore"] = new("https://storeedgefd.dsx.mp.microsoft.com/v9.0", "StoreEdgeFD", "msstore", "Microsoft.Rest"),
    };

    /// <summary>Lo que se puede exportar: las apps que WinGet conoce, de los catálogos de serie, sin repetir.</summary>
    public static IReadOnlyList<ListedPackage> FromLinks(IEnumerable<PackageLink> links, bool includeVersions)
    {
        ArgumentNullException.ThrowIfNull(links);
        return links
            .Where(link => link.CatalogName is { } catalog && KnownSources.ContainsKey(catalog))
            .DistinctBy(link => link.PackageId, StringComparer.OrdinalIgnoreCase)
            .OrderBy(link => link.PackageId, StringComparer.OrdinalIgnoreCase)
            .Select(link => new ListedPackage(link.PackageId, link.CatalogName!, includeVersions ? link.InstalledVersion : null))
            .ToList();
    }

    public static string Write(IReadOnlyList<ListedPackage> packages, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(packages);
        var file = new ExportFile(
            Schema,
            now.ToString("yyyy-MM-ddTHH:mm:ss.fffzzz", System.Globalization.CultureInfo.InvariantCulture),
            packages
                .GroupBy(package => package.CatalogName, StringComparer.OrdinalIgnoreCase)
                .Where(group => KnownSources.ContainsKey(group.Key))
                .Select(group => new ExportSource(
                    group.Select(package => new ExportPackage(package.PackageId, package.Version)).ToList(),
                    KnownSources[group.Key]))
                .ToList(),
            WinGetVersion: null);
        return JsonSerializer.Serialize(file, PackageListJsonContext.Default.ExportFile);
    }

    /// <summary>Lee una lista exportada (por Drydock o por <c>winget export</c>). Si el archivo no es una lista, lanza <see cref="JsonException"/>.</summary>
    public static IReadOnlyList<ListedPackage> Read(string json)
    {
        var file = JsonSerializer.Deserialize(json, PackageListJsonContext.Default.ExportFile)
            ?? throw new JsonException("El archivo está vacío.");
        return (file.Sources ?? [])
            .Where(source => source.SourceDetails?.Name is { Length: > 0 })
            .SelectMany(source => (source.Packages ?? [])
                .Where(package => !string.IsNullOrWhiteSpace(package.PackageIdentifier))
                .Select(package => new ListedPackage(package.PackageIdentifier.Trim(), source.SourceDetails!.Name, string.IsNullOrWhiteSpace(package.Version) ? null : package.Version.Trim())))
            .DistinctBy(package => package.PackageId, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    /// <summary>Lo que hay que instalar al importar: lo de la lista que no está ya instalado.</summary>
    public static IReadOnlyList<ListedPackage> Missing(IReadOnlyList<ListedPackage> listed, IEnumerable<PackageLink> installed)
    {
        ArgumentNullException.ThrowIfNull(listed);
        ArgumentNullException.ThrowIfNull(installed);
        var have = installed.Select(link => link.PackageId).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return listed.Where(package => !have.Contains(package.PackageId)).ToList();
    }
}

internal sealed record ExportFile(
    [property: JsonPropertyName("$schema")] string? Schema,
    string? CreationDate,
    List<ExportSource>? Sources,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? WinGetVersion);

internal sealed record ExportSource(List<ExportPackage>? Packages, SourceDetails? SourceDetails);

internal sealed record ExportPackage(
    string PackageIdentifier,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Version);

internal sealed record SourceDetails(string Argument, string Identifier, string Name, string Type);

[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(ExportFile))]
internal sealed partial class PackageListJsonContext : JsonSerializerContext
{
}
