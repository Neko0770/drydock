using Drydock.Core.LastUse;
using Drydock.Windows.LastUse;

namespace Drydock.Windows.Tests.LastUse;

public class LastUseReadersTests
{
    [Theory]
    [InlineData("Uryyb", "Hello")]
    [InlineData("P:\\Cebtenz Svyrf\\ncc.rkr", "C:\\Program Files\\app.exe")]
    public void UserAssist_names_are_ROT13(string stored, string real) =>
        Assert.Equal(real, UserAssistReader.Rot13(stored));

    [Fact]
    public void UserAssist_gives_paths_and_store_apps_but_not_shortcuts()
    {
        var time = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc).ToFileTimeUtc();

        Assert.Equal(LastUseKeyKind.ExecutablePath, UserAssistReader.ToSignal(@"C:\Apps\app.exe", time)?.KeyKind);
        Assert.Equal(LastUseKeyKind.AppUserModelId, UserAssistReader.ToSignal("Microsoft.WindowsCalculator_8wekyb3d8bbwe!App", time)?.KeyKind);
        Assert.Null(UserAssistReader.ToSignal(@"C:\Users\Ana\Desktop\App.lnk", time));
        Assert.Null(UserAssistReader.ToSignal("UEME_CTLSESSION", time));
        Assert.Null(UserAssistReader.ToSignal(@"C:\Apps\app.exe", 0));
    }

    [Theory]
    [InlineData("BLENDER.EXE-1A2B3C4D.pf", "BLENDER.EXE")]
    [InlineData("NTOSBOOT-B00DFAAD.pf", null)]
    public void Prefetch_file_names_give_the_executable(string file, string? exe) =>
        Assert.Equal(exe, PrefetchReader.ExecutableName(file));

    [Theory]
    [InlineData("S-1-5-21-1004336348-1177238915-682003330-1001", true)]
    [InlineData("S-1-5-21-1\\..\\..\\SAM", false)]
    [InlineData("hola", false)]
    public void Only_real_SIDs_are_accepted_by_the_helper(string sid, bool valid) =>
        Assert.Equal(valid, BamReader.IsValidSid(sid));
}
