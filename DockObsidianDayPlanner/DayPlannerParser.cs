using System.Globalization;
using System.Text.RegularExpressions;

namespace DockObsidianDayPlanner;

/// <summary>
/// Reads the timed tasks of the Day planner section of a daily note, the way the
/// obsidian-day-planner plugin lays them out in the note:
/// "- [ ] 11:02 - 13:00 title" for a block with an end time, or "- [ ] 11:02 title" for
/// one whose end comes from the next block or the plugin's default duration.
/// </summary>
internal static partial class DayPlannerParser
{
    [GeneratedRegex(@"^[ \t]*[-*+][ \t]+\[(?<status>[^\]])\](?:[ \t]+(?<body>.*))?$")]
    private static partial Regex TaskLine();

    [GeneratedRegex(@"^(?<sh>\d{1,2}):(?<sm>\d{2})(?::\d{2})?(?:[ \t]*(?<samp>[AaPp]\.?[Mm]\.?))?(?:[ \t]*[-–—~][ \t]*(?<eh>\d{1,2}):(?<em>\d{2})(?::\d{2})?(?:[ \t]*(?<eamp>[AaPp]\.?[Mm]\.?))?)?(?:[ \t]+(?<title>.*))?$")]
    private static partial Regex TimedBody();

    [GeneratedRegex(@"^ {0,3}(?<hashes>#{1,6})(?:[ \t]+(?<text>.*?))?[ \t]*$")]
    private static partial Regex HeadingLine();

    [GeneratedRegex(@"(?:^|[ \t]+)#+[ \t]*$")]
    private static partial Regex ClosingHashes();

    private readonly record struct RawTask(TimeSpan Start, TimeSpan? End, string Title, bool Completed);

    /// <summary>
    /// Parses the first Day planner section of <paramref name="noteText"/>. Tasks keep their
    /// completed flag; callers decide whether a completed block is still "now".
    /// </summary>
    public static IReadOnlyList<PlanEntry> Parse(string noteText, DateOnly date, DayPlannerOptions? options = null)
    {
        options ??= new DayPlannerOptions();
        var tasks = ReadSection(noteText, options.PlannerHeading);
        if (tasks.Count == 0)
        {
            return [];
        }

        var day = date.ToDateTime(TimeOnly.MinValue);
        var defaultDuration = TimeSpan.FromMinutes(Math.Max(options.DefaultDurationMinutes, 1));
        var entries = new List<PlanEntry>(tasks.Count);

        foreach (var task in tasks)
        {
            var start = day + task.Start;
            DateTime end;
            if (task.End is { } explicitEnd)
            {
                end = day + explicitEnd;
                // "23:00 - 00:30" is a block that runs past midnight.
                if (end <= start)
                {
                    end = end.AddDays(1);
                }
            }
            else if (options.ExtendDurationUntilNext && NextStartAfter(tasks, task.Start) is { } nextStart)
            {
                // Stretch to the next timed block. A completed block still marks the next time.
                end = day + nextStart;
            }
            else
            {
                end = start + defaultDuration;
            }

            entries.Add(new PlanEntry(start, end, task.Title, task.Completed));
        }

        return entries
            .OrderBy(entry => entry.Start)
            .ThenBy(entry => entry.End)
            .ThenBy(entry => entry.Title, StringComparer.Ordinal)
            .ToArray();
    }

    private static TimeSpan? NextStartAfter(List<RawTask> tasks, TimeSpan start)
    {
        TimeSpan? next = null;
        foreach (var task in tasks)
        {
            if (task.Start > start && (next is null || task.Start < next.Value))
            {
                next = task.Start;
            }
        }

        return next;
    }

    private static List<RawTask> ReadSection(string noteText, string heading)
    {
        var tasks = new List<RawTask>();
        var lines = noteText.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
        var wanted = heading.Trim();
        if (wanted.Length == 0)
        {
            return tasks;
        }

        var inSection = false;
        var sectionLevel = 0;
        var inFence = false;
        var fenceChar = '\0';
        var fenceLength = 0;

        foreach (var line in lines)
        {
            if (inFence)
            {
                if (IsFenceClose(line, fenceChar, fenceLength))
                {
                    inFence = false;
                }

                continue;
            }

            if (IsFenceOpen(line, out fenceChar, out fenceLength))
            {
                inFence = true;
                continue;
            }

            var headingMatch = HeadingLine().Match(line);
            if (headingMatch.Success)
            {
                var level = headingMatch.Groups["hashes"].Value.Length;
                var text = ClosingHashes().Replace(headingMatch.Groups["text"].Value, string.Empty).Trim();
                if (inSection)
                {
                    if (level <= sectionLevel)
                    {
                        break;
                    }
                }
                else if (text.Equals(wanted, StringComparison.OrdinalIgnoreCase))
                {
                    inSection = true;
                    sectionLevel = level;
                }

                continue;
            }

            if (!inSection)
            {
                continue;
            }

            var taskMatch = TaskLine().Match(line);
            if (!taskMatch.Success)
            {
                continue;
            }

            var body = taskMatch.Groups["body"].Value.Trim();
            if (body.Length == 0)
            {
                continue;
            }

            var timeMatch = TimedBody().Match(body);
            if (!timeMatch.Success)
            {
                continue;
            }

            if (!TryParseTime(timeMatch.Groups["sh"].Value, timeMatch.Groups["sm"].Value, timeMatch.Groups["samp"].Value, out var start))
            {
                continue;
            }

            TimeSpan? end = null;
            if (timeMatch.Groups["eh"].Success)
            {
                if (!TryParseTime(timeMatch.Groups["eh"].Value, timeMatch.Groups["em"].Value, timeMatch.Groups["eamp"].Value, out var parsedEnd))
                {
                    continue;
                }

                end = parsedEnd;
            }

            tasks.Add(new RawTask(
                start,
                end,
                timeMatch.Groups["title"].Value.Trim(),
                taskMatch.Groups["status"].Value != " "));
        }

        return tasks;
    }

    private static bool IsFenceOpen(string line, out char fenceChar, out int fenceLength)
    {
        fenceChar = '\0';
        fenceLength = 0;
        var index = LeadingSpaces(line, 3);
        if (index >= line.Length || line[index] is not ('`' or '~'))
        {
            return false;
        }

        var c = line[index];
        var start = index;
        while (index < line.Length && line[index] == c)
        {
            index++;
        }

        if (index - start < 3)
        {
            return false;
        }

        fenceChar = c;
        fenceLength = index - start;
        return true;
    }

    private static bool IsFenceClose(string line, char fenceChar, int fenceLength)
    {
        var index = LeadingSpaces(line, 3);
        var start = index;
        while (index < line.Length && line[index] == fenceChar)
        {
            index++;
        }

        if (index - start < fenceLength)
        {
            return false;
        }

        for (; index < line.Length; index++)
        {
            if (line[index] is not (' ' or '\t'))
            {
                return false;
            }
        }

        return true;
    }

    private static int LeadingSpaces(string line, int maximum)
    {
        var index = 0;
        while (index < line.Length && index < maximum && line[index] == ' ')
        {
            index++;
        }

        return index;
    }

    private static bool TryParseTime(string hourText, string minuteText, string meridiem, out TimeSpan time)
    {
        time = default;
        if (!int.TryParse(hourText, NumberStyles.None, CultureInfo.InvariantCulture, out var hour) ||
            !int.TryParse(minuteText, NumberStyles.None, CultureInfo.InvariantCulture, out var minute) ||
            minute < 0 || minute > 59)
        {
            return false;
        }

        if (!string.IsNullOrEmpty(meridiem))
        {
            if (hour < 1 || hour > 12)
            {
                return false;
            }

            var afternoon = char.ToUpperInvariant(meridiem[0]) == 'P';
            if (hour == 12)
            {
                hour = 0;
            }

            if (afternoon)
            {
                hour += 12;
            }
        }
        else if (hour < 0 || hour > 23)
        {
            return false;
        }

        time = new TimeSpan(hour, minute, 0);
        return true;
    }
}
