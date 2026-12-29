# Dock Obsidian Day Planner

A PowerToys Command Palette extension that puts what is happening **now** in your Obsidian [Day Planner](https://github.com/ivan-lednev/obsidian-day-planner) daily note on the Dock.

The band reads today's daily note directly from the vault and shows how long is left in the running block and its task on the first line (`1h 55m · Finish the report`); the subtitle lines below it hold the running block's time range and the rest of today's plan, which is what the hover tooltip shows. When a block ends it moves on to the next one; when you tick a task off it moves on too. Click the band to open today's daily note in Obsidian.

## Obsidian and Day Planner

- [Obsidian](https://obsidian.md) is a note-taking app that keeps notes as Markdown files in a local folder called a vault. Its core [Daily notes](https://obsidian.md/help/plugins/daily-notes) plugin opens (and creates) one note per day, named from the date format and placed in the folder set under **Settings → Daily notes**; the community [Periodic Notes](https://github.com/liamcain/obsidian-periodic-notes) plugin can manage those daily note settings instead.
- [Day Planner](https://github.com/ivan-lednev/obsidian-day-planner) is a community plugin for Obsidian (by James Lynch, continued by Ivan Lednev) that turns timed tasks in the daily note into blocks on a timeline, next to events from optional ICS calendars. The tasks live under the **Day planner** heading and start with a time or a time range, for example `- [ ] 11:02 - 13:00 Finish the report` or `- [ ] 14:00 Interview prep`.
- This extension is a read-only companion to that setup. It reads the same daily note and the same Day Planner settings and puts the block that is running (or the next one) on the Command Palette Dock; the full day stays in Obsidian. It never writes to the vault and does not need Obsidian to be running.

### Setting it up

1. Install [Obsidian](https://obsidian.md), open or create a vault, and enable the core **Daily notes** plugin (**Settings → Core plugins → Daily notes**) with the folder and date format you want, or enable the **Periodic Notes** plugin and configure daily notes there.
2. Install and enable the community plugin [Day Planner](https://github.com/ivan-lednev/obsidian-day-planner) (**Settings → Community plugins → Browse**).
3. In today's daily note, add a `Day planner` heading with timed tasks under it (format below). The band honours Day Planner's planner heading, default task duration and stretch-until-the-next-task settings.
4. [Build](#build) and install this extension, then add the **Day planner (Obsidian)** band under Command Palette **Settings → Dock → Bands → Dock Obsidian Day Planner** and place it next to the clock in the End region.

## Examples

Illustrative previews rendered from the extension's wording (not live screenshots). The band sits in the Dock's End region, next to the clock.

![Top dock in Compact size with the highlighted Day Planner band next to the clock](screenshots/dock-next-to-clock.png)

| Situation | Band title | Band subtitle |
|---|---|---|
| A block is running | `1h 55m · Finish the report` | `11:02-13:00 Finish the report · Now` |
| Nothing running, next block later today | `in 32m · Interview prep` | `14:00-15:00 Interview prep · Next` |
| Today's blocks are over | `No more plans today` | `Last block ended at 13:00` |
| Every block is ticked off | `All done today` | `3 done` |
| No timed blocks today | `No plans today` | `Obsidian Day Planner` |
| Today's daily note does not exist yet | `No plans today` | `No daily note for today yet` |
| Vault not found | `Day planner —` | `Obsidian vault not found` |

![Band wording for each state in the default two-line dock size](screenshots/band-states.png)

Hovering over the band shows a tooltip. Command Palette builds the tooltip from the title and the subtitle, so under the countdown title it lists the running (or next) block and every other block of the day in time order, `HH:mm-HH:mm Task` per line. Ticked-off blocks end in `· done`, the running block in `· Now` and the next one in `· Next`.

![Hover tooltip listing the running block and the rest of today's schedule](screenshots/hover-tooltip.png)

On a Dock anchored **Top** or **Bottom** with **Size: Compact** (the default) subtitles are hidden, so only the title line shows there. The time range and the `Now`/`Next` label are on the subtitle whenever the Dock shows subtitles (**Size: Default**, or a vertical Left/Right Dock). The Dock also cuts band titles at a fixed width with an ellipsis, so the countdown comes first and long task names may be shortened.

![Single-line titles as shown in Compact size](screenshots/band-compact.png)

The band follows the Day Planner note format:

```markdown
## Day planner
- [ ] 11:02 - 13:00 Finish the report
- [ ] 14:00 Interview prep
```

A task without an end time gets one the way the Day Planner plugin gives it one: stretched to the next timed task when **Stretch task until next one in timeline** (`extendDurationUntilNext`) is on, otherwise `defaultDurationMinutes` long. `14:00` and `2:00 PM` style times, and blocks that run past midnight (`23:00 - 00:30`), are understood too. Completed tasks (`- [x]`) are skipped for the band.

## Build

There is no installer yet, so the extension is built from source with the .NET SDK; Visual Studio is not needed.

### Requirements

| Needed | Why | `setup.ps1` installs it |
|---|---|---|
| Windows 11 (x64 or ARM64) | The Dock | no |
| .NET 10 SDK, `10.0.401` or a later 10.0 feature band | Builds the project (`global.json` pins `10.0.401`, rolling forward within 10.0) | yes |
| Developer Mode | `build-and-install.ps1` registers an unsigned development package | turns it on when run as administrator |
| PowerToys with [Command Palette](https://learn.microsoft.com/en-us/windows/powertoys/command-palette/overview) 0.9 or newer, [Dock](https://learn.microsoft.com/en-us/windows/powertoys/command-palette/dock) enabled | Hosts the extension | yes |
| [Obsidian](https://obsidian.md) with the [Day Planner](https://github.com/ivan-lednev/obsidian-day-planner) plugin and daily notes | The daily note the band reads | yes |

The Windows SDK is not needed. The project targets `net10.0-windows10.0.26100.0`, and the .NET SDK takes the Windows API reference assemblies from the `Microsoft.Windows.SDK.NET.Ref` NuGet package during restore; a full rebuild never touches an installed Windows SDK. It is only useful for packing and signing an `.msix` yourself with `makeappx.exe` and `signtool.exe`, and `./setup.ps1 -WithWindowsSdk` installs it for that.

```powershell
./setup.ps1 -CheckOnly   # report what is missing, change nothing
./setup.ps1              # install what is missing with winget
```

### Build and test

From the repository root, in PowerShell:

```powershell
./build.ps1
```

`build.ps1` runs these three steps and stops on the first failure:

```powershell
dotnet restore DockObsidianDayPlanner/DockObsidianDayPlanner.csproj
dotnet build DockObsidianDayPlanner/DockObsidianDayPlanner.csproj -c Release --no-restore
dotnet test DockObsidianDayPlanner.Tests/DockObsidianDayPlanner.Tests.csproj -c Release
```

The build output is `DockObsidianDayPlanner\bin\Release\net10.0-windows10.0.26100.0\DockObsidianDayPlanner.exe`, a framework-dependent app that needs the .NET 10 runtime.

### Publish

```powershell
dotnet publish DockObsidianDayPlanner/DockObsidianDayPlanner.csproj -c Release -r win-arm64 --self-contained false
```

Use `-r win-x64` on an Intel or AMD machine. The output lands in `DockObsidianDayPlanner\bin\Release\net10.0-windows10.0.26100.0\<runtime>\publish`.

### Install as a development package

```powershell
./build-and-install.ps1                   # architecture of this machine
./build-and-install.ps1 -Architecture x64
./build-and-install.ps1 -Architecture arm64
```

The script builds and tests, publishes for the chosen architecture, stops Command Palette and the extension host, stages the package payload under `DockObsidianDayPlanner\bin\msix-staging`, registers it for the current user in development mode (Developer Mode required; no certificate needed) and restarts Command Palette. Then add the **Day planner (Obsidian)** band, listed under **Dock Obsidian Day Planner**, in Command Palette **Settings → Dock → Bands** (or right-click the Dock, choose **Edit Dock**, and add it with **+** in the End region next to the clock). Enabling the extension does not put the band on the Dock by itself.

## Use

- Click the band to open today's daily note in Obsidian through an `obsidian://open` [Obsidian URI](https://obsidian.md/help/uri) link. If today's note has not been created yet, the link opens the vault instead.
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

- **Vault**: the **Vault folder** setting, or the vault Obsidian marks as open in `%APPDATA%\obsidian\obsidian.json` (the one used most recently when none is marked open). No vault path is hard-coded in the extension.
- **Daily note path**: the [Periodic Notes](https://github.com/liamcain/obsidian-periodic-notes) plugin's daily settings (`.obsidian/plugins/periodic-notes/data.json`, when daily notes are enabled there) or the core [Daily notes](https://obsidian.md/help/plugins/daily-notes) settings (`.obsidian/daily-notes.json`): its folder and Moment-style format such as `YYYY-MM-DD`. A missing setting falls back to `YYYY-MM-DD` in the vault root.
- **Plan section**: the first heading that matches the [Day Planner](https://github.com/ivan-lednev/obsidian-day-planner) plugin's **Planner heading** (`plannerHeading` in `.obsidian/plugins/obsidian-day-planner/data.json`, default `Day planner`), up to the next heading of the same or a higher level. Tasks inside fenced code blocks are ignored.
- **Refresh**: a timer checks every 15 seconds and the band changes only when its words change. The daily note's files are small; the plugin's `data.json` can be several megabytes because of cached calendars, so it is only parsed again when its timestamp or size changes.

### Good to know

- Calendar events that Day Planner shows from its ICS calendars are not on the band yet; only the timed tasks of the daily note are.
- A task is treated as completed whenever its checkbox holds anything other than a space (`x`, `X`, `-`, `>` ...).
- The band shows today only. After midnight it reads the new day's daily note.
- The extension host exits when the Command Palette process that started it exits. Command Palette otherwise reconnects to a surviving host but stops applying the band's later title changes, which leaves the band on the wording it had when the new palette connected; a fresh host per Command Palette run keeps the band live.

## Related links

- [Obsidian](https://obsidian.md)
- [Obsidian Help: Daily notes](https://obsidian.md/help/plugins/daily-notes)
- [Obsidian Help: Obsidian URI](https://obsidian.md/help/uri)
- [Day Planner plugin for Obsidian](https://github.com/ivan-lednev/obsidian-day-planner)
- [Periodic Notes plugin for Obsidian](https://github.com/liamcain/obsidian-periodic-notes)
- [PowerToys Command Palette](https://learn.microsoft.com/en-us/windows/powertoys/command-palette/overview)
- [PowerToys Command Palette Dock](https://learn.microsoft.com/en-us/windows/powertoys/command-palette/dock)

## Acknowledgements

The overall structure of this extension (a Command Palette Dock band backed by an out-of-process COM server, and the build and install scripts) is adapted from [Dock Web Calendar](https://github.com/heesup/DockWebCalendar) by Heesup Yun, which in turn adapted it from [AI Usage Dock](https://github.com/GChavez0210/AIUsageDock) by Gabriel Chavez.

## License

[PolyForm Noncommercial License 1.0.0](LICENSE.md). You may use, modify and redistribute this software for any noncommercial purpose, as long as you pass on the license terms and the notice below. Commercial use is not permitted. This is a source-available license, not an OSI-approved open source one.

> Required Notice: Copyright (c) 2026 Heesup Yun (https://github.com/heesup/DockObsidianDayPlanner)

Parts adapted from other projects are listed in [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).
