using Drydock.Core.Actions;

namespace Drydock.Core.Tests.Actions;

public class CommandLineParserTests
{
    [Theory]
    [InlineData(@"""C:\Program Files\App\unins000.exe"" /SILENT", @"C:\Program Files\App\unins000.exe", "/SILENT")]
    [InlineData(@"""C:\Program Files\App\uninstall.exe""", @"C:\Program Files\App\uninstall.exe", "")]
    [InlineData(@"C:\Program Files\App\uninstall.exe /S", @"C:\Program Files\App\uninstall.exe", "/S")]
    [InlineData(@"C:\Program Files (x86)\Some App\Uninstall.EXE", @"C:\Program Files (x86)\Some App\Uninstall.EXE", "")]
    [InlineData(@"rundll32.exe C:\Windows\app.dll,Uninstall", "rundll32.exe", @"C:\Windows\app.dll,Uninstall")]
    [InlineData(@"""C:\App\un.exe"" --remove ""all files""", @"C:\App\un.exe", @"--remove ""all files""")]
    [InlineData(@"C:\Apps.exes\tool\remove.exe /q", @"C:\Apps.exes\tool\remove.exe", "/q")]
    [InlineData("uninstaller --quiet", "uninstaller", "--quiet")]
    [InlineData(@"""C:\App\broken.exe", @"C:\App\broken.exe", "")]
    public void Split_SeparatesProgramAndArguments(string commandLine, string fileName, string arguments)
    {
        var command = CommandLineParser.Split(commandLine);

        Assert.NotNull(command);
        Assert.Equal(fileName, command.FileName);
        Assert.Equal(arguments, command.Arguments);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Split_ReturnsNull_WhenThereIsNoCommand(string? commandLine)
    {
        Assert.Null(CommandLineParser.Split(commandLine));
    }

    [Theory]
    [InlineData("msiexec.exe", true)]
    [InlineData("MsiExec", true)]
    [InlineData(@"C:\Windows\System32\msiexec.exe", true)]
    [InlineData(@"C:\App\uninstall.exe", false)]
    public void IsWindowsInstaller_RecognizesMsiexec(string fileName, bool expected)
    {
        Assert.Equal(expected, new CommandLine(fileName, string.Empty).IsWindowsInstaller);
    }
}
