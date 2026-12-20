using System.ComponentModel;
using System.Globalization;
using System.Resources;

namespace Drydock.App.Localization;

/// <summary>
/// Los textos de la interfaz en el idioma elegido. Las vistas se enlazan a sus propiedades
/// (por ejemplo, <c>{Binding Loc.SearchLabel}</c>); al cambiar de idioma, avisa de que han cambiado
/// todas y la ventana se actualiza sola, sin reiniciar.
/// Los textos están en <c>Strings.resx</c> (inglés), <c>Strings.es.resx</c> y <c>Strings.ca.resx</c>.
/// </summary>
public sealed class Localizer : INotifyPropertyChanged
{
    private static readonly ResourceManager Resources = new("Drydock.App.Localization.Strings", typeof(Localizer).Assembly);

    // Nombres de todas las propiedades de texto, para avisar a la interfaz cuando cambia el idioma
    private static readonly string[] TextNames =
    [
        nameof(AppTitle),
        nameof(SearchLabel),
        nameof(SourceAll),
        nameof(SourceRegistry),
        nameof(SourceMsix),
        nameof(ShowSystemComponents),
        nameof(SortLabel),
        nameof(SortName),
        nameof(SortPublisher),
        nameof(SortSize),
        nameof(SortInstallDate),
        nameof(Descending),
        nameof(Refresh),
        nameof(LanguageLabel),
        nameof(DetailsPublisher),
        nameof(DetailsVersion),
        nameof(DetailsInstallDate),
        nameof(DetailsLocation),
        nameof(DetailsSize),
        nameof(DetailsSource),
        nameof(DetailsScope),
        nameof(ScopeMachine),
        nameof(ScopeUser),
        nameof(Unknown),
        nameof(Calculating),
        nameof(SystemComponentBadge),
        nameof(Open),
        nameof(Uninstall),
        nameof(Cancel),
        nameof(NoSelection),
        nameof(StatusLoading),
        nameof(StatusCountFormat),
        nameof(StatusSourceFailedFormat),
        nameof(ConfirmUninstallTitle),
        nameof(ConfirmUninstallMessageFormat),
        nameof(UninstallingFormat),
        nameof(UninstallCompletedFormat),
        nameof(UninstallRebootFormat),
        nameof(UninstallCancelledFormat),
        nameof(UninstallFailedFormat),
        nameof(OpenFailedFormat),
        nameof(OnlyWithUpdates),
        nameof(CheckUpdates),
        nameof(UpdateAll),
        nameof(Update),
        nameof(SkipVersion),
        nameof(NeverUpdate),
        nameof(DetailsNewVersion),
        nameof(UpdateBadgeFormat),
        nameof(UnknownVersionUpdateFormat),
        nameof(StatusCheckingUpdates),
        nameof(StatusUpdatesFormat),
        nameof(StatusStartFailedFormat),
        nameof(Settings),
        nameof(Back),
        nameof(SettingsGeneral),
        nameof(SettingsUpdates),
        nameof(CheckIntervalLabel),
        nameof(StatusWinGetMissing),
        nameof(InstallWinGet),
        nameof(StatusWinGetFailedFormat),
        nameof(ConfirmUpdateTitle),
        nameof(ConfirmUpdateMessageFormat),
        nameof(ConfirmUpdateAllMessageFormat),
        nameof(ReleaseNotesLabel),
        nameof(NoReleaseNotes),
        nameof(ReleaseNotesLinkFormat),
        nameof(ConfirmSkipTitle),
        nameof(ConfirmSkipMessageFormat),
        nameof(ConfirmNeverTitle),
        nameof(ConfirmNeverMessageFormat),
        nameof(IgnoredUpdates),
        nameof(IgnoredNone),
        nameof(IgnoredNever),
        nameof(IgnoredSkipFormat),
        nameof(StopIgnoring),
        nameof(QueueTitle),
        nameof(QueueEmpty),
        nameof(QueuePause),
        nameof(QueueResume),
        nameof(QueuePaused),
        nameof(QueueCancelCurrent),
        nameof(QueueClearFinished),
        nameof(QueueMoveUp),
        nameof(QueueMoveDown),
        nameof(QueueRemove),
        nameof(QueueRetry),
        nameof(QueueAddedFormat),
        nameof(QueueAlreadyFormat),
        nameof(StatePending),
        nameof(StateRunning),
        nameof(StateCompleted),
        nameof(StateRebootRequired),
        nameof(StateFailed),
        nameof(StateCancelled),
        nameof(StageWaiting),
        nameof(StageDownloading),
        nameof(StageInstalling),
        nameof(StageFinishing),
        nameof(RunInBackground),
        nameof(TrayOpen),
        nameof(TrayExit),
        nameof(NotifyUpdatesTitle),
        nameof(NotifyUpdatesMessageFormat),
        nameof(NotifyQueueTitle),
        nameof(NotifyQueueMessageFormat),
    ];

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Idioma actual de la interfaz.</summary>
    public CultureInfo Culture { get; private set; } = CultureInfo.CurrentUICulture;

    /// <summary>Cambia el idioma de toda la app al momento.</summary>
    public void SetLanguage(string languageCode)
    {
        var culture = CultureInfo.GetCultureInfo(languageCode);
        Culture = culture;

        // Así también las fechas y los números salen con el formato del idioma
        CultureInfo.CurrentCulture = culture;
        CultureInfo.CurrentUICulture = culture;
        CultureInfo.DefaultThreadCurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;

        // Se avisa de cada texto por su nombre: la interfaz vuelve a leerlos todos
        OnPropertyChanged(nameof(Culture));
        foreach (var name in TextNames)
        {
            OnPropertyChanged(name);
        }
    }

    /// <summary>Rellena un texto con huecos ({0}, {1}…) usando el formato del idioma actual.</summary>
    public string Format(string format, params object?[] arguments) => string.Format(Culture, format, arguments);

    private string Get(string key) => Resources.GetString(key, Culture) ?? key;

    private void OnPropertyChanged(string propertyName) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

    // --- Un texto por clave de Strings.resx (el comentario es el texto en español) ---

    /// <summary>Drydock</summary>
    public string AppTitle => Get(nameof(AppTitle));

    /// <summary>Buscar:</summary>
    public string SearchLabel => Get(nameof(SearchLabel));

    /// <summary>Todos los orígenes</summary>
    public string SourceAll => Get(nameof(SourceAll));

    /// <summary>Programas</summary>
    public string SourceRegistry => Get(nameof(SourceRegistry));

    /// <summary>Microsoft Store</summary>
    public string SourceMsix => Get(nameof(SourceMsix));

    /// <summary>Mostrar componentes del sistema</summary>
    public string ShowSystemComponents => Get(nameof(ShowSystemComponents));

    /// <summary>Ordenar por:</summary>
    public string SortLabel => Get(nameof(SortLabel));

    /// <summary>Nombre</summary>
    public string SortName => Get(nameof(SortName));

    /// <summary>Editor</summary>
    public string SortPublisher => Get(nameof(SortPublisher));

    /// <summary>Tamaño</summary>
    public string SortSize => Get(nameof(SortSize));

    /// <summary>Fecha de instalación</summary>
    public string SortInstallDate => Get(nameof(SortInstallDate));

    /// <summary>Descendente</summary>
    public string Descending => Get(nameof(Descending));

    /// <summary>Actualizar lista</summary>
    public string Refresh => Get(nameof(Refresh));

    /// <summary>Idioma:</summary>
    public string LanguageLabel => Get(nameof(LanguageLabel));

    /// <summary>Editor</summary>
    public string DetailsPublisher => Get(nameof(DetailsPublisher));

    /// <summary>Versión</summary>
    public string DetailsVersion => Get(nameof(DetailsVersion));

    /// <summary>Instalada el</summary>
    public string DetailsInstallDate => Get(nameof(DetailsInstallDate));

    /// <summary>Ubicación</summary>
    public string DetailsLocation => Get(nameof(DetailsLocation));

    /// <summary>Tamaño</summary>
    public string DetailsSize => Get(nameof(DetailsSize));

    /// <summary>Origen</summary>
    public string DetailsSource => Get(nameof(DetailsSource));

    /// <summary>Instalada para</summary>
    public string DetailsScope => Get(nameof(DetailsScope));

    /// <summary>Todos los usuarios</summary>
    public string ScopeMachine => Get(nameof(ScopeMachine));

    /// <summary>Solo este usuario</summary>
    public string ScopeUser => Get(nameof(ScopeUser));

    /// <summary>Desconocido</summary>
    public string Unknown => Get(nameof(Unknown));

    /// <summary>Calculando…</summary>
    public string Calculating => Get(nameof(Calculating));

    /// <summary>Componente del sistema</summary>
    public string SystemComponentBadge => Get(nameof(SystemComponentBadge));

    /// <summary>Abrir</summary>
    public string Open => Get(nameof(Open));

    /// <summary>Desinstalar</summary>
    public string Uninstall => Get(nameof(Uninstall));

    /// <summary>Cancelar</summary>
    public string Cancel => Get(nameof(Cancel));

    /// <summary>Selecciona una app para ver sus detalles.</summary>
    public string NoSelection => Get(nameof(NoSelection));

    /// <summary>Buscando las apps instaladas…</summary>
    public string StatusLoading => Get(nameof(StatusLoading));

    /// <summary>Mostrando {0} de {1} apps</summary>
    public string StatusCountFormat => Get(nameof(StatusCountFormat));

    /// <summary>No se pudieron leer algunas apps ({0}).</summary>
    public string StatusSourceFailedFormat => Get(nameof(StatusSourceFailedFormat));

    /// <summary>Desinstalar app</summary>
    public string ConfirmUninstallTitle => Get(nameof(ConfirmUninstallTitle));

    /// <summary>¿Quieres desinstalar {0}?</summary>
    public string ConfirmUninstallMessageFormat => Get(nameof(ConfirmUninstallMessageFormat));

    /// <summary>Desinstalando {0}…</summary>
    public string UninstallingFormat => Get(nameof(UninstallingFormat));

    /// <summary>{0} se ha desinstalado.</summary>
    public string UninstallCompletedFormat => Get(nameof(UninstallCompletedFormat));

    /// <summary>{0} se ha desinstalado. Reinicia Windows para terminar.</summary>
    public string UninstallRebootFormat => Get(nameof(UninstallRebootFormat));

    /// <summary>Se canceló la desinstalación de {0}.</summary>
    public string UninstallCancelledFormat => Get(nameof(UninstallCancelledFormat));

    /// <summary>El desinstalador de {0} terminó con un error ({1}).</summary>
    public string UninstallFailedFormat => Get(nameof(UninstallFailedFormat));

    /// <summary>No se pudo abrir {0}: {1}</summary>
    public string OpenFailedFormat => Get(nameof(OpenFailedFormat));

    /// <summary>Solo con actualización</summary>
    public string OnlyWithUpdates => Get(nameof(OnlyWithUpdates));

    /// <summary>Buscar actualizaciones</summary>
    public string CheckUpdates => Get(nameof(CheckUpdates));

    /// <summary>Actualizar todo</summary>
    public string UpdateAll => Get(nameof(UpdateAll));

    /// <summary>Actualizar</summary>
    public string Update => Get(nameof(Update));

    /// <summary>Saltar esta versión</summary>
    public string SkipVersion => Get(nameof(SkipVersion));

    /// <summary>No actualizar nunca</summary>
    public string NeverUpdate => Get(nameof(NeverUpdate));

    /// <summary>Versión nueva</summary>
    public string DetailsNewVersion => Get(nameof(DetailsNewVersion));

    /// <summary>Actualización: {0}</summary>
    public string UpdateBadgeFormat => Get(nameof(UpdateBadgeFormat));

    /// <summary>{0} (no se sabe la versión instalada: puede que haya actualización)</summary>
    public string UnknownVersionUpdateFormat => Get(nameof(UnknownVersionUpdateFormat));

    /// <summary>Buscando actualizaciones…</summary>
    public string StatusCheckingUpdates => Get(nameof(StatusCheckingUpdates));

    /// <summary>{0} actualizaciones disponibles (WinGet ha leído {1} apps).</summary>
    public string StatusUpdatesFormat => Get(nameof(StatusUpdatesFormat));

    /// <summary>No se pudo poner en marcha la parte de actualizaciones ({0}).</summary>
    public string StatusStartFailedFormat => Get(nameof(StatusStartFailedFormat));

    /// <summary>Ajustes</summary>
    public string Settings => Get(nameof(Settings));

    /// <summary>Volver</summary>
    public string Back => Get(nameof(Back));

    /// <summary>General</summary>
    public string SettingsGeneral => Get(nameof(SettingsGeneral));

    /// <summary>Actualizaciones</summary>
    public string SettingsUpdates => Get(nameof(SettingsUpdates));

    /// <summary>Buscar actualizaciones cada:</summary>
    public string CheckIntervalLabel => Get(nameof(CheckIntervalLabel));

    /// <summary>WinGet no está instalado, así que Drydock no puede buscar actualizaciones.</summary>
    public string StatusWinGetMissing => Get(nameof(StatusWinGetMissing));

    /// <summary>Instalar App Installer</summary>
    public string InstallWinGet => Get(nameof(InstallWinGet));

    /// <summary>No se pudieron buscar actualizaciones ({0}).</summary>
    public string StatusWinGetFailedFormat => Get(nameof(StatusWinGetFailedFormat));

    /// <summary>Actualizar app</summary>
    public string ConfirmUpdateTitle => Get(nameof(ConfirmUpdateTitle));

    /// <summary>¿Quieres actualizar {0} de la versión {1} a la {2}?</summary>
    public string ConfirmUpdateMessageFormat => Get(nameof(ConfirmUpdateMessageFormat));

    /// <summary>¿Quieres añadir {0} actualizaciones a la cola?</summary>
    public string ConfirmUpdateAllMessageFormat => Get(nameof(ConfirmUpdateAllMessageFormat));

    /// <summary>Notas de la versión</summary>
    public string ReleaseNotesLabel => Get(nameof(ReleaseNotesLabel));

    /// <summary>Esta versión no trae notas.</summary>
    public string NoReleaseNotes => Get(nameof(NoReleaseNotes));

    /// <summary>Más información: {0}</summary>
    public string ReleaseNotesLinkFormat => Get(nameof(ReleaseNotesLinkFormat));

    /// <summary>Saltar versión</summary>
    public string ConfirmSkipTitle => Get(nameof(ConfirmSkipTitle));

    /// <summary>¿Saltar la versión {1} de {0}? Se volverá a ofrecer cuando salga una más nueva.</summary>
    public string ConfirmSkipMessageFormat => Get(nameof(ConfirmSkipMessageFormat));

    /// <summary>No actualizar nunca</summary>
    public string ConfirmNeverTitle => Get(nameof(ConfirmNeverTitle));

    /// <summary>¿No actualizar nunca {0}? Lo puedes deshacer en la lista de actualizaciones ignoradas.</summary>
    public string ConfirmNeverMessageFormat => Get(nameof(ConfirmNeverMessageFormat));

    /// <summary>Actualizaciones ignoradas</summary>
    public string IgnoredUpdates => Get(nameof(IgnoredUpdates));

    /// <summary>No hay actualizaciones ignoradas.</summary>
    public string IgnoredNone => Get(nameof(IgnoredNone));

    /// <summary>No se actualiza nunca</summary>
    public string IgnoredNever => Get(nameof(IgnoredNever));

    /// <summary>Salta la versión {0}</summary>
    public string IgnoredSkipFormat => Get(nameof(IgnoredSkipFormat));

    /// <summary>Dejar de ignorar</summary>
    public string StopIgnoring => Get(nameof(StopIgnoring));

    /// <summary>Cola de actualizaciones</summary>
    public string QueueTitle => Get(nameof(QueueTitle));

    /// <summary>La cola está vacía.</summary>
    public string QueueEmpty => Get(nameof(QueueEmpty));

    /// <summary>Pausar</summary>
    public string QueuePause => Get(nameof(QueuePause));

    /// <summary>Reanudar</summary>
    public string QueueResume => Get(nameof(QueueResume));

    /// <summary>En pausa: la actualización en curso termina, pero no empieza la siguiente.</summary>
    public string QueuePaused => Get(nameof(QueuePaused));

    /// <summary>Cancelar la actual</summary>
    public string QueueCancelCurrent => Get(nameof(QueueCancelCurrent));

    /// <summary>Quitar las terminadas</summary>
    public string QueueClearFinished => Get(nameof(QueueClearFinished));

    /// <summary>Subir</summary>
    public string QueueMoveUp => Get(nameof(QueueMoveUp));

    /// <summary>Bajar</summary>
    public string QueueMoveDown => Get(nameof(QueueMoveDown));

    /// <summary>Quitar</summary>
    public string QueueRemove => Get(nameof(QueueRemove));

    /// <summary>Reintentar</summary>
    public string QueueRetry => Get(nameof(QueueRetry));

    /// <summary>{0} se ha añadido a la cola de actualizaciones.</summary>
    public string QueueAddedFormat => Get(nameof(QueueAddedFormat));

    /// <summary>{0} ya está en la cola.</summary>
    public string QueueAlreadyFormat => Get(nameof(QueueAlreadyFormat));

    /// <summary>Esperando</summary>
    public string StatePending => Get(nameof(StatePending));

    /// <summary>Actualizando</summary>
    public string StateRunning => Get(nameof(StateRunning));

    /// <summary>Actualizada</summary>
    public string StateCompleted => Get(nameof(StateCompleted));

    /// <summary>Actualizada (reinicia Windows para terminar)</summary>
    public string StateRebootRequired => Get(nameof(StateRebootRequired));

    /// <summary>Ha fallado</summary>
    public string StateFailed => Get(nameof(StateFailed));

    /// <summary>Cancelada</summary>
    public string StateCancelled => Get(nameof(StateCancelled));

    /// <summary>Esperando a WinGet…</summary>
    public string StageWaiting => Get(nameof(StageWaiting));

    /// <summary>Descargando…</summary>
    public string StageDownloading => Get(nameof(StageDownloading));

    /// <summary>Instalando…</summary>
    public string StageInstalling => Get(nameof(StageInstalling));

    /// <summary>Terminando…</summary>
    public string StageFinishing => Get(nameof(StageFinishing));

    /// <summary>Seguir en la bandeja del sistema al cerrar</summary>
    public string RunInBackground => Get(nameof(RunInBackground));

    /// <summary>Abrir Drydock</summary>
    public string TrayOpen => Get(nameof(TrayOpen));

    /// <summary>Salir</summary>
    public string TrayExit => Get(nameof(TrayExit));

    /// <summary>Hay actualizaciones</summary>
    public string NotifyUpdatesTitle => Get(nameof(NotifyUpdatesTitle));

    /// <summary>{0} nuevas: {1}</summary>
    public string NotifyUpdatesMessageFormat => Get(nameof(NotifyUpdatesMessageFormat));

    /// <summary>Cola de actualizaciones terminada</summary>
    public string NotifyQueueTitle => Get(nameof(NotifyQueueTitle));

    /// <summary>{0} actualizadas, {1} con problemas.</summary>
    public string NotifyQueueMessageFormat => Get(nameof(NotifyQueueMessageFormat));
}
