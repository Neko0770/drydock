namespace Drydock.Core.SelfUpdate;

/// <summary>Una versión nueva de Drydock publicada en las releases de GitHub.</summary>
/// <param name="Version">La versión nueva, por ejemplo <c>0.2.0</c>.</param>
/// <param name="Notes">Las notas de la versión (Markdown), si las tiene.</param>
/// <param name="IsMandatory">Es obligatoria: se instala aunque el usuario no tenga activadas las actualizaciones automáticas.</param>
public sealed record SelfUpdateInfo(string Version, string? Notes, bool IsMandatory);

/// <summary>Qué hacer con una versión nueva de Drydock.</summary>
public enum SelfUpdateAction
{
    /// <summary>Descargarla sin preguntar e instalarla al cerrar Drydock (o al pulsar «Reiniciar ahora»).</summary>
    InstallInBackground,

    /// <summary>Avisar y que el usuario elija si actualiza.</summary>
    Ask,
}

/// <summary>
/// Actualiza el propio Drydock (lo hace Velopack en <c>Drydock.Windows</c>). Solo funciona en la versión
/// instalada o la portable: ejecutándolo desde Rider, <see cref="IsInstalled"/> es <c>false</c>.
/// </summary>
public interface ISelfUpdater
{
    bool IsInstalled { get; }

    /// <summary>La versión que se está ejecutando, si se sabe.</summary>
    string? CurrentVersion { get; }

    /// <summary>Busca una versión nueva. <c>null</c> si Drydock está al día.</summary>
    Task<SelfUpdateInfo?> CheckAsync(CancellationToken cancellationToken = default);

    /// <summary>Descarga la última versión encontrada por <see cref="CheckAsync"/>. El progreso va de 0 a 100.</summary>
    Task DownloadAsync(IProgress<int>? progress = null, CancellationToken cancellationToken = default);

    /// <summary>Instala la versión descargada y vuelve a abrir Drydock.</summary>
    void ApplyAndRestart();

    /// <summary>Deja preparada la instalación para cuando Drydock se cierre (sin volver a abrirlo).</summary>
    void ApplyOnExit();
}

/// <summary>Las reglas de las actualizaciones de Drydock (decisión de Angel, F6).</summary>
public static class SelfUpdateRules
{
    /// <summary>
    /// La marca que se pone en las notas de una release para que sea obligatoria
    /// (por ejemplo, un arreglo de seguridad). Es un comentario de Markdown: en GitHub no se ve.
    /// </summary>
    public const string MandatoryMarker = "<!-- drydock:obligatoria -->";

    /// <summary>Las notas llevan la marca de obligatoria.</summary>
    public static bool IsMandatory(string? notes) =>
        notes is not null && notes.Contains(MandatoryMarker, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Con las actualizaciones automáticas activadas, o si la versión es obligatoria, se descarga sola y se
    /// instala al cerrar; si no, se avisa y decide el usuario. Nunca se reinicia Drydock sin que el usuario lo pida.
    /// </summary>
    public static SelfUpdateAction Decide(bool autoUpdate, SelfUpdateInfo update)
    {
        ArgumentNullException.ThrowIfNull(update);
        return autoUpdate || update.IsMandatory ? SelfUpdateAction.InstallInBackground : SelfUpdateAction.Ask;
    }
}
