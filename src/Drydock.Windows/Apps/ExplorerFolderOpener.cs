using System.ComponentModel;
using System.Diagnostics;
using Drydock.Core.Apps;

namespace Drydock.Windows.Apps;

/// <summary>Abre la carpeta de una app en el Explorador de archivos (solo carpetas que existen, nunca programas).</summary>
public sealed class ExplorerFolderOpener : IFolderOpener
{
    public bool OpenFolder(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || !Directory.Exists(path))
        {
            return false;
        }

        try
        {
            var start = new ProcessStartInfo("explorer.exe") { UseShellExecute = false };
            start.ArgumentList.Add(Path.GetFullPath(path));
            using var process = Process.Start(start);
            return true;
        }
        catch (Exception exception) when (exception is Win32Exception or IOException)
        {
            return false;
        }
    }
}
