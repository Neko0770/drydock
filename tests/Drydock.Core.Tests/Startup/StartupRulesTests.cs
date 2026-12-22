using Drydock.Core.Startup;

namespace Drydock.Core.Tests.Startup;

public class StartupRulesTests
{
    [Theory]
    [InlineData(null, true)]
    [InlineData(new byte[] { 0x02, 0, 0, 0 }, true)]
    [InlineData(new byte[] { 0x06, 0, 0, 0 }, true)]
    [InlineData(new byte[] { 0x03, 0, 0, 0 }, false)]
    [InlineData(new byte[] { 0x07, 0, 0, 0 }, false)]
    public void Odd_first_byte_means_disabled(byte[]? value, bool enabled) =>
        Assert.Equal(enabled, StartupRules.IsEnabled(value));

    [Fact]
    public void Disabling_writes_what_Task_Manager_writes()
    {
        var now = new DateTimeOffset(2026, 12, 22, 12, 0, 0, TimeSpan.Zero);

        var off = StartupRules.ApprovedValue(enable: false, now);
        var on = StartupRules.ApprovedValue(enable: true, now);

        Assert.Equal(12, off.Length);
        Assert.False(StartupRules.IsEnabled(off));
        Assert.Equal(now.UtcDateTime.ToFileTimeUtc(), BitConverter.ToInt64(off, 4));
        Assert.True(StartupRules.IsEnabled(on));
    }

    [Theory]
    [InlineData(StartupLocation.UserRun, false)]
    [InlineData(StartupLocation.MachineRun, true)]
    [InlineData(StartupLocation.MachineRun32, true)]
    [InlineData(StartupLocation.CommonFolder, true)]
    public void Machine_places_need_the_helper(StartupLocation location, bool machine) =>
        Assert.Equal(machine, StartupRules.IsMachine(location));

    [Theory]
    [InlineData("Discord", true)]
    [InlineData(@"..\..\Run\Otra", false)]
    [InlineData("", false)]
    public void The_helper_only_accepts_plain_names(string name, bool valid) =>
        Assert.Equal(valid, StartupRules.Validate(new StartupChange(StartupLocation.MachineRun, name, Enable: false)) is null);

    [Fact]
    public void Each_place_has_its_approved_key()
    {
        Assert.EndsWith(@"StartupApproved\Run32", StartupRules.ApprovedKey(StartupLocation.MachineRun32));
        Assert.EndsWith(@"StartupApproved\StartupFolder", StartupRules.ApprovedKey(StartupLocation.UserFolder));
    }
}
