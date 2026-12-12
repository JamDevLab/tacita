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

Enable **Play a sound on mute and unmute** and pick a **Style**: Pulse (default), Chime, Pop, Glass, Marimba or Walkie. **Volume** scales the built-in sounds (custom `.wav` files play as recorded). They are synthesised in memory, no audio files ship with the app. Use **Play mute** and **Play unmute** to listen. With *Custom .wav files...* two file pickers appear; a missing file falls back to Chime.

## On-screen notice

**Show a short on-screen notice** displays "Microphone muted" or "Microphone on" for about a second. **Notice position** puts it at the bottom or top centre, the centre or one of the four corners of the screen with the mouse cursor. **Place...** opens a small stand-in pill: drag it where you want the notice, then double-click it (or press Enter) to keep the spot, Esc to cancel. It never takes focus, clicks pass through, and it does not appear above exclusive-fullscreen games (borderless windowed is fine).

## settings.json

```json
{
  "hotkeys": ["Ctrl+Alt+M"],
  "deviceId": "",
  "mode": "toggle",
  "enforceMute": true,
  "startupState": "last",
  "playSound": true,
  "showOverlay": false,
  "overlayPosition": "bottom",
  "overlayX": 0.5,
  "overlayY": 0.9,
  "soundStyle": "pulse",
  "soundVolume": 100,
  "customMuteSound": "",
  "customUnmuteSound": "",
  "startWithWindows": false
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
* `showOverlay`: show the on-screen notice. Default `false`.
* `overlayPosition`: `bottom` (default), `top`, `center`, `bottomLeft`, `bottomRight`, `topLeft`, `topRight` or `custom`.
* `overlayX`, `overlayY`: with `custom`, the centre of the notice as a fraction (0 to 1) of the screen's work area, so it survives resolution changes.
* `startWithWindows`: autostart entry in the user Run key.

## Log

`%APPDATA%\Tacita\tacita.log` (tray menu > *Open log*) records every state change, every failed write and every device switch. It rotates at 512 KB. Please attach it to bug reports, after removing anything personal.
