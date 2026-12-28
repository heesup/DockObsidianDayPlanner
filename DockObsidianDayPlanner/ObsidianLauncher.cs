using System.ComponentModel;
using System.Diagnostics;

namespace DockObsidianDayPlanner;

/// <summary>Opens today's daily note in Obsidian through its obsidian:// link.</summary>
internal static class ObsidianLauncher
{
    /// <summary>
    /// Opens the reading's daily note, or the vault itself when the note does not exist yet.
    /// Returns an error message when nothing could be launched, and null on success.
    /// </summary>
    public static string? Open(PlanReading reading)
    {
        if (reading.VaultName is null || reading.NoteRelativePath is null)
        {
            return "Obsidian vault not found.";
        }

        var noteExists = reading.NoteFullPath is not null && File.Exists(reading.NoteFullPath);
        var uri = ObsidianUri.ForNote(reading.VaultName, reading.NoteRelativePath, noteExists);
        try
        {
            Process.Start(new ProcessStartInfo(uri) { UseShellExecute = true });
            return null;
        }
        catch (Exception exception) when (exception is Win32Exception or InvalidOperationException)
        {
            // No handler for obsidian:// links. The note itself may still open with the
            // default app for Markdown files, which is usually Obsidian.
            if (noteExists)
            {
                try
                {
                    Process.Start(new ProcessStartInfo(reading.NoteFullPath!) { UseShellExecute = true });
                    return null;
                }
                catch (Exception fallback) when (fallback is Win32Exception or InvalidOperationException)
                {
                    // Reported below.
                }
            }

            return "Obsidian is not installed or does not handle obsidian:// links.";
        }
    }
}
