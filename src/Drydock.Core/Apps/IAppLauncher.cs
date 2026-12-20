namespace Drydock.Core.Apps;

/// <summary>Abre apps instaladas.</summary>
public interface IAppLauncher
{
    /// <summary>Indica si Drydock sabe cómo abrir esta app.</summary>
    bool CanLaunch(InstalledApp app);

    /// <summary>Abre la app. Solo se llama si <see cref="CanLaunch"/> devuelve <c>true</c>.</summary>
    void Launch(InstalledApp app);
}
