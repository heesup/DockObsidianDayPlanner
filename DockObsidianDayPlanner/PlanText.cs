using System.Globalization;

namespace DockObsidianDayPlanner;

internal enum PlanReadingKind
{
    Plan,
    NoDailyNote,
    VaultNotFound,
    Unreadable,
}

/// <summary>What one look at the vault found, including where the daily note lives.</summary>
internal sealed record PlanReading(
    PlanReadingKind Kind,
    string? VaultPath = null,
    string? VaultName = null,
    string? NoteRelativePath = null,
    string? NoteFullPath = null,
    IReadOnlyList<PlanEntry>? Entries = null);

internal readonly record struct BandText(string Title, string Subtitle);

/// <summary>
/// The words on the Dock band: the time left in the running block (or until the next
/// one starts) and its task on the first line, then the running block's time range and the
/// rest of today's schedule as further subtitle lines.
/// Command Palette builds the Dock tooltip as "Title newline Subtitle", so the extra
/// subtitle lines are what the mouse-over tooltip shows as the whole day's plan.
/// </summary>
internal static class PlanText
{
    public static BandText Describe(PlanReading reading, DateTime now)
    {
        switch (reading.Kind)
        {
            case PlanReadingKind.VaultNotFound:
                return new BandText("Day planner —", "Obsidian vault not found");
            case PlanReadingKind.Unreadable:
                return new BandText("Day planner —", "Could not read the daily note");
            case PlanReadingKind.NoDailyNote:
                return new BandText("No plans today", "No daily note for today yet");
        }

        var entries = reading.Entries ?? [];
        var selection = PlanSelection.Select(entries, now);
        switch (selection.Status)
        {
            case PlanStatus.Now:
            {
                var entry = selection.Entry!;
                return new BandText(
                    Lead(Duration(entry.End - now), entry.Title),
                    WithSchedule($"{ScheduleLine(entry)} · Now", entries, entry));
            }
            case PlanStatus.Next:
            {
                var entry = selection.Entry!;
                return new BandText(
                    Lead($"in {Duration(entry.Start - now)}", entry.Title),
                    WithSchedule($"{ScheduleLine(entry)} · Next", entries, entry));
            }
            case PlanStatus.DoneToday:
            {
                if (selection.CompletedCount == selection.EntryCount)
                {
                    return new BandText(
                        "All done today",
                        WithSchedule($"{selection.CompletedCount} done", entries, focus: null));
                }

                var ended = (selection.LastEnd ?? now).ToString("HH:mm", CultureInfo.InvariantCulture);
                return new BandText(
                    "No more plans today",
                    WithSchedule($"Last block ended at {ended}", entries, focus: null));
            }
            default:
                return new BandText("No plans today", "Obsidian Day Planner");
        }
    }

    /// <summary>
    /// The band title: how long is left (or until the block starts) and the task, when the
    /// block has one. The Dock cuts band titles off at a fixed width, so the countdown
    /// comes first and the time range moves to the subtitle.
    /// </summary>
    public static string Lead(string time, string title) =>
        string.IsNullOrWhiteSpace(title) ? time : $"{time} · {title}";

    /// <summary>The block's time range as the daily note writes it ("11:02-13:00").</summary>
    public static string Range(PlanEntry entry) =>
        $"{entry.Start.ToString("HH:mm", CultureInfo.InvariantCulture)}-{entry.End.ToString("HH:mm", CultureInfo.InvariantCulture)}";

    /// <summary>One schedule line for the tooltip: time range first, then the task, in time order.</summary>
    public static string ScheduleLine(PlanEntry entry)
    {
        var line = string.IsNullOrWhiteSpace(entry.Title) ? Range(entry) : $"{Range(entry)} {entry.Title}";
        return entry.Completed ? $"{line} · done" : line;
    }

    /// <summary>
    /// The block in focus ("11:02-13:00 Finish the report · Now") first, then every other
    /// block of the day in time order. The first line is what a Dock that shows subtitles
    /// displays in the band; all lines are shown in the tooltip.
    /// </summary>
    private static string WithSchedule(string focusLine, IReadOnlyList<PlanEntry> entries, PlanEntry? focus)
    {
        var lines = new List<string> { focusLine };
        foreach (var entry in entries.OrderBy(entry => entry.Start).ThenBy(entry => entry.End))
        {
            if (focus is not null && ReferenceEquals(entry, focus))
            {
                continue;
            }

            lines.Add(ScheduleLine(entry));
        }

        return string.Join("\n", lines);
    }

    /// <summary>A countdown rounded up to whole minutes, so a running block never reads "0m left".</summary>
    internal static string Duration(TimeSpan span)
    {
        var totalMinutes = Math.Max(1, (int)Math.Ceiling(span.TotalMinutes));
        var hours = totalMinutes / 60;
        var minutes = totalMinutes % 60;
        if (hours > 0)
        {
            return minutes > 0 ? $"{hours}h {minutes}m" : $"{hours}h";
        }

        return $"{minutes}m";
    }
}
