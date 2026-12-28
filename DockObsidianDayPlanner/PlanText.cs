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
/// The words on the Dock band: the running (or next) block's "HH:mm-HH:mm title"
/// on the first line, and how long is left or until it starts on the second.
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

        var selection = PlanSelection.Select(reading.Entries ?? [], now);
        switch (selection.Status)
        {
            case PlanStatus.Now:
            {
                var entry = selection.Entry!;
                return new BandText(Title(entry), $"Now · {Duration(entry.End - now)} left");
            }
            case PlanStatus.Next:
            {
                var entry = selection.Entry!;
                return new BandText(Title(entry), $"Next · in {Duration(entry.Start - now)}");
            }
            case PlanStatus.DoneToday:
            {
                if (selection.CompletedCount == selection.EntryCount)
                {
                    return new BandText("All done today", $"{selection.CompletedCount} done");
                }

                var ended = (selection.LastEnd ?? now).ToString("HH:mm", CultureInfo.InvariantCulture);
                return new BandText("No more plans today", $"Last block ended at {ended}");
            }
            default:
                return new BandText("No plans today", "Obsidian Day Planner");
        }
    }

    /// <summary>
    /// The band title for a block: its time range followed by the task, if it has one. The
    /// Dock cuts band titles off at a fixed width, so the range is written without spaces
    /// around the dash ("11:02-13:00") to leave room for the task.
    /// </summary>
    public static string Title(PlanEntry entry)
    {
        var range = $"{entry.Start.ToString("HH:mm", CultureInfo.InvariantCulture)}-{entry.End.ToString("HH:mm", CultureInfo.InvariantCulture)}";
        return string.IsNullOrWhiteSpace(entry.Title) ? range : $"{range} {entry.Title}";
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
