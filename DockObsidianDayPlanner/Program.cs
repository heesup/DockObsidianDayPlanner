using System.Runtime.InteropServices;
using JPSoftworks.CommandPalette.Extensions.Toolkit;
using Microsoft.CommandPalette.Extensions;

namespace DockObsidianDayPlanner;

public static class Program
{
    // The extension, the command its band runs, and the band as listed under Edit Dock.
    internal const string ProductName = "Dock Obsidian Day Planner";
    internal const string CommandName = "Open today's daily note";
    internal const string BandName = "Day planner (Obsidian)";

    [MTAThread]
    public static int Main(string[] args)
    {
        // Command Palette starts the packaged exe as a COM server.
        if (args.Any(arg => arg.Equals("-RegisterProcessAsComServer", StringComparison.OrdinalIgnoreCase)))
        {
            PaletteLifetime.ExitWhenPaletteExits();
            ExtensionHostRunner.RunAsync(
                args,
                new ExtensionHostRunnerParameters
                {
                    PublisherMoniker = "DockObsidianDayPlanner",
                    ProductMoniker = "DockObsidianDayPlanner",
                    ExtensionFactories = new()
                    {
                        new DelegateExtensionFactory(disposed => new DockObsidianDayPlannerExtension(disposed)),
                    },
                }).GetAwaiter().GetResult();
            return 0;
        }

        return DevCli.Run(args);
    }
}

[Guid("8f3c2a51-6d4e-4b7a-9c1e-5a2b7d9e4f60")]
public sealed partial class DockObsidianDayPlannerExtension : IExtension, IDisposable
{
    private readonly ManualResetEvent _disposed;
    private readonly DockObsidianDayPlannerCommandsProvider _provider = new();

    public DockObsidianDayPlannerExtension(ManualResetEvent disposed)
    {
        _disposed = disposed;
    }

    public object? GetProvider(ProviderType providerType) =>
        providerType == ProviderType.Commands ? _provider : null;

    public void Dispose()
    {
        _provider.Dispose();
        _disposed.Set();
    }
}
