using Drydock.Core.Apps;
using Drydock.Core.Leftovers;
using Drydock.Core.Tests.Fakes;

namespace Drydock.Core.Tests.Leftovers;

public class LeftoverScannerTests
{
    private static readonly KnownFolders Folders = new()
    {
        Windows = @"C:\Windows",
        ProgramFiles = @"C:\Program Files",
        ProgramFilesX86 = @"C:\Program Files (x86)",
        ProgramData = @"C:\ProgramData",
        UserProfile = @"C:\Users\Ana",
        AppDataRoaming = @"C:\Users\Ana\AppData\Roaming",
        AppDataLocal = @"C:\Users\Ana\AppData\Local",
    };

    private static readonly InstalledApp Player = TestApps.Create(
        "Acme Player 2.1 (x64)",
        id: "registry:HKLM64:AcmePlayer",
        publisher: "Acme",
        installLocation: @"C:\Program Files\Acme\Player");

    private static LeftoverCandidate Folder(string path, LeftoverLocation location, params string[] children) =>
        new(LeftoverKind.Folder, path, path[(path.LastIndexOf('\\') + 1)..], location, ChildNames: children.Length > 0 ? children : null);

    private static IReadOnlyList<Leftover> Scan(IReadOnlyList<InstalledApp> stillInstalled, params LeftoverCandidate[] candidates) =>
        LeftoverScanner.Scan(Player, candidates, stillInstalled, Folders);

    [Fact]
    public void The_install_folder_and_the_uninstall_entry_are_high_confidence()
    {
        var leftovers = Scan(
            [],
            Folder(@"C:\Program Files\Acme\Player\", LeftoverLocation.InstallFolder),
            new LeftoverCandidate(LeftoverKind.RegistryKey, @"HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\AcmePlayer", "AcmePlayer", LeftoverLocation.UninstallEntry));

        Assert.Equal(2, leftovers.Count);
        Assert.All(leftovers, leftover => Assert.Equal(LeftoverConfidence.High, leftover.Confidence));
        Assert.Contains(leftovers, leftover => leftover.Reason == LeftoverReason.InstallFolderStillExists);
        Assert.Contains(leftovers, leftover => leftover.Reason == LeftoverReason.UninstallEntryStillExists);
    }

    [Fact]
    public void Folders_and_keys_named_after_the_app_are_medium_confidence()
    {
        var leftovers = Scan(
            [],
            Folder(@"C:\Users\Ana\AppData\Roaming\Acme-Player", LeftoverLocation.AppDataRoaming),
            new LeftoverCandidate(LeftoverKind.RegistryKey, @"HKCU\Software\Acme\Acme Player", "Acme Player", LeftoverLocation.RegistrySoftware));

        Assert.Equal(2, leftovers.Count);
        Assert.All(leftovers, leftover => Assert.Equal(LeftoverConfidence.Medium, leftover.Confidence));
    }

    [Fact]
    public void A_publisher_folder_counts_only_if_nothing_else_is_inside()
    {
        var onlyPlayer = Scan([], Folder(@"C:\ProgramData\Acme", LeftoverLocation.ProgramData, "Acme Player"));
        var withMore = Scan([], Folder(@"C:\ProgramData\Acme", LeftoverLocation.ProgramData, "Acme Player", "Licencias"));

        Assert.Equal(LeftoverReason.NamedAfterPublisher, Assert.Single(onlyPlayer).Reason);
        Assert.Empty(withMore);
    }

    [Fact]
    public void Similar_names_are_low_confidence()
    {
        var leftover = Assert.Single(Scan([], Folder(@"C:\Users\Ana\AppData\Local\AcmePlayerUpdater", LeftoverLocation.AppDataLocal)));

        Assert.Equal(LeftoverConfidence.Low, leftover.Confidence);
    }

    [Fact]
    public void Never_proposes_what_belongs_to_another_installed_app()
    {
        var editor = TestApps.Create("Acme Editor", id: "registry:HKLM64:AcmeEditor", publisher: "Acme", installLocation: @"C:\Program Files\Acme\Editor");

        var leftovers = Scan(
            [editor],
            Folder(@"C:\Program Files\Acme", LeftoverLocation.ProgramFiles, "Player", "Editor"),
            Folder(@"C:\ProgramData\Acme", LeftoverLocation.ProgramData, "Acme Player", "Acme Editor"),
            Folder(@"C:\Users\Ana\AppData\Roaming\Acme Editor", LeftoverLocation.AppDataRoaming));

        Assert.Empty(leftovers);
    }

    [Fact]
    public void Never_proposes_protected_places_even_if_the_name_matches()
    {
        var leftovers = Scan(
            [],
            Folder(@"C:\Program Files\Common Files\Acme Player", LeftoverLocation.ProgramFiles),
            new LeftoverCandidate(LeftoverKind.RegistryKey, @"HKLM\SYSTEM\CurrentControlSet\Services\AcmePlayer", "AcmePlayer", LeftoverLocation.RegistrySoftware));

        Assert.Empty(leftovers);
    }

    [Fact]
    public void Apps_with_very_short_names_only_get_the_sure_leftovers()
    {
        var qq = TestApps.Create("QQ", id: "registry:HKCU:QQ", installLocation: @"C:\Program Files\QQ");

        var leftovers = LeftoverScanner.Scan(
            qq,
            [Folder(@"C:\Program Files\QQ", LeftoverLocation.InstallFolder), Folder(@"C:\Users\Ana\AppData\Roaming\QQ", LeftoverLocation.AppDataRoaming)],
            [],
            Folders);

        Assert.Equal(LeftoverReason.InstallFolderStillExists, Assert.Single(leftovers).Reason);
    }

    [Fact]
    public void Results_are_sorted_by_confidence_without_duplicates()
    {
        var leftovers = Scan(
            [],
            Folder(@"C:\Users\Ana\AppData\Local\AcmePlayerUpdater", LeftoverLocation.AppDataLocal),
            Folder(@"C:\Users\Ana\AppData\Roaming\Acme Player", LeftoverLocation.AppDataRoaming),
            Folder(@"C:\Program Files\Acme\Player", LeftoverLocation.InstallFolder),
            Folder(@"c:\program files\acme\player", LeftoverLocation.InstallFolder));

        Assert.Equal(
            new[] { LeftoverConfidence.High, LeftoverConfidence.Medium, LeftoverConfidence.Low },
            leftovers.Select(leftover => leftover.Confidence).ToList());
    }
}
