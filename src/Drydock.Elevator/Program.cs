using System.IO.Pipes;
using Drydock.Core.LastUse;
using Drydock.Core.Quarantine;
using Drydock.Core.Startup;
using Drydock.Core.SafePoints;
using Drydock.Windows.Elevation;
using Drydock.Windows.LastUse;
using Drydock.Windows.Leftovers;
using Drydock.Windows.Quarantine;
using Drydock.Windows.Startup;

// Drydock.Elevator: el helper que hace, como administrador, lo que la app no puede hacer sin serlo.
// Solo sabe hacer dos cosas: las operaciones de cuarentena de la lista cerrada (mover, restaurar, borrar),
// cada una comprobada otra vez aquí con QuarantineRules.Validate antes de tocar nada, y pedir a Windows
// un punto de restauración (con la descripción limpiada otra vez aquí), leer el último uso preciso (solo lectura)
// y activar o desactivar un programa de inicio de toda la máquina (con el nombre comprobado otra vez aquí).
// Lo arranca la app con UAC y le habla por una tubería con un nombre aleatorio; contesta una vez y se cierra.

const int Ok = 0;
const int BadArguments = 2;
const int Failed = 3;

var pipeIndex = Array.IndexOf(args, "--pipe");
var pipeName = pipeIndex >= 0 && pipeIndex + 1 < args.Length ? args[pipeIndex + 1] : null;
if (pipeName is null || !pipeName.StartsWith(PipeMessages.PipePrefix, StringComparison.Ordinal) || pipeName.Length > 64)
{
    return BadArguments;
}

try
{
    await using var pipe = new NamedPipeClientStream(".", pipeName, PipeDirection.InOut, PipeOptions.Asynchronous);
    using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(5));
    await pipe.ConnectAsync(timeout.Token);

    var request = await PipeMessages.ReadRequestAsync(pipe, timeout.Token);
    if (request is null)
    {
        return BadArguments;
    }

    // Solo la carpeta de la máquina, preparada para que solo la toquen los administradores
    var machineRoot = QuarantineFolders.Default.Machine;
    MachineQuarantineFolder.Ensure(machineRoot);

    var operations = new LocalQuarantineOperations(machineRoot, WindowsKnownFolders.Read());
    var results = await operations.ExecuteAsync(request.Operations, timeout.Token);

    bool? restorePointCreated = null;
    string? restorePointError = null;
    if (request.RestorePointDescription is { } description)
    {
        (restorePointCreated, restorePointError) = await WindowsRestorePoint.CreateAsync(RestorePointRules.CleanDescription(description), timeout.Token);
    }

    // Último uso preciso: solo lectura (Prefetch y el BAM del usuario que lo pide, con su SID comprobado)
    List<LastUseSignal>? lastUse = null;
    if (request.LastUseSid is { } sid && BamReader.IsValidSid(sid))
    {
        lastUse = [.. PrefetchReader.Read(), .. BamReader.Read(sid)];
    }

    // Gestor de inicio: solo activar o desactivar, con el nombre comprobado otra vez aquí
    string? startupError = null;
    if (request.StartupChange is { } startup)
    {
        startupError = StartupRules.IsMachine(startup.Location)
            ? StartupRegistry.Apply(startup, DateTimeOffset.UtcNow)
            : "El helper solo cambia lo de toda la máquina.";
    }

    await PipeMessages.WriteResponseAsync(pipe, new ElevationResponse([.. results], restorePointCreated, restorePointError, lastUse, startupError), timeout.Token);
    return Ok;
}
catch (Exception exception) when (exception is IOException or OperationCanceledException or InvalidDataException or InvalidOperationException or UnauthorizedAccessException or System.Text.Json.JsonException)
{
    return Failed;
}
