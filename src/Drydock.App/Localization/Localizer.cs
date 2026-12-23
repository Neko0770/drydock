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
        nameof(LeftoversTitleFormat),
        nameof(LeftoversIntroFormat),
        nameof(LeftoversNoneFormat),
        nameof(ShowMoreFormat),
        nameof(ShowLess),
        nameof(MoveToQuarantine),
        nameof(Simulate),
        nameof(SimulationNotice),
        nameof(ConfidenceHigh),
        nameof(ConfidenceMedium),
        nameof(ConfidenceLow),
        nameof(ReasonInstallFolder),
        nameof(ReasonUninstallEntry),
        nameof(ReasonNamedAfterApp),
        nameof(ReasonNamedAfterPublisher),
        nameof(NeedsAdmin),
        nameof(KindFolder),
        nameof(KindFile),
        nameof(KindRegistry),
        nameof(ScanningLeftovers),
        nameof(StillInstalledFormat),
        nameof(QuarantineDoneFormat),
        nameof(QuarantineFailedFormat),
        nameof(QuarantineAdminCancelled),
        nameof(SimulationDoneFormat),
        nameof(SimulationMode),
        nameof(QuarantineTitle),
        nameof(QuarantineEmpty),
        nameof(QuarantineRetentionLabel),
        nameof(RetentionOneDay),
        nameof(RetentionDaysFormat),
        nameof(RetentionForever),
        nameof(QuarantineEntryFormat),
        nameof(Restore),
        nameof(DeleteNow),
        nameof(ConfirmDeleteQuarantineTitle),
        nameof(ConfirmDeleteQuarantineMessageFormat),
        nameof(RestoreDoneFormat),
        nameof(RestoreFailedFormat),
        nameof(DeleteDoneFormat),
        nameof(QuarantineLoadFailedFormat),
        nameof(UninstallCheckedFormat),
        nameof(ConfirmBatchUninstallMessageFormat),
        nameof(BatchUninstallingFormat),
        nameof(BatchDoneFormat),
        nameof(SearchPlaceholder),
        nameof(CreatingRestorePoint),
        nameof(RestorePointUninstallFormat),
        nameof(RestorePointUpdateFormat),
        nameof(RestorePointCancelled),
        nameof(RestorePointFailedFormat),
        nameof(HistoryTitle),
        nameof(HistoryEmpty),
        nameof(RestorePointToggle),
        nameof(SafePointsSpaceFormat),
        nameof(HistoryLoadFailedFormat),
        nameof(HistoryUninstallFormat),
        nameof(HistoryUpdateFormat),
        nameof(HistoryUndoFormat),
        nameof(HistoryFailed),
        nameof(HistoryCancelled),
        nameof(HistoryUndone),
        nameof(HistoryNoSafePoint),
        nameof(Undo),
        nameof(ConfirmUndoTitle),
        nameof(ConfirmUndoMessageFormat),
        nameof(UndoLevelFull),
        nameof(UndoLevelPartial),
        nameof(UndoLimitUnknownVersion),
        nameof(UndoLimitInstallerNotSaved),
        nameof(UndoLimitCannotReinstall),
        nameof(UndoLimitMsix),
        nameof(UndoLimitNoConfiguration),
        nameof(UndoLimitMachineConfiguration),
        nameof(UndoingFormat),
        nameof(UndoDoneFormat),
        nameof(UndoPartlyFormat),
        nameof(UndoRebootFormat),
        nameof(UndoCancelledFormat),
        nameof(UndoFailedFormat),
        nameof(SavingSafePointFormat),
        nameof(UndoNotReinstalledFormat),
        nameof(UndoLatestFormat),
        nameof(UndoAlsoQuarantine),
        nameof(HistoryCannotUndoFormat),
        nameof(SortLastUse),
        nameof(DetailsLastUse),
        nameof(OnlyForgotten),
        nameof(OnlyForgottenTip),
        nameof(LastUseUnknown),
        nameof(LastUseToday),
        nameof(LastUseYesterday),
        nameof(LastUseDaysFormat),
        nameof(LastUseFormat),
        nameof(LastUseSourceDrydock),
        nameof(LastUseSourceUserAssist),
        nameof(LastUseSourceBam),
        nameof(LastUseSourcePrefetch),
        nameof(StartupTitle),
        nameof(PreciseLastUse),
        nameof(PreciseLastUseHelp),
        nameof(StartupHelp),
        nameof(StartupEmpty),
        nameof(StartupDetailsFormat),
        nameof(StartupUserRun),
        nameof(StartupMachineRun),
        nameof(StartupUserFolder),
        nameof(StartupCommonFolder),
        nameof(StartupEnabledFormat),
        nameof(StartupDisabledFormat),
        nameof(StartupAdminCancelled),
        nameof(StartupFailedFormat),
        nameof(ListTitle),
        nameof(ListHelp),
        nameof(ExportList),
        nameof(ImportList),
        nameof(ExportTitle),
        nameof(ImportTitle),
        nameof(ExportNothing),
        nameof(ExportDoneFormat),
        nameof(ListFileFailedFormat),
        nameof(ImportNothing),
        nameof(ConfirmImportFormat),
        nameof(ImportInstall),
        nameof(ImportingFormat),
        nameof(ImportDoneFormat),
        nameof(ThemeLabel),
        nameof(ThemeSystem),
        nameof(ThemeLight),
        nameof(ThemeDark),
        nameof(OpenFolderFailedFormat),
        nameof(OpenWebsiteFailedFormat),
        nameof(UpdateToFormat),
        nameof(DiskLocalName),
        nameof(DiskFreeFormat),
        nameof(SpeedFormat),
        nameof(SpeedPeakFormat),
        nameof(SpeedIdle),
        nameof(ViewCards),
        nameof(ViewList),
        nameof(FilterAndSort),
        nameof(TabAll),
        nameof(TabUpdates),
        nameof(PanelActions),
        nameof(PanelDownloadSpeed),
        nameof(PanelStorage),
        nameof(CollapsePanel),
        nameof(ExpandPanel),
        nameof(ClearChecked),
        nameof(Recent),
        nameof(SeeAll),
        nameof(Downloads),
        nameof(DownloadsEmpty),
        nameof(DownloadsHelp),
        nameof(OpenFolder),
        nameof(OpenFolderTip),
        nameof(Website),
        nameof(WebsiteTip),
        nameof(SelectTip),
        nameof(MoreOptions),
        nameof(Close),
        nameof(DetailsInfo),
        nameof(NoApps),
        nameof(LibraryTitle),
        nameof(SelfUpdateTitle),
        nameof(SelfUpdateVersionFormat),
        nameof(SelfUpdateDevVersion),
        nameof(SelfUpdateDevHelp),
        nameof(SelfUpdateAuto),
        nameof(SelfUpdateAutoHelp),
        nameof(SelfUpdateCheck),
        nameof(SelfUpdateChecking),
        nameof(SelfUpdateUpToDate),
        nameof(SelfUpdateAvailableFormat),
        nameof(SelfUpdateReadyFormat),
        nameof(SelfUpdateMandatoryFormat),
        nameof(SelfUpdateDownloadingFormat),
        nameof(SelfUpdateFailedFormat),
        nameof(SelfUpdateInstallNow),
        nameof(SelfUpdateRestartNow),
        nameof(SelfUpdateWaitQueue),
        nameof(TutorialWelcomeTitle),
        nameof(TutorialWelcomeText),
        nameof(TutorialTabsTitle),
        nameof(TutorialTabsText),
        nameof(TutorialToolbarTitle),
        nameof(TutorialToolbarText),
        nameof(TutorialAppsTitle),
        nameof(TutorialAppsText),
        nameof(TutorialActionsTitle),
        nameof(TutorialActionsText),
        nameof(TutorialActivityTitle),
        nameof(TutorialActivityText),
        nameof(TutorialBottomTitle),
        nameof(TutorialBottomText),
        nameof(TutorialSettingsTitle),
        nameof(TutorialSettingsText),
        nameof(TutorialDoneTitle),
        nameof(TutorialDoneText),
        nameof(TutorialNext),
        nameof(TutorialBack),
        nameof(TutorialFinish),
        nameof(TutorialClose),
        nameof(TutorialShow),
        nameof(WhatsNewTitle),
        nameof(WhatsNewEmpty),
        nameof(FeedbackTitle),
        nameof(FeedbackBug),
        nameof(FeedbackIdea),
        nameof(AboutTitle),
        nameof(AboutText),
        nameof(AboutRepository),
        nameof(AboutLicense),
        nameof(AboutThirdParty),
        nameof(AboutPrivacy),
        nameof(StatusWinGetFailedShort),
        nameof(UpdateCheckedFormat),
        nameof(UpdateAllSkippedFormat),
        nameof(UpdateAllOnlyCautionFormat),
        nameof(CautionTitle),
        nameof(CautionMajorVersion),
        nameof(CautionRuntimeBranch),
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

    /// <summary>Actualización disponible</summary>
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

    /// <summary>Residuos de {0}</summary>
    public string LeftoversTitleFormat => Get(nameof(LeftoversTitleFormat));

    /// <summary>Esto es lo que ha dejado {0}. Lo que marques irá a la cuarentena, desde donde lo podrás restaurar durante el tiempo elegido en Ajustes.</summary>
    public string LeftoversIntroFormat => Get(nameof(LeftoversIntroFormat));

    /// <summary>{0} no ha dejado residuos.</summary>
    public string LeftoversNoneFormat => Get(nameof(LeftoversNoneFormat));

    /// <summary>Ver más ({0})</summary>
    public string ShowMoreFormat => Get(nameof(ShowMoreFormat));

    /// <summary>Ver menos</summary>
    public string ShowLess => Get(nameof(ShowLess));

    /// <summary>Mover a la cuarentena</summary>
    public string MoveToQuarantine => Get(nameof(MoveToQuarantine));

    /// <summary>Simular</summary>
    public string Simulate => Get(nameof(Simulate));

    /// <summary>El modo simulación está activado: no se tocará nada.</summary>
    public string SimulationNotice => Get(nameof(SimulationNotice));

    /// <summary>Seguro</summary>
    public string ConfidenceHigh => Get(nameof(ConfidenceHigh));

    /// <summary>Probable</summary>
    public string ConfidenceMedium => Get(nameof(ConfidenceMedium));

    /// <summary>Quizá</summary>
    public string ConfidenceLow => Get(nameof(ConfidenceLow));

    /// <summary>Su carpeta de instalación sigue ahí</summary>
    public string ReasonInstallFolder => Get(nameof(ReasonInstallFolder));

    /// <summary>Su entrada en «Aplicaciones» sigue ahí</summary>
    public string ReasonUninstallEntry => Get(nameof(ReasonUninstallEntry));

    /// <summary>Tiene el nombre de la app</summary>
    public string ReasonNamedAfterApp => Get(nameof(ReasonNamedAfterApp));

    /// <summary>Carpeta del editor con solo esta app dentro</summary>
    public string ReasonNamedAfterPublisher => Get(nameof(ReasonNamedAfterPublisher));

    /// <summary>necesita administrador</summary>
    public string NeedsAdmin => Get(nameof(NeedsAdmin));

    /// <summary>Carpeta</summary>
    public string KindFolder => Get(nameof(KindFolder));

    /// <summary>Archivo</summary>
    public string KindFile => Get(nameof(KindFile));

    /// <summary>Clave del registro</summary>
    public string KindRegistry => Get(nameof(KindRegistry));

    /// <summary>Buscando residuos…</summary>
    public string ScanningLeftovers => Get(nameof(ScanningLeftovers));

    /// <summary>{0} sigue apareciendo como instalada, así que no se buscan sus residuos.</summary>
    public string StillInstalledFormat => Get(nameof(StillInstalledFormat));

    /// <summary>{0} elementos movidos a la cuarentena.</summary>
    public string QuarantineDoneFormat => Get(nameof(QuarantineDoneFormat));

    /// <summary>No se pudieron mover {0} elementos: {1}</summary>
    public string QuarantineFailedFormat => Get(nameof(QuarantineFailedFormat));

    /// <summary>No se dio el permiso de administrador: lo que lo necesitaba no se ha tocado.</summary>
    public string QuarantineAdminCancelled => Get(nameof(QuarantineAdminCancelled));

    /// <summary>Simulación: se moverían {0} elementos a la cuarentena ({1} necesitan administrador). No se ha tocado nada.</summary>
    public string SimulationDoneFormat => Get(nameof(SimulationDoneFormat));

    /// <summary>Modo simulación (enseña qué se quitaría sin tocar nada)</summary>
    public string SimulationMode => Get(nameof(SimulationMode));

    /// <summary>Cuarentena</summary>
    public string QuarantineTitle => Get(nameof(QuarantineTitle));

    /// <summary>La cuarentena está vacía.</summary>
    public string QuarantineEmpty => Get(nameof(QuarantineEmpty));

    /// <summary>Guardar la cuarentena:</summary>
    public string QuarantineRetentionLabel => Get(nameof(QuarantineRetentionLabel));

    /// <summary>1 día</summary>
    public string RetentionOneDay => Get(nameof(RetentionOneDay));

    /// <summary>{0} días</summary>
    public string RetentionDaysFormat => Get(nameof(RetentionDaysFormat));

    /// <summary>Siempre (no borrar nunca)</summary>
    public string RetentionForever => Get(nameof(RetentionForever));

    /// <summary>{0} elementos · {1}</summary>
    public string QuarantineEntryFormat => Get(nameof(QuarantineEntryFormat));

    /// <summary>Restaurar</summary>
    public string Restore => Get(nameof(Restore));

    /// <summary>Borrar ya</summary>
    public string DeleteNow => Get(nameof(DeleteNow));

    /// <summary>Borrar para siempre</summary>
    public string ConfirmDeleteQuarantineTitle => Get(nameof(ConfirmDeleteQuarantineTitle));

    /// <summary>¿Borrar para siempre la cuarentena de {0}? Después no se podrá restaurar.</summary>
    public string ConfirmDeleteQuarantineMessageFormat => Get(nameof(ConfirmDeleteQuarantineMessageFormat));

    /// <summary>{0} elementos restaurados.</summary>
    public string RestoreDoneFormat => Get(nameof(RestoreDoneFormat));

    /// <summary>No se pudieron restaurar {0} elementos: {1}</summary>
    public string RestoreFailedFormat => Get(nameof(RestoreFailedFormat));

    /// <summary>{0} elementos borrados para siempre.</summary>
    public string DeleteDoneFormat => Get(nameof(DeleteDoneFormat));

    /// <summary>No se pudo leer la lista de la cuarentena ({0}).</summary>
    public string QuarantineLoadFailedFormat => Get(nameof(QuarantineLoadFailedFormat));

    /// <summary>Desinstalar marcadas ({0})</summary>
    public string UninstallCheckedFormat => Get(nameof(UninstallCheckedFormat));

    /// <summary>¿Quieres desinstalar estas {0} apps?</summary>
    public string ConfirmBatchUninstallMessageFormat => Get(nameof(ConfirmBatchUninstallMessageFormat));

    /// <summary>Desinstalando {0} de {1}: {2}…</summary>
    public string BatchUninstallingFormat => Get(nameof(BatchUninstallingFormat));

    /// <summary>{0} de {1} apps desinstaladas.</summary>
    public string BatchDoneFormat => Get(nameof(BatchDoneFormat));

    /// <summary>Buscar apps…</summary>
    public string SearchPlaceholder => Get(nameof(SearchPlaceholder));

    /// <summary>Creando un punto de restauración de Windows…</summary>
    public string CreatingRestorePoint => Get(nameof(CreatingRestorePoint));

    /// <summary>Drydock: antes de desinstalar {0} apps</summary>
    public string RestorePointUninstallFormat => Get(nameof(RestorePointUninstallFormat));

    /// <summary>Drydock: antes de actualizar {0} apps</summary>
    public string RestorePointUpdateFormat => Get(nameof(RestorePointUpdateFormat));

    /// <summary>Sin punto de restauración: no se dio permiso de administrador. Se sigue igual.</summary>
    public string RestorePointCancelled => Get(nameof(RestorePointCancelled));

    /// <summary>Windows no ha creado el punto de restauración ({0}). Se sigue igual.</summary>
    public string RestorePointFailedFormat => Get(nameof(RestorePointFailedFormat));

    /// <summary>Historial y puntos seguros</summary>
    public string HistoryTitle => Get(nameof(HistoryTitle));

    /// <summary>Todavía no hay nada en el historial.</summary>
    public string HistoryEmpty => Get(nameof(HistoryEmpty));

    /// <summary>Crear un punto de restauración de Windows antes de los lotes</summary>
    public string RestorePointToggle => Get(nameof(RestorePointToggle));

    /// <summary>Los puntos seguros ocupan {0}. Se guardan el mismo tiempo que la cuarentena.</summary>
    public string SafePointsSpaceFormat => Get(nameof(SafePointsSpaceFormat));

    /// <summary>No se pudo leer el historial: {0}</summary>
    public string HistoryLoadFailedFormat => Get(nameof(HistoryLoadFailedFormat));

    /// <summary>Desinstalada (versión {0}) · {1}</summary>
    public string HistoryUninstallFormat => Get(nameof(HistoryUninstallFormat));

    /// <summary>Actualizada de {0} a {1} · {2}</summary>
    public string HistoryUpdateFormat => Get(nameof(HistoryUpdateFormat));

    /// <summary>Deshecho: vuelta a la versión {0} · {1}</summary>
    public string HistoryUndoFormat => Get(nameof(HistoryUndoFormat));

    /// <summary>falló</summary>
    public string HistoryFailed => Get(nameof(HistoryFailed));

    /// <summary>cancelada</summary>
    public string HistoryCancelled => Get(nameof(HistoryCancelled));

    /// <summary>ya deshecha</summary>
    public string HistoryUndone => Get(nameof(HistoryUndone));

    /// <summary>sin punto seguro</summary>
    public string HistoryNoSafePoint => Get(nameof(HistoryNoSafePoint));

    /// <summary>Deshacer</summary>
    public string Undo => Get(nameof(Undo));

    /// <summary>Deshacer</summary>
    public string ConfirmUndoTitle => Get(nameof(ConfirmUndoTitle));

    /// <summary>¿Deshacer lo que se hizo con {0}? {1}</summary>
    public string ConfirmUndoMessageFormat => Get(nameof(ConfirmUndoMessageFormat));

    /// <summary>Se puede deshacer del todo: se volverá a instalar la versión de antes con su configuración.</summary>
    public string UndoLevelFull => Get(nameof(UndoLevelFull));

    /// <summary>Solo se puede deshacer en parte (mira abajo).</summary>
    public string UndoLevelPartial => Get(nameof(UndoLevelPartial));

    /// <summary>No se sabe qué versión había.</summary>
    public string UndoLimitUnknownVersion => Get(nameof(UndoLimitUnknownVersion));

    /// <summary>No se guardó el instalador: WinGet tendrá que descargar esa versión y puede que ya no esté.</summary>
    public string UndoLimitInstallerNotSaved => Get(nameof(UndoLimitInstallerNotSaved));

    /// <summary>No se puede volver a instalar: la app no viene de WinGet y no hay instalador.</summary>
    public string UndoLimitCannotReinstall => Get(nameof(UndoLimitCannotReinstall));

    /// <summary>Es una app de la Store: Windows no deja volver a una versión anterior.</summary>
    public string UndoLimitMsix => Get(nameof(UndoLimitMsix));

    /// <summary>No se guardó configuración (no se encontró ninguna).</summary>
    public string UndoLimitNoConfiguration => Get(nameof(UndoLimitNoConfiguration));

    /// <summary>La configuración de todo el equipo (ProgramData, HKLM) no se guarda; la vuelve a crear el instalador.</summary>
    public string UndoLimitMachineConfiguration => Get(nameof(UndoLimitMachineConfiguration));

    /// <summary>Deshaciendo {0}…</summary>
    public string UndoingFormat => Get(nameof(UndoingFormat));

    /// <summary>{0}: deshecho. Configuración devuelta: {1}.</summary>
    public string UndoDoneFormat => Get(nameof(UndoDoneFormat));

    /// <summary>{0}: deshecho en parte. Configuración devuelta: {1}; no se pudo: {2}.</summary>
    public string UndoPartlyFormat => Get(nameof(UndoPartlyFormat));

    /// <summary>{0}: deshecho. Reinicia Windows para terminar.</summary>
    public string UndoRebootFormat => Get(nameof(UndoRebootFormat));

    /// <summary>{0}: no se ha deshecho (cancelado). No se ha tocado nada.</summary>
    public string UndoCancelledFormat => Get(nameof(UndoCancelledFormat));

    /// <summary>{0}: no se ha podido deshacer.</summary>
    public string UndoFailedFormat => Get(nameof(UndoFailedFormat));

    /// <summary>Guardando un punto seguro de {0}…</summary>
    public string SavingSafePointFormat => Get(nameof(SavingSafePointFormat));

    /// <summary>{0}: se ha devuelto su configuración, pero la app no se ha podido volver a instalar. Instálala tú y la configuración ya estará.</summary>
    public string UndoNotReinstalledFormat => Get(nameof(UndoNotReinstalledFormat));

    /// <summary>{0}: vuelta a instalar en su última versión (la que tenías ya no está).</summary>
    public string UndoLatestFormat => Get(nameof(UndoLatestFormat));

    /// <summary>Lo que fue a la cuarentena al desinstalarla volverá primero a su sitio.</summary>
    public string UndoAlsoQuarantine => Get(nameof(UndoAlsoQuarantine));

    /// <summary>no se puede deshacer: {0}</summary>
    public string HistoryCannotUndoFormat => Get(nameof(HistoryCannotUndoFormat));

    /// <summary>Último uso</summary>
    public string SortLastUse => Get(nameof(SortLastUse));

    /// <summary>Último uso</summary>
    public string DetailsLastUse => Get(nameof(DetailsLastUse));

    /// <summary>Olvidadas</summary>
    public string OnlyForgotten => Get(nameof(OnlyForgotten));

    /// <summary>Sin usar en 90 días o más, las que más ocupan primero</summary>
    public string OnlyForgottenTip => Get(nameof(OnlyForgottenTip));

    /// <summary>No se sabe</summary>
    public string LastUseUnknown => Get(nameof(LastUseUnknown));

    /// <summary>hoy</summary>
    public string LastUseToday => Get(nameof(LastUseToday));

    /// <summary>ayer</summary>
    public string LastUseYesterday => Get(nameof(LastUseYesterday));

    /// <summary>hace {0} días</summary>
    public string LastUseDaysFormat => Get(nameof(LastUseDaysFormat));

    /// <summary>{0} (aproximado, según {1})</summary>
    public string LastUseFormat => Get(nameof(LastUseFormat));

    /// <summary>Drydock</summary>
    public string LastUseSourceDrydock => Get(nameof(LastUseSourceDrydock));

    /// <summary>el menú Inicio y la barra de tareas</summary>
    public string LastUseSourceUserAssist => Get(nameof(LastUseSourceUserAssist));

    /// <summary>la actividad de Windows</summary>
    public string LastUseSourceBam => Get(nameof(LastUseSourceBam));

    /// <summary>Prefetch</summary>
    public string LastUseSourcePrefetch => Get(nameof(LastUseSourcePrefetch));

    /// <summary>Último uso e inicio de Windows</summary>
    public string StartupTitle => Get(nameof(StartupTitle));

    /// <summary>Último uso más preciso (pide permiso de administrador una vez por sesión)</summary>
    public string PreciseLastUse => Get(nameof(PreciseLastUse));

    /// <summary>Sin esto, Drydock solo ve lo que abres desde el menú Inicio, el escritorio o la barra de tareas. Con esto, también lee Prefetch, que lo ve casi todo.</summary>
    public string PreciseLastUseHelp => Get(nameof(PreciseLastUseHelp));

    /// <summary>Programas que arrancan con Windows. Desactivar uno no lo borra: lo puedes volver a activar cuando quieras, como en el Administrador de tareas.</summary>
    public string StartupHelp => Get(nameof(StartupHelp));

    /// <summary>No arranca nada con Windows.</summary>
    public string StartupEmpty => Get(nameof(StartupEmpty));

    /// <summary>{0} · {1}</summary>
    public string StartupDetailsFormat => Get(nameof(StartupDetailsFormat));

    /// <summary>Solo tú</summary>
    public string StartupUserRun => Get(nameof(StartupUserRun));

    /// <summary>Todos los usuarios</summary>
    public string StartupMachineRun => Get(nameof(StartupMachineRun));

    /// <summary>Tu carpeta Inicio</summary>
    public string StartupUserFolder => Get(nameof(StartupUserFolder));

    /// <summary>Carpeta Inicio de todos</summary>
    public string StartupCommonFolder => Get(nameof(StartupCommonFolder));

    /// <summary>{0} volverá a arrancar con Windows.</summary>
    public string StartupEnabledFormat => Get(nameof(StartupEnabledFormat));

    /// <summary>{0} ya no arrancará con Windows.</summary>
    public string StartupDisabledFormat => Get(nameof(StartupDisabledFormat));

    /// <summary>No se ha cambiado: no se dio permiso de administrador.</summary>
    public string StartupAdminCancelled => Get(nameof(StartupAdminCancelled));

    /// <summary>No se pudo cambiar {0}: {1}</summary>
    public string StartupFailedFormat => Get(nameof(StartupFailedFormat));

    /// <summary>Lista de apps</summary>
    public string ListTitle => Get(nameof(ListTitle));

    /// <summary>Guarda la lista de tus apps de WinGet para instalarlas en otro PC, con Drydock o con «winget import».</summary>
    public string ListHelp => Get(nameof(ListHelp));

    /// <summary>Exportar…</summary>
    public string ExportList => Get(nameof(ExportList));

    /// <summary>Importar…</summary>
    public string ImportList => Get(nameof(ImportList));

    /// <summary>Exportar la lista de apps</summary>
    public string ExportTitle => Get(nameof(ExportTitle));

    /// <summary>Importar una lista de apps</summary>
    public string ImportTitle => Get(nameof(ImportTitle));

    /// <summary>Todavía no hay nada que exportar: espera a que Drydock termine de buscar actualizaciones.</summary>
    public string ExportNothing => Get(nameof(ExportNothing));

    /// <summary>Lista guardada con {0} apps.</summary>
    public string ExportDoneFormat => Get(nameof(ExportDoneFormat));

    /// <summary>No se pudo usar el archivo: {0}</summary>
    public string ListFileFailedFormat => Get(nameof(ListFileFailedFormat));

    /// <summary>Ya está instalado todo lo de la lista.</summary>
    public string ImportNothing => Get(nameof(ImportNothing));

    /// <summary>¿Instalar estas {0} apps con WinGet?</summary>
    public string ConfirmImportFormat => Get(nameof(ConfirmImportFormat));

    /// <summary>Instalar</summary>
    public string ImportInstall => Get(nameof(ImportInstall));

    /// <summary>Instalando {0} de {1}: {2}…</summary>
    public string ImportingFormat => Get(nameof(ImportingFormat));

    /// <summary>Instaladas {0} de {1}.</summary>
    public string ImportDoneFormat => Get(nameof(ImportDoneFormat));

    /// <summary>Tema</summary>
    public string ThemeLabel => Get(nameof(ThemeLabel));

    /// <summary>El de Windows</summary>
    public string ThemeSystem => Get(nameof(ThemeSystem));

    /// <summary>Claro</summary>
    public string ThemeLight => Get(nameof(ThemeLight));

    /// <summary>Oscuro</summary>
    public string ThemeDark => Get(nameof(ThemeDark));

    /// <summary>No se pudo abrir la carpeta de {0}.</summary>
    public string OpenFolderFailedFormat => Get(nameof(OpenFolderFailedFormat));

    /// <summary>No se pudo abrir la web de {0}.</summary>
    public string OpenWebsiteFailedFormat => Get(nameof(OpenWebsiteFailedFormat));

    /// <summary>Actualizar a {0}</summary>
    public string UpdateToFormat => Get(nameof(UpdateToFormat));

    /// <summary>Disco local</summary>
    public string DiskLocalName => Get(nameof(DiskLocalName));

    /// <summary>{0} libres de {1}</summary>
    public string DiskFreeFormat => Get(nameof(DiskFreeFormat));

    /// <summary>{0}/s</summary>
    public string SpeedFormat => Get(nameof(SpeedFormat));

    /// <summary>Máximo: {0}/s</summary>
    public string SpeedPeakFormat => Get(nameof(SpeedPeakFormat));

    /// <summary>Ahora no se descarga nada</summary>
    public string SpeedIdle => Get(nameof(SpeedIdle));

    /// <summary>Tarjetas</summary>
    public string ViewCards => Get(nameof(ViewCards));

    /// <summary>Lista</summary>
    public string ViewList => Get(nameof(ViewList));

    /// <summary>Filtrar y ordenar</summary>
    public string FilterAndSort => Get(nameof(FilterAndSort));

    /// <summary>Todas</summary>
    public string TabAll => Get(nameof(TabAll));

    /// <summary>Actualizaciones</summary>
    public string TabUpdates => Get(nameof(TabUpdates));

    /// <summary>Acciones</summary>
    public string PanelActions => Get(nameof(PanelActions));

    /// <summary>Velocidad de descarga</summary>
    public string PanelDownloadSpeed => Get(nameof(PanelDownloadSpeed));

    /// <summary>Almacenamiento</summary>
    public string PanelStorage => Get(nameof(PanelStorage));

    /// <summary>Plegar el panel</summary>
    public string CollapsePanel => Get(nameof(CollapsePanel));

    /// <summary>Desplegar el panel</summary>
    public string ExpandPanel => Get(nameof(ExpandPanel));

    /// <summary>Desmarcar todas</summary>
    public string ClearChecked => Get(nameof(ClearChecked));

    /// <summary>Recientes</summary>
    public string Recent => Get(nameof(Recent));

    /// <summary>Ver todo</summary>
    public string SeeAll => Get(nameof(SeeAll));

    /// <summary>Descargas</summary>
    public string Downloads => Get(nameof(Downloads));

    /// <summary>No hay descargas ni actualizaciones en curso.</summary>
    public string DownloadsEmpty => Get(nameof(DownloadsEmpty));

    /// <summary>Las actualizaciones salen aquí mientras se instalan.</summary>
    public string DownloadsHelp => Get(nameof(DownloadsHelp));

    /// <summary>Carpeta</summary>
    public string OpenFolder => Get(nameof(OpenFolder));

    /// <summary>Abrir la carpeta de la app en el Explorador de archivos</summary>
    public string OpenFolderTip => Get(nameof(OpenFolderTip));

    /// <summary>Web</summary>
    public string Website => Get(nameof(Website));

    /// <summary>Abrir la página de descarga</summary>
    public string WebsiteTip => Get(nameof(WebsiteTip));

    /// <summary>Marcar (para desinstalar varias a la vez)</summary>
    public string SelectTip => Get(nameof(SelectTip));

    /// <summary>Más opciones</summary>
    public string MoreOptions => Get(nameof(MoreOptions));

    /// <summary>Cerrar</summary>
    public string Close => Get(nameof(Close));

    /// <summary>Información</summary>
    public string DetailsInfo => Get(nameof(DetailsInfo));

    /// <summary>Ninguna app coincide con la búsqueda o los filtros.</summary>
    public string NoApps => Get(nameof(NoApps));

    /// <summary>Biblioteca</summary>
    public string LibraryTitle => Get(nameof(LibraryTitle));

    /// <summary>Actualizaciones de Drydock</summary>
    public string SelfUpdateTitle => Get(nameof(SelfUpdateTitle));

    /// <summary>Versión {0}</summary>
    public string SelfUpdateVersionFormat => Get(nameof(SelfUpdateVersionFormat));

    /// <summary>Versión de desarrollo</summary>
    public string SelfUpdateDevVersion => Get(nameof(SelfUpdateDevVersion));

    /// <summary>Las actualizaciones solo funcionan en la versión instalada o en la portable (no al ejecutarlo desde el código).</summary>
    public string SelfUpdateDevHelp => Get(nameof(SelfUpdateDevHelp));

    /// <summary>Actualizar Drydock automáticamente</summary>
    public string SelfUpdateAuto => Get(nameof(SelfUpdateAuto));

    /// <summary>La versión nueva se descarga sola y se instala al cerrar Drydock. Si está desactivado, Drydock avisa y tú eliges. (Las actualizaciones obligatorias, por ejemplo un arreglo de seguridad, se instalan siempre).</summary>
    public string SelfUpdateAutoHelp => Get(nameof(SelfUpdateAutoHelp));

    /// <summary>Buscar versión nueva</summary>
    public string SelfUpdateCheck => Get(nameof(SelfUpdateCheck));

    /// <summary>Buscando una versión nueva de Drydock…</summary>
    public string SelfUpdateChecking => Get(nameof(SelfUpdateChecking));

    /// <summary>Drydock está al día.</summary>
    public string SelfUpdateUpToDate => Get(nameof(SelfUpdateUpToDate));

    /// <summary>Drydock {0} está disponible.</summary>
    public string SelfUpdateAvailableFormat => Get(nameof(SelfUpdateAvailableFormat));

    /// <summary>Drydock {0} se instalará al cerrar Drydock.</summary>
    public string SelfUpdateReadyFormat => Get(nameof(SelfUpdateReadyFormat));

    /// <summary>Drydock {0} es una actualización obligatoria: se instalará al cerrar Drydock.</summary>
    public string SelfUpdateMandatoryFormat => Get(nameof(SelfUpdateMandatoryFormat));

    /// <summary>Descargando Drydock {0}… {1} %</summary>
    public string SelfUpdateDownloadingFormat => Get(nameof(SelfUpdateDownloadingFormat));

    /// <summary>No se pudo buscar o descargar la versión nueva: {0}</summary>
    public string SelfUpdateFailedFormat => Get(nameof(SelfUpdateFailedFormat));

    /// <summary>Actualizar y reiniciar</summary>
    public string SelfUpdateInstallNow => Get(nameof(SelfUpdateInstallNow));

    /// <summary>Reiniciar ahora</summary>
    public string SelfUpdateRestartNow => Get(nameof(SelfUpdateRestartNow));

    /// <summary>Espera a que termine la cola de actualizaciones para reiniciar.</summary>
    public string SelfUpdateWaitQueue => Get(nameof(SelfUpdateWaitQueue));

    /// <summary>Bienvenido a Drydock</summary>
    public string TutorialWelcomeTitle => Get(nameof(TutorialWelcomeTitle));

    /// <summary>Drydock enseña todas las apps de tu PC y te ayuda a actualizarlas, desinstalarlas y limpiar lo que dejan. Este recorrido dura un minuto. Un aviso: Drydock quita programas y archivos, así que mira bien lo que marcas. La cuarentena y los puntos seguros permiten deshacer, pero Drydock se ofrece tal cual, sin garantías.</summary>
    public string TutorialWelcomeText => Get(nameof(TutorialWelcomeText));

    /// <summary>Tus apps, por grupos</summary>
    public string TutorialTabsTitle => Get(nameof(TutorialTabsTitle));

    /// <summary>Todas, solo las que tienen actualización o las olvidadas (sin usar en 90 días, las que más ocupan primero).</summary>
    public string TutorialTabsText => Get(nameof(TutorialTabsText));

    /// <summary>Buscar, vista y filtros</summary>
    public string TutorialToolbarTitle => Get(nameof(TutorialToolbarTitle));

    /// <summary>Escribe para buscar. Cambia entre tarjetas y lista, y usa «Filtrar y ordenar» para ordenar por tamaño o último uso, o enseñar los componentes del sistema.</summary>
    public string TutorialToolbarText => Get(nameof(TutorialToolbarText));

    /// <summary>Cada app</summary>
    public string TutorialAppsTitle => Get(nameof(TutorialAppsTitle));

    /// <summary>Haz clic en una app para ver su página. Pasa el ratón por una tarjeta para abrirla, marcarla (para desinstalar varias a la vez) o abrir «…»: carpeta, web, actualizar o desinstalar.</summary>
    public string TutorialAppsText => Get(nameof(TutorialAppsText));

    /// <summary>Acciones</summary>
    public string TutorialActionsTitle => Get(nameof(TutorialActionsTitle));

    /// <summary>Actualizar todo, desinstalar las marcadas, buscar actualizaciones, ajustes y comentarios. La flecha de arriba pliega este panel.</summary>
    public string TutorialActionsText => Get(nameof(TutorialActionsText));

    /// <summary>Descargas y discos</summary>
    public string TutorialActivityTitle => Get(nameof(TutorialActivityTitle));

    /// <summary>Mientras Drydock actualiza apps, aquí verás la velocidad de descarga, y debajo, cuánto espacio le queda a cada disco.</summary>
    public string TutorialActivityText => Get(nameof(TutorialActivityText));

    /// <summary>Recientes y Descargas</summary>
    public string TutorialBottomTitle => Get(nameof(TutorialBottomTitle));

    /// <summary>«Recientes» es el historial: desde ahí puedes deshacer una desinstalación o una actualización. «Descargas» es la cola de actualizaciones: pausarla, reordenarla o reintentar.</summary>
    public string TutorialBottomText => Get(nameof(TutorialBottomText));

    /// <summary>Ajustes</summary>
    public string TutorialSettingsTitle => Get(nameof(TutorialSettingsTitle));

    /// <summary>Idioma, tema, modo simulación (enseña lo que quitaría sin tocar nada), cuarentena, inicio de Windows, actualizaciones de Drydock y este recorrido otra vez.</summary>
    public string TutorialSettingsText => Get(nameof(TutorialSettingsText));

    /// <summary>¡Listo!</summary>
    public string TutorialDoneTitle => Get(nameof(TutorialDoneTitle));

    /// <summary>Si algo falla o tienes una idea, usa «Comentarios» en el panel. ¡Que disfrutes de Drydock!</summary>
    public string TutorialDoneText => Get(nameof(TutorialDoneText));

    /// <summary>Siguiente</summary>
    public string TutorialNext => Get(nameof(TutorialNext));

    /// <summary>Atrás</summary>
    public string TutorialBack => Get(nameof(TutorialBack));

    /// <summary>Terminar</summary>
    public string TutorialFinish => Get(nameof(TutorialFinish));

    /// <summary>Cerrar el tutorial</summary>
    public string TutorialClose => Get(nameof(TutorialClose));

    /// <summary>Ver el tutorial</summary>
    public string TutorialShow => Get(nameof(TutorialShow));

    /// <summary>Novedades</summary>
    public string WhatsNewTitle => Get(nameof(WhatsNewTitle));

    /// <summary>Todavía no hay notas de versión.</summary>
    public string WhatsNewEmpty => Get(nameof(WhatsNewEmpty));

    /// <summary>Comentarios</summary>
    public string FeedbackTitle => Get(nameof(FeedbackTitle));

    /// <summary>Avisar de un error</summary>
    public string FeedbackBug => Get(nameof(FeedbackBug));

    /// <summary>Proponer una idea</summary>
    public string FeedbackIdea => Get(nameof(FeedbackIdea));

    /// <summary>Acerca de Drydock</summary>
    public string AboutTitle => Get(nameof(AboutTitle));

    /// <summary>Software libre con licencia GPL-3.0, hecho por Neko0770. Se ofrece tal cual, sin garantías. No tiene relación con Microsoft. Los comentarios abren GitHub (hace falta una cuenta allí): Drydock solo rellena su versión y la de Windows.</summary>
    public string AboutText => Get(nameof(AboutText));

    /// <summary>Código fuente</summary>
    public string AboutRepository => Get(nameof(AboutRepository));

    /// <summary>Licencia</summary>
    public string AboutLicense => Get(nameof(AboutLicense));

    /// <summary>Licencias de terceros</summary>
    public string AboutThirdParty => Get(nameof(AboutThirdParty));

    /// <summary>Privacidad</summary>
    public string AboutPrivacy => Get(nameof(AboutPrivacy));

    /// <summary>No se pudieron buscar actualizaciones (pasa el ratón para ver el motivo)</summary>
    public string StatusWinGetFailedShort => Get(nameof(StatusWinGetFailedShort));

    /// <summary>Actualizar marcadas ({0})</summary>
    public string UpdateCheckedFormat => Get(nameof(UpdateCheckedFormat));

    /// <summary>Se dejan fuera {0} por precaución (cambian mucho de versión o de rama de un entorno de programación o una base de datos). Revísalas y actualízalas una a una o marcándolas.</summary>
    public string UpdateAllSkippedFormat => Get(nameof(UpdateAllSkippedFormat));

    /// <summary>Las {0} actualizaciones que quedan conviene mirarlas antes: actualízalas una a una o marcándolas.</summary>
    public string UpdateAllOnlyCautionFormat => Get(nameof(UpdateAllOnlyCautionFormat));

    /// <summary>Revísala antes de actualizar</summary>
    public string CautionTitle => Get(nameof(CautionTitle));

    /// <summary>Es un salto de versión grande: puede cambiar mucho o romper complementos o ajustes. Por eso no entra en «Actualizar todo».</summary>
    public string CautionMajorVersion => Get(nameof(CautionMajorVersion));

    /// <summary>Es un entorno de programación o una base de datos y cambia de rama (por ejemplo, Python 3.12 → 3.13): los proyectos o datos que dependen de ella pueden dejar de funcionar. Por eso no entra en «Actualizar todo».</summary>
    public string CautionRuntimeBranch => Get(nameof(CautionRuntimeBranch));
}
