namespace Drydock.Core.Startup;

/// <summary>
/// Cómo se activa y desactiva un programa de inicio, igual que el Administrador de tareas: no se toca su entrada,
/// sino un valor en <c>...\Explorer\StartupApproved</c>. El primer byte par = activado (02), impar = desactivado (03);
/// al desactivar, los bytes 4-11 guardan cuándo (FILETIME). Así se puede volver a activar siempre.
/// </summary>
public static class StartupRules
{
    public const string ApprovedRoot = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved";

    private const int MaxNameLength = 260;

    /// <summary>La subclave de <c>StartupApproved</c> de cada sitio (en HKCU o en HKLM según <see cref="IsMachine"/>).</summary>
    public static string ApprovedKey(StartupLocation location) => location switch
    {
        StartupLocation.UserRun or StartupLocation.MachineRun => $@"{ApprovedRoot}\Run",
        StartupLocation.MachineRun32 => $@"{ApprovedRoot}\Run32",
        _ => $@"{ApprovedRoot}\StartupFolder",
    };

    /// <summary>Es de toda la máquina (HKLM): cambiarlo necesita el helper elevado.</summary>
    public static bool IsMachine(StartupLocation location) =>
        location is StartupLocation.MachineRun or StartupLocation.MachineRun32 or StartupLocation.CommonFolder;

    /// <summary>Sin valor en <c>StartupApproved</c>, Windows lo da por activado.</summary>
    public static bool IsEnabled(byte[]? approved) => approved is not { Length: > 0 } || (approved[0] & 1) == 0;

    /// <summary>El valor que escribe el Administrador de tareas para activar o desactivar.</summary>
    public static byte[] ApprovedValue(bool enable, DateTimeOffset now)
    {
        var value = new byte[12];
        value[0] = enable ? (byte)0x02 : (byte)0x03;
        if (!enable)
        {
            BitConverter.GetBytes(now.UtcDateTime.ToFileTimeUtc()).CopyTo(value, 4);
        }

        return value;
    }

    /// <summary>
    /// ¿Se puede hacer este cambio? El helper elevado lo vuelve a comprobar: solo un nombre normal
    /// (sin barras ni caracteres raros), así no puede escribir en otra clave. Devuelve el motivo o <c>null</c>.
    /// </summary>
    public static string? Validate(StartupChange change)
    {
        ArgumentNullException.ThrowIfNull(change);
        if (!Enum.IsDefined(change.Location))
        {
            return "Sitio desconocido.";
        }

        if (string.IsNullOrWhiteSpace(change.Name) || change.Name.Length > MaxNameLength)
        {
            return "Nombre vacío o demasiado largo.";
        }

        return change.Name.Any(c => c is '\\' or '/' || char.IsControl(c)) ? "El nombre no puede tener barras." : null;
    }
}
