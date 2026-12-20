using System.Security.AccessControl;
using System.Security.Principal;

namespace Drydock.Windows.Elevation;

/// <summary>
/// Prepara la carpeta de la cuarentena de la máquina para que solo la puedan tocar los administradores.
/// Si no, un programa sin permisos podría dejar ahí algo y conseguir que el helper elevado lo «restaurara»
/// dentro de Program Files. Tampoco se aceptan enlaces (reparse points) en el camino.
/// </summary>
public static class MachineQuarantineFolder
{
    public static void Ensure(string root)
    {
        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException();
        }

        var parent = Path.GetDirectoryName(root) ?? throw new InvalidOperationException("Carpeta de cuarentena no válida.");
        foreach (var folder in new[] { parent, root })
        {
            if (Directory.Exists(folder) && File.GetAttributes(folder).HasFlag(FileAttributes.ReparsePoint))
            {
                throw new InvalidOperationException($"La carpeta {folder} es un enlace: no se usa por seguridad.");
            }

            var directory = Directory.CreateDirectory(folder);
            directory.SetAccessControl(AdminsOnly());
        }
    }

    private static DirectorySecurity AdminsOnly()
    {
        var security = new DirectorySecurity();
        security.SetAccessRuleProtection(isProtected: true, preserveInheritance: false); // Sin permisos heredados
        const InheritanceFlags inherit = InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit;
        foreach (var sid in new[] { WellKnownSidType.BuiltinAdministratorsSid, WellKnownSidType.LocalSystemSid })
        {
            security.AddAccessRule(new FileSystemAccessRule(new SecurityIdentifier(sid, null), FileSystemRights.FullControl, inherit, PropagationFlags.None, AccessControlType.Allow));
        }

        security.SetOwner(new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null));
        return security;
    }
}
