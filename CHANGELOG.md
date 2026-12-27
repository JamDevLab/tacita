# Changelog

**English** · [Deutsch](CHANGELOG.de.md)

All notable changes are documented here. The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), versions follow [Semantic Versioning](https://semver.org/).

## [Unreleased]

## [1.2.6] - 2026-12-27

### Fixed
- Settings: "Start with Windows" and "Remote control" were drawn into the same row, which mixed up the layout (since 1.2.5).

## [1.2.5] - 2026-12-26

### Added
- Option to keep the on-screen notice up while the microphone is muted. It is off by default and needs the notice to be turned on.

### Fixed
- The setup and uninstall pages say "Tacita" where they said "Name", for example "Run Tacita" on the last page.

## [1.2.4] - 2026-12-26

### Fixed
- Updating or uninstalling works while Tacita is running. Setup says so, closes it and continues, and the last page offers to start it again. An update leaves the microphone muted or open as it was; uninstalling opens it.

## [1.2.3] - 2026-12-26

### Fixed
- `Tacita.exe --status` returns the real state. It always ended with exit code 2 ("not running"), and the other commands did too, although they worked.
- Plugging in headphones or another device no longer mutes a microphone that you opened in Windows or in a call app.
- Push to talk: the microphone mutes when you save a new hotkey while holding the old one, a newly connected microphone opens while you hold the key, and nothing opens briefly at start.
- The restart after a remote control change keeps a muted microphone muted. It used to open for a moment.
- The first press works again after the Windows audio service was restarted.
- `--mute` and remote mute check the device first, so they also work when Tacita missed a change.
- Web pages can no longer lock the remote control by sending requests without a token.
- A `settings.json` that was locked at start, for example by a virus scanner, is not overwritten with default settings.
- The tray menu shows "(unavailable)" when no hotkey could be registered, and "(hold)" only in push to talk.
- The settings refuse a hotkey that is already in the list and keys Tacita does not support, and they say why.
- *Start with Windows* is shown as off when the entry points to another folder, for example after you moved the portable file.
- Opening the settings again brings the open window to the front.
- Screen readers get names and values for the dropdowns, the volume slider and the text fields. Tab no longer stops twice on a field, the arrow keys up and down move the slider, and the green in light mode is darker and easier to read.
- More German texts: hotkey errors, the notice placement and the .NET page of the small installer.
- The uninstall entry quotes its path, so Windows cannot start a wrong program when the user folder contains a space.
- The zip and the installers include the third-party licence notices.

## [1.2.2] - 2026-12-25

### Fixed
- A microphone chosen in the settings is used right away, not only after a restart.
- The microphone is opened again when you sign out or shut down Windows, as on a normal exit.
- After switching to another microphone while muted, the old one is opened again with the next unmute or on exit. It used to stay muted in Windows.
- The status shows "unknown" when no microphone is left.
- *Enforce mute* no longer misses an unmute that follows directly after another one.
- A remote toggle can no longer open the microphone when remote unmute is off.
- An unreadable `settings.json` is kept as `settings.json.broken`, and a crash while saving no longer damages the file.
- The uninstaller removes the autostart entry and no longer deletes other files when Tacita was installed into a shared folder.
- A chosen microphone that is unplugged stays selected when you save the settings.
- If another program already uses one of your hotkeys, the others still work after the start.
- Saving the settings no longer undoes a change made in the tray menu while the window was open. Those menu entries are greyed out until you close it.
- When two people are signed in to the same PC, commands such as `--toggle` reach the Tacita of the right person.

## [1.2.1] - 2026-12-12

### Changed
- Shorter sound style names (Pulse, Chime, Pop, Glass, Marimba, Walkie, Custom files...) so they fit the dropdown, also in German.

## [1.2.0] - 2026-12-12

### Added
- German user interface, including the tray menu. It follows the Windows display language; `language` in `settings.json` forces `en` or `de`.
- Tray menu entry *On-screen notice* to switch the notice on or off.
- Mouse wheel and keyboard control on the dropdowns and the volume slider.

### Changed
- Settings window redesigned: drop-downs, volume slider and text fields are drawn in the app theme (rounded, dark mode), all controls share one height, the layout is more compact and scrolls on small screens.
- The on-screen notice now defaults to the top left corner (still off by default). Existing settings keep their value.
- The remote control dialog follows the same design and works in dark mode.

## [1.1.0] - 2026-12-12

### Added
- Custom notice position: choose whether the left edge, the centre or the right edge of the notice sits at the placed point.
- Command line: `Tacita.exe --mute`, `--unmute`, `--toggle` and `--status` talk to the running instance and exit at once; `--status` reports through the exit code.
- Optional HTTP remote control for ESP32, Home Assistant and scripts (`GET /state`, `POST /mute`, `/unmute`, `/toggle`). Off by default and only started after a restart; token required, remote unmute is a separate opt-in, browser requests are refused, repeated wrong tokens lock it out.

## [1.0.0] - 2026-12-12

### Added
- More sounds (glass, marimba, walkie) next to chime, pop and pulse (new default, first in the list). Mute always falls, unmute always rises.
- Volume slider for the built-in sounds, and the built-in sounds are louder.
- Play buttons for both the mute and the unmute sound, also for custom files.
- Start state option: start unmuted, muted or as last time.
- On-screen notice (opt-in) when the microphone state changes; its position is selectable (centre, corners, top or bottom) or freely placed by dragging a stand-in pill (*Place...*).
- Double click on the tray icon opens the settings.
- One-line footer in the settings with the project link, version, copyright and licence.
- Dark mode for the settings dialog and the tray menu.
- Release workflow, `SHA256SUMS.txt`, release notes with a download table, Dependabot; CI runs on Windows and Linux.
- Contributing guide, security policy, issue forms, pull request template, `NOTICE`, `THIRD-PARTY-NOTICES.md`, German documentation.

### Changed
- The small installer (`-fd`) now detects the .NET 8 Desktop Runtime reliably and offers to download and install it (Microsoft-signed installer, one Windows permission prompt). Silent installs (`/S`) do it automatically. The old check never recognised an installed runtime.
- Settings dialog redesigned: cards, flat buttons, table layout that scales with DPI. The custom file pickers only show for the custom sound style.
- New app icon: a large microphone with a mute slash.
- Settings: *Save* applies the changes and keeps the dialog open, *Close* leaves it. The window can be minimised and shows in the taskbar.
- README shortened; configuration and development details moved to `docs/`.
- Sound styles `chirp`, `blip`, `sonar`, `thump`, `tone` and `click` were removed (too quiet); saved settings fall back to `pulse`.

### Fixed
- Left click on the tray icon did nothing: `NotifyIcon.MouseUp` always reports `Clicks = 0`. It now uses `MouseClick`.
- Custom `.wav` sounds were never played: the paths were saved but not passed to the player.
- The app icon was a black square (colour bug in the icon generator).
- Disabled buttons were unreadable in dark mode, for example *Remove* with nothing selected.

## [0.3.0] - 2026-12-08

### Added
- Multiple hotkeys, all triggering the same action.
- Microphone device selection; follows the Windows default.
- Custom `.wav` sounds for mute and unmute.
- Push-to-talk toggle in the tray menu.
- Two installers: small (framework-dependent) and self-contained, plus a framework-dependent single file. The installer checks for .NET 8 and shows a download link if it is missing.
- Application icon embedded in all executables.

### Changed
- License changed from AGPL-3.0 to Apache-2.0.
- Settings format: `hotkey` string replaced by a `hotkeys` array.
- `build-release.sh` produces all five files in one run.

### Fixed
- The hotkey *Add* button read the placeholder text after the box lost focus.
- *Remove* works with a single hotkey (validation moved to OK).
- Numpad `/` (`NumpadDivide`) is accepted as a single key.
- Installer size for the framework-dependent variant reduced.

## [0.2.0] - 2026-12-08

### Added
- Push-to-talk mode and optional sound feedback.
- Enforce mute (re-applies mute when another app unmutes).
- The mute intent survives default-device switches.
- Single instance: a second start toggles the first.
- Settings in `%APPDATA%\Tacita\settings.json`, log with rotation at 512 KB.

### Changed
- Hotkeys use `RegisterHotKey` (no low-level hook); tray icons are drawn at runtime.
- The microphone is opened on exit, so you are never left silently muted.

## [0.1.0] - 2026-12-08

### Added
- First version: global hotkey (default `Ctrl+Alt+M`), tray icon with the real device state (mint, red, grey), left click toggles, menu on right click, xUnit tests.

[Unreleased]: https://github.com/JamDevLab/tacita/compare/v1.2.6...HEAD
[1.2.6]: https://github.com/JamDevLab/tacita/compare/v1.2.5...v1.2.6
[1.2.5]: https://github.com/JamDevLab/tacita/compare/v1.2.4...v1.2.5
[1.2.4]: https://github.com/JamDevLab/tacita/compare/v1.2.3...v1.2.4
[1.2.3]: https://github.com/JamDevLab/tacita/compare/v1.2.2...v1.2.3
[1.2.2]: https://github.com/JamDevLab/tacita/compare/v1.2.1...v1.2.2
[1.2.1]: https://github.com/JamDevLab/tacita/compare/v1.2.0...v1.2.1
[1.2.0]: https://github.com/JamDevLab/tacita/compare/v1.1.0...v1.2.0
[1.1.0]: https://github.com/JamDevLab/tacita/compare/v1.0.0...v1.1.0
[1.0.0]: https://github.com/JamDevLab/tacita/releases/tag/v1.0.0
[0.3.0]: https://github.com/JamDevLab/tacita/commits/main
