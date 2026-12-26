# Configuration

**English** · [Deutsch](CONFIGURATION.de.md)

Open **Settings...** in the tray menu (or double click the tray icon). Settings are stored in `%APPDATA%\Tacita\settings.json`; the dialog writes the file, editing it by hand is optional.

## Hotkeys

Click the hotkey box, press the combination and click **Add**. **Remove** deletes the selected entry. At least one hotkey is required, all of them trigger the same action and the first one is shown in the tray menu.

Single keys are accepted for keys that cannot type text: `F1`-`F24`, the numpad (including `/` = `NumpadDivide`), `Pause`, `ScrollLock` and the media and volume keys. A lone letter or digit is rejected on purpose, because registering it would swallow that key in every application. Letters, digits and `Space` need `Ctrl`, `Alt`, `Shift` or `Win`.

## Tray icon

A left click toggles the microphone immediately. A double click opens the settings: the first click toggles, then Tacita undoes that silently (no sound, no notice) and opens the dialog.

## Push to talk

Set **Mode** to *Push to talk*. The microphone is muted as soon as the mode is active, opens while the hotkey is held and mutes again on release. If you unmuted manually before holding the key, releasing returns to that manual state. A tray click during a hold cancels the hold. The release is detected by polling that one key every 25 ms, not by a keyboard hook. Push to talk always starts muted; **On start** is ignored.

## Microphone

**Microphone** lists all active capture devices. "(System default)" follows the Windows default; when it changes, Tacita applies your current mute intent to the new device.

## Start state

**On start** decides how the microphone is right after Tacita starts: *Same as last time* (default), *Unmuted* or *Muted*. Without a remembered state, *Same as last time* keeps what the device reports.

## Sounds

Enable **Play a sound on mute and unmute** and pick a **Style**: Pulse (default), Chime, Pop, Glass, Marimba or Walkie. **Volume** scales the built-in sounds (custom `.wav` files play as recorded). They are synthesised in memory, no audio files ship with the app. Use **Play mute** and **Play unmute** to listen. With *Custom files...* two file pickers appear; a missing file falls back to Pulse.

## On-screen notice

**Show a short on-screen notice** displays "Microphone muted" or "Microphone on" for about a second. **Notice position** puts it at the bottom or top centre, the centre or one of the four corners of the screen with the mouse cursor. **Custom spot** has a *Place...* button and a choice of which edge sits at the placed point: left edge, centre or right edge. Because "muted" is longer than "on", a left or right edge keeps one side fixed. *Place...* opens a small stand-in pill: drag it where you want the notice, then double-click it (or press Enter) to keep the spot, Esc to cancel. It never takes focus, clicks pass through, and it does not appear above exclusive-fullscreen games (borderless windowed is fine).

## Remote control

**Command line.** Start `Tacita.exe` with one of `--mute`, `--unmute`, `--toggle` or `--status`. The command goes to the running instance and the new process ends at once, so repeated calls never pile up. Without an argument a second start toggles. Exit codes: `0` done (for `--status`: microphone open), `1` muted (`--status` only), `2` Tacita is not running (it is not started for a command), `3` state unknown (`--status` only), `64` unknown argument.

**Physical buttons.** A Digispark, Raspberry Pi Pico or any USB or Bluetooth key that types `F13` to `F24` already works: add that key as a hotkey in the settings. No extra code is needed.

**HTTP (ESP32, Home Assistant, scripts).** Off by default. *Settings > Remote control > Configure...* switches it on; Tacita restarts to apply it, and a normal start never runs the server unless it was enabled before. By default it listens on `127.0.0.1` only; "Reachable from other devices" opens it to the network (Windows asks for a firewall rule). Every request needs the token from the dialog, sent as `Authorization: Bearer <token>` or `X-Tacita-Token: <token>`.

| Request | Answer |
| --- | --- |
| `GET /state` | `{"muted":true}`, `false`, or `null` when unknown |
| `POST /mute` | Mutes; the answer shows the new state |
| `POST /unmute` | Unmutes, only when *Allow remote unmute* is on, otherwise `403` |
| `POST /toggle` | Toggles; a toggle that would open the microphone needs *Allow remote unmute* too |

```sh
curl -X POST -H "Authorization: Bearer <token>" http://<pc>:8765/mute
```

Safeguards: remote unmute is a separate opt-in because a stolen token could otherwise open the microphone; requests with an `Origin` header (web pages) are refused; five wrong tokens lock all requests out for a minute (a missing token does not count); header size, read time and parallel connections are capped; the comparison is constant time. The connection is plain HTTP, so on a network use it only where nobody can listen in, or put it behind a reverse proxy with TLS. The token is stored in plain text in `settings.json` (`remote.token`); *New* creates another one. Remote actions and refused requests appear in the log.

## settings.json

*Start with Windows* is not in this file. It is an entry in the Run key of your Windows user.

```json
{
  "hotkeys": ["Ctrl+Alt+M"],
  "deviceId": "",
  "mode": "toggle",
  "enforceMute": true,
  "startupState": "last",
  "playSound": true,
  "showOverlay": false,
  "keepOverlay": false,
  "overlayPosition": "topLeft",
  "overlayX": 0.5,
  "overlayY": 0.9,
  "overlayAnchor": "center",
  "language": "auto",
  "soundStyle": "pulse",
  "soundVolume": 100,
  "customMuteSound": "",
  "customUnmuteSound": "",
  "remote": {
    "enabled": false,
    "allowLan": false,
    "allowUnmute": false,
    "port": 8765,
    "token": "(generated on first start)"
  }
}
```

* `hotkeys`: array of hotkey strings: modifiers (`Ctrl`, `Alt`, `Shift`, `Win`) plus a key, or a safe single key (see above). Media keys: `VolumeMute`, `VolumeUp`, `VolumeDown`, `MediaNext`, `MediaPrevious`, `MediaStop`, `MediaPlayPause`.
* `deviceId`: empty = system default, or a Core Audio device ID.
* `mode`: `toggle` or `pushToTalk`. Unknown values fall back to `toggle`.
* `enforceMute`: re-apply mute when another app unmutes the microphone. The tray menu changes the same value.
* `startupState`: `last` (default), `unmuted` or `muted`. `lastMuted` is written by Tacita to remember the state; leave it alone.
* `playSound`: play the mute and unmute sounds.
* `soundStyle`: `pulse`, `chime`, `pop`, `glass`, `marimba`, `walkie` or `custom`. Unknown values (including the retired `sonar`, `thump`, `tone`, `click`, `chirp` and `blip`) fall back to `pulse`.
* `soundVolume`: 0 to 100, volume of the built-in sounds. Default `100`.
* `customMuteSound`, `customUnmuteSound`: full paths to `.wav` files, used when `soundStyle` is `custom`.
* `showOverlay`: show the on-screen notice. Default `false`. The tray menu changes the same value.
* `keepOverlay`: keep the notice on screen while the microphone is muted. Default `false`. Needs `showOverlay`.
* `overlayPosition`: `topLeft` (default), `top`, `center`, `bottom`, `bottomLeft`, `bottomRight`, `topRight` or `custom`.
* `overlayX`, `overlayY`: with `custom`, the point for the notice as a fraction (0 to 1) of the screen's work area, so it survives resolution changes.
* `language`: `auto` (default, follows the Windows display language), `en` or `de`. Takes effect after a restart of Tacita.
* `overlayAnchor`: with `custom`, which edge of the notice sits at that point: `left`, `center` (default) or `right`. The text length changes between "muted" and "on", so a left or right anchor keeps one edge fixed.
* `remote`: the HTTP remote control (see above). `enabled` and `allowLan` default to `false`, `allowUnmute` too, `port` is 1024 to 65535 (default `8765`). Changes need a restart, which Tacita offers after saving.

## Log

`%APPDATA%\Tacita\tacita.log` (tray menu > *Open log*) records every state change, every failed write and every device switch. It rotates at 512 KB. Please attach it to bug reports, after removing anything personal.
