# Testing the preview

## Automated checks

The same small console test entry point is compiled once per tool. Assertions on shared helpers run more than once. It tests size formatting, CSV escaping, scan limits, cancellation, folder rollups, matching by content, age and change checks, move / restore conflicts, restrictions on deletion, Turkish search normalization, volume parsing and bounded chart history. All file modifications use fresh temporary fixtures.

The preview's x64 managed Windows assemblies were checked with Mono pedump. The console checks ran on Linux with Mono. Monitor, Space and Memory preview images were rendered under Mono with fixtures. No Windows hardware or performance claims follow from those checks.

## Manual Windows test plan

- Start on a standard account at 100% and 150% scaling. Toggle the theme and language. Restart and check persistence.
- Dock a known shortcut, reorder, hide, restore and quit from the tray. Check primary display resizing.
- Open a disposable Notepad window, protect it in Memory and confirm close is disabled. Remove protection, request close, cancel the editor prompt and confirm the editor survives.
- Compare Monitor trends with Task Manager. Repeat without a 3D counter. Pause, resume and inspect CSV columns.
- Play two local audio streams at low volume. Check mute, preset recall, denied mic access, test timeout, device switching and refresh.
- Test Launcher with another program using Alt + Space. Try the fallback and search Turkish filenames.
- Compare Space with a small known directory. Cancel a large scan and test a junction. For Cleaner, use disposable old temp files. Test restore before any permanent removal. Confirm duplicate scans never modify originals.
