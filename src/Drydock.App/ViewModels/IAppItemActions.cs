using Drydock.Core.Apps;

namespace Drydock.App.ViewModels;

/// <summary>
/// Lo que se puede hacer con una app desde su tarjeta, su fila o su página de detalles.
/// Lo hace la ventana principal (<see cref="MainViewModel"/>); la tarjeta solo lo pide.
/// </summary>
public interface IAppItemActions
{
    bool CanLaunch(InstalledApp app);

    void OpenDetails(AppItemViewModel item);

    void Launch(AppItemViewModel item);

    void OpenFolder(AppItemViewModel item);

    void OpenWebsite(AppItemViewModel item);

    Task UninstallAsync(AppItemViewModel item);

    Task UpdateAsync(AppItemViewModel item);
}
