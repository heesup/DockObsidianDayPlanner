# Dock Obsidian Day Planner

A PowerToys Command Palette extension that puts what is happening **now** in your Obsidian [Day Planner](https://github.com/ivan-lednev/obsidian-day-planner) daily note on the Dock.

The band reads today's daily note directly from the vault and shows how long is left in the running block and its task on the first line (`1h 55m · Finish the report`), with the block's time range on the second. When a block ends it moves on to the next one; when you tick a task off it moves on too. Click the band to open today's daily note in Obsidian.

| Situation | Band title | Band subtitle |
|---|---|---|
| A block is running | `1h 55m · Finish the report` | `11:02-13:00 · Now` |
| Nothing running, next block later today | `in 32m · Interview prep` | `14:00-15:00 · Next` |
| Today's blocks are over | `No more plans today` | `Last block ended at 13:00` |
| Every block is ticked off | `All done today` | `3 done` |
| No timed blocks today | `No plans today` | `Obsidian Day Planner` |
| Today's daily note does not exist yet | `No plans today` | `No daily note for today yet` |
| Vault not found | `Day planner —` | `Obsidian vault not found` |

A Dock anchored **Top** or **Bottom** with **Size: Compact** hides subtitles, so only the title line — the time left and the task — shows there. The time range and the `Now`/`Next` label are on the subtitle whenever the Dock shows subtitles (**Size: Default**, or a vertical Left/Right Dock). The Dock cuts band titles at a fixed width with an ellipsis, so the countdown comes first and long task names may be shortened.

The band follows the Day Planner note format:

```markdown
## Day planner
- [ ] 11:02 - 13:00 Finish the report
- [ ] 14:00 Interview prep
```

A task without an end time gets one the way the Day Planner plugin gives it one: stretched to the next timed task when **Stretch task until next one in timeline** (`extendDurationUntilNext`) is on, otherwise `defaultDurationMinutes` long. `14:00` and `2:00 PM` style times, and blocks that run past midnight (`23:00 - 00:30`), are understood too. Completed tasks (`- [x]`) are skipped for the band.

## Development setup

There is no installer yet, so the extension is built from source.

| Needed | Why | `setup.ps1` installs it |
|---|---|---|
| Windows 11 | The Dock | no |
| .NET 10 SDK, `10.0.401` or a later 10.0 feature band | Builds the project | yes |
| Developer Mode | `build-and-install.ps1` registers an unsigned development package | turns it on when run as administrator |
| PowerToys with Command Palette 0.9 or newer, Dock enabled | Hosts the extension | yes |
| Obsidian with the Day Planner plugin and daily notes | The daily note the band reads | yes |

The Windows SDK is not needed. The project targets `net10.0-windows10.0.26100.0`, and the .NET SDK takes the Windows API reference assemblies from the `Microsoft.Windows.SDK.NET.Ref` NuGet package during restore; a full rebuild never touches an installed Windows SDK. It is only useful for packing and signing an `.msix` yourself with `makeappx.exe` and `signtool.exe`, and `./setup.ps1 -WithWindowsSdk` installs it for that.

```powershell
./setup.ps1 -CheckOnly   # report what is missing, change nothing
./setup.ps1              # install what is missing with winget
```

To build and run the tests without installing, run `./build.ps1`.

## Install

```powershell
./build-and-install.ps1
```

This builds, publishes, registers the package for the current user in development mode and restarts Command Palette. Then add the **Day planner (Obsidian)** band, listed under **Dock Obsidian Day Planner**, in Command Palette **Settings → Dock → Bands**. Enabling the extension does not put the band on the Dock by itself.

## Use

- Click the band to open today's daily note in Obsidian through an `obsidian://open` link. If today's note has not been created yet, the link opens the vault instead.
- Right-click the band and choose **Settings** to pick the vault the band reads.

## Settings

The settings are under Command Palette **Settings → Extensions → Dock Obsidian Day Planner**, or in the band's context menu.

| Setting | Meaning |
|---|---|
| Vault folder | Full path of an Obsidian vault to read. Leave empty to use the vault Obsidian currently has open (from `%APPDATA%\obsidian\obsidian.json`); when Obsidian is closed, the most recently used vault is used. |

The choice is stored in `%LocalAppData%\DockObsidianDayPlanner\settings.json`.

## Run without Command Palette

```powershell
dotnet run --project DockObsidianDayPlanner -c Release -- --status   # print what the band would say now
dotnet run --project DockObsidianDayPlanner -c Release -- --open     # open today's daily note in Obsidian
```

Starting the exe with no arguments also opens today's daily note. Command Palette starts the same exe with `-RegisterProcessAsComServer`, which runs the extension host instead.

## How it reads the Day Planner

Nothing is written to the vault and no Obsidian CLI or plugin API is used; the extension only reads files, so it works whether or not Obsidian is running.

- **Vault**: the **Vault folder** setting, or the open vault in `%APPDATA%\obsidian\obsidian.json`.
- **Daily note path**: the Periodic Notes plugin's daily settings (`.obsidian/plugins/periodic-notes/data.json`, when daily notes are enabled there) or the core Daily notes settings (`.obsidian/daily-notes.json`): its folder and Moment-style format such as `YYYY-MM-DD`. A missing setting falls back to `YYYY-MM-DD` in the vault root.
- **Plan section**: the first heading that matches the Day Planner plugin's **Planner heading** (`plannerHeading` in `.obsidian/plugins/obsidian-day-planner/data.json`, default `Day planner`), up to the next heading of the same or a higher level. Tasks inside fenced code blocks are ignored.
- **Refresh**: a timer checks every 15 seconds and the band changes only when its words change. The daily note's files are small; the plugin's `data.json` can be several megabytes because of cached calendars, so it is only parsed again when its timestamp or size changes.

### Good to know

- Calendar events that Day Planner shows from its ICS calendars are not on the band yet; only the timed tasks of the daily note are.
- A task is treated as completed whenever its checkbox holds anything other than a space (`x`, `X`, `-`, `>` …).
- The band shows today only. After midnight it reads the new day's daily note.

## Acknowledgements

The overall structure of this extension (a Command Palette Dock band backed by an out-of-process COM server, and the build and install scripts) is adapted from [Dock Web Calendar](https://github.com/heesup/DockWebCalendar) by Heesup Yun, which in turn adapted it from [AI Usage Dock](https://github.com/GChavez0210/AIUsageDock) by Gabriel Chavez.

## License

[PolyForm Noncommercial License 1.0.0](LICENSE.md). You may use, modify and redistribute this software for any noncommercial purpose, as long as you pass on the license terms and the notice below. Commercial use is not permitted. This is a source-available license, not an OSI-approved open source one.

> Required Notice: Copyright (c) 2026 Heesup Yun (https://github.com/heesup/DockObsidianDayPlanner)

Parts adapted from other projects are listed in [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).
