namespace Drydock.Core.Apps;

/// <summary>Desinstala apps con su desinstalador oficial.</summary>
public interface IAppUninstaller
{
    /// <summary>Indica si esta app se puede desinstalar desde Drydock.</summary>
    bool CanUninstall(InstalledApp app);

    /// <summary>Lanza el desinstalador oficial y espera a que termine.</summary>
    Task<UninstallResult> UninstallAsync(InstalledApp app, CancellationToken cancellationToken = default);
}
