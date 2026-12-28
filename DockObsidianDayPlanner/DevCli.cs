using System.Runtime.InteropServices;
using System.Text;

namespace DockObsidianDayPlanner;

/// <summary>
/// Development entry points when the exe is started by hand instead of as a COM server.
/// Command Palette starts the exe with -RegisterProcessAsComServer; anything else lands here.
/// </summary>
internal static class DevCli
{
    private const int AttachParentProcess = -1;

    [DllImport("kernel32.dll")]
    private static extern bool AttachConsole(int processId);

    public static int Run(string[] args)
    {
        var showStatus = args.Any(arg => arg.Equals("--status", StringComparison.OrdinalIgnoreCase));
        var open = args.Any(arg => arg.Equals("--open", StringComparison.OrdinalIgnoreCase));

        // Started as an app (no arguments, or --open): open today's daily note in Obsidian.
        // --status prints what the Dock band would say right now and changes nothing.
        if (showStatus || open)
        {
            AttachConsole(AttachParentProcess);
        }

        var settings = new PlannerSettings(PlannerSettings.DefaultPath);
        var source = new VaultPlanSource(() => settings.VaultPath);
        var now = DateTime.Now;
        var reading = source.Read(now);

        if (showStatus)
        {
            Console.OutputEncoding = Encoding.UTF8;
            var band = PlanText.Describe(reading, now);
            var output = new StringBuilder();
            output.AppendLine($"Title:    {band.Title}");
            output.AppendLine($"Subtitle: {band.Subtitle}");
            output.AppendLine($"State:    {reading.Kind}");
            output.AppendLine($"Vault:    {reading.VaultPath ?? "(not found)"}");
            output.AppendLine($"Note:     {reading.NoteRelativePath ?? "(none)"}");
            foreach (var entry in reading.Entries ?? [])
            {
                output.AppendLine($"  [{(entry.Completed ? "x" : " ")}] {entry.Start:HH:mm} - {entry.End:HH:mm}  {entry.Title}");
            }

            Console.Out.Write(output.ToString());
            return 0;
        }

        var error = ObsidianLauncher.Open(reading);
        if (error is not null)
        {
            Console.Error.WriteLine(error);
            return 1;
        }

        return 0;
    }
}
