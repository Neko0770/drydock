namespace Drydock.Core.LastUse;

/// <summary>De dónde sale un dato de último uso. Ninguna fuente de Windows es perfecta: por eso se enseña cuál es.</summary>
public enum LastUseSource
{
    /// <summary>Drydock abrió la app.</summary>
    Drydock,

    /// <summary>Lo que apunta el Explorador cuando abres algo (menú Inicio, escritorio, barra de tareas). No ve lo que se abre de otras formas.</summary>
    UserAssist,

    /// <summary>Background Activity Moderator: Windows apunta cuándo se ejecutó cada programa. Puede no dejarse leer sin administrador.</summary>
    Bam,

    /// <summary>Prefetch: Windows apunta cada ejecución para arrancar más rápido. El más fiable, pero necesita administrador.</summary>
    Prefetch,
}

/// <summary>
/// Un dato crudo de «esto se usó en tal momento», tal como lo lee <c>Drydock.Windows</c>.
/// Qué app es lo decide <see cref="LastUseResolver"/>.
/// </summary>
/// <param name="Key">Según la fuente: la ruta completa del ejecutable, el AUMID de una app MSIX, el nombre del .exe (Prefetch) o el id de la app (Drydock).</param>
public sealed record LastUseSignal(LastUseSource Source, LastUseKeyKind KeyKind, string Key, DateTimeOffset When);

/// <summary>Qué es la clave de una señal.</summary>
public enum LastUseKeyKind
{
    /// <summary>Ruta completa de un ejecutable (<c>C:\Program Files\App\app.exe</c>).</summary>
    ExecutablePath,

    /// <summary>Solo el nombre del ejecutable (<c>APP.EXE</c>), como en Prefetch.</summary>
    ExecutableName,

    /// <summary>El AUMID de una app MSIX (<c>Familia_xxx!App</c>).</summary>
    AppUserModelId,

    /// <summary>El id de la app en Drydock.</summary>
    AppId,
}

/// <summary>El último uso conocido de una app y de qué fuente sale.</summary>
public sealed record LastUseInfo(DateTimeOffset When, LastUseSource Source);

/// <summary>Lee las señales de último uso de este PC.</summary>
public interface ILastUseSource
{
    /// <param name="precise">Incluir Prefetch (y BAM si hace falta), que necesitan administrador: un UAC por sesión.</param>
    Task<IReadOnlyList<LastUseSignal>> ReadAsync(bool precise, CancellationToken cancellationToken = default);
}

/// <summary>Los ejecutables de una app (para cruzar Prefetch, que solo da el nombre del .exe).</summary>
public interface IAppExecutables
{
    IReadOnlyCollection<string> NamesOf(Drydock.Core.Apps.InstalledApp app);
}

/// <summary>Apunta cuándo abre Drydock cada app (otra fuente de último uso, la única 100 % segura).</summary>
public interface ILaunchLog
{
    void Record(string appId, DateTimeOffset when);

    IReadOnlyDictionary<string, DateTimeOffset> Read();
}
