using Drydock.Core.Notifications;
using Microsoft.Win32;
using Windows.UI.Notifications;

namespace Drydock.Windows.Notifications;

/// <summary>
/// Notificaciones de Windows (las del centro de notificaciones). Una app sin paquete MSIX tiene que registrar
/// antes un identificador (AUMID) con su nombre en <c>HKCU\Software\Classes\AppUserModelId</c>.
/// </summary>
public sealed class WindowsToastNotifier : INotifier
{
    /// <summary>Identificador de Drydock para Windows. Esta clave del registro se borrará al desinstalar (F6).</summary>
    public const string AppUserModelId = "Neko0770.Drydock";

    private bool _registered;

    public void Show(string title, string message)
    {
        try
        {
            EnsureRegistered();

            var content = ToastNotificationManager.GetTemplateContent(ToastTemplateType.ToastText02);
            var texts = content.GetElementsByTagName("text");
            texts[0].AppendChild(content.CreateTextNode(title));
            texts[1].AppendChild(content.CreateTextNode(message));

            ToastNotificationManager.CreateToastNotifier(AppUserModelId).Show(new ToastNotification(content));
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            // Notificaciones desactivadas o Windows sin soporte: no pasa nada, la ventana también avisa
        }
    }

    private void EnsureRegistered()
    {
        if (_registered)
        {
            return;
        }

        using var key = Registry.CurrentUser.CreateSubKey($@"Software\Classes\AppUserModelId\{AppUserModelId}");
        key.SetValue("DisplayName", "Drydock");
        _registered = true;
    }
}
