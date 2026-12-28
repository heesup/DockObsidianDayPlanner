using System.Globalization;
using System.Text.Json;

namespace DockObsidianDayPlanner;

/// <summary>
/// The Day Planner plugin settings that decide how the daily note's plan is read: which
/// heading holds it, how a task without an end time gets one, and the fallback duration.
/// </summary>
internal sealed record DayPlannerOptions(
    string PlannerHeading = DayPlannerOptions.DefaultPlannerHeading,
    bool ExtendDurationUntilNext = false,
    int DefaultDurationMinutes = 30,
    int MinimalDurationMinutes = 10)
{
    public const string DefaultPlannerHeading = "Day planner";

    /// <summary>
    /// Reads the options from the plugin's data.json. Missing or malformed values keep
    /// the plugin's own defaults.
    /// </summary>
    public static DayPlannerOptions FromPluginData(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return new DayPlannerOptions();
        }

        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return new DayPlannerOptions();
            }

            var heading = ReadString(root, "plannerHeading");
            return new DayPlannerOptions(
                string.IsNullOrWhiteSpace(heading) ? DefaultPlannerHeading : heading.Trim(),
                ReadBoolean(root, "extendDurationUntilNext") ?? false,
                ReadMinutes(root, "defaultDurationMinutes", 30),
                ReadMinutes(root, "minimalDurationMinutes", 10));
        }
        catch (JsonException)
        {
            return new DayPlannerOptions();
        }
    }

    private static string? ReadString(JsonElement root, string name) =>
        root.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static bool? ReadBoolean(JsonElement root, string name) =>
        root.TryGetProperty(name, out var value) && value.ValueKind is JsonValueKind.True or JsonValueKind.False
            ? value.GetBoolean()
            : null;

    private static int ReadMinutes(JsonElement root, string name, int fallback)
    {
        if (!root.TryGetProperty(name, out var value))
        {
            return fallback;
        }

        var minutes = value.ValueKind switch
        {
            JsonValueKind.Number when value.TryGetDouble(out var number) => number,
            JsonValueKind.String when double.TryParse(value.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var number) => number,
            _ => double.NaN,
        };
        return double.IsFinite(minutes) && minutes >= 1 && minutes <= 24 * 60
            ? (int)Math.Round(minutes)
            : fallback;
    }
}
