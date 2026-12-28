using System.Globalization;
using System.Text;

namespace DockObsidianDayPlanner;

/// <summary>
/// Formats a date the way Obsidian's daily notes setting writes it (Moment.js tokens such
/// as YYYY-MM-DD), because the daily note's file name follows that format.
/// </summary>
internal static class DailyNoteFormat
{
    public const string DefaultFormat = "YYYY-MM-DD";

    // Longest tokens first so "MMMM" wins over "MM" and "MMM".
    private static readonly string[] Tokens =
    [
        "YYYY", "MMMM", "dddd", "MMM", "ddd", "YY", "MM", "DD", "dd", "M", "D", "d",
    ];

    public static string FormatDate(string? format, DateOnly date, CultureInfo? culture = null)
    {
        format = string.IsNullOrWhiteSpace(format) ? DefaultFormat : format;
        culture ??= CultureInfo.InvariantCulture;
        var text = new StringBuilder(format.Length + 8);

        for (var index = 0; index < format.Length;)
        {
            // Moment's escape for literal text: [MM] stays "MM".
            if (format[index] == '[')
            {
                var close = format.IndexOf(']', index + 1);
                if (close > index + 1)
                {
                    text.Append(format, index + 1, close - index - 1);
                    index = close + 1;
                    continue;
                }
            }

            string? token = null;
            foreach (var candidate in Tokens)
            {
                if (index + candidate.Length <= format.Length &&
                    format.AsSpan(index, candidate.Length).SequenceEqual(candidate))
                {
                    token = candidate;
                    break;
                }
            }

            if (token is null)
            {
                text.Append(format[index]);
                index++;
                continue;
            }

            text.Append(token switch
            {
                "YYYY" => date.Year.ToString("0000", CultureInfo.InvariantCulture),
                "YY" => (date.Year % 100).ToString("00", CultureInfo.InvariantCulture),
                "MMMM" => culture.DateTimeFormat.GetMonthName(date.Month),
                "MMM" => culture.DateTimeFormat.GetAbbreviatedMonthName(date.Month),
                "MM" => date.Month.ToString("00", CultureInfo.InvariantCulture),
                "M" => date.Month.ToString(CultureInfo.InvariantCulture),
                "DD" => date.Day.ToString("00", CultureInfo.InvariantCulture),
                "D" => date.Day.ToString(CultureInfo.InvariantCulture),
                "dddd" => culture.DateTimeFormat.GetDayName(date.DayOfWeek),
                "ddd" => culture.DateTimeFormat.GetAbbreviatedDayName(date.DayOfWeek),
                "dd" => ShortWeekday(date.DayOfWeek, culture),
                "d" => ((int)date.DayOfWeek).ToString(CultureInfo.InvariantCulture),
                _ => token,
            });
            index += token.Length;
        }

        return text.ToString();
    }

    private static string ShortWeekday(DayOfWeek day, CultureInfo culture)
    {
        var name = culture.DateTimeFormat.GetAbbreviatedDayName(day);
        return name.Length <= 2 ? name : name[..2];
    }
}
