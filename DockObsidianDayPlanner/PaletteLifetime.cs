using System.Diagnostics;

namespace DockObsidianDayPlanner;

/// <summary>
/// Ties this extension host's lifetime to the Command Palette process that started it.
/// Command Palette reconnects to an extension host that outlived it, but the Dock then
/// stops applying the title changes that host pushes: the band stays on the wording it had
/// when the new palette connected (the same reason Dock Web Calendar's date can stay on
/// yesterday). Exiting as soon as that palette process exits makes the next Command
/// Palette start a fresh host instead of reconnecting to this one.
/// </summary>
internal static class PaletteLifetime
{
    private const string PaletteProcessName = "Microsoft.CmdPal.UI";

    public static void ExitWhenPaletteExits()
    {
        Process[] palettes;
        try
        {
            palettes = Process.GetProcessesByName(PaletteProcessName);
        }
        catch (Exception exception) when (exception is InvalidOperationException or System.ComponentModel.Win32Exception or NotSupportedException)
        {
            // Without a palette process to watch, leave the host running as before.
            return;
        }

        if (palettes.Length == 0)
        {
            // Command Palette only starts this exe as its COM server, so there is no
            // palette left to serve.
            Environment.Exit(0);
            return;
        }

        var palette = palettes[0];
        for (var index = 1; index < palettes.Length; index++)
        {
            palettes[index].Dispose();
        }

        var watchdog = new Thread(() =>
        {
            try
            {
                palette.WaitForExit();
            }
            catch (Exception)
            {
                // Fall through and exit: the palette is gone either way.
            }

            Environment.Exit(0);
        })
        {
            IsBackground = true,
            Name = "DockObsidianDayPlanner palette lifetime",
        };
        watchdog.Start();
    }
}
