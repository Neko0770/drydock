using Drydock.Core.Leftovers;
using Drydock.Core.Quarantine;

namespace Drydock.Core.Tests.Quarantine;

public class QuarantineRulesTests
{
    internal static readonly KnownFolders Folders = new()
    {
        Windows = @"C:\Windows",
        ProgramFiles = @"C:\Program Files",
        ProgramData = @"C:\ProgramData",
        UserProfile = @"C:\Users\Ana",
        AppDataRoaming = @"C:\Users\Ana\AppData\Roaming",
        AppDataLocal = @"C:\Users\Ana\AppData\Local",
    };

    [Theory]
    [InlineData(LeftoverKind.Folder, @"C:\Users\Ana\AppData\Roaming\App", false)]
    [InlineData(LeftoverKind.Folder, @"C:\Program Files\App", true)]
    [InlineData(LeftoverKind.Folder, @"C:\ProgramData\App", true)]
    [InlineData(LeftoverKind.RegistryKey, @"HKCU\Software\App", false)]
    [InlineData(LeftoverKind.RegistryKey, @"HKLM\SOFTWARE\App", true)]
    public void Only_user_places_can_be_moved_without_admin(LeftoverKind kind, string path, bool admin)
    {
        Assert.Equal(admin, QuarantineRules.NeedsAdmin(kind, path, Folders));
    }

    [Theory]
    [InlineData(1, 1, true)]
    [InlineData(6, 7, false)]
    [InlineData(7, 7, true)]
    [InlineData(400, null, false)]
    public void Entries_expire_after_the_chosen_days(int ageDays, int? retention, bool expired)
    {
        var now = new DateTimeOffset(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);
        var entry = new QuarantineEntry(Guid.NewGuid(), "App", now.AddDays(-ageDays), []);

        Assert.Equal(expired, QuarantineRules.IsExpired(entry, now, retention));
    }

    [Fact]
    public void Default_retention_is_seven_days_and_never_is_an_option()
    {
        Assert.Equal(7, QuarantineRules.DefaultRetentionDays);
        Assert.Contains(null, QuarantineRules.RetentionOptions);
        Assert.Equal(7, QuarantineRules.RetentionOptions.Count);
    }

    [Fact]
    public void Stored_paths_go_inside_the_root_by_entry_and_index()
    {
        var id = Guid.Parse("11111111-2222-3333-4444-555555555555");

        Assert.Equal(@"C:\Q\11111111222233334444555555555555\0", QuarantineRules.StoredPathFor(@"C:\Q\", id, 0, LeftoverKind.Folder));
        Assert.Equal(@"C:\Q\11111111222233334444555555555555\3.reg", QuarantineRules.StoredPathFor(@"C:\Q", id, 3, LeftoverKind.RegistryKey));
    }

    [Theory]
    [InlineData(@"C:\Program Files\App", @"C:\ProgramData\Drydock\Quarantine\abc\0", true)]
    [InlineData(@"C:\Windows\System32", @"C:\ProgramData\Drydock\Quarantine\abc\0", false)]
    [InlineData(@"C:\Program Files\App", @"C:\Windows\abc", false)]
    [InlineData(@"C:\Program Files\App", @"C:\ProgramData\Drydock\Quarantine\..\..\Windows", false)]
    [InlineData(@"C:\Program Files\App", @"C:\ProgramData\Drydock\Quarantine", false)]
    public void Operations_must_touch_unprotected_paths_and_store_inside_the_quarantine(string original, string stored, bool valid)
    {
        var operation = new QuarantineOperation(QuarantineAction.Quarantine, LeftoverKind.Folder, original, stored);

        Assert.Equal(valid, QuarantineRules.Validate(operation, @"C:\ProgramData\Drydock\Quarantine", Folders) is null);
    }
}
