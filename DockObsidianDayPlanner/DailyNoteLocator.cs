using System.Globalization;
using System.Text.Json;

namespace DockObsidianDayPlanner;

/// <summary>Where daily notes live and how their file names are built, from the vault's .obsidian settings.</summary>
internal sealed record DailyNoteConfig(string Folder, string Format)
{
    public static DailyNoteConfig Read(string vaultPath)
    {
        // The Periodic Notes plugin, when it handles daily notes, replaces the core Daily notes settings.
        var periodic = TryRead(vaultPath, Path.Combine("plugins", "periodic-notes", "data.json"), root =>
        {
            if (!root.TryGetProperty("daily", out var daily) || daily.ValueKind != JsonValueKind.Object)
            {
                return null;
            }

            if (daily.TryGetProperty("enabled", out var enabled) && enabled.ValueKind == JsonValueKind.False)
            {
                return null;
            }

            var format = ReadString(daily, "format");
            if (string.IsNullOrWhiteSpace(format))
            {
                return null;
            }

            return new DailyNoteConfig(ReadString(daily, "folder") ?? string.Empty, format);
        });
        if (periodic is not null)
        {
            return periodic;
        }

        var core = TryRead(vaultPath, "daily-notes.json", root => new DailyNoteConfig(
            ReadString(root, "folder") ?? string.Empty,
            NullIfBlank(ReadString(root, "format")) ?? DailyNoteFormat.DefaultFormat));
        return core ?? new DailyNoteConfig(string.Empty, DailyNoteFormat.DefaultFormat);
    }

    private static T? TryRead<T>(string vaultPath, string relativePath, Func<JsonElement, T?> read)
        where T : class
    {
        try
        {
            var path = Path.Combine(vaultPath, ".obsidian", relativePath);
            if (!File.Exists(path))
            {
                return null;
            }

            using var document = JsonDocument.Parse(File.ReadAllText(path));
            return document.RootElement.ValueKind == JsonValueKind.Object ? read(document.RootElement) : null;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }
    }

    private static string? ReadString(JsonElement root, string name) =>
        root.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static string? NullIfBlank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value;
}

internal sealed record DailyNoteLocation(string VaultPath, string VaultName, string RelativePath, string FullPath);

internal static class DailyNoteLocator
{
    /// <summary>
    /// Works out today's daily note from the vault's daily notes settings, the same way
    /// Obsidian names the file. Returns null when the vault path cannot name a note.
    /// </summary>
    public static DailyNoteLocation? Resolve(string vaultPath, DateTime localNow)
    {
        var fullVault = Path.GetFullPath(vaultPath);
        var trimmedVault = fullVault.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        var vaultName = Path.GetFileName(trimmedVault);
        if (string.IsNullOrEmpty(vaultName))
        {
            return null;
        }

        var config = DailyNoteConfig.Read(fullVault);
        var formatted = DailyNoteFormat.FormatDate(config.Format, DateOnly.FromDateTime(localNow), CultureInfo.InvariantCulture);
        if (string.IsNullOrWhiteSpace(formatted))
        {
            return null;
        }

        var folder = config.Folder.Replace('\\', '/').Trim('/');
        var relative = string.IsNullOrEmpty(folder) ? formatted + ".md" : $"{folder}/{formatted}.md";
        var fullPath = Path.GetFullPath(Path.Combine(fullVault, relative.Replace('/', Path.DirectorySeparatorChar)));

        // A format or folder with ".." must not reach outside the vault.
        if (!fullPath.StartsWith(trimmedVault + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return new DailyNoteLocation(fullVault, vaultName, relative, fullPath);
    }
}
