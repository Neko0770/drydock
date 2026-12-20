using Drydock.Core.Apps;

namespace Drydock.Core.Tests.Fakes;

/// <summary>Fuente de apps falsa: devuelve una lista fija o lanza el error que le digas.</summary>
internal sealed class FakeAppSource(string name, IReadOnlyList<InstalledApp> apps, Exception? error = null) : IAppSource
{
    public string Name { get; } = name;

    public Task<IReadOnlyList<InstalledApp>> GetInstalledAppsAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return error is null ? Task.FromResult(apps) : Task.FromException<IReadOnlyList<InstalledApp>>(error);
    }
}
