using Xunit;

namespace DockObsidianDayPlanner.Tests;

public sealed class PlanSelectionTests
{
    private static DateTime At(int hour, int minute) => new(2026, 12, 28, hour, minute, 0);

    private static PlanEntry Entry(int startHour, int startMinute, int endHour, int endMinute, string title = "Task", bool completed = false) =>
        new(At(startHour, startMinute), At(endHour, endMinute), title, completed);

    [Fact]
    public void RunningBlockWinsIncludingItsStartMinute()
    {
        var entries = new[] { Entry(11, 0, 13, 0, "Work"), Entry(14, 0, 15, 0, "Later") };

        var atStart = PlanSelection.Select(entries, At(11, 0));
        Assert.Equal(PlanStatus.Now, atStart.Status);
        Assert.Equal("Work", atStart.Entry!.Title);

        var inMiddle = PlanSelection.Select(entries, At(12, 30));
        Assert.Equal(PlanStatus.Now, inMiddle.Status);
        Assert.Equal("Work", inMiddle.Entry!.Title);
    }

    [Fact]
    public void BlockStopsBeingNowAtItsEndMinute()
    {
        var entries = new[] { Entry(11, 0, 13, 0, "Work"), Entry(14, 0, 15, 0, "Later") };

        var selection = PlanSelection.Select(entries, At(13, 0));

        Assert.Equal(PlanStatus.Next, selection.Status);
        Assert.Equal("Later", selection.Entry!.Title);
    }

    [Fact]
    public void NextIsTheEarliestUpcomingBlock()
    {
        var entries = new[] { Entry(16, 0, 17, 0, "Evening"), Entry(14, 0, 15, 0, "Afternoon") };

        var selection = PlanSelection.Select(entries, At(12, 0));

        Assert.Equal(PlanStatus.Next, selection.Status);
        Assert.Equal("Afternoon", selection.Entry!.Title);
    }

    [Fact]
    public void CompletedBlocksAreSkippedForNowAndNext()
    {
        var entries = new[]
        {
            Entry(11, 0, 13, 0, "Done already", completed: true),
            Entry(11, 30, 14, 0, "Next up"),
        };

        var selection = PlanSelection.Select(entries, At(11, 10));

        Assert.Equal(PlanStatus.Next, selection.Status);
        Assert.Equal("Next up", selection.Entry!.Title);
        Assert.Equal(1, selection.CompletedCount);
    }

    [Fact]
    public void OverlappingBlocksPickTheOneThatStartedFirst()
    {
        var entries = new[]
        {
            Entry(11, 30, 12, 30, "Second"),
            Entry(11, 0, 12, 0, "First"),
        };

        var selection = PlanSelection.Select(entries, At(11, 45));

        Assert.Equal(PlanStatus.Now, selection.Status);
        Assert.Equal("First", selection.Entry!.Title);
    }

    [Fact]
    public void OverlappingBlocksWithTheSameStartPickTheLongerOne()
    {
        var entries = new[]
        {
            Entry(11, 0, 12, 0, "Short"),
            Entry(11, 0, 13, 0, "Long"),
        };

        var selection = PlanSelection.Select(entries, At(11, 30));

        Assert.Equal("Long", selection.Entry!.Title);
    }

    [Fact]
    public void PastBlocksMeanDoneForTodayWithTheLastEnd()
    {
        var entries = new[] { Entry(9, 0, 10, 0, "A"), Entry(11, 0, 13, 0, "B") };

        var selection = PlanSelection.Select(entries, At(14, 0));

        Assert.Equal(PlanStatus.DoneToday, selection.Status);
        Assert.Null(selection.Entry);
        Assert.Equal(At(13, 0), selection.LastEnd);
        Assert.Equal(2, selection.EntryCount);
        Assert.Equal(0, selection.CompletedCount);
    }

    [Fact]
    public void AllCompletedReportsEveryEntryAsCompleted()
    {
        var entries = new[]
        {
            Entry(9, 0, 10, 0, "A", completed: true),
            Entry(11, 0, 13, 0, "B", completed: true),
        };

        var selection = PlanSelection.Select(entries, At(11, 30));

        Assert.Equal(PlanStatus.DoneToday, selection.Status);
        Assert.Equal(2, selection.EntryCount);
        Assert.Equal(2, selection.CompletedCount);
    }

    [Fact]
    public void EmptyDayHasNoPlans()
    {
        var selection = PlanSelection.Select([], At(11, 30));

        Assert.Equal(PlanStatus.NoPlans, selection.Status);
        Assert.Null(selection.Entry);
    }
}
