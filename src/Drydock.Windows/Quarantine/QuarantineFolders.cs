using Drydock.Core.Quarantine;

namespace Drydock.Windows.Quarantine;

/// <summary>Dónde vive la cuarentena en este PC.</summary>
public static class QuarantineFolders
{
    /// <summary>La del usuario (<c>%LocalAppData%\Drydock\Quarantine</c>) y la de la máquina (<c>%ProgramData%\Drydock\Quarantine</c>, solo administradores).</summary>
    public static QuarantineRoots Default => new(
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Drydock", "Quarantine"),
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "Drydock", "Quarantine"));
}
