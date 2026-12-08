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
| 3 | Press `Ctrl+Alt+M` again | Icon turns green, microphone open |
| 4 | Left click the tray icon | Toggles once (a double click must not toggle twice) |
| 5 | Mute in Windows Sound Settings (outside Tacita) | Tray icon turns red within a fraction of a second |
| 6 | Mute with Tacita, then unmute in Windows Sound Settings | Icon turns red again instantly (enforce mute on) |
| 7 | Turn off *Enforce mute*, repeat 6 | Icon stays green and shows the truth, no fighting |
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

## Failure cases

| # | Action | Expected |
| --- | --- | --- |
| 19 | Disable the microphone in Windows Settings | Tray turns grey, log explains the read failure, no crash |
| 20 | Disable and re-enable the device | Tacita reconnects without a restart |
| 21 | Close Tacita while the log folder is read-only | No crash; the app keeps running |

## What to report

If a check fails, attach the log file and state which step failed. The log is the fastest way
to see whether the write failed, the read failed, or the device was replaced.
