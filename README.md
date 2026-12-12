# Tacita

System-wide microphone mute for Windows 10/11 that tells you the truth.

[![CI](https://github.com/JamDevLab/tacita/actions/workflows/ci.yml/badge.svg)](https://github.com/JamDevLab/tacita/actions/workflows/ci.yml)
[![License: Apache-2.0](https://img.shields.io/badge/license-Apache--2.0-blue.svg)](LICENSE)
[![Release](https://img.shields.io/github/v/release/JamDevLab/tacita)](https://github.com/JamDevLab/tacita/releases/latest)

*Tacita* is Latin for "silent" and the name of the Roman goddess of silence. One hotkey mutes or opens the default microphone at the Windows audio endpoint, so every app sees the same state: Discord, Teams, Zoom, OBS, browsers, games.

## Why another mic mute tool?

The existing tools fall into three traps:

* **Polling instead of events.** MicMute (itsnateai) re-checks every 15 seconds and its own README admits that "apps that actively manage mute mid-call will win in the moment". That is a 15 second window where you believe you are muted and are not.
* **Optimistic state.** Some tools show the state they asked for, not the state the device reports. Change the mic in the Windows mixer and the tray icon starts lying.
* **Loose device handling.** Config files next to the exe, required icon files, or a COM object that is never released when the device disappears.

Tacita is built around three rules:

1. **The device is the only truth.** Every icon change and every menu label is based on a read from the endpoint, never on a cached flag.
2. **React, do not poll.** `IAudioEndpointVolumeCallback` reports external mute changes immediately, `IMMNotificationClient` reports device switches and hot-plug.
3. **Verify writes.** After every write the state is read back. If the write did not stick, it is logged as an error instead of being displayed as success.

## Features

* **Start state**: choose in the settings whether the microphone starts unmuted, muted or as it was last time.
* **Optional on-screen notice** ("Microphone muted" / "Microphone on") for a moment after each change. Off by default, enable it in the settings. It never takes focus and clicks pass through; it does not show above exclusive-fullscreen games.
* **Dark mode**: the settings dialog and the tray menu follow the Windows app theme.

* **Multiple global hotkeys** — configure any number of hotkeys (e.g., `Ctrl+Alt+M`, `NumpadDivide`, `F13`). All trigger the same action. The first is primary (shown in tray menu). Add/remove in Settings.
* **Live key capture** — click the hotkey box in Settings and press any combination. Single keys work for F1-F24, numpad (0-9, /, *, -, +, .), Pause, ScrollLock, and media/volume keys. Modifiers required for letters/numbers/Space.
* **Two hotkey modes:**
  - **Toggle** (default): each press flips the microphone between muted and open.
  - **Push to talk**: microphone is muted while idle, opens only while the hotkey is held. Releases detected by polling `GetAsyncKeyState` every 25 ms — no low-level keyboard hook, safe for anti-cheat.
* **Microphone device selection** — Settings lists all active capture devices. Pick one or use system default. Switches survive default-device changes (intent is applied to the new endpoint).
* **Custom sounds** — Browse for `.wav` files for mute/unmute sounds, or use four built-in styles (tone, chirp, blip, click) synthesised at runtime. Preview button in Settings.
* **Enforce mute** — optionally re-applies mute when another app unmutes the microphone (throttled, never fights deliberate app mutes).
* **Tray menu** — status, toggle, settings, enforce mute, push-to-talk toggle, autostart, open log, exit. Left-click tray icon toggles mute.
* **Single instance** — starting `Tacita.exe` again toggles the running instance.
* **Own artwork** — tray icons drawn at runtime (mint=open, red=muted, grey=unknown). Application icon embedded in all executables (generated from SDF, no image editor needed).
* **Settings & log in `%APPDATA%\Tacita`** — not next to the exe. Log rotates at 512 KB.
* **Opens microphone on exit** — you are never left silently muted without a visible process.

## Install

Not sure? Take **Tacita-Setup-<version>-sc.exe**. It installs everything it needs and works on any Windows 10/11 PC.

| File | Size | Type | Needs .NET 8 Desktop Runtime? | Pick it if |
|------|------|------|-------------------------------|------------|
| `Tacita-Setup-<version>-sc.exe` | 61 MB | Installer | No | You want it to just work (**recommended**) |
| `Tacita-Setup-<version>-fd.exe` | 494 KB | Small installer | Yes, the installer tells you if it is missing | You already have .NET 8 or want the smallest download |
| `Tacita-<version>-single-sc.exe` | 63 MB | Single file, no install | No | You want one portable file, for example on a USB stick |
| `Tacita-<version>-single-fd.exe` | 826 KB | Single file, no install | Yes | Portable and small, and .NET 8 is installed |
| `Tacita-<version>-portable-win-x64.zip` | 293 KB | Zip, extract and run | Yes | You prefer a folder over a single file |

**fd** = framework-dependent (small, needs the .NET 8 Desktop Runtime). **sc** = self-contained (bigger, brings its own runtime).

All files contain the same program and version. Installers add a Start menu entry and an uninstaller; the portable files leave nothing behind except the settings in `%APPDATA%\Tacita`.

**Verify your download:** compare the SHA-256 of the file with `SHA256SUMS.txt`, with `sha256sum -c SHA256SUMS.txt` (Linux/macOS) or `Get-FileHash <file>` (PowerShell).

The program is not code-signed, so Windows SmartScreen may warn on first start: choose "More info", then "Run anyway".

Download from the Releases page. The same table is part of every release description.

## Usage

| Action | Result |
| --- | --- |
| `Ctrl+Alt+M` (default) | Toggle mute (configurable) |
| Left click tray icon | Toggle mute |
| Double click tray icon | Open the settings (the microphone stays as it was) |
| Right click tray icon | Menu: status, toggle, settings, enforce mute, push-to-talk, autostart, log, about, exit (follows the Windows light/dark mode) |
| Start `Tacita.exe` again | Toggle mute in the running instance |

Open **Settings...** in the tray menu, click the hotkey box and press the new combination. Click **Add** to add it to the list, **Remove** to delete. At least one hotkey is required.

Single keys are accepted for keys that cannot type text: F1-F24, the numpad (including `/` = `NumpadDivide`), `Pause`, `ScrollLock` and the media/volume keys. A lone letter or digit is rejected on purpose, because registering it would swallow that key in every application.

### Push to talk

Set **Mode** to *Push to talk (hold the key)* in the settings dialog. The microphone is muted as soon as the mode is active, opens while the hotkey is held and mutes again when you let go. If you unmuted manually with a tray click before holding the key, releasing the key returns to that manual state instead of muting you. A tray click during a hold cancels the hold, so a deliberate click always wins.

Release detection does not need a keyboard hook: `RegisterHotKey` reports the press, and the app then polls `GetAsyncKeyState` for that one key every 25 ms until it is up.

### Microphone selection

Open Settings, choose a device from the **Microphone** dropdown. "(System default)" follows the Windows default device. When the default changes, Tacita reapplies your current mute intent to the new device.

### Custom sounds

In Settings, enable **Play a sound on mute and unmute**, set **Style** to *Custom .wav files...*, then click **Browse...** next to "Mute sound" and "Unmute sound" to pick `.wav` files. Falls back to built-in styles if files are missing.

The tooltip shows the real state and the device name. When the state cannot be read, the icon turns grey and the log says why.

## Configuration

Settings are stored in `%APPDATA%\Tacita\settings.json`:

```json
{
  "hotkeys": ["Ctrl+Alt+M"],
  "deviceId": "",
  "mode": "toggle",
  "enforceMute": true,
  "startupState": "last",
  "playSound": true,
  "showOverlay": false,
  "soundStyle": "chime",
  "customMuteSound": "",
  "customUnmuteSound": "",
  "startWithWindows": false
}
```

* `hotkeys`: array of hotkey strings. Each entry: modifiers (`Ctrl`, `Alt`, `Shift`, `Win`) plus a key (`A`-`Z`, `0`-`9`, `F1`-`F24`, `Space`, `Tab`, `Insert`, `Home`, `End`, `PageUp`, `PageDown`, `Pause`, `ScrollLock`, ...), or a safe single key (`F1`-`F24`, `Numpad0`-`Numpad9`, `NumpadAdd`, `NumpadSubtract`, `NumpadMultiply`, `NumpadDivide`, `NumpadDecimal`, `Pause`, `ScrollLock`, `VolumeMute`, `VolumeUp`, `VolumeDown`, `MediaPlayPause`, ...). The settings dialog writes this value; editing by hand is optional.
* `deviceId`: empty = system default, or a Core Audio device ID string.
* `mode`: `toggle` or `pushToTalk`. Unknown values fall back to `toggle`.
* `enforceMute`: re-apply mute when another app unmutes the microphone. Tray menu toggles the same value at runtime.
* `startupState`: how the microphone is right after Tacita starts: `last` (default, restores the state it had when you last used it), `unmuted` or `muted`. Push to talk always starts muted. `lastMuted` is written by Tacita to remember that state; leave it alone.
* `playSound`: play the mute/unmute tone. Also toggled in the settings dialog.
* `soundStyle`: `chime`, `pop`, `pulse`, `glass`, `marimba`, `sonar`, `walkie`, `thump`, `tone`, `click`, or `custom`. Unknown values (including the retired `chirp` and `blip`) fall back to `chime`.
* `customMuteSound` / `customUnmuteSound`: full paths to `.wav` files (used when `soundStyle` is `custom`).
* `showOverlay`: show the short on-screen notice on state changes. Default `false`.
* `startWithWindows`: autostart entry in user Run key.

The log is written to `%APPDATA%\Tacita\tacita.log` and rotates at 512 KB. It records every state change, every failed write and every device switch.

## Build

Prerequisites: .NET 8 SDK.

### Windows

```powershell
dotnet build Tacita.sln -c Release
dotnet test Tacita.sln -c Release
dotnet publish src/Tacita.App/Tacita.App.csproj -c Release -r win-x64 `
  --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish
```

### Linux (cross-compile, `EnableWindowsTargeting` is already set in the project file)

```bash
dotnet publish src/Tacita.App/Tacita.App.csproj -c Release -r win-x64 \
  --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish
```

### Framework-dependent build (much smaller, needs .NET 8 on target)

```bash
dotnet publish src/Tacita.App/Tacita.App.csproj -c Release -r win-x64 \
  --self-contained false -p:PublishSingleFile=true -o publish
```

### All distributions at once (Linux + NSIS + wine)

```bash
./build-release.sh
```

Outputs in `dist/`: the five files from the table above plus `RELEASE_NOTES.md` (the same table with measured sizes, ready to paste into a GitHub release).

The build script requires `makensis` (NSIS) for installers. On Linux with Wine:
```bash
sudo apt-get install nsis wine
```

## Tests

The state machine and the hotkey parser are platform independent and covered by xUnit tests (78 tests). They run on Linux and Windows:

```bash
dotnet test Tacita.sln -c Release
```

Covered cases include: adopting the device state on start, toggling, external unmute reverted, external mute never fought, enforcement throttling, write and read failures, missing device, device switch while muted, unmute on dispose, throwing event handlers, push to talk (open while held, restore on release, manual override, repeated presses), and hotkey parsing (modifiers, numpad names, standalone-key rules, round trips).

## Project layout

| Path | Contents |
| --- | --- |
| `src/Tacita.Core` | State machine, device abstraction, hotkey parser. No Windows dependency. |
| `src/Tacita.App` | Tray app, Core Audio backend (NAudio), hotkey window, settings, sounds, IPC. |
| `tests/Tacita.Core.Tests` | xUnit tests for the core. |
| `assets` | `tacita.ico` (256 px PNG), alternative candidates, `preview.html`. |
| `tools/make_icons.py` | Regenerates all icon assets. Standard library only, no dependencies. |
| `installer/tacita.nsi` | NSIS installer script (builds both FD and SC variants). |
| `build-release.sh` | Builds all 5 distribution artifacts. |

### Icons

`assets/tacita.ico` is embedded into the exe (Explorer, taskbar, settings dialog); the tray icons are drawn at runtime in the same style. Open `assets/preview.html` to compare the candidates at 16 to 256 px on light and dark backgrounds. To use another candidate:

```bash
python3 tools/make_icons.py b   # a, b or c
```

The script renders the mark itself with signed distance functions and a box downscale, so the artwork is reproducible and no image editor or icon pack is involved.

### Architecture notes

`MuteCoordinator` serialises all device access behind one lock and raises events outside it. COM callbacks are marshalled to the UI thread, so a notification from an audio thread can never interleave with a toggle.

`HotkeyWindow` uses `RegisterHotKey` (message-only window, `HWND_MESSAGE`). Only the bound key is polled for release detection in push-to-talk mode — no global keyboard hook, nothing for anti-cheat to flag.

`EndpointAudio` wraps NAudio `MMDeviceEnumerator` and `AudioEndpointVolume`. Device changes via `IMMNotificationClient` trigger a re-selection of the preferred device.

`FeedbackTone` synthesises sounds at runtime (no audio files) or plays custom `.wav` files via `NAudio.Wave.WaveOutEvent`.

## Limitations

* Mute happens at the endpoint, so it mutes every app that uses that microphone. That is what users expect from a "mic mute", but it cannot mute only Discord.
* Only the default capture device is controlled (communications role first, multimedia as fallback). A second microphone on a different endpoint is not touched.
* Windows only. The core would port to PipeWire, the backend would have to be rewritten.
* Windows ignores `RegisterHotKey` while an elevated (administrator) window is focused. That is an OS security boundary; run Tacita elevated too if you need the hotkey there.
* Push-to-talk release is detected by polling the one bound key, so a release can be up to 25 ms late. It is not a per-keyboard-driver path.
* No deafen mode (mute plus headphones off) or per-app profiles yet.

## License

Apache-2.0, see [LICENSE](LICENSE) and [NOTICE](NOTICE). Third-party components (NAudio, .NET) are listed in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md). The same links are in the app under **About Tacita...** in the tray menu.

Contributing: [CONTRIBUTING.md](CONTRIBUTING.md) · Security reports: [SECURITY.md](SECURITY.md) · [Code of conduct](CODE_OF_CONDUCT.md)

Project: <https://github.com/JamDevLab/tacita> · Issues: <https://github.com/JamDevLab/tacita/issues>

## Note on AI

Parts of this project were written with the help of an AI assistant. All code is reviewed, built and tested before it is committed.