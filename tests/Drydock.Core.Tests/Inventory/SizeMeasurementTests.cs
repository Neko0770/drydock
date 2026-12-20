using Drydock.Core.Inventory;

namespace Drydock.Core.Tests.Inventory;

public class SizeMeasurementTests
{
    private const string WindowsFolder = @"C:\Windows";

    [Theory]
    [InlineData(@"C:\Program Files\Example", true)]
    [InlineData(@"C:\Program Files\WindowsApps\Example_1.0_x64__abc", true)]
    [InlineData(@"C:\WindowsTools\App", true)]
    [InlineData(@"D:\Games\Example\", true)]
    [InlineData(@"C:\", false)]
    [InlineData(@"C:", false)]
    [InlineData(@"C:\Windows", false)]
    [InlineData(@"c:\windows\System32", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsWorthMeasuring_SkipsWholeDrivesAndTheWindowsFolder(string? folder, bool expected)
    {
        Assert.Equal(expected, SizeMeasurement.IsWorthMeasuring(folder, WindowsFolder));
    }

    [Fact]
    public void IsWorthMeasuring_WorksWithoutKnowingTheWindowsFolder()
    {
        Assert.True(SizeMeasurement.IsWorthMeasuring(@"C:\Windows\Something", null));
    }
}
