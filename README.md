<div align="center">

<img src="assets/tacita-256.png" alt="Tacita icon" width="96" height="96">

# Tacita

### System-wide microphone mute for Windows that tells you the truth.

**English** · [Deutsch](README.de.md)

[![CI](https://github.com/JamDevLab/tacita/actions/workflows/ci.yml/badge.svg)](https://github.com/JamDevLab/tacita/actions/workflows/ci.yml)
[![License: Apache-2.0](https://img.shields.io/badge/license-Apache--2.0-blue.svg)](LICENSE)
[![Release](https://img.shields.io/github/v/release/JamDevLab/tacita)](https://github.com/JamDevLab/tacita/releases/latest)

</div>

*Tacita* is Latin for "silent" and the name of the Roman goddess of silence. One hotkey mutes or opens the default microphone at the Windows audio endpoint, so every app sees the same state: Discord, Teams, Zoom, OBS, browsers, games. It lives in the tray and always shows what the device really does, not what it was last told.

## Features

* **Real state, not a guess.** Every icon and menu label comes from a read of the device. Writes are read back, and a failed write is logged instead of shown as success.
* **Events, not polling.** Changes from other apps, the Windows mixer, device switches and hot-plug are reported by Windows immediately.
* **Several global hotkeys**, including single keys such as `F13` or the numpad. Plain `RegisterHotKey`, no keyboard hook, nothing for anti-cheat to flag.
* **Toggle or push to talk.** Push to talk mutes while idle and opens only while the key is held.
* **Tray click toggles**, double click opens the settings.
* **Start state:** start unmuted, muted or as you left it.
* **Enforce mute:** optionally re-mutes when another app unmutes the microphone (throttled, never fights a deliberate mute).
* **Six built-in sounds** with a volume slider, or your own `.wav` files. Mute falls, unmute rises.
* **Optional on-screen notice** after each change, off by default.
* **Light and dark mode** for the settings and the tray menu.
* **Microphone choice**, and Tacita opens the microphone when it exits, so you are never left silently muted.

Limits you should know: it mutes at the device, so it mutes every app at once (it cannot mute only Discord); Windows ignores hotkeys while an administrator window has focus; Windows only. See [Development](docs/DEVELOPMENT.md#limitations).

## Privacy

Tacita makes no network connections, has no telemetry and needs no account. Settings and a log (device name, state changes, errors) are stored in `%APPDATA%\Tacita` on your PC and never sent anywhere. The project link in the settings footer opens your browser only when you click it.

## Quick start

Not sure? Take **Tacita-Setup-<version>-sc.exe** from the [latest release](https://github.com/JamDevLab/tacita/releases/latest). It installs everything it needs and works on any Windows 10/11 PC.

| File | Size | Type | Needs .NET 8 Desktop Runtime? | Pick it if |
|------|------|------|-------------------------------|------------|
| `Tacita-Setup-<version>-sc.exe` | 61 MB | Installer | No | You want it to just work (**recommended**) |
| `Tacita-Setup-<version>-fd.exe` | 494 KB | Small installer | Yes, the installer offers to download and install it | You already have .NET 8 or want the smallest download |
| `Tacita-<version>-single-sc.exe` | 63 MB | Single file, no install | No | You want one portable file, for example on a USB stick |
| `Tacita-<version>-single-fd.exe` | 826 KB | Single file, no install | Yes | Portable and small, and .NET 8 is installed |
| `Tacita-<version>-portable-win-x64.zip` | 293 KB | Zip, extract and run | Yes | You prefer a folder over a single file |

**fd** = framework-dependent (small, needs the .NET 8 Desktop Runtime). **sc** = self-contained (bigger, brings its own runtime). The single `-fd` file and the zip cannot install anything themselves: without the runtime, Windows shows the standard ".NET is required" message with a download link. Take an `sc` file if you want to avoid that. All files contain the same program.

**Verify your download:** compare its SHA-256 with `SHA256SUMS.txt`: `sha256sum -c SHA256SUMS.txt` (Linux/macOS) or `Get-FileHash <file>` (PowerShell). The program is not code-signed, so Windows SmartScreen may warn on first start: choose "More info", then "Run anyway".

Then press `Ctrl+Alt+M` (default) or click the tray icon. Details in [Configuration](docs/CONFIGURATION.md).

| Action | Result |
| --- | --- |
| `Ctrl+Alt+M` (default hotkey) | Toggle mute |
| Left click on the tray icon | Toggle mute |
| Double click on the tray icon | Open the settings |
| Right click on the tray icon | Menu: status, toggle, settings, enforce mute, push to talk, autostart, log, exit |
| Start `Tacita.exe` again | Toggle mute in the running instance |

## Documentation

* [Configuration](docs/CONFIGURATION.md): hotkeys, push to talk, sounds, start state, `settings.json`
* [Development](docs/DEVELOPMENT.md): build, tests, structure, architecture, releasing, limitations
* [Manual test plan](TESTING.md) and [changelog](CHANGELOG.md)

## Development

You need the .NET 8 SDK. The platform-independent core and its tests build and run on Linux and Windows:

```bash
dotnet build Tacita.sln -c Release
dotnet test Tacita.sln -c Release
```

All five download files at once (Linux with `nsis` and `zip`): `./build-release.sh`. More in [docs/DEVELOPMENT.md](docs/DEVELOPMENT.md).

## Contributing

Issues and pull requests are welcome, see [CONTRIBUTING.md](CONTRIBUTING.md). Report security problems privately, see [SECURITY.md](SECURITY.md).

## AI assistance

Parts of this project were written with the help of an AI assistant. All code is reviewed, built and tested before it is committed.

## License

Apache-2.0, see [LICENSE](LICENSE) and [NOTICE](NOTICE). Third-party components (NAudio, .NET) are listed in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md); the app shows version, copyright and licence in the settings footer. The software is provided "as is", without warranty.
