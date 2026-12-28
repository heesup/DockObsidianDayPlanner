using JPSoftworks.CommandPalette.Extensions.Toolkit;
using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;

namespace DockObsidianDayPlanner;

public sealed partial class DockObsidianDayPlannerCommandsProvider : CommandProvider, IDisposable
{
    private const int RefreshSeconds = 15;

    private static readonly HashSet<Timer> LiveTimers = [];

    private readonly PlannerSettings _settings;
    private readonly VaultPlanSource _source;
    private readonly ListItem _bandItem;
    private readonly WrappedDockItem _dockItem;
    private readonly Timer _refreshTimer;
    private readonly object _gate = new();
    private bool _disposed;

    public DockObsidianDayPlannerCommandsProvider()
        : this(new PlannerSettings(PlannerSettings.DefaultPath), startTimer: true)
    {
    }

    /// <param name="startTimer">False in tests, so no background thread reads the vault.</param>
    /// <param name="source">Where plans are read from; null reads the real Obsidian vault.</param>
    internal DockObsidianDayPlannerCommandsProvider(PlannerSettings settings, bool startTimer = true, VaultPlanSource? source = null)
    {
        Id = "DockObsidianDayPlanner";
        DisplayName = Program.ProductName;
        Icon = IconHelpers.FromRelativePath("Assets/Square44x44Logo.png");

        _settings = settings;
        Settings = settings.ToolkitSettings;
        _source = source ?? new VaultPlanSource(() => _settings.VaultPath);

        var openCommand = new OpenDailyNoteCommand(this);

        // Settings live in the band's context menu (right-click it on the Dock).
        IContextItem[] contextCommands =
        [
            new CommandContextItem(settings.ToolkitSettings.SettingsPage)
            {
                Title = "Settings",
                Subtitle = "Choose the vault the band reads",
                Icon = new IconInfo("\uE713"),
            },
        ];

        // The band is text only. Its command carries no icon either, because Command Palette
        // falls back to the command's icon when the item has none.
        _bandItem = new ListItem(openCommand)
        {
            Title = "Day planner —",
            Subtitle = "Obsidian Day Planner",
            MoreCommands = contextCommands,
        };
        _dockItem = new WrappedDockItem([_bandItem], "dockobsidiandayplanner.dock.dayplanner", Program.BandName);

        _settings.ToolkitSettings.SettingsChanged += OnSettingsChanged;
        Refresh();

        _refreshTimer = new Timer(
            _ => Refresh(),
            null,
            startTimer ? TimeSpan.FromSeconds(RefreshSeconds) : Timeout.InfiniteTimeSpan,
            TimeSpan.FromSeconds(RefreshSeconds));
        if (startTimer)
        {
            // A timer is only kept alive by references to it, and Command Palette may let go of
            // this provider while it keeps showing the band. Unrooted, the timer would be
            // collected and the band would keep showing the block it last had.
            lock (LiveTimers)
            {
                LiveTimers.Add(_refreshTimer);
            }
        }
    }

    // The extension is its Dock band only: nothing is listed in the palette.
    public override ICommandItem[] TopLevelCommands() => [];

    public override ICommandItem[]? GetDockBands() => [_dockItem];

    internal string BandTitle => _bandItem.Title;

    internal string BandSubtitle => _bandItem.Subtitle;

    private void OnSettingsChanged(object? sender, Settings args) => Refresh();

    /// <summary>Reads the vault again right now, the way a timer tick does. For tests.</summary>
    internal void RefreshNow() => Refresh();

    /// <summary>
    /// Puts the running (or next) block on the band. The title and subtitle are set in
    /// place, which notifies the Dock without making Command Palette rebuild every band;
    /// RaiseItemsChanged is deliberately not called on each tick.
    /// </summary>
    private void Refresh()
    {
        lock (_gate)
        {
            if (_disposed)
            {
                return;
            }

            var now = DateTime.Now;
            var reading = _source.Read(now);
            Apply(PlanText.Describe(reading, now));
        }
    }

    private void Apply(BandText band)
    {
        if (_bandItem.Title != band.Title)
        {
            _bandItem.Title = band.Title;
        }

        if (_bandItem.Subtitle != band.Subtitle)
        {
            _bandItem.Subtitle = band.Subtitle;
        }
    }

    internal void OpenDailyNote()
    {
        PlanReading reading;
        lock (_gate)
        {
            if (_disposed)
            {
                return;
            }

            reading = _source.Read(DateTime.Now);
        }

        ObsidianLauncher.Open(reading);
        Refresh();
    }

    public override void Dispose()
    {
        lock (_gate)
        {
            _disposed = true;
        }

        lock (LiveTimers)
        {
            LiveTimers.Remove(_refreshTimer);
        }

        _refreshTimer.Dispose();
        _settings.ToolkitSettings.SettingsChanged -= OnSettingsChanged;
        base.Dispose();
    }
}

internal sealed partial class OpenDailyNoteCommand : InvokableCommand
{
    private readonly DockObsidianDayPlannerCommandsProvider _provider;

    public OpenDailyNoteCommand(DockObsidianDayPlannerCommandsProvider provider)
    {
        _provider = provider;
        Id = "dockobsidiandayplanner.command.open";
        Name = Program.CommandName;
    }

    public override ICommandResult Invoke()
    {
        _provider.OpenDailyNote();
        return CommandResult.KeepOpen();
    }
}
