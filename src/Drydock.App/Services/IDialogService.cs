namespace Drydock.App.Services;

/// <summary>
/// Diálogos para el usuario. Los ViewModels los piden a través de esta interfaz
/// en lugar de crear ventanas, así no dependen de la interfaz gráfica.
/// </summary>
public interface IDialogService
{
    /// <summary>Pregunta algo con dos botones. Devuelve <c>true</c> solo si el usuario confirma.</summary>
    Task<bool> ConfirmAsync(string title, string message, string confirmText, string cancelText);
}
