# Entwicklung

[English](DEVELOPMENT.md) · **Deutsch**

## Bauen und testen

Du brauchst das .NET 8 SDK. Der Kern und seine 110 xUnit-Tests sind plattformunabhängig und laufen unter Linux und Windows:

```bash
dotnet build Tacita.sln -c Release
dotnet test Tacita.sln -c Release
```

Die Windows-Forms-App lässt sich unter Linux cross-kompilieren (`EnableWindowsTargeting` ist gesetzt). Einzeldatei:

```bash
dotnet publish src/Tacita.App/Tacita.App.csproj -c Release -r win-x64 \
  --self-contained false -p:PublishSingleFile=true -o publish
```

Für die Variante ohne Runtime `--self-contained true -p:IncludeNativeLibrariesForSelfExtract=true` nutzen. `PublishTrimmed` nicht aktivieren: Trimming zerstört Windows Forms.

Alle fünf Download-Dateien, die Prüfsummen und die Release-Notes auf einmal:

```bash
sudo apt-get install nsis zip
./build-release.sh
```

Audio-Backend und Oberfläche laufen nicht unter Linux; die manuellen Prüfungen stehen in [TESTING.md](../TESTING.md).

## Aufbau

| Pfad | Inhalt |
| --- | --- |
| `src/Tacita.Core` | Zustandsautomat (`MuteCoordinator`), Geräteabstraktion, Kürzel-Parser, Ton-Synthese. Keine Windows-Abhängigkeit. |
| `src/Tacita.App` | Tray-App: Core-Audio-Backend (NAudio), Hotkey-Fenster, Einstellungen, Sounds, Einblendung, Einzelinstanz-IPC. |
| `tests/Tacita.Core.Tests` | xUnit-Tests für den Kern. |
| `assets`, `tools/make_icons.py` | Symbole und Generator (nur Standardbibliothek). |
| `installer/tacita.nsi` | NSIS-Installer, framework-dependent und self-contained. |
| `build-release.sh`, `tools/release-notes.sh` | Release-Dateien, Prüfsummen, Release-Notes. |

## Architektur

`MuteCoordinator` serialisiert alle Gerätezugriffe hinter einem Lock und löst Ereignisse außerhalb davon aus. COM-Rückrufe werden auf den UI-Thread umgeleitet, damit eine Meldung vom Audio-Thread nie ein Umschalten unterbricht. Nach jedem Schreiben wird der Zustand zurückgelesen.

`HotkeyWindow` nutzt `RegisterHotKey` auf einem Nur-Nachrichten-Fenster. Beim Push-to-Talk wird nur die gebundene Taste auf Loslassen abgefragt.

`EndpointAudio` kapselt NAudio (`MMDeviceEnumerator`, `AudioEndpointVolume`); `IMMNotificationClient` meldet Geräteänderungen.

`ToneSynth` (Core) rendert Noten zu WAV-Bytes; `FeedbackTone` definiert die Stile und spielt sie mit `SoundPlayer`.

## Symbole

`assets/tacita.ico` steckt in der exe, die Tray-Symbole werden zur Laufzeit gezeichnet. `python3 tools/make_icons.py d` erzeugt alles neu (Varianten a bis d; `assets/preview.html` vergleicht sie in 16 bis 256 px). Der Generator zeichnet das Zeichen mit Signed-Distance-Funktionen, ein Bildeditor ist nicht nötig.

## Social Preview

`node tools/make-social.mjs` erzeugt `docs/social-preview.png` (1280x640, braucht Chrome; Texte und Farben stehen im Konfig-Block oben). Hochladen unter Settings > General > Social preview. Sobald es einen Screenshot der Einstellungen gibt, `variant` auf `window` stellen.

## Release

1. `<Version>` in `src/Tacita.App/Tacita.App.csproj` setzen, `[Unreleased]` in `CHANGELOG.md` und `CHANGELOG.de.md` zu `## [X.Y.Z] - JJJJ-MM-TT` machen.
2. Committen, Tag `vX.Y.Z` setzen und den Tag nach Freigabe pushen.
3. `.github/workflows/release.yml` prüft Tag und Version, startet die Tests, baut die fünf Dateien, legt einen Release-Entwurf mit Changelog-Abschnitt, Download-Tabelle und `SHA256SUMS.txt` an, lädt alles hoch und veröffentlicht.
4. Release prüfen: Notes, Download, `sha256sum -c SHA256SUMS.txt`, Installation.

## Grenzen

* Stummschaltung passiert am Endpunkt und trifft damit jede App, die dieses Mikrofon nutzt.
* Nur ein Aufnahmegerät wird gesteuert: das in den Einstellungen gewählte, sonst das Standardgerät (erst Kommunikationsrolle, dann Multimedia).
* Nur Windows. Der Kern ließe sich auf PipeWire übertragen, das Backend müsste neu geschrieben werden.
* Windows ignoriert `RegisterHotKey`, solange ein Fenster mit erhöhten Rechten den Fokus hat. Tacita dann ebenfalls als Administrator starten.
* Das Loslassen im Push-to-Talk kann bis zu 25 ms zu spät erkannt werden (Abfrage).
* Die exe ist nicht signiert, SmartScreen kann warnen.
* Noch kein Deafen-Modus und keine Profile pro App.
