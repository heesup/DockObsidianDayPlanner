namespace DockObsidianDayPlanner;

/// <summary>One timed block of the daily note's Day planner section.</summary>
internal sealed record PlanEntry(DateTime Start, DateTime End, string Title, bool Completed);

internal enum PlanStatus
{
    /// <summary>A block is running now.</summary>
    Now,

    /// <summary>No block is running, but one starts later today.</summary>
    Next,

    /// <summary>Today had blocks and none is running or still to come.</summary>
    DoneToday,

    /// <summary>Today has no timed blocks at all.</summary>
    NoPlans,
}

internal sealed record PlanSelection(PlanStatus Status, PlanEntry? Entry, int EntryCount, int CompletedCount, DateTime? LastEnd)
{
    /// <summary>
    /// Picks what the Dock should show at <paramref name="now"/>. Completed blocks are
    /// skipped, so ticking a task off moves the band on to whatever is next.
    /// </summary>
    public static PlanSelection Select(IReadOnlyList<PlanEntry> entries, DateTime now)
    {
        PlanEntry? current = null;
        foreach (var entry in entries)
        {
            if (entry.Completed || now < entry.Start || now >= entry.End)
            {
                continue;
            }

            // Overlapping blocks: the one that started first, and on a tie the longer one.
            if (current is null || entry.Start < current.Start || (entry.Start == current.Start && entry.End > current.End))
            {
                current = entry;
            }
        }

        if (current is not null)
        {
            return new PlanSelection(PlanStatus.Now, current, entries.Count, CountCompleted(entries), null);
        }

        PlanEntry? next = null;
        foreach (var entry in entries)
        {
            if (entry.Completed || entry.Start <= now)
            {
                continue;
            }

            if (next is null || entry.Start < next.Start || (entry.Start == next.Start && entry.End < next.End))
            {
                next = entry;
            }
        }

        if (next is not null)
        {
            return new PlanSelection(PlanStatus.Next, next, entries.Count, CountCompleted(entries), null);
        }

        if (entries.Count == 0)
        {
            return new PlanSelection(PlanStatus.NoPlans, null, 0, 0, null);
        }

        var lastEnd = entries.Max(entry => entry.End);
        return new PlanSelection(PlanStatus.DoneToday, null, entries.Count, CountCompleted(entries), lastEnd);
    }

    private static int CountCompleted(IReadOnlyList<PlanEntry> entries)
    {
        var completed = 0;
        foreach (var entry in entries)
        {
            if (entry.Completed)
            {
                completed++;
            }
        }

        return completed;
    }
}
