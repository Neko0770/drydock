using Drydock.Core.Updates;

namespace Drydock.Core.Tests.Updates;

public class UpdateResultsTests
{
    [Theory]
    [InlineData(false, UpdateOutcome.Completed)]
    [InlineData(true, UpdateOutcome.RebootRequired)]
    public void Success_is_completed_or_needs_a_reboot(bool reboot, UpdateOutcome expected)
    {
        Assert.Equal(expected, UpdateResults.Interpret(new RawUpdateResult(true, reboot, "Ok", 0)).Outcome);
    }

    [Theory]
    [InlineData(1223u)]
    [InlineData(1602u)]
    public void Uac_or_installer_cancel_counts_as_cancelled(uint code)
    {
        Assert.Equal(UpdateOutcome.Cancelled, UpdateResults.Interpret(new RawUpdateResult(false, false, "InstallError", code)).Outcome);
    }

    [Theory]
    [InlineData(3010u)]
    [InlineData(1641u)]
    public void Reboot_codes_count_as_done_with_reboot(uint code)
    {
        Assert.Equal(UpdateOutcome.RebootRequired, UpdateResults.Interpret(new RawUpdateResult(false, false, "InstallError", code)).Outcome);
    }

    [Fact]
    public void Other_errors_fail_with_a_message()
    {
        var withCode = UpdateResults.Interpret(new RawUpdateResult(false, false, "InstallError", 5));
        var withoutCode = UpdateResults.Interpret(new RawUpdateResult(false, false, "DownloadError", 0, "Sin conexión"));

        Assert.Equal(new UpdateResult(UpdateOutcome.Failed, "InstallError (5)"), withCode);
        Assert.Equal(new UpdateResult(UpdateOutcome.Failed, "Sin conexión"), withoutCode);
    }
}
