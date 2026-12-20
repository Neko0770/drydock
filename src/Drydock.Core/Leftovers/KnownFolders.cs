namespace Drydock.Core.Leftovers;

/// <summary>
/// Las carpetas importantes de Windows en este PC. Las lee <c>Drydock.Windows</c> y se pasan a Core:
/// así las reglas no dependen del PC y se pueden probar con carpetas inventadas.
/// </summary>
public sealed record KnownFolders
{
    public required string Windows { get; init; }

    public required string ProgramFiles { get; init; }

    public string? ProgramFilesX86 { get; init; }

    public required string ProgramData { get; init; }

    /// <summary>La carpeta del usuario (<c>C:\Users\nombre</c>).</summary>
    public required string UserProfile { get; init; }

    public required string AppDataRoaming { get; init; }

    public required string AppDataLocal { get; init; }

    /// <summary>Otras carpetas del usuario que no se pueden quitar enteras (Documentos, Escritorio, Descargas…).</summary>
    public IReadOnlyList<string> UserLibraries { get; init; } = [];
}
