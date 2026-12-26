# Manual test checklist (Windows)

The audio backend cannot run on Linux, so these checks have to happen on a Windows machine.

## Setup

1. Install via one of the installers, or copy `Tacita.exe` to a folder.
2. Start it. The process must not show a window, only a tray icon.

## Checks

| # | Action | Expected |
| --- | --- | --- |
| 1 | Look at the tray icon | Matches the current microphone state in Windows Settings > Sound |
| 2 | Press `Ctrl+Alt+M` | Icon turns red, Windows Sound shows the microphone muted |
| 3 | Press `Ctrl+Alt+M` again | Icon turns mint, microphone open |
| 4 | Left click the tray icon | Toggles immediately |
| 5 | Mute in Windows Sound Settings (outside Tacita) | Tray icon turns red within a fraction of a second |
| 6 | Mute with Tacita, then unmute in Windows Sound Settings | Icon turns red again instantly (enforce mute on) |
| 7 | Turn off *Enforce mute*, repeat 6 | Icon stays mint and shows the truth, no fighting |
| 8 | Plug in a headset, select it as default input | Tooltip shows the new device, mute state is preserved |
| 9 | Exit via the tray menu while muted | Microphone is open afterwards |
| 10 | Start `Tacita.exe` a second time | No second tray icon appears; the first instance toggles |
| 11 | Start a second instance in the background (shortcut) | Same as 10 |
| 12 | Enable *Start with Windows*, reboot | Tacita starts automatically |
| 13 | Occupy `Ctrl+Alt+M` in another app, then start Tacita | Balloon tip explains the conflict, tray toggling still works |
| 14 | Open `%APPDATA%\Tacita\tacita.log` | Start, hotkey, device and mute events are listed with timestamps |
| 15 | Settings > click the hotkey box, press `NumpadAdd` | Field shows `NumpadAdd`, no restart needed, key works immediately |
| 16 | Settings > click the hotkey box, press numpad `/` (divide) | Field shows `NumpadDivide`, no restart needed, key works immediately |
| 17 | Try to capture a lone `A` in the settings box | Rejected with an explanation, old hotkey stays |
| 18 | Settings > add a second hotkey (e.g., `F13`) | Both hotkeys appear in list, both toggle the microphone |
| 19 | Settings > remove the first hotkey | Second hotkey remains, still works |
| 20 | Settings > remove all hotkeys, click Save | Dialog refuses to close, shows "At least one hotkey is required" |
| 21 | Settings > enable sound, mute and unmute | Falling tone on mute, rising tone on unmute |
| 22 | Settings > choose a hotkey that another app owns | Warning appears with Windows error code, the previous hotkey stays active |
| 23 | Look at `Tacita.exe` in Explorer, and at the title bar of the settings dialog | Own Tacita icon, not the generic .NET icon |
| 24 | Settings > Sound: select each style and press **Preview** | Four distinct sounds, all audible |
| 25 | Settings > Mode: *Push to talk*, Save | Microphone mutes immediately, no restart needed |
| 26 | Hold the push-to-talk key | Microphone opens, icon turns mint, rising sound |
| 27 | Release the key | Microphone mutes again, icon turns red, falling sound |
| 28 | Hold the key for 30 seconds, then release | Still mutes; no stuck-open microphone |
| 29 | In push to talk, left click the tray icon | Manual toggle wins; the next hold/release still works |
| 30 | Switch back to toggle mode | One press toggles again |
| 31 | Settings > Microphone dropdown: select a specific device | That device is controlled; tooltip shows its name |
| 32 | Change default input device in Windows Settings | Tacita follows and reapplies mute state to the new device; after the next unmute the previous device is open too |
| 32b | Unplug the chosen microphone, open the settings, change the volume, Save, plug it in again | The dropdown showed "(Chosen microphone, not connected)"; the microphone is used again |
| 33 | Settings > Sound Style: *Custom files...*, browse mute/unmute `.wav` | Custom sounds play on mute/unmute; built-in styles ignored |
| 34 | Settings > Sound Style: *Custom files...*, leave one file empty | Falls back to built-in for the missing sound |
| 35 | Tray menu > "Push to talk" checkbox | Toggles mode immediately, hotkey behavior switches |
| 36 | Tray menu > "Enforce mute" checkbox | Toggles enforcement immediately |
| 36b | Tray menu > "On-screen notice" checkbox | Toggles the notice at once; the settings checkbox agrees after reopening |
| 36c | Open the settings, then the tray menu | "Enforce mute", "On-screen notice", "Push to talk" and "Start with Windows" are greyed out until the window is closed |
| 37 | Tray menu > "Start with Windows" checkbox | Creates/removes Run key entry |
| 38 | Open log from tray menu | Opens `%APPDATA%\Tacita\tacita.log` in default editor |

## Failure cases

| # | Action | Expected |
| --- | --- | --- |
| 39 | Disable the microphone in Windows Settings | Tray turns grey, log explains the read failure, no crash |
| 40 | Disable and re-enable the device | Tacita reconnects without a restart |
| 41 | Close Tacita while the log folder is read-only | No crash; the app keeps running |
| 42 | Hold and release push to talk while the device is unplugged | No crash, grey icon, log entry |
| 43 | Register a hotkey that another app owns, try to add it in Settings | Error shown with Windows error code, previous hotkeys stay |
| 43b | Save two hotkeys, exit, let another app take the first one, start Tacita | Balloon names the taken key; the second hotkey works |
| 43c | Push to talk: hold the key, save another hotkey with the mouse, release | The microphone mutes when you press Save |
| 43d | Let another app take the only hotkey, start Tacita | The tray menu shows "(unavailable)" next to *Toggle mute* |
| 43e | Mute in Tacita with *Enforce mute* off, open the microphone in Windows, plug in headphones | The microphone stays open |
| 43f | Restart the service "Windows Audio", then press the hotkey once | The first press mutes |
| 44 | Run `Tacita.exe --mute`, `--unmute`, `--toggle` 20 times in a row | Microphone follows; Task Manager shows a single Tacita process |
| 45 | `start /wait Tacita.exe --status` in a console, then `echo %errorlevel%` | `0` when open, `1` when muted; `2` after exiting Tacita (and no tray icon appears) |
| 46 | Settings > Remote control > Configure..., enable, Save, answer Yes to the restart | Tacita restarts, log says "Remote control listening", the microphone state is as before and a muted microphone never opens in between |
| 47 | `curl` with the token: `GET /state`, `POST /mute`, `POST /unmute` | State and mute work; unmute answers 403 until *Allow remote unmute* is on and Tacita restarted |
| 48 | `curl` with a wrong token, six times; then six times without a token | 401, then 429 for a minute; without a token always 401 once the minute is over |
| 49 | Enable *Reachable from other devices*, restart, call from a second device | Windows firewall prompt; the call works with the token; with the option off it does not connect |
| 50 | Occupy the port with another program, start Tacita | Balloon "Remote control not started", Tacita keeps running |

## Settings dialog and sounds (visual checks, Windows only)

Run these once in light mode and once in dark mode (Windows Settings > Personalization > Colors > app mode).

1. Open Settings from the tray menu. All three cards are fully visible, nothing is cut off or overlaps, the title bar matches the theme.
2. Set the DPI scale to 150 % and open Settings again: text and buttons are not clipped.
3. Style = *Pulse*, click **Play mute**: three notes falling. **Play unmute**: three notes rising. Repeat for the other styles, then drag **Volume** to 0 (silent), 50 and 100 and play again.
4. Style = *Custom files...*: the two file rows appear (and the dialog grows). Any other style hides them.
5. Untick *Play a sound*: style and both play buttons are disabled.
6. Left click the tray icon: the microphone toggles once.
7. Double click the tray icon: the settings open and the microphone ends in the state it had before (the undo is silent: no second sound, no overlay).
8. Dark mode: the *Remove* button with nothing selected is readable (dimmed, not invisible); the tray menu is dark and its check marks are mint.
9. Tick *Show a short on-screen notice*, press Save, mute and unmute: a pill appears for about a second and fades. Clicking through it works; it does not steal focus from a running app. Toggle ten times quickly (hotkey): no flicker or leftover pill. Change *Notice position* to each entry: the pill appears there. *Place...*: drag the pill, double-click: the position switches to *Custom* and the notice appears there after Save; Esc leaves everything as it was.
10. *On start* = *Muted*: exit, start Tacita again: the microphone is muted. *Unmuted* with a muted device: it opens. *Same as last time*: mute, exit, start: still muted; unmute, exit, start: open. In push to talk it always starts muted.
11. On a PC without the .NET 8 Desktop Runtime: `Tacita-Setup-*-fd.exe` shows the runtime page; with the box ticked it downloads and installs it (one permission prompt), then Tacita starts. Unticked or offline: a warning at the end, install still completes. On a PC with the runtime the page is skipped. `Tacita-*-single-fd.exe` without runtime: Windows shows its own ".NET is required" dialog.
12. Settings footer: one line `Tacita <version> · © 2026 JamDevLab · Apache-2.0`; clicking *Tacita* opens the repository. *Save* shows "Saved" for a moment and the dialog stays open; the change applies at once. *Close* / Esc leaves. Minimise the window: it sits in the taskbar and comes back.

13. Turn on Narrator and tab through the settings and the remote control dialog: every dropdown, slider, field and button is announced with its name and value, Tab stops once per control, and the focus is visible.
14. With Tacita running and muted, run the newer setup: it asks, closes Tacita, installs without a file error, and the microphone stays muted; *Run Tacita* on the last page starts it. Repeat with the uninstaller: the microphone is open afterwards and no Tacita process is left. Cancel in the question leaves everything as it was.
15. Tick the notice and *Keep the notice on screen while muted*: mute: the notice stays, clicks go through it. Unmute: "Microphone on" shows briefly and disappears. Start Tacita muted: the notice is there. Untick either box or the tray entry: it disappears at once.

## What to report

If a check fails, attach the log file (`%APPDATA%\Tacita\tacita.log`) and state which step failed. The log is the fastest way to see whether the write failed, the read failed, or the device was replaced.

## For AI agents: regression test focus

When modifying code, prioritize testing:

1. **Hotkey registration** — `HotkeyWindow.TryRegister` returns detailed error on failure; multiple hotkeys all fire the same action.
2. **Mode switching** — toggle ↔ push-to-talk changes `HotkeyWindow.TrackRelease` and `MuteCoordinator` state immediately.
3. **Device selection** — `EndpointAudio.SetPreferredDevice` with empty string = system default; device ID persisted in settings.
4. **Enforce mute** — throttled re-application; never fights a deliberate app mute (check `MuteCoordinatorOptions.EnforceMute`).
5. **Sound feedback** — only on real state change (`MuteCoordinator.Changed` + `TrackRelease`); never at startup or on volume change.
6. **Single instance IPC** — second `Tacita.exe` process sends its command (toggle, mute, unmute, status) to the first instance via named pipe and exits; `RemoteApi` (Core) holds every rule of the optional HTTP remote control.
7. **Cleanup on exit** — microphone opened, hotkeys unregistered, COM objects released, log flushed.