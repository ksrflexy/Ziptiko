# [Ziptiko](https://ziptiko.intactraven128.chatgpt.site) · Portable Windows tools

**[Download all nine for Windows x64](https://github.com/ksrflexy/Flexy-Desktop/raw/29e236769061c40cd821ce4a7372ac66d30e0d72/downloads/Ziptiko-Windows-x64.zip)** &nbsp; · &nbsp; [Choose a tool](https://ziptiko.intactraven128.chatgpt.site/#araclar) &nbsp; · &nbsp; [Türkçe rehber](docs/TR.md) &nbsp; · &nbsp; [SHA-256](downloads/Ziptiko-SHA256.txt)

Find out why a drive is full with **Atlas**, send a file to a second PC with **Relay**, or keep your shortcuts on a floating bar with **Orbit**. Each tool runs on its own, in Turkish or English, without an installer or account.

**0.9.0 preview** · Windows 10/11 x64 · .NET Framework 4.8 · C# / WinForms. Extract the whole ZIP. The executables are unsigned. Keep Windows protections enabled. Hardware and desktop integration still need testing on physical Windows machines.

[![Ziptiko Pulse showing sample CPU, memory, graphics, disk and network activity in Flexy Monitor](docs/Monitor.png)](https://ziptiko.intactraven128.chatgpt.site/pulse/)

*The screenshots show the actual WinForms views with sample data from the [preview harness](tests/Preview.cs).*

## Pick a tool

Ziptiko is the new name for the Flexy Desktop collection. In this preview, the apps still show their Flexy names. Each link in the third column opens the corresponding C# source file.

| Tool & guide | What you can do | Executable & source | Download |
| :-- | :-- | :-- | :-- |
| [Pulse](https://ziptiko.intactraven128.chatgpt.site/pulse/) | Graph six performance signals and export up to 3,600 samples as CSV. | [FlexyMonitor.exe](src/Monitor.cs) | [Pulse.zip](https://github.com/ksrflexy/Flexy-Desktop/raw/29e236769061c40cd821ce4a7372ac66d30e0d72/downloads/ZiptikoPulse.zip) |
| [Orbit](https://ziptiko.intactraven128.chatgpt.site/orbit/) | Pin apps and folders, reorder with drag and drop, auto-hide the bar and move a clock with CPU and RAM readings. | [FlexyDock.exe](src/Dock.cs) | [Orbit.zip](https://github.com/ksrflexy/Flexy-Desktop/raw/29e236769061c40cd821ce4a7372ac66d30e0d72/downloads/ZiptikoOrbit.zip) |
| [Relay](https://ziptiko.intactraven128.chatgpt.site/relay/) | Send one file between two PCs using a temporary invitation, receiver approval and a streamed checksum. | [FlexyConnect.exe](src/Connect.cs) | [Relay.zip](https://github.com/ksrflexy/Flexy-Desktop/raw/29e236769061c40cd821ce4a7372ac66d30e0d72/downloads/ZiptikoRelay.zip) |
| [Atlas](https://ziptiko.intactraven128.chatgpt.site/atlas/) | Drill into a folder treemap and export its 100 largest files. | [FlexySpace.exe](src/Space.cs) | [Atlas.zip](https://github.com/ksrflexy/Flexy-Desktop/raw/29e236769061c40cd821ce4a7372ac66d30e0d72/downloads/ZiptikoAtlas.zip) |
| [Wave](https://ziptiko.intactraven128.chatgpt.site/wave/) | Mix sessions on the default output, save three presets and check the default mic for ten seconds. | [FlexyAudio.exe](src/Audio.cs) | [Wave.zip](https://github.com/ksrflexy/Flexy-Desktop/raw/29e236769061c40cd821ce4a7372ac66d30e0d72/downloads/ZiptikoWave.zip) |
| [Lens](https://ziptiko.intactraven128.chatgpt.site/lens/) | Search Start menu shortcuts and documents in a selected folder. Press Alt + Space or use the alternate key in the title bar. | [FlexyLauncher.exe](src/Launcher.cs) | [Lens.zip](https://github.com/ksrflexy/Flexy-Desktop/raw/29e236769061c40cd821ce4a7372ac66d30e0d72/downloads/ZiptikoLens.zip) |
| [Gauge](https://ziptiko.intactraven128.chatgpt.site/gauge/) | Rank visible apps by working set, protect favorites and ask an app to close normally. | [FlexyMemory.exe](src/Memory.cs) | [Gauge.zip](https://github.com/ksrflexy/Flexy-Desktop/raw/29e236769061c40cd821ce4a7372ac66d30e0d72/downloads/ZiptikoGauge.zip) |
| [Sweep](https://ziptiko.intactraven128.chatgpt.site/sweep/) | Review old temp files, hold or restore them, and compare potential duplicates by size and SHA-256. | [FlexyCleaner.exe](src/Cleaner.cs) | [Sweep.zip](https://github.com/ksrflexy/Flexy-Desktop/raw/29e236769061c40cd821ce4a7372ac66d30e0d72/downloads/ZiptikoSweep.zip) |
| [Trace](https://ziptiko.intactraven128.chatgpt.site/trace/) | Inspect JSON, headers, status and timing for HTTPS and local HTTP endpoints. | [FlexyApiStudio.exe](src/ApiStudio.cs) | [Trace.zip](https://github.com/ksrflexy/Flexy-Desktop/raw/29e236769061c40cd821ce4a7372ac66d30e0d72/downloads/ZiptikoTrace.zip) |

| [Relay · transfer guide](docs/Connect.txt) | [Trace · API guide](docs/ApiStudio.txt) |
| --- | --- |
| ![Example file transfer](docs/Connect.png) | ![Example JSON request and response](docs/ApiStudio.png) |

| Explore storage | Review memory |
| --- | --- |
| ![Space sample treemap](docs/Space.png) | ![Memory sample working sets](docs/Memory.png) |

## First run

1. Extract the ZIP to a folder you control. Use a standard account. Keep both NAudio DLLs beside the EXE in Wave.
2. Open **Orbit** (`FlexyDock.exe`). Drop trusted shortcuts onto the bar. Click the clock to show or hide the widget. Right-click the bar or tray icon for settings and exit.
3. Try **Atlas** (`FlexySpace.exe`) on your Downloads folder. The map shows logical sizes. Click a folder to explore it or double-click a large file to reveal it in Explorer.

### Data and limits

- **Relay** accepts one file (up to 32 GiB) over private IPv4. The receiver listens only after creating an invitation. The invitation expires after three minutes or one connection. Share it privately. The sender verifies the receiver certificate against its fingerprint in the invitation. Sender identity is not authenticated. Check the file and source IP before accepting. A SHA-256 digest is checked before renaming the temporary file. No downloads open automatically.
- **Trace** supports GET, HEAD, POST, PUT, PATCH and DELETE. It disables redirects and automatic cookies. The body limit is 1 MiB in each direction. In-memory history keeps only the last 25 method, origin, status and timing summaries. The Bearer field clears on URL edits. Review custom headers before switching hosts. Changing theme or language clears the session.

- **Gauge** sends a normal window close request after confirmation. Save work first. A request can be declined by the app. Child processes, hidden services and many Windows apps are excluded. Free memory changes reflect the whole system.
- **Sweep** looks for nonempty .tmp and .log files older than seven days in the current user's temp directory. Hold moves selected files to a local review folder. Restore skips conflicts. Only explicit, confirmed deletion from **View held** frees space and is irreversible. Duplicate review is read-only. The scan stops at 100,000 files and limits the results list to roughly 5,000 entries.
- **Pulse** uses Windows counters. A dash means no measurement. The GPU graph samples the busiest 3D engine. An ACPI zone reading does not identify CPU core temperature. Virtual adapters can affect network totals.
- **Wave** uses Windows settings for default device changes. Refresh after switching or launching apps. Sessions with the same executable name share preset values. The mic test runs only on demand and saves no audio.
- **Lens** scans up to 30,000 files in one optional folder. The first 100 matches are shown. Only open trusted shortcuts. **Orbit** runs on the primary screen and leaves the Windows taskbar in place.
- Settings, pinned paths, audio profiles and held files stay under `%LOCALAPPDATA%\FlexyDesktop`. No telemetry. Restore held files before deleting settings. To remove a tool, quit it and delete its extracted folder.

## Build and test

On Windows x64 with the .NET 8 SDK and the .NET Framework 4.8 developer pack, run from PowerShell in the repository root.

```powershell
dotnet build Flexy.csproj -c Release -p:ToolName=Dock
./build.ps1
```

The script builds all nine tools, runs [checks](tests/Checks.cs) with temporary fixtures, and produces ZIP archives in `bin/`. NuGet supplies NAudio.Core and NAudio.Wasapi 2.2.1 for Audio. The manually packaged preview files under `downloads/` were cross-compiled with Mono against Microsoft .NET Framework 4.8 references. A local rebuild may differ byte-for-byte. See [verification notes](docs/TESTING.md).

To recreate the Ziptiko packages from the existing Flexy preview archives, run `python scripts/bundle.py` with Python 3. The [packaging script](scripts/bundle.py) checks the original hashes, adds bilingual startup notes, then writes nine independent ZIPs, the complete bundle and their checksums to `downloads/`.

[Report a bug](https://github.com/ksrflexy/Flexy-Desktop/issues) with the tool name, Windows version and steps to reproduce. Please remove personal file paths and window titles from reports.

Built by [Batuhan Keser](https://github.com/ksrflexy) · [Notices](NOTICE.txt) · [NAudio license](NAudio-LICENSE.txt)
