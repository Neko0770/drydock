using Drydock.Core.Startup;
using Drydock.Windows.Elevation;

namespace Drydock.Windows.Startup;

/// <summary>El gestor de inicio: lo del usuario se cambia aquí; lo de la máquina, con el helper elevado (un UAC).</summary>
public sealed class StartupManager(ElevatedQuarantineOperations elevated, TimeProvider time) : IStartupManager
{
    public Task<IReadOnlyList<StartupEntry>> ReadAsync(CancellationToken cancellationToken = default) =>
        Task.Run(StartupRegistry.Read, cancellationToken);

    public async Task<StartupChangeResult> SetEnabledAsync(StartupEntry entry, bool enable, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entry);
        var change = new StartupChange(entry.Location, entry.Name, enable);
        if (StartupRules.IsMachine(entry.Location))
        {
            return await elevated.ChangeStartupAsync(change, cancellationToken);
        }

        var error = await Task.Run(() => StartupRegistry.Apply(change, time.GetUtcNow()), cancellationToken);
        return new StartupChangeResult(error is null, Error: error);
    }
}
