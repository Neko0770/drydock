using System.ComponentModel;
using System.Diagnostics;
using Drydock.Core.Apps;

namespace Drydock.Windows.Apps;

/// <summary>Abre enlaces con el programa predeterminado de Windows, solo si <see cref="LinkPolicy"/> los permite.</summary>
public sealed class ShellLinkOpener : ILinkOpener
{
    public bool Open(string uri)
    {
        if (!LinkPolicy.IsSafe(uri))
        {
            return false;
        }

        try
        {
            using var process = Process.Start(new ProcessStartInfo(uri.Trim()) { UseShellExecute = true });
            return true;
        }
        catch (Win32Exception)
        {
            return false; // No hay programa para ese tipo de enlace
        }
    }
}
