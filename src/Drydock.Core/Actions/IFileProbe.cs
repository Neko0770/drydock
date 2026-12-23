namespace Drydock.Core.Actions;

/// <summary>Las consultas al disco que necesita Core para decidir qué abrir. En los tests se usa una falsa.</summary>
public interface IFileProbe
{
    bool FileExists(string path);

    /// <summary>Los <c>.exe</c> que hay directamente en la carpeta (sin entrar en subcarpetas).</summary>
    IReadOnlyList<string> GetExecutables(string folder);

    /// <summary>Los accesos directos (<c>.lnk</c>) del menú Inicio, del usuario y de todos los usuarios.</summary>
    IReadOnlyList<string> GetStartMenuShortcuts() => [];
}
