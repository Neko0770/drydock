using Drydock.Core.Apps;

namespace Drydock.Core.Tests.Fakes;

/// <summary>Crea apps inventadas para los tests, con valores por defecto razonables.</summary>
internal static class TestApps
{
    public static InstalledApp Create(
        string name,
        string? id = null,
        string? version = "1.0",
        string? publisher = "Example Corp",
        string? installLocation = null,
        long? estimatedSizeBytes = null,
        DateOnly? installDate = null,
        AppSource source = AppSource.Registry,
        InstallScope scope = InstallScope.Machine,
        bool isSystemComponent = false) => new()
        {
            Id = id ?? $"test:{name}",
            Name = name,
            Version = version,
            Publisher = publisher,
            InstallLocation = installLocation,
            EstimatedSizeBytes = estimatedSizeBytes,
            InstallDate = installDate,
            Source = source,
            Scope = scope,
            IsSystemComponent = isSystemComponent,
        };
}
