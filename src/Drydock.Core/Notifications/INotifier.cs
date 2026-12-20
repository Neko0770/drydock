namespace Drydock.Core.Notifications;

/// <summary>Enseña un aviso al usuario aunque la ventana de Drydock no esté a la vista.</summary>
public interface INotifier
{
    /// <summary>Enseña el aviso. Si no se puede (notificaciones desactivadas…), no hace nada: avisar nunca es imprescindible.</summary>
    void Show(string title, string message);
}
