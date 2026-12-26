<div align="center">

<img src="assets/tacita-256.png" alt="Tacita icon" width="96" height="96">

# Tacita

### System-wide microphone mute for Windows that tells you the truth.

**English** · [Deutsch](README.de.md)

[![CI](https://github.com/JamDevLab/tacita/actions/workflows/ci.yml/badge.svg)](https://github.com/JamDevLab/tacita/actions/workflows/ci.yml)
[![License: Apache-2.0](https://img.shields.io/badge/license-Apache--2.0-blue.svg)](LICENSE)
[![Release](https://img.shields.io/github/v/release/JamDevLab/tacita)](https://github.com/JamDevLab/tacita/releases/latest)

</div>

*Tacita* is Latin for "silent" and the name of the Roman goddess of silence. One hotkey mutes or opens the default microphone at the Windows audio endpoint, so every app sees the same state: Discord, Teams, Zoom, OBS, browsers, games. It sits in the tray and shows what the device itself reports.

## Features

* Every icon and menu label comes from reading the device. Each write is read back, and a failed write goes into the log instead of showing as success.
* Windows reports changes from other apps, the mixer, device switches and hot-plug right away, so Tacita does not poll.
* Any number of global hotkeys, including single keys such as `F13` or the numpad. They use `RegisterHotKey`, with no keyboard hook for anti-cheat to flag.
* Toggle mode flips the microphone on each press. Push to talk keeps it muted and opens it only while you hold the key.
* A click on the tray icon toggles, a double click opens the settings.
* The microphone can start unmuted, muted or as you left it.
* Enforce mute re-mutes the microphone when another app unmutes it. It is throttled and never fights a deliberate mute.
* Six built-in sounds with a volume slider, or your own `.wav` files. Mute falls, unmute rises.
* An optional on-screen notice after each change, which can also stay up while you are muted. Both are off by default.
* Light and dark mode for the settings and the tray menu.
* You can pick the microphone. Tacita unmutes it on exit, so you are never left silently muted.

Limits: it mutes at the device, so every app is muted at once and Discord alone is not possible. Windows ignores hotkeys while an administrator window has focus. Windows only. See [Development](docs/DEVELOPMENT.md#limitations).

## Privacy

Tacita has no telemetry and needs no account. Settings and a log (device name, state changes, errors) are stored in `%APPDATA%\Tacita` on your PC and never sent anywhere. The project link in the settings footer opens your browser only when you click it.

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
| `Tacita.exe --mute`, `--unmute`, `--toggle`, `--status` | Command the running instance from a script, a shortcut or a Stream Deck; see [Configuration](docs/CONFIGURATION.md#remote-control) |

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

This project was developed with the help of AI tools (Claude by Anthropic). The maintainer set the requirements, made the design decisions and reviewed and tested the results. The core logic is covered by automated tests (`dotnet test`), but the Windows interface has not been independently audited.

## License

Apache-2.0, see [LICENSE](LICENSE) and [NOTICE](NOTICE). Third-party components (NAudio, .NET) are listed in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md); the app shows version, copyright and licence in the settings footer. The software is provided "as is", without warranty.
