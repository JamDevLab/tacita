<div align="center">

<img src="assets/tacita-256.png" alt="Tacita-Symbol" width="96" height="96">

# Tacita

### Systemweite Mikrofon-Stummschaltung für Windows, die dir die Wahrheit sagt.

[English](README.md) · **Deutsch**

[![CI](https://github.com/JamDevLab/tacita/actions/workflows/ci.yml/badge.svg)](https://github.com/JamDevLab/tacita/actions/workflows/ci.yml)
[![License: Apache-2.0](https://img.shields.io/badge/license-Apache--2.0-blue.svg)](LICENSE)
[![Release](https://img.shields.io/github/v/release/JamDevLab/tacita)](https://github.com/JamDevLab/tacita/releases/latest)

</div>

*Tacita* ist lateinisch für „die Schweigende“ und der Name der römischen Göttin der Stille. Ein Tastendruck schaltet das Standardmikrofon am Windows-Audio-Endpunkt stumm oder wieder an, damit jede App denselben Zustand sieht: Discord, Teams, Zoom, OBS, Browser, Spiele. Tacita sitzt im Infobereich und zeigt, was das Gerät selbst meldet.

## Funktionen

* Jedes Symbol und jeder Menütext kommt aus einer Abfrage des Geräts. Nach jedem Schreiben wird zurückgelesen, und ein fehlgeschlagenes Schreiben landet im Protokoll, statt als Erfolg zu erscheinen.
* Windows meldet Änderungen durch andere Apps, den Mixer, Gerätewechsel und Hot-Plug sofort, deshalb fragt Tacita nicht ständig ab.
* Beliebig viele globale Tastenkürzel, auch einzelne Tasten wie `F13` oder der Ziffernblock. Sie nutzen `RegisterHotKey`, ohne Tastatur-Hook, den Anti-Cheat beanstanden könnte.
* Im Umschalt-Modus wechselt jeder Tastendruck den Zustand. Push-to-Talk bleibt stumm und öffnet das Mikrofon nur, solange die Taste gehalten wird.
* Ein Klick auf das Symbol schaltet um, ein Doppelklick öffnet die Einstellungen.
* Das Mikrofon kann entmutet, stumm oder wie zuletzt starten.
* „Stummschaltung erzwingen“ schaltet wieder stumm, wenn eine andere App das Mikrofon freigibt. Es ist gedrosselt und kämpft nie gegen eine bewusste Stummschaltung.
* Sechs eingebaute Sounds mit Lautstärkeregler oder eigene `.wav`-Dateien. Stumm klingt fallend, an klingt steigend.
* Eine optionale Einblendung nach jeder Änderung, die auch stehen bleiben kann, solange du stumm bist. Beides ist standardmäßig aus.
* Heller und dunkler Modus für Einstellungen und Tray-Menü.
* Das Mikrofon ist wählbar. Beim Beenden öffnet Tacita es wieder, damit du nie unbemerkt stumm bleibst.

Grenzen: Es schaltet am Gerät stumm, also alle Apps gleichzeitig, nur Discord geht nicht. Windows ignoriert Tastenkürzel, solange ein Administrator-Fenster den Fokus hat. Nur Windows. Siehe [Entwicklung](docs/DEVELOPMENT.de.md#grenzen).

## Datenschutz

Tacita hat keine Telemetrie und braucht kein Konto. Einstellungen und ein Protokoll (Gerätename, Zustandswechsel, Fehler) liegen in `%APPDATA%\Tacita` auf deinem PC und werden nirgendwohin gesendet. Der Projekt-Link in der Fußzeile der Einstellungen öffnet den Browser nur, wenn du ihn anklickst.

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
| Rechtsklick auf das Symbol | Menü: Status, Umschalten, Einstellungen, Erzwingen, Push-to-Talk, Autostart, Protokoll, Beenden |
| `Tacita.exe` erneut starten | Schaltet in der laufenden Instanz um |
| `Tacita.exe --mute`, `--unmute`, `--toggle`, `--status` | Steuert die laufende Instanz aus Skript, Verknüpfung oder Stream Deck; siehe [Konfiguration](docs/CONFIGURATION.de.md#fernsteuerung) |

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

Dieses Projekt wurde mit Hilfe von KI-Werkzeugen (Claude von Anthropic) entwickelt. Anforderungen, Designentscheidungen sowie Prüfung und Test der Ergebnisse liegen beim Maintainer. Die Kernlogik ist durch automatische Tests abgedeckt (`dotnet test`), die Windows-Oberfläche wurde aber nicht unabhängig geprüft.

## Lizenz

Apache-2.0, siehe [LICENSE](LICENSE) und [NOTICE](NOTICE). Fremde Komponenten (NAudio, .NET) stehen in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md). Die Software wird „wie besehen“ ohne Gewährleistung bereitgestellt.
