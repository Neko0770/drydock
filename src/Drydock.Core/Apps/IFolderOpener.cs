namespace Drydock.Core.Apps;

/// <summary>Abre una carpeta en el Explorador de archivos.</summary>
public interface IFolderOpener
{
    /// <summary>Abre la carpeta si existe. Devuelve <c>false</c> si no se pudo.</summary>
    bool OpenFolder(string path);
}
