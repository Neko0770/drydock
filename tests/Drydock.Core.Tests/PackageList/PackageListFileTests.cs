using System.Text.Json;
using Drydock.Core.PackageList;
using Drydock.Core.Updates;

namespace Drydock.Core.Tests.PackageList;

public class PackageListFileTests
{
    private static readonly PackageLink[] Links =
    [
        new("a", "7zip.7zip", "26.06", CatalogName: "winget"),
        new("b", "9NBLGGH4NNS1", "1.0", CatalogName: "msstore"),
        new("c", "Otra.Cosa", "1.0", CatalogName: "mi-catalogo"),
        new("d", "7zip.7zip", "26.06", CatalogName: "winget"),
    ];

    [Fact]
    public void Exports_and_reads_back_the_same_packages()
    {
        var listed = PackageListFile.FromLinks(Links, includeVersions: false);

        var json = PackageListFile.Write(listed, new DateTimeOffset(2026, 12, 22, 12, 0, 0, TimeSpan.Zero));
        var read = PackageListFile.Read(json);

        Assert.Contains(PackageListFile.Schema, json, StringComparison.Ordinal);
        Assert.Equal(2, read.Count); // Sin repetir y sin el catálogo que winget import no conocería
        Assert.Contains(read, package => package is { PackageId: "7zip.7zip", CatalogName: "winget", Version: null });
        Assert.Contains(read, package => package is { PackageId: "9NBLGGH4NNS1", CatalogName: "msstore" });
    }

    [Fact]
    public void Reads_a_list_made_by_winget_export()
    {
        const string json = """
            {
              "$schema" : "https://aka.ms/winget-packages.schema.2.0.json",
              "CreationDate" : "2026-12-01T10:00:00.000-00:00",
              "Sources" : [
                {
                  "Packages" : [ { "PackageIdentifier" : "Git.Git", "Version" : "2.56.1" }, { "PackageIdentifier" : "BlenderFoundation.Blender" } ],
                  "SourceDetails" : { "Argument" : "https://cdn.winget.microsoft.com/cache", "Identifier" : "Microsoft.Winget.Source_8wekyb3d8bbwe", "Name" : "winget", "Type" : "Microsoft.PreIndexed.Package" }
                }
              ],
              "WinGetVersion" : "1.30.320"
            }
            """;

        var read = PackageListFile.Read(json);

        Assert.Equal(2, read.Count);
        Assert.Equal("2.56.1", read.Single(package => package.PackageId == "Git.Git").Version);
    }

    [Fact]
    public void Importing_only_installs_what_is_missing()
    {
        var listed = new[] { new ListedPackage("7zip.7zip", "winget"), new ListedPackage("Git.Git", "winget") };

        var missing = PackageListFile.Missing(listed, Links);

        Assert.Equal("Git.Git", Assert.Single(missing).PackageId);
    }

    [Fact]
    public void A_file_that_is_not_a_list_is_an_error() =>
        Assert.ThrowsAny<JsonException>(() => PackageListFile.Read("esto no es json"));
}
