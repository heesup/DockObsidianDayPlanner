using Xunit;

namespace DockObsidianDayPlanner.Tests;

public sealed class PlanTextTests
{
    private static DateTime At(int hour, int minute) => new(2026, 12, 28, hour, minute, 0);

    private static PlanReading Reading(params PlanEntry[] entries) => new(PlanReadingKind.Plan, Entries: entries);

    [Fact]
    public void RunningBlockShowsTimeLeftAndTheTask()
    {
        var reading = Reading(new PlanEntry(At(11, 2), At(13, 0), "Write the report", false));

        var text = PlanText.Describe(reading, At(11, 5));

        Assert.Equal("1h 55m · Write the report", text.Title);
        Assert.Equal("11:02-13:00 Write the report · Now", text.Subtitle);
    }

    [Fact]
    public void RunningBlockWithoutTitleShowsOnlyTheTimeLeft()
    {
        var reading = Reading(new PlanEntry(At(11, 2), At(13, 0), "", false));

        var text = PlanText.Describe(reading, At(11, 5));

        Assert.Equal("1h 55m", text.Title);
        Assert.Equal("11:02-13:00 · Now", text.Subtitle);
    }

    [Fact]
    public void NextBlockCountsDownToItsStartAndNamesTheTask()
    {
        var reading = Reading(new PlanEntry(At(14, 0), At(15, 0), "Interview", false));

        var text = PlanText.Describe(reading, At(13, 28));

        Assert.Equal("in 32m · Interview", text.Title);
        Assert.Equal("14:00-15:00 Interview · Next", text.Subtitle);
    }

    [Fact]
    public void LessThanAMinuteStillReadsAsAMinute()
    {
        var reading = Reading(new PlanEntry(At(11, 0), At(13, 0), "Task", false));

        var text = PlanText.Describe(reading, At(12, 59).AddSeconds(30));

        Assert.Equal("1m · Task", text.Title);
    }

    [Theory]
    [InlineData(65, "1h 5m")]
    [InlineData(120, "2h")]
    [InlineData(45, "45m")]
    public void FormatsCountdowns(int minutes, string expected)
    {
        Assert.Equal(expected, PlanText.Duration(TimeSpan.FromMinutes(minutes)));
    }

    [Fact]
    public void TooltipListsTheRunningBlockThenTheRestOfTheDayInTimeOrder()
    {
        var reading = Reading(
            new PlanEntry(At(16, 30), At(17, 30), "Review", false),
            new PlanEntry(At(11, 2), At(13, 0), "Write the report", false),
            new PlanEntry(At(9, 0), At(10, 0), "Morning run", true),
            new PlanEntry(At(14, 0), At(15, 0), "Interview prep", false));

        var text = PlanText.Describe(reading, At(11, 5));

        Assert.Equal("1h 55m · Write the report", text.Title);
        Assert.Equal(
            "11:02-13:00 Write the report · Now\n" +
            "09:00-10:00 Morning run · done\n" +
            "14:00-15:00 Interview prep\n" +
            "16:30-17:30 Review",
            text.Subtitle);
    }

    [Fact]
    public void TooltipWhenWaitingForTheNextBlockStillListsTheWholeDay()
    {
        var reading = Reading(
            new PlanEntry(At(14, 0), At(15, 0), "Interview prep", false),
            new PlanEntry(At(9, 0), At(10, 0), "Morning run", true),
            new PlanEntry(At(16, 30), At(17, 30), "", false));

        var text = PlanText.Describe(reading, At(13, 40));

        Assert.Equal("in 20m · Interview prep", text.Title);
        Assert.Equal(
            "14:00-15:00 Interview prep · Next\n" +
            "09:00-10:00 Morning run · done\n" +
            "16:30-17:30",
            text.Subtitle);
    }

    [Fact]
    public void PastBlocksShowThatNothingIsLeftToday()
    {
        var reading = Reading(new PlanEntry(At(11, 2), At(13, 0), "Work", false));

        var text = PlanText.Describe(reading, At(15, 0));

        Assert.Equal(new BandText("No more plans today", "Last block ended at 13:00\n11:02-13:00 Work"), text);
    }

    [Fact]
    public void AllCompletedBlocksShowAllDone()
    {
        var reading = Reading(
            new PlanEntry(At(9, 0), At(10, 0), "A", true),
            new PlanEntry(At(11, 0), At(12, 0), "B", true));

        var text = PlanText.Describe(reading, At(11, 30));

        Assert.Equal("All done today", text.Title);
        Assert.Equal("2 done\n09:00-10:00 A · done\n11:00-12:00 B · done", text.Subtitle);
    }

    [Fact]
    public void EmptyDayAndMissingFilesHaveTheirOwnWords()
    {
        Assert.Equal(new BandText("No plans today", "Obsidian Day Planner"), PlanText.Describe(Reading(), At(11, 0)));

        var noNote = PlanText.Describe(new PlanReading(PlanReadingKind.NoDailyNote), At(11, 0));
        Assert.Equal("No plans today", noNote.Title);
        Assert.Equal("No daily note for today yet", noNote.Subtitle);

        var noVault = PlanText.Describe(new PlanReading(PlanReadingKind.VaultNotFound), At(11, 0));
        Assert.Equal("Day planner —", noVault.Title);
        Assert.Equal("Obsidian vault not found", noVault.Subtitle);

        var unreadable = PlanText.Describe(new PlanReading(PlanReadingKind.Unreadable), At(11, 0));
        Assert.Equal("Day planner —", unreadable.Title);
        Assert.Equal("Could not read the daily note", unreadable.Subtitle);
    }
}
