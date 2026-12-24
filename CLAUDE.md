# CLAUDE.md — Tacita project guide for AI agents

## Project overview

Tacita is a Windows system-wide microphone mute tool. It lives in the tray, toggles the default capture endpoint mute state, and reports the **real** device state (not a cached flag).

**Key principles:**
- Device is the only truth (read back after every write)
- React, don't poll (COM callbacks for device/mute changes)
- Verify writes (log errors instead of displaying success)

## Architecture

```
src/Tacita.Core/          # Platform-independent logic
  ├── ToneSynth.cs            # Renders notes to WAV bytes (sound styles are defined in App/FeedbackTone.cs)
  ├── MuteCoordinator.cs      # Core state machine (toggle, push-to-talk, enforce, read-back)
  ├── MuteCoordinatorOptions.cs
  ├── MuteSnapshot.cs / MicState.cs
  ├── IMicTarget.cs           # IMicTarget, IMicTargetFactory, ITacitaLog seams
  ├── HotkeyBinding.cs        # Parser/validator for hotkey strings
  └── RemoteApi.cs            # Rules of the HTTP remote control: token, Origin, lockout, unmute opt-in, plus CLI action parsing

src/Tacita.App/           # Windows-specific tray app
  ├── TrayContext.cs          # Main coordinator (tray, hotkeys, settings, IPC)
  ├── EndpointAudio.cs        # NAudio wrapper: IMicTarget impl, device callbacks
  ├── Settings.cs / SettingsStore.cs  # Settings model + JSON persistence
  ├── HotkeyWindow.cs         # RegisterHotKey message-only window
  ├── SettingsForm.cs         # Settings dialog (multi-hotkey, device, sounds)
  ├── FeedbackTone.cs         # Synthesised + custom .wav playback
  ├── MuteOverlay.cs, OverlayPlacer.cs, AppInfo.cs  # Opt-in on-screen notice, draggable placer, repo link/version (settings footer)
  ├── Theme.cs, FlatButton.cs, MenuTheme.cs      # Light/dark colours, owner-drawn button, dark tray menu
  ├── TrayIcons.cs            # Runtime-drawn tray icons
  ├── UiDispatcher.cs         # Marshals COM callbacks to the UI thread
  ├── Loc.cs                  # English-keyed EN/DE translation (Loc.T / Loc.F); missing entries fall back to English
  ├── Autostart.cs, FileLog.cs, SingleInstanceIpc.cs
  ├── RemoteServer.cs, RemoteForm.cs  # Optional HTTP listener (TcpListener, off by default, started only at launch) and its settings dialog
  ├── Win32.cs                # P/Invoke signatures
  └── Program.cs              # Entry point, single-instance IPC

tests/Tacita.Core.Tests/  # 102 xUnit tests (run on Linux & Windows)
```

## Build & test commands

```bash
# Build all distributions (Linux + Wine + NSIS)
./build-release.sh

# Build only
dotnet build Tacita.sln -c Release

# Test (102 tests, platform-independent)
dotnet test Tacita.sln -c Release

# Single-file portable (needs .NET 8 on target)
dotnet publish src/Tacita.App/Tacita.App.csproj -c Release -r win-x64 \
  --self-contained false -p:PublishSingleFile=true -o publish

# Self-contained single file (no runtime needed)
dotnet publish src/Tacita.App/Tacita.App.csproj -c Release -r win-x64 \
  --self-contained true -p:PublishSingleFile=true \
  -p:IncludeNativeLibrariesForSelfExtract=true \
  -p:EnableCompressionInSingleFile=true -o publish

# Framework-dependent installer (~489 KB)
makensis -DAPP_FD=1 installer/tacita.nsi

# Self-contained installer (~62 MB)
makensis installer/tacita.nsi
```

## Distribution matrix

| File | Size | Type | Needs .NET 8 Desktop Runtime? | Pick it if |
|------|------|------|-------------------------------|------------|
| `Tacita-Setup-<ver>-sc.exe` | 61 MB | Installer | No | You want it to just work (**recommended**) |
| `Tacita-Setup-<ver>-fd.exe` | 494 KB | Small installer | Yes, the installer offers to download and install it | You already have .NET 8 or want the smallest download |
| `Tacita-<ver>-single-sc.exe` | 63 MB | Single file, no install | No | You want one portable file, for example on a USB stick |
| `Tacita-<ver>-single-fd.exe` | 826 KB | Single file, no install | Yes | Portable and small, and .NET 8 is installed |
| `Tacita-<ver>-portable-win-x64.zip` | 293 KB | Zip, extract and run | Yes | You prefer a folder over a single file |

`build-release.sh` writes `dist/RELEASE_NOTES.md` with this table and measured sizes; paste it into every GitHub release.

## Settings model (`%APPDATA%\Tacita\settings.json`)

```json
{
  "hotkeys": ["Ctrl+Alt+M"],
  "deviceId": "",
  "mode": "toggle",
  "enforceMute": true,
  "startupState": "last",
  "playSound": true,
  "showOverlay": false,
  "overlayPosition": "topLeft",
  "overlayX": 0.5,
  "overlayY": 0.9,
  "overlayAnchor": "center",
  "language": "auto",
  "soundStyle": "pulse",
  "soundVolume": 100,
  "customMuteSound": "",
  "customUnmuteSound": "",
  "startWithWindows": false,
  "remote": { "enabled": false, "allowLan": false, "allowUnmute": false, "port": 8765, "token": "<generated>" }
}
```

- `hotkeys`: array of strings like `Ctrl+Alt+M`, `NumpadDivide`, `F13`, `Shift+Space`
- `deviceId`: empty = system default, or Core Audio endpoint ID
- `mode`: `toggle` or `pushToTalk`
- `startupState`: `last` (default; uses `lastMuted`, written by the app), `unmuted` or `muted`; maps to `StartState` in Core
- `soundStyle`: `pulse` (default), `chime`, `pop`, `glass`, `marimba`, `walkie`, or `custom`; `soundVolume` 0-100 scales the built-ins only

## Hotkey parsing rules

`HotkeyBinding.TryParse` accepts:
- Modifiers: `Ctrl`, `Alt`, `Shift`, `Win` (case-insensitive)
- Keys: `A`-`Z`, `0`-`9`, `F1`-`F24`, `Space`, `Tab`, `Insert`, `Home`, `End`, `PageUp`, `PageDown`, `Pause`, `ScrollLock`, `Escape`, `Backspace`, `Enter`, `Delete`, `PrintScreen`, `NumLock`
- Numpad: `Numpad0`-`Numpad9`, `NumpadAdd`, `NumpadSubtract`, `NumpadMultiply`, `NumpadDivide`, `NumpadDecimal`
- Media: `VolumeMute`, `VolumeUp`, `VolumeDown`, `MediaNext`, `MediaPrevious`, `MediaStop`, `MediaPlayPause`

Standalone (no modifier) allowed only for: F1-F24, numpad, Pause, ScrollLock, media/volume keys. Letters/numbers/Space require a modifier.

## Testing

Manual tests: see `TESTING.md` (50 checks + failure cases).

Unit tests (run on Linux):
```bash
dotnet test tests/Tacita.Core.Tests/Tacita.Core.Tests.csproj -c Release
```

Focus areas for regression:
1. Hotkey registration failure → detailed Windows error code
2. Mode switch (toggle ↔ push-to-talk) → immediate behavior change
3. Device selection → follows Windows default, reapplies intent
4. Enforce mute → throttled, never fights deliberate app mute
5. Sound feedback → only on real state change, never at startup
6. Single instance IPC → second exe hands its command (toggle/mute/unmute/status) to the first instance and exits
7. Cleanup on exit → mic opened, hotkeys unregistered, COM released

## Icons

- `assets/tacita.ico` — embedded in all executables (generated by `tools/make_icons.py`)
- Tray icons drawn at runtime (mint/red/grey circles with microphone glyph)
- To regenerate: `python3 tools/make_icons.py a` (or `b`, `c` for candidates)

## Release

Version lives in `src/Tacita.App/Tacita.App.csproj` (`<Version>`); `build-release.sh` reads it and passes it to NSIS. Tag `vX.Y.Z` (must equal the version) triggers `.github/workflows/release.yml`: tests, `build-release.sh`, draft release with the CHANGELOG section + download table, `SHA256SUMS.txt`, then publish. Actions are pinned by SHA. Repo URL lives in `AppInfo.cs`, `installer/tacita.nsi` and the READMEs. Docs are bilingual: `README(.de).md`, `CHANGELOG(.de).md`, `docs/*.md` + `.de.md`; keep both languages in sync.

## Local toolchain

`dotnet` is not on PATH; the repo-local SDK lives in `.tools/dotnet` (gitignored):
`export DOTNET_ROOT=$PWD/.tools/dotnet PATH=$PWD/.tools/dotnet:$PATH`

## Dependencies

- `NAudio.Wasapi` 2.2.1 (Core Audio wrapper)
- .NET 8 (Windows Forms, `EnableWindowsTargeting`)

## Common pitfalls

- **NotifyIcon.MouseUp reports `Clicks = 0`**: use `MouseClick` / `MouseDoubleClick` for tray clicks. A double click raises `MouseClick` for its first click too, so `OnTrayDoubleClick` toggles back silently (`_suppressSound`) before opening the settings.
- **Trimming breaks Windows Forms** — do not enable `PublishTrimmed` for this project
- **RegisterHotKey fails silently** — always check return value + `Marshal.GetLastWin32Error()`
- **COM callbacks on wrong thread** — `TrayContext` marshals to the UI thread via `UiDispatcher`
- **Push-to-talk release detection** — polls `GetAsyncKeyState` every 25 ms, not a keyboard hook
- **Settings dialog** — table-based layout (cards in `SettingsForm.cs`), no pixel positions; keep it that way so it scales with DPI

## License

Apache-2.0 (see `LICENSE`). No CLA required.