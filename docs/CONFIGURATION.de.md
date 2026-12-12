# Konfiguration

[English](CONFIGURATION.md) · **Deutsch**

Öffne **Settings...** im Tray-Menü (oder doppelklicke das Symbol). Die Einstellungen liegen in `%APPDATA%\Tacita\settings.json`. Der Dialog schreibt die Datei, von Hand bearbeiten ist optional.

## Tastenkürzel

Klicke in das Feld, drücke die Kombination und klicke **Add**. **Remove** löscht den gewählten Eintrag. Mindestens ein Kürzel ist nötig, alle lösen dasselbe aus, das erste steht im Tray-Menü.

Einzelne Tasten gehen nur für Tasten, die keinen Text schreiben: `F1`-`F24`, Ziffernblock (auch `/` = `NumpadDivide`), `Pause`, `ScrollLock` sowie Medien- und Lautstärketasten. Ein einzelner Buchstabe oder eine Ziffer wird absichtlich abgelehnt, weil sie sonst in jeder Anwendung verschluckt würde. Buchstaben, Ziffern und `Space` brauchen `Ctrl`, `Alt`, `Shift` oder `Win`.

## Tray-Symbol

Linksklick schaltet das Mikrofon sofort um. Doppelklick öffnet die Einstellungen: Der erste Klick schaltet um, danach macht Tacita das lautlos rückgängig (kein Sound, keine Einblendung) und öffnet den Dialog.

## Push-to-Talk

Stelle **Mode** auf *Push to talk*. Das Mikrofon ist sofort stumm, öffnet sich, solange das Kürzel gehalten wird, und schaltet beim Loslassen wieder stumm. Wenn du vorher von Hand freigegeben hast, kehrt das Loslassen zu diesem Zustand zurück. Ein Klick auf das Symbol während des Haltens bricht das Halten ab. Das Loslassen wird durch Abfragen genau dieser Taste alle 25 ms erkannt, nicht durch einen Tastatur-Hook. Push-to-Talk startet immer stumm, **On start** wird ignoriert.

## Mikrofon

**Microphone** listet alle aktiven Aufnahmegeräte. „(System default)“ folgt dem Windows-Standard. Wechselt er, wendet Tacita deinen aktuellen Stumm-Wunsch auf das neue Gerät an.

## Startzustand

**On start** legt fest, wie das Mikrofon direkt nach dem Start ist: *Same as last time* (Standard), *Unmuted* oder *Muted*. Ohne gemerkten Zustand übernimmt *Same as last time* den Zustand des Geräts.

## Sounds

Aktiviere **Play a sound on mute and unmute** und wähle einen **Style**: Pulse (Standard), Chime, Pop, Glass, Marimba oder Walkie. **Volume** regelt die eingebauten Sounds (eigene `.wav`-Dateien laufen unverändert). Sie werden im Speicher erzeugt, die App bringt keine Audiodateien mit. Mit **Play mute** und **Play unmute** hörst du sie an. Bei *Custom .wav files...* erscheinen zwei Dateiauswahlen; fehlt eine Datei, wird Chime gespielt.

## Einblendung

**Show a short on-screen notice** zeigt „Microphone muted“ oder „Microphone on“ etwa eine Sekunde lang. **Notice position** setzt sie unten oder oben mittig, in die Mitte oder in eine der vier Ecken des Bildschirms mit dem Mauszeiger. **Place...** öffnet eine kleine Platzhalter-Pille: Ziehe sie an die gewünschte Stelle und doppelklicke sie (oder Enter), um den Platz zu übernehmen, Esc bricht ab. Sie nimmt keinen Fokus, Klicks gehen durch, und über exklusiven Vollbild-Spielen erscheint sie nicht (randloses Fenster geht).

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

* `hotkeys`: Liste von Kürzeln: Modifikatoren (`Ctrl`, `Alt`, `Shift`, `Win`) plus Taste, oder eine sichere Einzeltaste (siehe oben). Medientasten: `VolumeMute`, `VolumeUp`, `VolumeDown`, `MediaNext`, `MediaPrevious`, `MediaStop`, `MediaPlayPause`.
* `deviceId`: leer = Systemstandard, sonst eine Core-Audio-Geräte-ID.
* `mode`: `toggle` oder `pushToTalk`. Unbekannte Werte werden zu `toggle`.
* `enforceMute`: Stummschaltung erneut anwenden, wenn eine andere App das Mikrofon freigibt. Das Tray-Menü ändert denselben Wert.
* `startupState`: `last` (Standard), `unmuted` oder `muted`. `lastMuted` schreibt Tacita selbst, um den Zustand zu merken; nicht anfassen.
* `playSound`: Sounds bei Stumm und An abspielen.
* `soundStyle`: `pulse`, `chime`, `pop`, `glass`, `marimba`, `walkie` oder `custom`. Unbekannte Werte (auch die entfernten `sonar`, `thump`, `tone`, `click`, `chirp` und `blip`) werden zu `pulse`.
* `soundVolume`: 0 bis 100, Lautstärke der eingebauten Sounds. Standard `100`.
* `customMuteSound`, `customUnmuteSound`: vollständige Pfade zu `.wav`-Dateien, genutzt bei `soundStyle` = `custom`.
* `showOverlay`: Einblendung anzeigen. Standard `false`.
* `overlayPosition`: `bottom` (Standard), `top`, `center`, `bottomLeft`, `bottomRight`, `topLeft`, `topRight` oder `custom`.
* `overlayX`, `overlayY`: bei `custom` die Mitte der Einblendung als Anteil (0 bis 1) der Arbeitsfläche des Bildschirms, damit sie Auflösungswechsel übersteht.
* `startWithWindows`: Autostart-Eintrag im Run-Schlüssel des Benutzers.

## Protokoll

`%APPDATA%\Tacita\tacita.log` (Tray-Menü > *Open log*) hält jeden Zustandswechsel, jedes fehlgeschlagene Schreiben und jeden Gerätewechsel fest. Es rotiert bei 512 KB. Bitte an Fehlerberichte anhängen, vorher Persönliches entfernen.
