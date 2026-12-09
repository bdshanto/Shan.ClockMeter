# Desktop Clock

A lightweight, always-on-top digital clock for Windows, built with C# and WPF.

![Desktop Clock screenshot](docs/screenshot.png)

*The clock while unlocked, with the network meter; the outline disappears once it is locked.*

- **Always on top** of other windows, with no taskbar button and no focus stealing
- **Drop shadow** text on a transparent background, readable on any wallpaper
- **Movable and resizable** while unlocked; **click-through** when locked
- **Customizable**: 12/24-hour, seconds, date, size, color, opacity
- **Remembers** its position, size and settings
- **Start with Windows**, on by default (turn it off from the tray menu)
- **Desktop and Start menu shortcuts** you can add or remove from the tray menu
- **Network meter**: live download and upload speed with a graph, daily/weekly/monthly usage reports, and data-limit alerts

## Requirements

- Windows 10 or 11
- [.NET SDK](https://dotnet.microsoft.com/download) matching the target framework in `DesktopClock.csproj` (currently `net10.0-windows`)

## Run

```powershell
git clone https://github.com/bdshanto/shan-desktop-clock.git
cd shan-desktop-clock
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

## Installer

Releases include `shan-desktop-clock-setup-<version>.exe`, a setup wizard that:

- shows the MIT License and asks you to accept it
- installs per user by default (no admin prompt), or for all users if you choose
- adds a Start menu entry and a desktop shortcut, and starts with Windows (all three are checkboxes you can untick)
- registers the app in **Settings > Apps > Installed apps** (Programs and Features) with an **Uninstall** button; uninstalling removes the files and shortcuts and offers to delete your settings

To build it yourself (requires [Inno Setup 6](https://jrsoftware.org/isinfo.php): `winget install JRSoftware.InnoSetup`):

```powershell
.\build-installer.ps1 -Version 1.0.1      # output: publish\installer\shan-desktop-clock-setup-1.0.1.exe
```

The installer script is [installer/DesktopClock.iss](installer/DesktopClock.iss). Silent install and uninstall work for scripting: `setup.exe /VERYSILENT /CURRENTUSER`, then `unins000.exe /VERYSILENT` from the install folder.

### ClickOnce (alternative)

For a ClickOnce installer with a Start menu entry, desktop shortcut and automatic updates:

```powershell
.\publish-clickonce.ps1 -Version 1.0.0.0
```

The output is in `publish\clickonce\app.publish\`; run `DesktopClock.application` there to install. ClickOnce requires Visual Studio's MSBuild (the script finds it automatically), so plain `dotnet publish` cannot produce it. The manifests are unsigned by default; sign them with your own certificate before distributing widely.

## Network meter

Inspired by bandwidth monitors such as DU Meter, the clock can show your network activity under the time:

- **Live speed**: current download (cyan) and upload (orange) speed under the date, with a 60-second graph drawn as the clock's background. Switch between bytes (MB/s) and bits (Mbps) in the tray menu.
- **Usage tracking**: bytes sent and received are totaled per day and kept for about 13 months in `%AppData%\DesktopClock\usage.json`.
- **Usage report**: tray menu > *Network usage...* shows today, this week and this month, plus a 31-day history table.
- **Data limits**: set a daily and/or monthly limit in GB in the usage window. You get a notification at 80% and at 100%, once each.
- **Adapter choice**: by default all physical adapters that are up are counted (virtual, VPN-tunnel and loopback adapters are skipped to avoid double counting). Pick a single adapter under *Network meter > Adapter*.
- The tray icon tooltip also shows the live speed.

Turn the display off with *Network meter > Show network speed and graph*; usage is still recorded. Totals count network-adapter traffic at the interface level, so they can differ slightly from your ISP's figures.

## Usage

| Action | How |
| --- | --- |
| Move | Drag the clock (unlocked) |
| Resize | Drag the bottom-right grip, or scroll the mouse wheel over the clock (unlocked) |
| Open settings | Right-click the clock (unlocked) or the tray icon (always) |
| Lock / unlock | Tray menu → *Lock position* / *Unlock position* |
| Exit | Tray menu → *Exit* |

When locked, mouse clicks pass through the clock to the window beneath it, so use the tray icon to unlock.

Settings are stored in `%AppData%\DesktopClock\settings.json`.

## Project layout

| File | Purpose |
| --- | --- |
| `App.xaml.cs` | Startup, single-instance guard |
| `MainWindow.xaml(.cs)` | Clock window, dragging, resizing, rendering |
| `TrayIcon.cs` | Tray icon and settings menu |
| `Settings.cs` | Load/save JSON settings |
| `NativeMethods.cs` | Win32 calls for click-through and topmost |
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
