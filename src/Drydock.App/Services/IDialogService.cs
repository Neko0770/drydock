namespace Drydock.App.Services;

/// <summary>
/// Diálogos para el usuario. Los ViewModels los piden a través de esta interfaz
/// en lugar de crear ventanas, así no dependen de la interfaz gráfica.
/// </summary>
public interface IDialogService
{
    /// <summary>Pregunta algo con dos botones. Devuelve <c>true</c> solo si el usuario confirma.</summary>
    /// <param name="details">Texto largo opcional (por ejemplo, notas de versión) que se enseña con barra de desplazamiento y se puede copiar.</param>
    Task<bool> ConfirmAsync(string title, string message, string confirmText, string cancelText, string? details = null);

    /// <summary>Enseña la ventana de residuos. Devuelve lo marcado, o <c>null</c> si el usuario cancela.</summary>
    Task<IReadOnlyList<Drydock.Core.Leftovers.Leftover>?> ChooseLeftoversAsync(ViewModels.LeftoversViewModel leftovers);

    /// <summary>Pide dónde guardar un archivo JSON. Devuelve la ruta, o <c>null</c> si el usuario cancela.</summary>
    Task<string?> PickSaveFileAsync(string title, string suggestedName);

    /// <summary>Pide un archivo JSON para abrir. Devuelve la ruta, o <c>null</c> si el usuario cancela.</summary>
    Task<string?> PickOpenFileAsync(string title);
}
