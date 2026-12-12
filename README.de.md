<div align="center">

<img src="assets/tacita-256.png" alt="Tacita-Symbol" width="96" height="96">

# Tacita

### Systemweite Mikrofon-Stummschaltung für Windows, die dir die Wahrheit sagt.

[English](README.md) · **Deutsch**

[![CI](https://github.com/JamDevLab/tacita/actions/workflows/ci.yml/badge.svg)](https://github.com/JamDevLab/tacita/actions/workflows/ci.yml)
[![License: Apache-2.0](https://img.shields.io/badge/license-Apache--2.0-blue.svg)](LICENSE)
[![Release](https://img.shields.io/github/v/release/JamDevLab/tacita)](https://github.com/JamDevLab/tacita/releases/latest)

</div>

*Tacita* ist lateinisch für „die Schweigende“ und der Name der römischen Göttin der Stille. Ein Tastendruck schaltet das Standardmikrofon am Windows-Audio-Endpunkt stumm oder wieder an, damit jede App denselben Zustand sieht: Discord, Teams, Zoom, OBS, Browser, Spiele. Tacita sitzt im Infobereich und zeigt immer, was das Gerät wirklich tut, nicht was ihm zuletzt gesagt wurde.

## Funktionen

* **Echter Zustand statt Vermutung.** Jedes Symbol und jeder Menütext kommt aus einer Abfrage des Geräts. Nach jedem Schreiben wird zurückgelesen, ein fehlgeschlagenes Schreiben wird protokolliert statt als Erfolg angezeigt.
* **Ereignisse statt Abfragen.** Änderungen durch andere Apps, den Windows-Mixer, Gerätewechsel und Hot-Plug meldet Windows sofort.
* **Mehrere globale Tastenkürzel**, auch einzelne Tasten wie `F13` oder der Ziffernblock. Reines `RegisterHotKey`, kein Tastatur-Hook, nichts für Anti-Cheat.
* **Umschalten oder Push-to-Talk.** Push-to-Talk bleibt im Ruhezustand stumm und öffnet nur, solange die Taste gehalten wird.
* **Klick auf das Symbol schaltet um**, Doppelklick öffnet die Einstellungen.
* **Startzustand:** entmutet, stumm oder wie zuletzt.
* **Stummschaltung erzwingen:** schaltet wieder stumm, wenn eine andere App das Mikrofon freigibt (gedrosselt, kämpft nie gegen eine bewusste Stummschaltung).
* **Sechs eingebaute Sounds** mit Lautstärkeregler oder eigene `.wav`-Dateien. Stumm klingt fallend, an klingt steigend.
* **Optionale Einblendung** nach jeder Änderung, standardmäßig aus.
* **Heller und dunkler Modus** für Einstellungen und Tray-Menü.
* **Mikrofonauswahl**, und Tacita öffnet das Mikrofon beim Beenden, damit du nie unbemerkt stumm bleibst.

Grenzen: Es schaltet am Gerät stumm und damit alle Apps gleichzeitig (nur Discord stummschalten geht nicht). Windows ignoriert Tastenkürzel, solange ein Administrator-Fenster den Fokus hat. Nur Windows. Siehe [Entwicklung](docs/DEVELOPMENT.de.md#grenzen).

## Datenschutz

Tacita baut keine Netzwerkverbindungen auf, hat keine Telemetrie und braucht kein Konto. Einstellungen und ein Protokoll (Gerätename, Zustandswechsel, Fehler) liegen in `%APPDATA%\Tacita` auf deinem PC und werden nirgendwohin gesendet. Die Links im Info-Dialog öffnen den Browser nur, wenn du sie anklickst.

## Schnellstart

Unsicher? Nimm **Tacita-Setup-<version>-sc.exe** aus dem [neuesten Release](https://github.com/JamDevLab/tacita/releases/latest). Der Installer bringt alles mit und läuft auf jedem Windows 10/11.

| Datei | Größe | Art | Braucht .NET 8 Desktop Runtime? | Nimm sie, wenn … |
|------|------|------|-------------------------------|------------|
| `Tacita-Setup-<version>-sc.exe` | 61 MB | Installer | Nein | du willst, dass es einfach funktioniert (**empfohlen**) |
| `Tacita-Setup-<version>-fd.exe` | 494 KB | Kleiner Installer | Ja, der Installer bietet an, sie herunterzuladen und zu installieren | du .NET 8 schon hast oder den kleinsten Download willst |
| `Tacita-<version>-single-sc.exe` | 63 MB | Einzeldatei, ohne Installation | Nein | du eine portable Datei willst, z. B. für einen USB-Stick |
| `Tacita-<version>-single-fd.exe` | 826 KB | Einzeldatei, ohne Installation | Ja | portabel und klein, und .NET 8 installiert ist |
| `Tacita-<version>-portable-win-x64.zip` | 293 KB | Zip, entpacken und starten | Ja | du einen Ordner einer Einzeldatei vorziehst |

**fd** = framework-dependent (klein, braucht die .NET 8 Desktop Runtime). **sc** = self-contained (größer, bringt die Runtime mit). Die `-fd`-Einzeldatei und das Zip können nichts selbst installieren: Ohne die Runtime zeigt Windows die übliche „.NET wird benötigt“-Meldung mit Download-Link. Wer das vermeiden will, nimmt eine `sc`-Datei. Alle Dateien enthalten dasselbe Programm.

**Download prüfen:** Vergleiche die SHA-256-Summe der Datei mit `SHA256SUMS.txt`: `sha256sum -c SHA256SUMS.txt` (Linux/macOS) oder `Get-FileHash <Datei>` (PowerShell). Das Programm ist nicht signiert, deshalb kann Windows SmartScreen beim ersten Start warnen: „Weitere Informationen“, dann „Trotzdem ausführen“.

Dann `Strg+Alt+M` (Standard) drücken oder auf das Symbol klicken. Details unter [Konfiguration](docs/CONFIGURATION.de.md).

| Aktion | Ergebnis |
| --- | --- |
| `Strg+Alt+M` (Standard-Tastenkürzel) | Stummschaltung umschalten |
| Linksklick auf das Symbol | Umschalten |
| Doppelklick auf das Symbol | Einstellungen öffnen |
| Rechtsklick auf das Symbol | Menü: Status, Umschalten, Einstellungen, Erzwingen, Push-to-Talk, Autostart, Protokoll, Info, Beenden |
| `Tacita.exe` erneut starten | Schaltet in der laufenden Instanz um |

## Dokumentation

* [Konfiguration](docs/CONFIGURATION.de.md): Tastenkürzel, Push-to-Talk, Sounds, Startzustand, `settings.json`
* [Entwicklung](docs/DEVELOPMENT.de.md): Bauen, Tests, Aufbau, Architektur, Releases, Grenzen
* [Manueller Testplan](TESTING.md) und [Changelog](CHANGELOG.de.md)

## Entwicklung

Du brauchst das .NET 8 SDK. Der plattformunabhängige Kern und seine Tests bauen und laufen unter Linux und Windows:

```bash
dotnet build Tacita.sln -c Release
dotnet test Tacita.sln -c Release
```

Alle fünf Download-Dateien auf einmal (Linux mit `nsis` und `zip`): `./build-release.sh`. Mehr in [docs/DEVELOPMENT.de.md](docs/DEVELOPMENT.de.md).

## Mitwirken

Issues und Pull Requests sind willkommen, siehe [CONTRIBUTING.md](CONTRIBUTING.md). Sicherheitsprobleme bitte privat melden, siehe [SECURITY.md](SECURITY.md).

## KI-Unterstützung

Teile dieses Projekts wurden mit Hilfe eines KI-Assistenten geschrieben. Aller Code wird geprüft, gebaut und getestet, bevor er committet wird.

## Lizenz

Apache-2.0, siehe [LICENSE](LICENSE) und [NOTICE](NOTICE). Fremde Komponenten (NAudio, .NET) stehen in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md); dieselben Links gibt es in der App unter **About Tacita...**. Die Software wird „wie besehen“ ohne Gewährleistung bereitgestellt.
