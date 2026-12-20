namespace Drydock.Core.Leftovers;

/// <summary>Dónde se ha encontrado un candidato a residuo.</summary>
public enum LeftoverLocation
{
    /// <summary>La carpeta de instalación que declaraba la app.</summary>
    InstallFolder,

    /// <summary>La entrada de la app en «Aplicaciones» (clave Uninstall del registro).</summary>
    UninstallEntry,

    ProgramFiles,
    ProgramData,
    AppDataRoaming,
    AppDataLocal,

    /// <summary>Una clave dentro de <c>HKLM\SOFTWARE</c> o <c>HKCU\Software</c>.</summary>
    RegistrySoftware,
}

/// <summary>
/// Algo que existe en el disco o en el registro y podría ser un residuo: datos crudos que lee <c>Drydock.Windows</c>.
/// Si es un residuo o no, y con qué confianza, lo decide <see cref="LeftoverScanner"/>.
/// </summary>
/// <param name="Name">El último nombre de la ruta (la carpeta o la clave).</param>
/// <param name="ChildNames">Lo que tiene dentro (solo para carpetas o claves con el nombre del editor).</param>
public sealed record LeftoverCandidate(
    LeftoverKind Kind,
    string Path,
    string Name,
    LeftoverLocation Location,
    long? SizeBytes = null,
    IReadOnlyList<string>? ChildNames = null);
