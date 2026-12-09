# ClockMeter

A lightweight, always-on-top digital clock for Windows with a built-in live network meter, built with C# and WPF.

![ClockMeter screenshot](docs/screenshot.png)

*The clock while unlocked, with download on the left and upload on the right of the date; the outline disappears once it is locked.*

- **Always on top** of other windows, with no taskbar button and no focus stealing
- **Drop shadow** text on a transparent background, readable on any wallpaper
- **Movable and resizable** while unlocked; **click-through** when locked
- **Customizable**: 12/24-hour, seconds (off by default), date, size, color, opacity, and separate fonts for the clock and the labels
- **Remembers** its position, size and settings
- **Start with Windows**, on by default (turn it off from the tray menu)
- **Desktop and Start menu shortcuts** you can add or remove from the tray menu
- **Network meter**: live download and upload speed with a graph, daily/weekly/monthly usage reports, and data-limit alerts; speed labels, graph and date can each be switched on or off
- **About page**: tray menu > *About...* shows the version, the developer and project links
- **Light on resources**: around 1% of one CPU core and roughly 45-90 MB of memory in typical use (see [Performance](#performance))

## Requirements

- Windows 10 or 11
- [.NET SDK](https://dotnet.microsoft.com/download) matching the target framework in `ClockMeter.csproj` (currently `net10.0-windows`)

## Run

```powershell
git clone https://github.com/bdshanto/shan-clockmeter.git
cd shan-clockmeter
dotnet run
```

## Build a standalone executable

```powershell
dotnet publish -c Release -r win-x64 --self-contained false
```

The output is in `bin\Release\<framework>\win-x64\publish\`.

Or use the bundled helpers, which produce a self-contained single-file exe in `publish\win-x64\`:

```powershell
.\publish.ps1                       # exe + zip in .\publish (add -FrameworkDependent for a small build)
dotnet publish -p:PublishProfile=win-x64
```

In Visual Studio, use *Build > Publish* and pick the `win-x64` profile.

### Size

The self-contained exe bundles .NET and WPF, so it is large (about 148 MB uncompressed). Releases use single-file compression, which brings it to about 67 MB at the cost of a slightly slower first launch.

The **installer** is small instead (about 2 MB): it installs a framework-dependent build of the app and, if the [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0) is missing, downloads it from Microsoft and installs it (Windows asks for administrator permission once). A framework-dependent zip (under 1 MB) is also attached to each release for people who already have the runtime. WPF does not support trimming, so the runtime cannot be shrunk further.

## Installer

Releases include `shan-clockmeter-setup-<version>.exe`, a setup wizard that:

- shows the MIT License and asks you to accept it (this is the only place the license is asked; the app itself does not show a license window)
- installs per user by default (no admin prompt), or for all users if you choose
- adds a Start menu entry and a desktop shortcut, and starts with Windows (all three are checkboxes you can untick)
- registers the app in **Settings > Apps > Installed apps** (Programs and Features) with an **Uninstall** button; before updating or uninstalling, Setup closes the running clock (cleanly first, then by force if needed), and uninstalling removes the files, shortcuts and startup entry and offers to delete your settings

To build it yourself (requires [Inno Setup 6](https://jrsoftware.org/isinfo.php): `winget install JRSoftware.InnoSetup`):

```powershell
.\build-installer.ps1 -Version 1.0.1      # output: publish\installer\shan-clockmeter-setup-1.0.1.exe
```

The installer script is [installer/ClockMeter.iss](installer/ClockMeter.iss). Silent install and uninstall work for scripting: `setup.exe /VERYSILENT /CURRENTUSER`, then `unins000.exe /VERYSILENT` from the install folder.

### ClickOnce (alternative)

For a ClickOnce installer with a Start menu entry, desktop shortcut and automatic updates:

```powershell
.\publish-clickonce.ps1 -Version 1.0.0.0
```

The output is in `publish\clickonce\app.publish\`; run `ClockMeter.application` there to install. ClickOnce requires Visual Studio's MSBuild (the script finds it automatically), so plain `dotnet publish` cannot produce it. The manifests are unsigned by default; sign them with your own certificate before distributing widely.

## Network meter

Inspired by bandwidth monitors such as DU Meter, the clock can show your network activity under the time:

- **Live speed**: current download (cyan) and upload (orange) speed, with a 60-second graph drawn as the clock's background. Switch between bytes (MB/s) and bits (Mbps) in the tray menu.
- **Glass labels**: the download and upload labels sit on frosted-glass pills so they stay readable over the graph and any wallpaper.
- **Label position**: *Below the date, centered*, or *Beside the date* with download on the left and upload on the right.
- **Independent toggles**: show or hide the speed labels, the speed graph and the date separately.
- **Fonts**: pick the font of the clock and of the labels (date and speeds) under *Fonts*; *More fonts...* opens the full Windows font picker.
- **Refresh rate**: repaint the speed labels and graph every 1, 3 or 5 seconds (*Network meter > Refresh rate*). Longer intervals show the average speed over that period and use less CPU.
- **Usage tracking**: bytes sent and received are totaled per day and kept for about 13 months in `%AppData%\ClockMeter\usage.json`.
- **Usage report**: tray menu > *Network usage...* shows today, this week and this month, plus a 31-day history table.
- **Data limits**: set a daily and/or monthly limit in GB in the usage window. You get a notification at 80% and at 100%, once each.
- **Adapter choice**: by default all physical adapters that are up are counted (virtual, VPN-tunnel and loopback adapters are skipped to avoid double counting). Pick a single adapter under *Network meter > Adapter*.
- The tray icon tooltip also shows the live speed.

Turn the labels and graph off under *Network meter*; usage is still recorded. Totals count network-adapter traffic at the interface level, so they can differ slightly from your ISP's figures.

### Screenshots

| | |
| --- | --- |
| ![Labels below the date](docs/screenshots/clock_default.png)<br>Labels below the date | ![Labels beside the date](docs/screenshots/clock_beside.png)<br>Labels beside the date |
| ![Seconds and custom fonts](docs/screenshots/clock_seconds_fonts.png)<br>Seconds on, custom fonts and color | ![Labels without graph](docs/screenshots/clock_labels_only.png)<br>Speed labels only, no graph |
| ![Clock only](docs/screenshots/clock_only.png)<br>Clock only, meter hidden | ![Usage report](docs/screenshots/usage.png)<br>Usage report (sample data) |

The speeds in these images come from a real download; the usage report uses generated sample numbers.

## Performance

The clock only repaints when something visible changes: once a minute with seconds off (the default), once a second with seconds on, and once per refresh interval for the speed labels and graph. Timers are aligned to the second boundary so the time and the speed update in one repaint, the adapter list is cached, and memory is trimmed after start-up and every 10 minutes.

Measured on Windows 11 (4K display at 200% scaling), release build, three 20-second samples after a 15-second warm-up, with each setting applied through a clean settings folder. CPU is a share of one core:

| Setting | CPU (three samples) | Working set |
| --- | --- | --- |
| Default (seconds off, labels and graph on, 1 s refresh) | 0.6-1.6% | about 56 MB |
| Seconds on | 0.4-4.0% | about 89 MB |
| Refresh every 3 s | 0.6-1.3% | about 57 MB |
| Refresh every 5 s | 0.5-1.3% | about 55 MB |
| Clock only (speed labels and graph off) | 0.2-0.4% | about 44 MB |

These numbers are noisy because other processes compete for the machine, so treat them as rough. The clear differences are that the speed meter is the main cost (clock only is about a third of the default) and that a longer refresh interval trims the upper end a little. Each repaint of a transparent window has a fixed cost on high-resolution displays, so fewer repaints (seconds off, a longer refresh rate, graph off) is the way to lower CPU use.

## Usage

| Action | How |
| --- | --- |
| Move | Drag the clock (unlocked) |
| Resize | Drag the bottom-right grip, or scroll the mouse wheel over the clock (unlocked) |
| Open settings | Right-click the clock (unlocked) or the tray icon (always) |
| Lock / unlock | Tray menu → *Lock position* / *Unlock position* |
| Exit | Tray menu → *Exit* |

When locked, mouse clicks pass through the clock to the window beneath it, so use the tray icon to unlock.

Settings are stored in `%AppData%\ClockMeter\settings.json`.

ClockMeter was previously called Desktop Clock. On first start it copies your old settings and usage history from `%AppData%\DesktopClock`, and the installer replaces the old program, shortcuts and startup entry, so upgrading keeps everything. To keep all data in one folder (portable use), set the `CLOCKMETER_DATA_DIR` environment variable to that folder.

## Project layout

| File | Purpose |
| --- | --- |
| `App.xaml.cs` | Startup, single-instance guard |
| `MainWindow.xaml(.cs)` | Clock window, dragging, resizing, rendering, speed graph |
| `TrayIcon.cs` | Tray icon and settings menu (display, fonts, network meter) |
| `Settings.cs` | Load/save JSON settings |
| `NativeMethods.cs` | Win32 calls for click-through, topmost, foreground watcher, memory trim |
| `NetworkMonitor.cs` | Samples adapter counters, speed, usage and limit alerts |
| `UsageStore.cs`, `UsageWindow.xaml(.cs)` | Daily usage totals and the usage report window |
| `NetFormat.cs` | Formats speeds and byte totals |
| `AboutInfo.cs`, `AboutWindow.xaml(.cs)` | Version, developer credits and the About window |
| `assets/app.ico` | App icon (exe, shortcuts, tray); regenerate it and the installer images with `scripts/generate-icons.ps1` |
| `installer/` | Inno Setup script and wizard images |
| `Autostart.cs` | Start-with-Windows registry entry |

## Code signing

Windows SmartScreen warns about programs that are not digitally signed with a trusted certificate. The release workflow signs the exe when a certificate is configured as a repository secret, and otherwise publishes an unsigned build. See [docs/SIGNING.md](docs/SIGNING.md) for the options (including free signing for open-source projects) and setup steps.

## CI/CD

GitHub Actions builds every push and pull request to `main` (`.github/workflows/ci.yml`). Pushing a version tag publishes a self-contained single-file Windows build and attaches it to a GitHub Release (`.github/workflows/release.yml`):

```powershell
git tag v1.0.0
git push origin v1.0.0
```

## Contributing

Contributions are welcome. See [CONTRIBUTING.md](CONTRIBUTING.md) and the [Code of Conduct](CODE_OF_CONDUCT.md). To report a vulnerability, see [SECURITY.md](SECURITY.md).

## License

[MIT](LICENSE)
