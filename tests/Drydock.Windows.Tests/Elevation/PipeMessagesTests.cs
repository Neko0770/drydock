using Drydock.Core.Leftovers;
using Drydock.Core.Quarantine;
using Drydock.Windows.Elevation;

namespace Drydock.Windows.Tests.Elevation;

public class PipeMessagesTests
{
    [Fact]
    public async Task A_request_and_its_response_go_through_unchanged()
    {
        var operation = new QuarantineOperation(QuarantineAction.Quarantine, LeftoverKind.RegistryKey, @"HKLM\SOFTWARE\Acme", @"C:\ProgramData\Drydock\Quarantine\x\0.reg");
        using var stream = new MemoryStream();

        await PipeMessages.WriteRequestAsync(stream, new ElevationRequest([operation]));
        await PipeMessages.WriteResponseAsync(stream, new ElevationResponse([new QuarantineOperationResult(operation, false, "no", Cancelled: true)]));
        stream.Position = 0;

        var request = await PipeMessages.ReadRequestAsync(stream);
        var response = await PipeMessages.ReadResponseAsync(stream);

        Assert.NotNull(request);
        Assert.Equal(operation, Assert.Single(request.Operations));
        Assert.NotNull(response);
        Assert.Equal(new QuarantineOperationResult(operation, false, "no", Cancelled: true), Assert.Single(response.Results));
    }

    [Fact]
    public async Task Refuses_messages_with_a_crazy_size()
    {
        using var stream = new MemoryStream([0xFF, 0xFF, 0xFF, 0x7F, 1, 2, 3]);

        await Assert.ThrowsAsync<InvalidDataException>(() => PipeMessages.ReadRequestAsync(stream));
    }
}
