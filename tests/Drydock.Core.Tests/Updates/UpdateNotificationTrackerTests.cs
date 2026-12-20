using Drydock.Core.Updates;

namespace Drydock.Core.Tests.Updates;

public class UpdateNotificationTrackerTests
{
    private static PackageUpdate Update(string id, string version) => new()
    {
        PackageId = id,
        CatalogName = "winget",
        Name = id,
        AvailableVersion = version,
    };

    [Fact]
    public void Only_new_updates_or_new_versions_are_notified()
    {
        var tracker = new UpdateNotificationTracker();

        Assert.Equal(2, tracker.TakeNew([Update("A", "2.0"), Update("B", "1.1")]).Count);
        Assert.Empty(tracker.TakeNew([Update("a", "2.0"), Update("B", "1.1")]));

        var newer = Assert.Single(tracker.TakeNew([Update("A", "2.1"), Update("B", "1.1")]));
        Assert.Equal("2.1", newer.AvailableVersion);
    }
}
