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

Aktiviere **Play a sound on mute and unmute** und wähle einen **Style**: Pulse (Standard), Chime, Pop, Glass, Marimba oder Walkie. **Volume** regelt die eingebauten Sounds (eigene `.wav`-Dateien laufen unverändert). Sie werden im Speicher erzeugt, die App bringt keine Audiodateien mit. Mit **Play mute** und **Play unmute** hörst du sie an. Bei *Custom files...* erscheinen zwei Dateiauswahlen; fehlt eine Datei, wird Pulse gespielt.

## Einblendung

**Show a short on-screen notice** zeigt „Microphone muted“ oder „Microphone on“ etwa eine Sekunde lang. **Notice position** setzt sie unten oder oben mittig, in die Mitte oder in eine der vier Ecken des Bildschirms mit dem Mauszeiger. **Custom spot** hat den Knopf *Place...* und die Wahl, welche Kante auf dem gesetzten Punkt sitzt: linke Kante, Mitte oder rechte Kante. Da „muted“ länger ist als „on“, hält eine linke oder rechte Kante eine Seite fest. *Place...* öffnet eine kleine Platzhalter-Pille: Ziehe sie an die gewünschte Stelle und doppelklicke sie (oder Enter), um den Platz zu übernehmen, Esc bricht ab. Sie nimmt keinen Fokus, Klicks gehen durch, und über exklusiven Vollbild-Spielen erscheint sie nicht (randloses Fenster geht).

## Fernsteuerung

**Kommandozeile.** `Tacita.exe` mit `--mute`, `--unmute`, `--toggle` oder `--status` starten. Der Befehl geht an die laufende Instanz, der neue Prozess endet sofort, es sammeln sich also keine Instanzen an. Ohne Argument schaltet ein zweiter Start um. Exit-Codes: `0` erledigt (bei `--status`: Mikrofon offen), `1` stumm (nur `--status`), `2` Tacita läuft nicht (für einen Befehl wird es nicht gestartet), `3` Zustand unbekannt (nur `--status`), `64` unbekanntes Argument.

**Physische Taster.** Ein Digispark, Raspberry Pi Pico oder jeder USB- oder Bluetooth-Taster, der `F13` bis `F24` tippt, funktioniert schon heute: Taste in den Einstellungen als Tastenkürzel hinzufügen. Dafür ist kein weiterer Code nötig.

**HTTP (ESP32, Home Assistant, Skripte).** Standardmäßig aus. *Einstellungen > Remote control > Configure...* schaltet es ein, Tacita startet dafür neu, und ein normaler Start betreibt den Server nie, solange er nicht vorher eingeschaltet wurde. Standardmäßig hört er nur auf `127.0.0.1`. „Reachable from other devices“ öffnet ihn ins Netzwerk (Windows fragt nach einer Firewall-Regel). Jede Anfrage braucht den Token aus dem Dialog, gesendet als `Authorization: Bearer <token>` oder `X-Tacita-Token: <token>`.

| Anfrage | Antwort |
| --- | --- |
| `GET /state` | `{"muted":true}`, `false`, oder `null` bei unbekanntem Zustand |
| `POST /mute` | Schaltet stumm; die Antwort zeigt den neuen Zustand |
| `POST /unmute` | Öffnet das Mikrofon, nur mit *Allow remote unmute*, sonst `403` |
| `POST /toggle` | Schaltet um; ein Umschalten, das das Mikrofon öffnen würde, braucht ebenfalls *Allow remote unmute* |

```sh
curl -X POST -H "Authorization: Bearer <token>" http://<pc>:8765/mute
```

Schutzmaßnahmen: Fernes Entmuten ist eine eigene Option, weil ein gestohlener Token sonst das Mikrofon öffnen könnte. Anfragen mit `Origin`-Header (Webseiten) werden abgelehnt. Fünf falsche Tokens sperren alle Anfragen für eine Minute (ein fehlender Token zählt nicht). Header-Größe, Lesezeit und parallele Verbindungen sind begrenzt, und der Vergleich läuft in konstanter Zeit. Die Verbindung ist unverschlüsseltes HTTP: im Netzwerk nur einsetzen, wo niemand mithören kann, oder hinter einen Reverse-Proxy mit TLS stellen. Der Token steht im Klartext in der `settings.json` (`remote.token`), *New* erzeugt einen neuen. Fernbefehle und abgelehnte Anfragen stehen im Protokoll.

## settings.json

*Mit Windows starten* steht nicht in dieser Datei. Es ist ein Eintrag im Run-Schlüssel deines Windows-Benutzers.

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

* `hotkeys`: Liste von Kürzeln: Modifikatoren (`Ctrl`, `Alt`, `Shift`, `Win`) plus Taste, oder eine sichere Einzeltaste (siehe oben). Medientasten: `VolumeMute`, `VolumeUp`, `VolumeDown`, `MediaNext`, `MediaPrevious`, `MediaStop`, `MediaPlayPause`.
* `deviceId`: leer = Systemstandard, sonst eine Core-Audio-Geräte-ID.
* `mode`: `toggle` oder `pushToTalk`. Unbekannte Werte werden zu `toggle`.
* `enforceMute`: Stummschaltung erneut anwenden, wenn eine andere App das Mikrofon freigibt. Das Tray-Menü ändert denselben Wert.
* `startupState`: `last` (Standard), `unmuted` oder `muted`. `lastMuted` schreibt Tacita selbst, um den Zustand zu merken; nicht anfassen.
* `playSound`: Sounds bei Stumm und An abspielen.
* `soundStyle`: `pulse`, `chime`, `pop`, `glass`, `marimba`, `walkie` oder `custom`. Unbekannte Werte (auch die entfernten `sonar`, `thump`, `tone`, `click`, `chirp` und `blip`) werden zu `pulse`.
* `soundVolume`: 0 bis 100, Lautstärke der eingebauten Sounds. Standard `100`.
* `customMuteSound`, `customUnmuteSound`: vollständige Pfade zu `.wav`-Dateien, genutzt bei `soundStyle` = `custom`.
* `showOverlay`: Einblendung anzeigen. Standard `false`. Das Tray-Menü ändert denselben Wert.
* `keepOverlay`: die Einblendung stehen lassen, solange das Mikrofon stumm ist. Standard `false`. Braucht `showOverlay`.
* `overlayPosition`: `topLeft` (Standard), `top`, `center`, `bottom`, `bottomLeft`, `bottomRight`, `topRight` oder `custom`.
* `overlayX`, `overlayY`: bei `custom` der Punkt der Einblendung als Anteil (0 bis 1) der Arbeitsfläche des Bildschirms, damit sie Auflösungswechsel übersteht.
* `language`: `auto` (Standard, folgt der Windows-Anzeigesprache), `en` oder `de`. Wirkt nach einem Neustart von Tacita.
* `overlayAnchor`: bei `custom` die Kante der Einblendung, die auf diesem Punkt sitzt: `left`, `center` (Standard) oder `right`. Der Text ist bei „muted“ und „on“ unterschiedlich lang, eine linke oder rechte Verankerung hält eine Kante fest.
* `remote`: die HTTP-Fernsteuerung (siehe oben). `enabled`, `allowLan` und `allowUnmute` stehen standardmäßig auf `false`, `port` liegt zwischen 1024 und 65535 (Standard `8765`). Änderungen brauchen einen Neustart, den Tacita nach dem Speichern anbietet.

## Protokoll

`%APPDATA%\Tacita\tacita.log` (Tray-Menü > *Open log*) hält jeden Zustandswechsel, jedes fehlgeschlagene Schreiben und jeden Gerätewechsel fest. Es rotiert bei 512 KB. Bitte an Fehlerberichte anhängen, vorher Persönliches entfernen.
