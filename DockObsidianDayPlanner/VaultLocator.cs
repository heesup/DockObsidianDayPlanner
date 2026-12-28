using System.Text.Json;

namespace DockObsidianDayPlanner;

/// <summary>Finds the Obsidian vault to read, from Obsidian's own list of vaults.</summary>
internal static class VaultLocator
{
    public static string ObsidianConfigPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "obsidian", "obsidian.json");

    /// <summary>
    /// The vault Obsidian has open (it marks one vault "open": true in obsidian.json), or the
    /// vault used most recently when Obsidian is closed. Null when there is no usable vault.
    /// </summary>
    public static string? FindOpenVault(string? configPath = null)
    {
        try
        {
            var path = configPath ?? ObsidianConfigPath;
            if (!File.Exists(path))
            {
                return null;
            }

            using var document = JsonDocument.Parse(File.ReadAllText(path));
            if (document.RootElement.ValueKind != JsonValueKind.Object ||
                !document.RootElement.TryGetProperty("vaults", out var vaults) ||
                vaults.ValueKind != JsonValueKind.Object)
            {
                return null;
            }

            string? openPath = null;
            long openStamp = long.MinValue;
            string? latestPath = null;
            long latestStamp = long.MinValue;

            foreach (var vault in vaults.EnumerateObject())
            {
                if (vault.Value.ValueKind != JsonValueKind.Object)
                {
                    continue;
                }

                var vaultPath = vault.Value.TryGetProperty("path", out var pathElement) && pathElement.ValueKind == JsonValueKind.String
                    ? pathElement.GetString()
                    : null;
                if (string.IsNullOrWhiteSpace(vaultPath))
                {
                    continue;
                }

                var stamp = vault.Value.TryGetProperty("ts", out var stampElement) && stampElement.TryGetInt64(out var value)
                    ? value
                    : 0;
                var isOpen = vault.Value.TryGetProperty("open", out var openElement) && openElement.ValueKind == JsonValueKind.True;

                if (isOpen && stamp > openStamp)
                {
                    openPath = vaultPath;
                    openStamp = stamp;
                }

                if (stamp > latestStamp)
                {
                    latestPath = vaultPath;
                    latestStamp = stamp;
                }
            }

            var chosen = openPath ?? latestPath;
            return !string.IsNullOrWhiteSpace(chosen) && Directory.Exists(chosen) ? chosen : null;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }
    }
}

internal static class ObsidianUri
{
    /// <summary>
    /// The obsidian:// link that opens the daily note in Obsidian. Without the note on disk
    /// it opens the vault instead, so the click still brings Obsidian forward.
    /// </summary>
    public static string ForNote(string vaultName, string relativePath, bool noteExists)
    {
        var vault = Uri.EscapeDataString(vaultName);
        if (!noteExists)
        {
            return $"obsidian://open?vault={vault}";
        }

        var file = relativePath.Replace('\\', '/');
        if (file.EndsWith(".md", StringComparison.OrdinalIgnoreCase))
        {
            file = file[..^3];
        }

        // The relative path is one query value, so its slashes are escaped too, as in
        // Obsidian's own example: obsidian://open?vault=my%20vault&file=path%2Fto%2Fmy%20note
        return $"obsidian://open?vault={vault}&file={Uri.EscapeDataString(file)}";
    }
}
