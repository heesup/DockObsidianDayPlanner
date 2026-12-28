using System.Globalization;
using Microsoft.CommandPalette.Extensions;
using Xunit;

namespace DockObsidianDayPlanner.Tests;

public sealed class DailyNoteFormatTests
{
    [Theory]
    [InlineData("YYYY-MM-DD", "2026-12-28")]
    [InlineData("YYYY/MM/DD", "2026/12/28")]
    [InlineData("YY.M.D", "26.12.28")]
    [InlineData("D MMM YYYY", "28 Dec 2026")]
    [InlineData("MMMM D, YYYY", "December 28, 2026")]
    [InlineData("YYYY-MM-DD ddd", "2026-12-28 Mon")]
    [InlineData("dddd, MMMM D", "Monday, December 28")]
    [InlineData("[Day] YYYY-MM-DD", "Day 2026-12-28")]
    [InlineData("[Daily]/YYYY-MM-DD", "Daily/2026-12-28")]
    [InlineData("YYYY-MM-DD-ddd", "2026-12-28-Mon")]
    [InlineData(null, "2026-12-28")]
    [InlineData("  ", "2026-12-28")]
    public void FormatsLikeMomentDoesForDailyNotes(string? format, string expected)
    {
        Assert.Equal(expected, DailyNoteFormat.FormatDate(format, new DateOnly(2026, 12, 28), CultureInfo.GetCultureInfo("en-US")));
    }
}

public sealed class DayPlannerOptionsTests
{
    [Fact]
    public void ReadsThePluginSettings()
    {
        var options = DayPlannerOptions.FromPluginData(
            """{"plannerHeading":"Schedule","extendDurationUntilNext":true,"defaultDurationMinutes":45,"minimalDurationMinutes":5}""");

        Assert.Equal(new DayPlannerOptions("Schedule", true, 45, 5), options);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("[]")]
    [InlineData("{}")]
    public void FallsBackToThePluginDefaults(string? json)
    {
        Assert.Equal(new DayPlannerOptions("Day planner", false, 30, 10), DayPlannerOptions.FromPluginData(json));
    }

    [Fact]
    public void OddDurationValuesKeepTheDefaults()
    {
        var options = DayPlannerOptions.FromPluginData("""{"defaultDurationMinutes":0,"minimalDurationMinutes":5000,"plannerHeading":"  "}""");

        Assert.Equal(new DayPlannerOptions("Day planner", false, 30, 10), options);
    }
}

public sealed class DailyNoteLocatorTests
{
    [Fact]
    public void UsesTheCoreDailyNotesSettings()
    {
        using var vault = new TempFolder();
        vault.Write(".obsidian/daily-notes.json", """{"folder":"diary","format":"YYYY-MM-DD"}""");

        var location = DailyNoteLocator.Resolve(vault.Path, new DateTime(2026, 12, 28, 11, 0, 0));

        Assert.NotNull(location);
        Assert.Equal("diary/2026-12-28.md", location.RelativePath);
        Assert.Equal(Path.Combine(vault.Path, "diary", "2026-12-28.md"), location.FullPath);
        Assert.Equal(Path.GetFileName(vault.Path), location.VaultName);
    }

    [Fact]
    public void PeriodicNotesOverrideCoreDailyNotesWhenDailyIsEnabled()
    {
        using var vault = new TempFolder();
        vault.Write(".obsidian/daily-notes.json", """{"folder":"core","format":"YYYY-MM-DD"}""");
        vault.Write(".obsidian/plugins/periodic-notes/data.json", """{"daily":{"enabled":true,"format":"YYYY-MM-DD","folder":"periodic"}}""");

        var location = DailyNoteLocator.Resolve(vault.Path, new DateTime(2026, 12, 28, 11, 0, 0));

        Assert.Equal("periodic/2026-12-28.md", location!.RelativePath);
    }

    [Fact]
    public void DisabledPeriodicNotesLeaveCoreSettingsInCharge()
    {
        using var vault = new TempFolder();
        vault.Write(".obsidian/daily-notes.json", """{"folder":"core","format":"YYYY-MM-DD"}""");
        vault.Write(".obsidian/plugins/periodic-notes/data.json", """{"daily":{"enabled":false,"format":"YYYY-MM-DD","folder":"periodic"}}""");

        var location = DailyNoteLocator.Resolve(vault.Path, new DateTime(2026, 12, 28, 11, 0, 0));

        Assert.Equal("core/2026-12-28.md", location!.RelativePath);
    }

    [Fact]
    public void MissingSettingsMeanTheObsidianDefaults()
    {
        using var vault = new TempFolder();

        var location = DailyNoteLocator.Resolve(vault.Path, new DateTime(2026, 1, 5, 9, 0, 0));

        Assert.Equal("2026-01-05.md", location!.RelativePath);
        Assert.Equal(Path.Combine(vault.Path, "2026-01-05.md"), location.FullPath);
    }
}

public sealed class VaultLocatorTests
{
    [Fact]
    public void PrefersTheVaultObsidianHasOpen()
    {
        using var open = new TempFolder();
        using var recent = new TempFolder();
        using var config = new TempFolder();
        var json = "{\"vaults\":{\"a\":{\"path\":" + System.Text.Json.JsonSerializer.Serialize(recent.Path) +
            ",\"ts\":200},\"b\":{\"path\":" + System.Text.Json.JsonSerializer.Serialize(open.Path) + ",\"ts\":100,\"open\":true}}}";
        config.Write("obsidian.json", json);

        Assert.Equal(open.Path, VaultLocator.FindOpenVault(Path.Combine(config.Path, "obsidian.json")));
    }

    [Fact]
    public void WithoutAnOpenVaultUsesTheMostRecentlyUsedOne()
    {
        using var older = new TempFolder();
        using var newer = new TempFolder();
        using var config = new TempFolder();
        var json = "{\"vaults\":{\"a\":{\"path\":" + System.Text.Json.JsonSerializer.Serialize(older.Path) +
            ",\"ts\":100},\"b\":{\"path\":" + System.Text.Json.JsonSerializer.Serialize(newer.Path) + ",\"ts\":200}}}";
        config.Write("obsidian.json", json);

        Assert.Equal(newer.Path, VaultLocator.FindOpenVault(Path.Combine(config.Path, "obsidian.json")));
    }

    [Fact]
    public void MissingOrBrokenConfigurationFindsNothing()
    {
        using var config = new TempFolder();
        Assert.Null(VaultLocator.FindOpenVault(Path.Combine(config.Path, "missing.json")));

        config.Write("broken.json", "{not json");
        Assert.Null(VaultLocator.FindOpenVault(Path.Combine(config.Path, "broken.json")));

        config.Write("gone.json", """{"vaults":{"a":{"path":"Z:\\no\\such\\vault","ts":1,"open":true}}}""");
        Assert.Null(VaultLocator.FindOpenVault(Path.Combine(config.Path, "gone.json")));
    }
}

public sealed class ObsidianUriTests
{
    [Fact]
    public void BuildsALinkToTheDailyNoteWithoutItsExtension()
    {
        var uri = ObsidianUri.ForNote("MyVault", "diary/2026-12-28.md", noteExists: true);

        Assert.Equal(
            "obsidian://open?vault=MyVault&file=diary%2F2026-12-28",
            uri);
    }

    [Fact]
    public void EscapesSpacesInTheVaultNameAndPath()
    {
        Assert.Equal(
            "obsidian://open?vault=My%20Vault&file=my%20note",
            ObsidianUri.ForNote("My Vault", "my note.md", noteExists: true));
        Assert.Equal(
            "obsidian://open?vault=My%20Vault&file=my%20folder%2Fmy%20note",
            ObsidianUri.ForNote("My Vault", "my folder/my note.md", noteExists: true));
    }

    [Fact]
    public void OpensTheVaultWhenTheNoteDoesNotExistYet()
    {
        Assert.Equal("obsidian://open?vault=My%20Vault", ObsidianUri.ForNote("My Vault", "Note.md", noteExists: false));
    }
}

public sealed class VaultPlanSourceTests
{
    private static readonly DateTime Now = new(2026, 12, 28, 10, 30, 0);

    [Fact]
    public void ReadsTheDailyNoteWithTheVaultsDailyNotesAndPluginSettings()
    {
        using var vault = new TempFolder();
        vault.Write(".obsidian/daily-notes.json", """{"folder":"diary","format":"YYYY-MM-DD"}""");
        vault.Write(
            ".obsidian/plugins/obsidian-day-planner/data.json",
            """{"plannerHeading":"Day planner","extendDurationUntilNext":true,"defaultDurationMinutes":20,"minimalDurationMinutes":10}""");
        vault.Write("diary/2026-12-28.md", "## Day planner\n- [ ] 10:00 Wake up\n- [ ] 11:30 Standup\n");
        var source = new VaultPlanSource(() => vault.Path);

        var reading = source.Read(Now);

        Assert.Equal(PlanReadingKind.Plan, reading.Kind);
        Assert.Equal("diary/2026-12-28.md", reading.NoteRelativePath);
        Assert.Equal(Path.Combine(vault.Path, "diary", "2026-12-28.md"), reading.NoteFullPath);
        Assert.NotNull(reading.Entries);
        Assert.Equal(2, reading.Entries!.Count);
        Assert.Equal(new DateTime(2026, 12, 28, 11, 30, 0), reading.Entries[0].End);
        Assert.Equal(new DateTime(2026, 12, 28, 11, 50, 0), reading.Entries[1].End);
    }

    [Fact]
    public void WithoutPluginSettingsThePluginDefaultsApply()
    {
        using var vault = new TempFolder();
        vault.Write("2026-12-28.md", "## Day planner\n- [ ] 10:00 Wake up\n");
        var source = new VaultPlanSource(() => vault.Path);

        var reading = source.Read(Now);

        var entry = Assert.Single(reading.Entries!);
        Assert.Equal(new DateTime(2026, 12, 28, 10, 30, 0), entry.End);
    }

    [Fact]
    public void MissingDailyNoteIsReportedSeparately()
    {
        using var vault = new TempFolder();
        var source = new VaultPlanSource(() => vault.Path);

        var reading = source.Read(Now);

        Assert.Equal(PlanReadingKind.NoDailyNote, reading.Kind);
        Assert.Equal("2026-12-28.md", reading.NoteRelativePath);
        Assert.Empty(reading.Entries!);
    }

    [Fact]
    public void MissingVaultIsReported()
    {
        using var vault = new TempFolder();
        var source = new VaultPlanSource(() => Path.Combine(vault.Path, "does-not-exist"));

        var reading = source.Read(Now);

        Assert.Equal(PlanReadingKind.VaultNotFound, reading.Kind);
    }

    [Fact]
    public void FallsBackToTheVaultOpenInObsidianWhenNoVaultIsChosen()
    {
        using var vault = new TempFolder();
        using var obsidian = new TempFolder();
        vault.Write("2026-12-28.md", "## Day planner\n- [ ] 10:00 - 11:00 From the open vault\n");
        obsidian.Write(
            "obsidian.json",
            "{\"vaults\":{\"a\":{\"path\":" + System.Text.Json.JsonSerializer.Serialize(vault.Path) + ",\"ts\":1,\"open\":true}}}");
        var source = new VaultPlanSource(() => null, Path.Combine(obsidian.Path, "obsidian.json"));

        var reading = source.Read(Now);

        Assert.Equal(PlanReadingKind.Plan, reading.Kind);
        Assert.Equal("From the open vault", Assert.Single(reading.Entries!).Title);
    }
}

public sealed class DockBandTests
{
    [Fact]
    public void BandShowsTheRunningPlanAndIsTheOnlyThingTheExtensionAdds()
    {
        using var vault = new TempFolder();
        var now = DateTime.Now;
        var start = now.AddMinutes(-5);
        var end = now.AddMinutes(55);
        vault.Write(".obsidian/daily-notes.json", """{"folder":"","format":"YYYY-MM-DD"}""");
        vault.Write(
            $"{now:yyyy-MM-dd}.md",
            $"## Day planner\n- [ ] {start:HH:mm} - {end:HH:mm} Deep work\n");
        var settings = new PlannerSettings(Path.Combine(vault.Path, "settings.json"));
        using var provider = new DockObsidianDayPlannerCommandsProvider(
            settings,
            startTimer: false,
            source: new VaultPlanSource(() => vault.Path));

        Assert.Empty(provider.TopLevelCommands());
        var band = Assert.Single(provider.GetDockBands()!);
        Assert.Equal("dockobsidiandayplanner.dock.dayplanner", band.Command.Id);
        var page = Assert.IsAssignableFrom<IListPage>(band.Command);
        var item = Assert.Single(page.GetItems());
        Assert.EndsWith("Deep work", item.Title);
        var firstSubtitleLine = item.Subtitle.Split('\n')[0];
        Assert.True(firstSubtitleLine.EndsWith(" · Now", StringComparison.Ordinal) || firstSubtitleLine.EndsWith(" · Next", StringComparison.Ordinal));
        Assert.Equal(item.Title, provider.BandTitle);
        Assert.Equal(item.Subtitle, provider.BandSubtitle);
    }

    [Fact]
    public void TheBandFollowsEditsToTheDailyNote()
    {
        using var vault = new TempFolder();
        var now = DateTime.Now;
        var notePath = $"{now:yyyy-MM-dd}.md";
        vault.Write(notePath, $"## Day planner\n- [ ] {now.AddMinutes(-5):HH:mm} - {now.AddMinutes(55):HH:mm} First task\n");
        var settings = new PlannerSettings(Path.Combine(vault.Path, "settings.json"));
        using var provider = new DockObsidianDayPlannerCommandsProvider(
            settings,
            startTimer: false,
            source: new VaultPlanSource(() => vault.Path));

        Assert.EndsWith("First task", provider.BandTitle);

        vault.Write(notePath, $"## Day planner\n- [ ] {now.AddMinutes(-5):HH:mm} - {now.AddMinutes(55):HH:mm} Second task\n");
        provider.RefreshNow();

        Assert.EndsWith("Second task", provider.BandTitle);
        Assert.NotEqual("First task", provider.BandTitle);
    }
}

/// <summary>A throwaway directory that is removed after the test.</summary>
public sealed class TempFolder : IDisposable
{
    public TempFolder()
    {
        Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "DockObsidianDayPlannerTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path);
    }

    public string Path { get; }

    public void Write(string relativePath, string content)
    {
        var fullPath = System.IO.Path.Combine(Path, relativePath);
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(fullPath)!);
        File.WriteAllText(fullPath, content);
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(Path, recursive: true);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // Left behind in the temp folder; harmless.
        }
    }
}
