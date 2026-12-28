using System.Text.Json;
using Microsoft.CommandPalette.Extensions.Toolkit;

namespace DockObsidianDayPlanner;

/// <summary>
/// The extension's options, shown on its settings page in Command Palette and kept in
/// %LocalAppData%\DockObsidianDayPlanner\settings.json.
/// </summary>
internal sealed class PlannerSettings
{
    private const string VaultPathKey = "vaultPath";

    private readonly string _path;
    private readonly Settings _settings = new();
    private readonly TextSetting _vaultPath;

    public PlannerSettings(string path)
    {
        _path = path;
        _vaultPath = new TextSetting(VaultPathKey, string.Empty)
        {
            Label = "Vault folder",
            Description = "Full path of an Obsidian vault, for example C:\\Users\\you\\Documents\\MyVault. Leave empty to use the vault that is open in Obsidian.",
            Placeholder = "Use the vault open in Obsidian",
        };
        _settings.Add(_vaultPath);

        try
        {
            if (File.Exists(_path))
            {
                _settings.Update(File.ReadAllText(_path));
            }
        }
        catch (Exception exception) when (exception is JsonException or IOException or UnauthorizedAccessException)
        {
            // Keep the defaults when the settings file cannot be read.
        }

        _settings.SettingsChanged += (_, _) => Persist();
    }

    public static string DefaultPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DockObsidianDayPlanner", "settings.json");

    public Settings ToolkitSettings => _settings;

    /// <summary>The vault folder entered in the settings, or null to follow the vault open in Obsidian.</summary>
    public string? VaultPath
    {
        get
        {
            var value = _vaultPath.Value?.Trim().Trim('"');
            return string.IsNullOrEmpty(value) ? null : value;
        }
    }

    private void Persist()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            File.WriteAllText(_path, _settings.ToJson());
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // The choice still applies for this run.
        }
    }
}
