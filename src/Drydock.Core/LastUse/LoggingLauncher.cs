using Drydock.Core.Apps;

namespace Drydock.Core.LastUse;

/// <summary>Envuelve el lanzador: al abrir una app desde Drydock, lo apunta como último uso.</summary>
public sealed class LoggingLauncher(IAppLauncher inner, ILaunchLog log, TimeProvider time) : IAppLauncher
{
    public bool CanLaunch(InstalledApp app) => inner.CanLaunch(app);

    public void Launch(InstalledApp app)
    {
        ArgumentNullException.ThrowIfNull(app);
        inner.Launch(app);
        try
        {
            log.Record(app.Id, time.GetUtcNow());
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // Si no se puede apuntar, la app se ha abierto igual
        }
    }
}
