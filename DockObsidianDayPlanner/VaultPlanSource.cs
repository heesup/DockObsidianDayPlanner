namespace DockObsidianDayPlanner;

/// <summary>
/// Reads the current plan from the vault's files. Every call reads the daily note afresh;
/// the files are small, and the Day Planner plugin's data.json (which can be several
/// megabytes because of cached calendars) is only parsed again when it has changed.
/// </summary>
internal sealed class VaultPlanSource
{
    private readonly Func<string?> _vaultOverride;
    private readonly string _obsidianConfigPath;
    private readonly object _gate = new();
    private string? _optionsPath;
    private DateTime _optionsWriteTime;
    private long _optionsLength;
    private DayPlannerOptions _options = new();

    /// <param name="vaultOverride">A vault folder chosen in the extension settings, or null to use the open vault.</param>
    /// <param name="obsidianConfigPath">obsidian.json; null uses the current user's Obsidian configuration.</param>
    public VaultPlanSource(Func<string?> vaultOverride, string? obsidianConfigPath = null)
    {
        _vaultOverride = vaultOverride;
        _obsidianConfigPath = obsidianConfigPath ?? VaultLocator.ObsidianConfigPath;
    }

    public PlanReading Read(DateTime now)
    {
        var chosen = _vaultOverride()?.Trim().Trim('"');
        var vaultPath = string.IsNullOrEmpty(chosen) ? VaultLocator.FindOpenVault(_obsidianConfigPath) : chosen;
        if (string.IsNullOrWhiteSpace(vaultPath) || !Directory.Exists(vaultPath))
        {
            return new PlanReading(PlanReadingKind.VaultNotFound);
        }

        DailyNoteLocation? location;
        try
        {
            location = DailyNoteLocator.Resolve(vaultPath, now);
        }
        catch (Exception exception) when (exception is ArgumentException or NotSupportedException or PathTooLongException or IOException or UnauthorizedAccessException)
        {
            location = null;
        }

        if (location is null)
        {
            return new PlanReading(PlanReadingKind.VaultNotFound);
        }

        if (!File.Exists(location.FullPath))
        {
            return new PlanReading(
                PlanReadingKind.NoDailyNote,
                location.VaultPath,
                location.VaultName,
                location.RelativePath,
                location.FullPath,
                []);
        }

        string noteText;
        try
        {
            noteText = File.ReadAllText(location.FullPath);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return new PlanReading(
                PlanReadingKind.Unreadable,
                location.VaultPath,
                location.VaultName,
                location.RelativePath,
                location.FullPath,
                []);
        }

        var options = ReadPluginOptions(location.VaultPath);
        var entries = DayPlannerParser.Parse(noteText, DateOnly.FromDateTime(now), options);
        return new PlanReading(
            PlanReadingKind.Plan,
            location.VaultPath,
            location.VaultName,
            location.RelativePath,
            location.FullPath,
            entries);
    }

    private DayPlannerOptions ReadPluginOptions(string vaultPath)
    {
        var path = Path.Combine(vaultPath, ".obsidian", "plugins", "obsidian-day-planner", "data.json");
        lock (_gate)
        {
            try
            {
                var info = new FileInfo(path);
                if (!info.Exists)
                {
                    return _optionsPath == path ? _options : new DayPlannerOptions();
                }

                if (_optionsPath == path && _optionsWriteTime == info.LastWriteTimeUtc && _optionsLength == info.Length)
                {
                    return _options;
                }

                var parsed = DayPlannerOptions.FromPluginData(File.ReadAllText(path));
                _optionsPath = path;
                _optionsWriteTime = info.LastWriteTimeUtc;
                _optionsLength = info.Length;
                _options = parsed;
                return parsed;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                // Obsidian may be writing the file right now; keep the last options read.
                return _optionsPath == path ? _options : new DayPlannerOptions();
            }
        }
    }
}
