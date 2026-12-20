using Drydock.Core.Actions;
using Drydock.Core.Apps;

namespace Drydock.Core.Tests.Actions;

public class UninstallExitCodesTests
{
    [Theory]
    [InlineData(0, true, UninstallOutcome.Completed)]
    [InlineData(0, false, UninstallOutcome.Completed)]
    [InlineData(1602, true, UninstallOutcome.Cancelled)]
    [InlineData(1605, true, UninstallOutcome.Completed)]
    [InlineData(3010, true, UninstallOutcome.RebootRequired)]
    [InlineData(1641, true, UninstallOutcome.RebootRequired)]
    [InlineData(1603, true, UninstallOutcome.Failed)]
    [InlineData(1602, false, UninstallOutcome.Failed)]
    [InlineData(2, false, UninstallOutcome.Failed)]
    public void Interpret_TranslatesExitCodes(int exitCode, bool isWindowsInstaller, UninstallOutcome expected)
    {
        Assert.Equal(expected, UninstallExitCodes.Interpret(exitCode, isWindowsInstaller));
    }
}
