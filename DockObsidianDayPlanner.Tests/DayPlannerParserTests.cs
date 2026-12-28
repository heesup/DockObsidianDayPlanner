using Xunit;

namespace DockObsidianDayPlanner.Tests;

public sealed class DayPlannerParserTests
{
    private static readonly DateOnly Day = new(2026, 12, 28);

    private static DateTime At(int hour, int minute) => new(2026, 12, 28, hour, minute, 0);

    private const string Note = """
        # 2026-12-28
        ## TODO
        - [ ] 08:00 - 09:00 not in the Day planner section

        ## Done Today
        ```tasks
        done 2026-12-28
        ```

        ## Day planner
        - [ ] 11:02 - 13:00 Finish the report
        - [x] 09:00 - 10:00 Morning run
        - [ ] 14:00 - 14:30

        ## Notes
        - [ ] 15:00 - 16:00 not in the section either
        """;

    [Fact]
    public void ParsesTheDayPlannerSectionOnly()
    {
        var entries = DayPlannerParser.Parse(Note, Day);

        Assert.Collection(
            entries,
            first =>
            {
                Assert.Equal(At(9, 0), first.Start);
                Assert.Equal(At(10, 0), first.End);
                Assert.Equal("Morning run", first.Title);
                Assert.True(first.Completed);
            },
            second =>
            {
                Assert.Equal(At(11, 2), second.Start);
                Assert.Equal(At(13, 0), second.End);
                Assert.Equal("Finish the report", second.Title);
                Assert.False(second.Completed);
            },
            third =>
            {
                Assert.Equal(At(14, 0), third.Start);
                Assert.Equal(At(14, 30), third.End);
                Assert.Equal(string.Empty, third.Title);
                Assert.False(third.Completed);
            });
    }

    [Fact]
    public void TaskWithoutEndTimeUsesDefaultDuration()
    {
        var entries = DayPlannerParser.Parse("## Day planner\n- [ ] 10:00 Wake up\n", Day);

        var entry = Assert.Single(entries);
        Assert.Equal(At(10, 0), entry.Start);
        Assert.Equal(At(10, 30), entry.End);
        Assert.Equal("Wake up", entry.Title);
    }

    [Fact]
    public void TaskWithoutEndTimeStretchesToTheNextTaskWhenThePluginSettingIsOn()
    {
        var options = new DayPlannerOptions(ExtendDurationUntilNext: true);
        var note = "## Day planner\n- [ ] 10:00 Wake up\n- [ ] 11:30 Standup\n";

        var entries = DayPlannerParser.Parse(note, Day, options);

        Assert.Equal(At(11, 30), entries[0].End);
        Assert.Equal(At(12, 0), entries[1].End);
    }

    [Fact]
    public void StretchingUsesTheNextTaskEvenWhenItIsCompleted()
    {
        var options = new DayPlannerOptions(ExtendDurationUntilNext: true);
        var note = "## Day planner\n- [ ] 10:00 Wake up\n- [x] 11:30 Standup\n";

        var entries = DayPlannerParser.Parse(note, Day, options);

        Assert.Equal(At(11, 30), entries[0].End);
    }

    [Fact]
    public void StretchingKeepsExplicitEndTimes()
    {
        var options = new DayPlannerOptions(ExtendDurationUntilNext: true);
        var note = "## Day planner\n- [ ] 10:00 - 10:20 Coffee\n- [ ] 11:30 Standup\n";

        var entries = DayPlannerParser.Parse(note, Day, options);

        Assert.Equal(At(10, 20), entries[0].End);
    }

    [Theory]
    [InlineData("- [ ] 10:00 - 11:00 Task")]
    [InlineData("* [ ] 10:00 - 11:00 Task")]
    [InlineData("+ [ ] 10:00 - 11:00 Task")]
    [InlineData("  - [ ] 10:00 - 11:00 Task")]
    [InlineData("- [ ] 10:00-11:00 Task")]
    [InlineData("- [ ] 10:00 – 11:00 Task")]
    [InlineData("- [ ] 10:00 — 11:00 Task")]
    public void AcceptsTheShapesThePluginWrites(string line)
    {
        var entries = DayPlannerParser.Parse($"## Day planner\n{line}\n", Day);

        var entry = Assert.Single(entries);
        Assert.Equal(At(10, 0), entry.Start);
        Assert.Equal(At(11, 0), entry.End);
        Assert.Equal("Task", entry.Title);
    }

    [Fact]
    public void RangePastMidnightEndsOnTheNextDay()
    {
        var entries = DayPlannerParser.Parse("## Day planner\n- [ ] 23:00 - 00:30 Late shift\n", Day);

        var entry = Assert.Single(entries);
        Assert.Equal(At(23, 0), entry.Start);
        Assert.Equal(new DateTime(2026, 12, 29, 0, 30, 0), entry.End);
    }

    [Fact]
    public void ParsesTwelveHourTimes()
    {
        var entries = DayPlannerParser.Parse(
            "## Day planner\n- [ ] 1:30 PM - 2:45 PM Meeting\n- [ ] 12:00 AM - 12:30 AM Midnight\n",
            Day);

        Assert.Equal(At(0, 0), entries[0].Start);
        Assert.Equal(At(0, 30), entries[0].End);
        Assert.Equal(At(13, 30), entries[1].Start);
        Assert.Equal(At(14, 45), entries[1].End);
    }

    [Fact]
    public void HandlesWindowsLineEndings()
    {
        var entries = DayPlannerParser.Parse("## Day planner\r\n- [ ] 10:00 - 11:00 Task\r\n", Day);

        var entry = Assert.Single(entries);
        Assert.Equal("Task", entry.Title);
        Assert.Equal(At(11, 0), entry.End);
    }

    [Fact]
    public void ReadsSubheadingsInsideTheSection()
    {
        var note = "## Day planner\n### Morning\n- [ ] 10:00 - 11:00 Task\n## Notes\n- [ ] 12:00 - 13:00 Other\n";

        var entry = Assert.Single(DayPlannerParser.Parse(note, Day));
        Assert.Equal("Task", entry.Title);
    }

    [Fact]
    public void IgnoresTasksInsideCodeBlocksInTheSection()
    {
        var note = "## Day planner\n```markdown\n- [ ] 10:00 - 11:00 Example\n```\n- [ ] 12:00 - 13:00 Real\n";

        var entry = Assert.Single(DayPlannerParser.Parse(note, Day));
        Assert.Equal("Real", entry.Title);
    }

    [Fact]
    public void IgnoresTasksBeforeTheSectionAndInsideCodeBlocks()
    {
        var note = "# A note\n```\n## Day planner\n- [ ] 10:00 - 11:00 Example\n```\n## TODO\n- [ ] 09:00 - 10:00 Todo\n";

        Assert.Empty(DayPlannerParser.Parse(note, Day));
    }

    [Fact]
    public void UsesTheHeadingFromThePluginSettings()
    {
        var options = new DayPlannerOptions(PlannerHeading: "Schedule");
        var note = "## Schedule\n- [ ] 10:00 - 11:00 Task\n## Day planner\n- [ ] 12:00 - 13:00 Other\n";

        var entry = Assert.Single(DayPlannerParser.Parse(note, Day, options));
        Assert.Equal("Task", entry.Title);
    }

    [Fact]
    public void ClosingHashesDoNotHideTheHeading()
    {
        var entry = Assert.Single(DayPlannerParser.Parse("## Day planner ##\n- [ ] 10:00 - 11:00 Task\n", Day));
        Assert.Equal("Task", entry.Title);
    }

    [Theory]
    [InlineData("## Day planner\n- [ ] 25:00 - 26:00 Bad\n")]
    [InlineData("## Day planner\n- [ ] 10:60 - 11:00 Bad\n")]
    [InlineData("## Day planner\n- [ ] 10:00 - 11:70 Bad\n")]
    [InlineData("## Day planner\n- [ ] no time here\n")]
    [InlineData("## Day planner\njust a sentence\n")]
    [InlineData("## Day planner\n- [ ] \n")]
    [InlineData("## Day planner\n- bullet without a checkbox\n")]
    [InlineData("## Day planner\n")]
    [InlineData("## Notes\n- [ ] 10:00 - 11:00 Task\n")]
    [InlineData("")]
    public void IgnoresLinesThatAreNotTimedTasks(string note)
    {
        Assert.Empty(DayPlannerParser.Parse(note, Day));
    }

    [Fact]
    public void TitlesKeepTheirText()
    {
        var entries = DayPlannerParser.Parse(
            "## Day planner\n- [ ] 13:16 - 14:00 Interview prep. Watch the video https://example.com/a b\n",
            Day);

        Assert.Equal("Interview prep. Watch the video https://example.com/a b", entries[0].Title);
    }
}
