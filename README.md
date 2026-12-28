# Flexy Desktop

**Nine portable Windows utilities** &nbsp; · &nbsp; C# / WinForms &nbsp; · &nbsp; English + Türkçe

Send a file to another PC on your LAN, inspect an API response or pin your daily tools to a floating dock. Each utility runs on its own. No account, installer or always-running suite service.

### [Download all nine · Windows x64 ZIP](https://github.com/ksrflexy/Flexy-Desktop/raw/refs/heads/main/downloads/Flexy-Desktop-Windows-x64.zip) &nbsp; · &nbsp; [Türkçe rehber](docs/TR.md) &nbsp; · &nbsp; [SHA-256](downloads/SHA256SUMS.txt)

**0.9.0 preview** · Windows 10/11 x64 with .NET Framework 4.8. Extract the full archive before launching. These preview binaries are unsigned. Keep Windows protections enabled. Hardware and desktop integration still need testing on physical Windows machines.

![Flexy Monitor showing sample CPU, memory, graphics, disk and network activity](docs/Monitor.png)

*The screenshots use the actual WinForms views with synthetic data supplied by a separate [preview harness](tests/Preview.cs).*

## Pick a tool

| Windows app | What you can do | Download |
| :-- | :-- | :-- |
| [Connect](src/Connect.cs) | Send one file between two PCs using a temporary invitation, receiver approval and a streamed checksum. | [Connect.zip](https://github.com/ksrflexy/Flexy-Desktop/raw/refs/heads/main/downloads/FlexyConnect.zip) |
| [API Studio](src/ApiStudio.cs) | Inspect JSON, headers, status and timing for HTTPS and local HTTP endpoints. | [API Studio.zip](https://github.com/ksrflexy/Flexy-Desktop/raw/refs/heads/main/downloads/FlexyApiStudio.zip) |
| [Dock](src/Dock.cs) | Pin apps and folders, reorder with drag and drop, auto-hide the bar and move a clock with CPU and RAM readings. | [Dock.zip](https://github.com/ksrflexy/Flexy-Desktop/raw/refs/heads/main/downloads/FlexyDock.zip) |
| [Memory](src/Memory.cs) | Rank visible apps by working set, protect favorites and ask an app to close normally. | [Memory.zip](https://github.com/ksrflexy/Flexy-Desktop/raw/refs/heads/main/downloads/FlexyMemory.zip) |
| [Monitor](src/Monitor.cs) | Graph six performance signals and export up to 3,600 samples as CSV. | [Monitor.zip](https://github.com/ksrflexy/Flexy-Desktop/raw/refs/heads/main/downloads/FlexyMonitor.zip) |
| [Space](src/Space.cs) | Drill into a folder treemap and export its 100 largest files. | [Space.zip](https://github.com/ksrflexy/Flexy-Desktop/raw/refs/heads/main/downloads/FlexySpace.zip) |
| [Audio](src/Audio.cs) | Mix sessions on the default output, save three presets and check the default mic for ten seconds. | [Audio.zip](https://github.com/ksrflexy/Flexy-Desktop/raw/refs/heads/main/downloads/FlexyAudio.zip) |
| [Launcher](src/Launcher.cs) | Search Start menu shortcuts and documents in a selected folder. Press Alt + Space or use the alternate key in the title bar. | [Launcher.zip](https://github.com/ksrflexy/Flexy-Desktop/raw/refs/heads/main/downloads/FlexyLauncher.zip) |
| [Cleaner](src/Cleaner.cs) | Review old temp files, hold or restore them, and compare potential duplicates by size and SHA-256. | [Cleaner.zip](https://github.com/ksrflexy/Flexy-Desktop/raw/refs/heads/main/downloads/FlexyCleaner.zip) |

| [Connect guide](docs/Connect.txt) | [API Studio guide](docs/ApiStudio.txt) |
| --- | --- |
| ![Example file transfer](docs/Connect.png) | ![Example JSON request and response](docs/ApiStudio.png) |

| Explore storage | Review memory |
| --- | --- |
| ![Space sample treemap](docs/Space.png) | ![Memory sample working sets](docs/Memory.png) |

## First run

1. Extract the ZIP to a folder you control. Use a standard account. Keep Audio's two NAudio DLLs beside its EXE.
2. Open **FlexyDock.exe**. Drop trusted shortcuts onto the bar. Click the clock to show or hide the widget. Right-click the bar or tray icon for settings and exit.
3. Try **FlexySpace.exe** on your Downloads folder. The map shows logical sizes. Click a folder to explore it or double-click a large file to reveal it in Explorer.

### Data and limits

- **Connect** accepts one file (up to 32 GiB) over private IPv4. The receiver listens only after creating an invitation. The invitation expires after three minutes or one connection. Share it privately. The sender verifies the receiver certificate against its fingerprint in the invitation. Sender identity is not authenticated. Check the file and source IP before accepting. A SHA-256 digest is checked before renaming the temporary file. No downloads open automatically.
- **API Studio** supports GET, HEAD, POST, PUT, PATCH and DELETE. It disables redirects and automatic cookies. The body limit is 1 MiB in each direction. In-memory history keeps only the last 25 method, origin, status and timing summaries. The Bearer field clears on URL edits. Review custom headers before switching hosts. Changing theme or language clears the session.

- **Memory** sends a normal window close request after confirmation. Save work first. A request can be declined by the app. Child processes, hidden services and many Windows apps are excluded. Free memory changes reflect the whole system.
- **Cleaner** looks for nonempty .tmp and .log files older than seven days in the current user's temp directory. Hold moves selected files to a local review folder. Restore skips conflicts. Only explicit, confirmed deletion from **View held** frees space and is irreversible. Duplicate review is read-only. The scan stops at 100,000 files and limits the results list to roughly 5,000 entries.
- **Monitor** uses Windows counters. A dash means no measurement. The GPU graph samples the busiest 3D engine. An ACPI zone reading does not identify CPU core temperature. Virtual adapters can affect network totals.
- **Audio** uses Windows settings for default device changes. Refresh after switching or launching apps. Sessions with the same executable name share preset values. The mic test runs only on demand and saves no audio.
- **Launcher** scans up to 30,000 files in one optional folder. The first 100 matches are shown. Only open trusted shortcuts. **Dock** runs on the primary screen and leaves the Windows taskbar in place.
- Settings, pinned paths, audio profiles and held files stay under `%LOCALAPPDATA%\FlexyDesktop`. No telemetry. Restore held files before deleting settings. To remove a tool, quit it and delete its extracted folder.

## Build and test

On Windows x64 with the .NET 8 SDK and the .NET Framework 4.8 developer pack, run from PowerShell in the repository root.

```powershell
dotnet build Flexy.csproj -c Release -p:ToolName=Dock
./build.ps1
```

The script builds all nine tools, runs [checks](tests/Checks.cs) with temporary fixtures, and produces ZIP archives in `bin/`. NuGet supplies NAudio.Core and NAudio.Wasapi 2.2.1 for Audio. The manually packaged preview files under `downloads/` were cross-compiled with Mono against Microsoft .NET Framework 4.8 references. A local rebuild may differ byte-for-byte. See [verification notes](docs/TESTING.md).

[Report a bug](https://github.com/ksrflexy/Flexy-Desktop/issues) with the tool name, Windows version and steps to reproduce. Please remove personal file paths and window titles from reports.

Built by [Batuhan Keser](https://github.com/ksrflexy) · [Notices](NOTICE.txt) · [NAudio license](NAudio-LICENSE.txt)
