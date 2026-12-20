namespace Drydock.Core.Leftovers;

/// <summary>Qué tipo de cosa es un residuo.</summary>
public enum LeftoverKind
{
    Folder,
    File,
    RegistryKey,
}

/// <summary>Lo seguro que está Drydock de que un residuo es de la app desinstalada.</summary>
public enum LeftoverConfidence
{
    /// <summary>Puede ser de la app, pero también de otra cosa: no se marca por defecto.</summary>
    Low,

    /// <summary>Probablemente es de la app.</summary>
    Medium,

    /// <summary>Casi seguro que es de la app (por ejemplo, su carpeta de instalación sigue ahí).</summary>
    High,
}

/// <summary>Por qué Drydock cree que algo es un residuo (la interfaz lo traduce).</summary>
public enum LeftoverReason
{
    /// <summary>La carpeta de instalación sigue existiendo después de desinstalar.</summary>
    InstallFolderStillExists,

    /// <summary>La entrada de «Aplicaciones» sigue en el registro después de desinstalar.</summary>
    UninstallEntryStillExists,

    /// <summary>Tiene el nombre de la app.</summary>
    NamedAfterApp,

    /// <summary>Tiene el nombre del editor y dentro solo queda lo de la app.</summary>
    NamedAfterPublisher,
}

/// <summary>Un posible residuo de una app desinstalada. Es solo una propuesta: nunca se toca sin que el usuario lo elija.</summary>
public sealed record Leftover(LeftoverKind Kind, string Path, LeftoverConfidence Confidence, LeftoverReason Reason, long? SizeBytes = null);
