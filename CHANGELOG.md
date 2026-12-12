# Changelog

All notable changes to this project will be documented in this format.

## [Unreleased]

### Added
- **New sound styles** — chime (new default), pop, pulse; mute always falls, unmute always rises. Synthesised in `Tacita.Core.ToneSynth` (unit tested)
- **Preview buttons** for both the mute and the unmute sound, also for custom files
- **Dark mode** — the settings dialog follows the Windows app theme
- **Release notes with a download table** — `build-release.sh` writes `dist/RELEASE_NOTES.md`

- **Five more sounds** — glass, marimba, sonar, walkie, thump
- **On-screen notice** (opt-in) when the microphone state changes
- **Double click on the tray icon** opens the settings
- **About dialog** with version, repository, licence and third-party credits; `NOTICE` and `THIRD-PARTY-NOTICES.md`
- **Dark tray menu** that follows the Windows app theme
- **Release workflow** (`release.yml`), `SHA256SUMS.txt`, Dependabot for Actions and NuGet; CI runs on Windows and Linux

- **Start state option** — start unmuted, muted or as last time (`startupState`); push to talk still starts muted
- **Community files** — `CONTRIBUTING.md`, `SECURITY.md`, `CODE_OF_CONDUCT.md`, issue forms and pull request template

### Fixed
- **Left click on the tray icon did nothing** — `NotifyIcon.MouseUp` always reports `Clicks = 0`, so the check never matched; now uses `MouseClick`
- **Custom .wav sounds were never played** — the paths were saved but not passed to the player
- **Disabled buttons unreadable in dark mode** (for example *Remove* with nothing selected)

### Changed
- **Settings dialog redesigned** — cards, flat buttons, table layout instead of pixel positions; custom .wav rows only show for the custom style
- **New app icon** — large microphone with a mute slash; the icon generator wrote a black square before (colour bug fixed)
- Sound styles `chirp` and `blip` removed; saved settings fall back to `chime`

## [0.3.0] - 2026-12-08

### Added
- **Multiple hotkeys** — configure any number of hotkeys in Settings (add/remove), all trigger the same action
- **Microphone device selection** — dropdown in Settings lists all active capture devices; follows Windows default
- **Custom .wav sounds** — browse for mute/unmute sound files; falls back to built-in styles if missing
- **Push-to-talk toggle in tray menu** — immediate mode switch without opening Settings
- **Two installer variants**:
  - Framework-dependent (`-fd.exe`, ~458 KB) — needs .NET 8 Desktop Runtime
  - Self-contained (`-sc.exe`, ~62 MB) — bundles .NET 8
- **Framework-dependent single-file portable** (`single-fd.exe`, ~593 KB)
- **NSIS installer checks for .NET 8** — shows clickable download link if missing
- **Custom application icon** — generated from SDF, embedded in all executables

### Changed
- **License** — changed from AGPL-3.0 to Apache-2.0
- **Settings format** — `hotkey` string replaced by `hotkeys` array
- **Settings dialog** — increased height to 580px, fixed layout overlap
- **Hotkey capture** — stores captured key internally, fixes "Add" button losing input on focus leave
- **Build script** — produces 5 artifacts in single run (`build-release.sh`)

### Fixed
- Hotkey "Add" button now works (was reading placeholder text after focus leave)
- Remove button now works with single hotkey (validation on OK instead)
- Numpad `/` (`NumpadDivide`) accepted as standalone hotkey
- Ctrl+Alt+M and other combinations can be removed
- Installer size dramatically reduced for framework-dependent variant

## [0.2.0] - 2024-xx-xx

### Added
- Push-to-talk mode (hold key to open mic)
- Optional sound feedback (tone, chirp, blip, click)
- Enforce mute (re-applies mute when another app unmutes)
- Device switch survival (reapplies intent to new default device)
- Single instance IPC (second exe toggles first)
- Settings persisted to `%APPDATA%\Tacita\settings.json`
- Log rotation (512 KB) at `%APPDATA%\Tacita\tacita.log`

### Changed
- Hotkey registration uses `RegisterHotKey` (no low-level hook)
- Tray icons drawn at runtime (no external icon files)
- Microphone opened on exit (never left silently muted)

## [0.1.0] - 2024-xx-xx

### Added
- Initial release
- Global hotkey toggle (default Ctrl+Alt+M)
- Tray icon with real device state (mint/red/grey)
- Left-click tray toggles, right-click opens menu
- Basic settings dialog
- xUnit test suite (66 tests)

---

## Versioning

This project uses [Semantic Versioning](https://semver.org/).

- `MAJOR` for breaking changes to settings format or public APIs
- `MINOR` for new features, backward-compatible
- `PATCH` for bug fixes

## Release process

1. Update version in `src/Tacita.App/Tacita.App.csproj` and `installer/tacita.nsi`
2. Run `./build-release.sh` (Linux with Wine + NSIS)
3. Verify all 5 artifacts in `dist/`
4. Create GitHub release with all artifacts attached