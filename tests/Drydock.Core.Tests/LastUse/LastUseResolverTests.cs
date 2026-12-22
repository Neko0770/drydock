using Drydock.Core.Apps;
using Drydock.Core.LastUse;
using Drydock.Core.Tests.Fakes;
using Drydock.Core.Tests.Quarantine;

namespace Drydock.Core.Tests.LastUse;

public class LastUseResolverTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 22, 12, 0, 0, TimeSpan.Zero);

    private static readonly InstalledApp Blender = TestApps.Create("Blender", id: "blender", installLocation: @"C:\Program Files\Blender Foundation\Blender 5.3");
    private static readonly InstalledApp Office = TestApps.Create("Office", id: "office", installLocation: @"C:\Program Files\Microsoft Office");
    private static readonly InstalledApp Word = TestApps.Create("Word", id: "word", installLocation: @"C:\Program Files\Microsoft Office\Word");
    private static readonly InstalledApp Broken = TestApps.Create("Rota", id: "broken", installLocation: @"C:\Program Files");
    private static readonly InstalledApp Calculator = TestApps.Create("Calculadora", id: "calc", source: AppSource.Msix) with { AppUserModelId = "Microsoft.WindowsCalculator_8wekyb3d8bbwe!App" };

    private static readonly InstalledApp[] Apps = [Blender, Office, Word, Broken, Calculator];

    private static IReadOnlyDictionary<string, LastUseInfo> Resolve(params LastUseSignal[] signals) =>
        LastUseResolver.Resolve(Apps, signals, ExecutablesOf, QuarantineRulesTests.Folders);

    private static IReadOnlyCollection<string> ExecutablesOf(InstalledApp app) => app.Id switch
    {
        "blender" => ["blender.exe", "blender-launcher.exe", "unins000.exe"],
        "word" => ["winword.exe", "setup.exe"],
        "office" => ["setup.exe"],
        _ => [],
    };

    private static LastUseSignal Path(string path, int daysAgo, LastUseSource source = LastUseSource.UserAssist) =>
        new(source, LastUseKeyKind.ExecutablePath, path, Now.AddDays(-daysAgo));

    [Fact]
    public void An_executable_inside_the_install_folder_is_that_app()
    {
        var result = Resolve(Path(@"C:\Program Files\Blender Foundation\Blender 5.3\blender.exe", 3));

        Assert.Equal(Now.AddDays(-3), result["blender"].When);
        Assert.Equal(LastUseSource.UserAssist, result["blender"].Source);
    }

    [Fact]
    public void The_most_specific_folder_wins()
    {
        var result = Resolve(Path(@"C:\Program Files\Microsoft Office\Word\winword.exe", 1));

        Assert.True(result.ContainsKey("word"));
        Assert.False(result.ContainsKey("office"));
    }

    [Fact]
    public void A_whole_Program_Files_is_not_an_install_folder()
    {
        var result = Resolve(Path(@"C:\Program Files\Otra\otra.exe", 1));

        Assert.False(result.ContainsKey("broken"));
    }

    [Fact]
    public void The_most_recent_signal_wins_and_says_where_it_comes_from()
    {
        var result = Resolve(
            Path(@"C:\Program Files\Blender Foundation\Blender 5.3\blender.exe", 10),
            Path(@"C:\Program Files\Blender Foundation\Blender 5.3\blender.exe", 2, LastUseSource.Bam),
            new LastUseSignal(LastUseSource.Drydock, LastUseKeyKind.AppId, "blender", Now.AddDays(-5)));

        Assert.Equal(LastUseSource.Bam, result["blender"].Source);
        Assert.Equal(Now.AddDays(-2), result["blender"].When);
    }

    [Fact]
    public void Store_apps_are_found_by_their_AUMID()
    {
        var result = Resolve(new LastUseSignal(LastUseSource.UserAssist, LastUseKeyKind.AppUserModelId, "microsoft.windowscalculator_8wekyb3d8bbwe!App", Now));

        Assert.True(result.ContainsKey("calc"));
    }

    [Fact]
    public void Prefetch_names_count_only_when_they_are_unique_and_not_generic()
    {
        var result = Resolve(
            new LastUseSignal(LastUseSource.Prefetch, LastUseKeyKind.ExecutableName, "BLENDER.EXE", Now.AddDays(-1)),
            new LastUseSignal(LastUseSource.Prefetch, LastUseKeyKind.ExecutableName, "SETUP.EXE", Now),
            new LastUseSignal(LastUseSource.Prefetch, LastUseKeyKind.ExecutableName, "UNINS000.EXE", Now));

        Assert.Equal(Now.AddDays(-1), result["blender"].When);
        Assert.False(result.ContainsKey("word"));
        Assert.False(result.ContainsKey("office"));
    }

    [Theory]
    [InlineData(89, false)]
    [InlineData(90, true)]
    public void Apps_are_forgotten_after_90_days(int daysAgo, bool forgotten) =>
        Assert.Equal(forgotten, LastUseResolver.IsForgotten(new LastUseInfo(Now.AddDays(-daysAgo), LastUseSource.UserAssist), Now));

    [Fact]
    public void Without_knowing_the_last_use_an_app_is_not_forgotten() =>
        Assert.False(LastUseResolver.IsForgotten(null, Now));
}
