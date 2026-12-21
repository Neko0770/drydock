using Drydock.Core.Quarantine;
using Drydock.Core.SafePoints;

namespace Drydock.Core.Tests.SafePoints;

/// <summary>Qué líneas del historial se pueden deshacer.</summary>
public class HistoryRulesTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);

    private static readonly SafePoint Point = new(
        Guid.NewGuid(), "app", "App", "1.0", "Acme.App", false, SafePointReason.Update, Now,
        [new SafePointItem(SafePointItemKind.Folder, @"C:\Users\Ana\AppData\Roaming\App", @"C:\SP\1\0", false)]);

    private static HistoryEntry Entry(HistoryAction action = HistoryAction.Update, HistoryOutcome outcome = HistoryOutcome.Completed, SafePoint? point = null, bool undone = false) =>
        new(Guid.NewGuid(), Now, action, "App", "1.0", "2.0", outcome, point ?? Point, undone);

    [Fact]
    public void A_finished_update_with_its_safe_point_can_be_undone() =>
        Assert.True(UndoRules.CanUndo(Entry(), Now, 7));

    [Theory]
    [InlineData(HistoryOutcome.Failed)]
    [InlineData(HistoryOutcome.Cancelled)]
    public void What_did_not_happen_cannot_be_undone(HistoryOutcome outcome) =>
        Assert.False(UndoRules.CanUndo(Entry(outcome: outcome), Now, 7));

    [Fact]
    public void An_undo_cannot_be_undone() =>
        Assert.False(UndoRules.CanUndo(Entry(HistoryAction.Undo), Now, 7));

    [Fact]
    public void Something_already_undone_cannot_be_undone_twice() =>
        Assert.False(UndoRules.CanUndo(Entry(undone: true), Now, 7));

    [Fact]
    public void Without_a_safe_point_there_is_nothing_to_undo() =>
        Assert.False(UndoRules.CanUndo(Entry() with { SafePoint = null }, Now, 7));

    [Fact]
    public void A_safe_point_that_brings_nothing_back_cannot_be_undone()
    {
        var empty = Point with { Version = null, Items = [] };

        Assert.False(UndoRules.CanUndo(Entry(point: empty), Now, 7));
    }

    [Fact]
    public void Updates_are_undone_by_reinstalling_the_old_version() =>
        Assert.True(UndoRules.NeedsReinstall(Point));

    [Fact]
    public void Undoing_an_uninstall_takes_its_leftovers_out_of_the_quarantine()
    {
        var uninstall = Entry(HistoryAction.Uninstall);
        var mine = new QuarantineEntry(Guid.NewGuid(), "App", Now.AddSeconds(30), []);
        var otherApp = new QuarantineEntry(Guid.NewGuid(), "Otra", Now.AddSeconds(30), []);
        var before = new QuarantineEntry(Guid.NewGuid(), "App", Now.AddDays(-1), []);
        var muchLater = new QuarantineEntry(Guid.NewGuid(), "App", Now.AddDays(2), []);

        var found = UndoRules.QuarantineFor(uninstall, [mine, otherApp, before, muchLater]);

        Assert.Equal(mine.Id, Assert.Single(found).Id);
        Assert.Empty(UndoRules.QuarantineFor(Entry(HistoryAction.Update), [mine]));
    }
}
