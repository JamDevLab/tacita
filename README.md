# Tacita

System-wide microphone mute for Windows 10/11 that tells you the truth.

*Tacita* is Latin for "silent" and the name of the Roman goddess of silence. One hotkey
mutes or opens the default microphone at the Windows audio endpoint, so every app sees
the same state: Discord, Teams, Zoom, OBS, browsers, games.

## Why another mic mute tool?

The existing tools fall into three traps:

* **Polling instead of events.** MicMute (itsnateai) re-checks every 15 seconds and its own
  README admits that "apps that actively manage mute mid-call will win in the moment".
  That is a 15 second window where you believe you are muted and are not.
* **Optimistic state.** Some tools show the state they asked for, not the state the device
  reports. Change the mic in the Windows mixer and the tray icon starts lying.
* **Loose device handling.** Config files next to the exe, required icon files, or a COM
  object that is never released when the device disappears.

Tacita is built around three rules:

1. **The device is the only truth.** Every icon change and every menu label is based on a
   read from the endpoint, never on a cached flag.
2. **React, do not poll.** `IAudioEndpointVolumeCallback` reports external mute changes
   immediately, `IMMNotificationClient` reports device switches and hot-plug.
3. **Verify writes.** After every write the state is read back. If the write did not stick,
   it is logged as an error instead of being displayed as success.

## Features

* Global hotkey, default `Ctrl+Alt+M`, plus left click on the tray icon.
* Settings dialog with live key capture: any modifier combination, or a single key for
  F1-F24, the numpad and media keys (for example `NumpadAdd`). The new hotkey is active
  immediately, no restart.
* Optional sound feedback: a falling tone for mute, a rising tone for unmute. Generated at
  runtime, no audio files.
* Direct mute and unmute from the tray menu, with the state read back from the device.
* Instantly reverts an external unmute while you want to be muted (optional, throttled).
  It never fights an app that mutes the microphone deliberately.
* Survives default-device switches: when the user picks another microphone, the current
  intent is applied to the new endpoint.
* Opens the microphone when Tacita exits, so you are never left silently muted without a
  visible process. Unhandled UI exceptions are logged and do not stop the tray.
* No low-level keyboard hook, only `RegisterHotKey`. Nothing for anti-cheat to flag.
* Single instance. Starting `Tacita.exe` again toggles the running instance, so the exe
  works as a shortcut for mute.
* No binary assets: tray icons are drawn at runtime.
* Settings and log live in `%APPDATA%\Tacita`, not next to the exe.

## Install

1. Copy `Tacita.exe` anywhere you like.
2. Start it. A green/red microphone appears in the notification area.
3. Optional: right click the tray icon and enable **Start with Windows**.

The self-contained build needs no .NET runtime. A framework-dependent build (about 300 KB)
requires the [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/8.0).

## Usage

| Action | Result |
| --- | --- |
| `Ctrl+Alt+M` | Toggle mute (configurable) |
| Left click tray icon | Toggle mute |
| Right click tray icon | Menu: status, toggle, settings, enforce mute, autostart, log, exit |
| Start `Tacita.exe` again | Toggle mute in the running instance |

Open **Settings...** in the tray menu, click the hotkey box and press the new combination.
Single keys are accepted for keys that cannot type text: F1-F24, the numpad, `Pause`,
`ScrollLock` and the media/volume keys. A lone letter or digit is rejected on purpose,
because registering it would swallow that key in every application.

The tooltip shows the real state and the device name. When the state cannot be read,
the icon turns grey and the log says why.

## Configuration

Settings are stored in `%APPDATA%\Tacita\settings.json`:

```json
{
  "hotkey": "NumpadAdd",
  "enforceMute": true,
  "playSound": true
}
```

* `hotkey`: modifiers (`Ctrl`, `Alt`, `Shift`, `Win`) plus a key (`A`-`Z`, `0`-`9`,
  `F1`-`F24`, `Space`, `Tab`, `Insert`, `Home`, `End`, `PageUp`, `PageDown`, `Pause`,
  `ScrollLock`, ...), or a safe single key (`F1`-`F24`, `Numpad0`-`Numpad9`,
  `NumpadAdd`, `NumpadSubtract`, `NumpadMultiply`, `NumpadDivide`, `NumpadDecimal`,
  `Pause`, `ScrollLock`, `VolumeMute`, `VolumeUp`, `VolumeDown`, `MediaPlayPause`, ...).
  The settings dialog writes this value, so editing the file by hand is optional.
* `enforceMute`: re-apply mute when another app unmutes the microphone. The tray menu
  toggles the same value at runtime.
* `playSound`: play the mute/unmute tone. Also toggled in the settings dialog.

The log is written to `%APPDATA%\Tacita\tacita.log` and rotates at 512 KB. It records every
state change, every failed write and every device switch.

## Build

Windows:

```powershell
dotnet build Tacita.sln -c Release
dotnet test Tacita.sln -c Release
dotnet publish src/Tacita.App/Tacita.App.csproj -c Release -r win-x64 `
  --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish
```

Linux (cross-compile, `EnableWindowsTargeting` is already set in the project file):

```bash
dotnet publish src/Tacita.App/Tacita.App.csproj -c Release -r win-x64 \
  --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish
```

Framework-dependent build, much smaller:

```bash
dotnet publish src/Tacita.App/Tacita.App.csproj -c Release -r win-x64 \
  --self-contained false -p:PublishSingleFile=true -o publish
```

## Tests

The state machine and the hotkey parser are platform independent and covered by xUnit
tests (60 tests). They run on Linux and Windows:

```bash
dotnet test Tacita.sln -c Release
```

Covered cases include: adopting the device state on start, toggling, external unmute
reverted, external mute never fought, enforcement throttling, write and read failures,
missing device, device switch while muted, unmute on dispose, throwing event handlers,
and hotkey parsing (modifiers, numpad names, standalone-key rules, round trips).

## Project layout

| Path | Contents |
| --- | --- |
| `src/Tacita.Core` | State machine, device abstraction, hotkey parser. No Windows dependency. |
| `src/Tacita.App` | Tray app, Core Audio backend (NAudio), hotkey window, settings, IPC. |
| `tests/Tacita.Core.Tests` | xUnit tests for the core. |

`MuteCoordinator` serialises all device access behind one lock and raises events outside
it. COM callbacks are marshalled to the UI thread, so a notification from an audio thread
can never interleave with a toggle.

## Limitations

* Mute happens at the endpoint, so it mutes every app that uses that microphone. That is
  what users expect from a "mic mute", but it cannot mute only Discord.
* Only the default capture device is controlled (communications role first, multimedia as
  fallback). A second microphone on a different endpoint is not touched.
* Windows only. The core would port to PipeWire, the backend would have to be rewritten.
* No push-to-talk, deafen mode or per-app profiles in v0.1.

## License

AGPL-3.0-or-later. See [LICENSE](LICENSE).

## Note on AI

Parts of this project were written with the help of an AI assistant. All code is reviewed,
built and tested before it is committed.
