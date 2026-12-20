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
}
