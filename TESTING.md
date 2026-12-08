# Manual test checklist (Windows)

The audio backend cannot run on Linux, so these checks have to happen on a Windows machine.

## Setup

1. Publish or copy `Tacita.exe` to a folder.
2. Start it. The process must not show a window, only a tray icon.

## Checks

| # | Action | Expected |
| --- | --- | --- |
| 1 | Look at the tray icon | Matches the current microphone state in Windows Settings > Sound |
| 2 | Press `Ctrl+Alt+M` | Icon turns red, Windows Sound shows the microphone muted |
| 3 | Press `Ctrl+Alt+M` again | Icon turns mint, microphone open |
| 4 | Left click the tray icon | Toggles once (a double click must not toggle twice) |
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
| 16 | Try to capture a lone `A` in the settings box | Rejected with an explanation, old hotkey stays |
| 17 | Settings > enable sound, mute and unmute | Falling tone on mute, rising tone on unmute |
| 18 | Settings > choose a hotkey that another app owns | Warning appears, the previous hotkey stays active |
| 19 | Look at `Tacita.exe` in Explorer, and at the title bar of the settings dialog | Own Tacita icon, not the generic .NET icon |
| 20 | Settings > Sound: select each style and press **Preview** | Four distinct sounds, all audible |
| 21 | Settings > Mode: *Push to talk*, OK | Microphone mutes immediately, no restart needed |
| 22 | Hold the push-to-talk key | Microphone opens, icon turns mint, rising sound |
| 23 | Release the key | Microphone mutes again, icon turns red, falling sound |
| 24 | Hold the key for 30 seconds, then release | Still mutes; no stuck-open microphone |
| 25 | In push to talk, left click the tray icon | Manual toggle wins; the next hold/release still works |
| 26 | Switch back to toggle mode | One press toggles again |

## Failure cases

| # | Action | Expected |
| --- | --- | --- |
| 27 | Disable the microphone in Windows Settings | Tray turns grey, log explains the read failure, no crash |
| 28 | Disable and re-enable the device | Tacita reconnects without a restart |
| 29 | Close Tacita while the log folder is read-only | No crash; the app keeps running |
| 30 | Hold and release push to talk while the device is unplugged | No crash, grey icon, log entry |

## What to report

If a check fails, attach the log file and state which step failed. The log is the fastest way
to see whether the write failed, the read failed, or the device was replaced.
