# Changelog

[English](CHANGELOG.md) · **Deutsch**

Alle wichtigen Änderungen stehen hier. Das Format folgt [Keep a Changelog](https://keepachangelog.com/de/1.1.0/), die Versionen folgen [Semantic Versioning](https://semver.org/lang/de/).

## [Unreleased]

## [1.2.6] - 2026-12-27

### Behoben
- Einstellungen: „Mit Windows starten“ und „Fernsteuerung“ lagen in derselben Zeile, dadurch war das Layout durcheinander (seit 1.2.5).

## [1.2.5] - 2026-12-26

### Neu
- Die Einblendung kann stehen bleiben, solange das Mikrofon stumm ist. Die Option ist standardmäßig aus und braucht die eingeschaltete Einblendung.

### Behoben
- Die Seiten von Setup und Deinstallation nennen „Tacita“, wo vorher „Name“ stand, zum Beispiel „Tacita ausführen“ auf der letzten Seite.

## [1.2.4] - 2026-12-26

### Behoben
- Aktualisieren und Deinstallieren klappen, während Tacita läuft. Das Setup weist darauf hin, beendet Tacita und macht weiter, die letzte Seite bietet den Neustart an. Beim Aktualisieren bleibt das Mikrofon stumm oder offen, wie es war; beim Deinstallieren wird es geöffnet.

## [1.2.3] - 2026-12-26

### Behoben
- `Tacita.exe --status` liefert den echten Zustand. Bisher endete der Aufruf immer mit Exitcode 2 („läuft nicht“), ebenso die anderen Befehle, obwohl sie funktionierten.
- Das Anstecken von Kopfhörern oder anderen Geräten schaltet kein Mikrofon mehr stumm, das du in Windows oder in einer Anruf-App geöffnet hast.
- Push-to-Talk: Das Mikrofon wird stumm, wenn du bei gehaltener Taste ein neues Kürzel speicherst. Ein neu angestecktes Mikrofon öffnet sich, solange du die Taste hältst, und beim Start geht nichts mehr kurz auf.
- Beim Neustart nach einer Änderung an der Fernsteuerung bleibt ein stummes Mikrofon stumm. Bisher war es einen Moment lang offen.
- Nach einem Neustart des Windows-Audiodienstes wirkt wieder schon der erste Tastendruck.
- `--mute` und das Stummschalten aus der Ferne prüfen zuerst das Gerät und wirken so auch, wenn Tacita eine Änderung verpasst hat.
- Webseiten können die Fernsteuerung nicht mehr sperren, indem sie Anfragen ohne Token schicken.
- Eine `settings.json`, die beim Start gesperrt war, zum Beispiel durch einen Virenscanner, wird nicht mehr mit Standardwerten überschrieben.
- Das Tray-Menü zeigt „(nicht verfügbar)“, wenn sich kein Tastenkürzel registrieren ließ, und „(halten)“ nur bei Push-to-Talk.
- Die Einstellungen lehnen doppelte Tastenkürzel und nicht unterstützte Tasten ab und nennen den Grund.
- *Mit Windows starten* erscheint als aus, wenn der Eintrag auf einen anderen Ordner zeigt, etwa nachdem du die portable Datei verschoben hast.
- Ein erneutes Öffnen der Einstellungen holt das offene Fenster nach vorn.
- Screenreader erhalten Namen und Werte für Dropdowns, Lautstärkeregler und Textfelder. Tab hält nicht mehr zweimal im selben Feld, Pfeil hoch und runter bewegen den Regler, und das Grün im hellen Modus ist dunkler und besser lesbar.
- Mehr deutsche Texte: Fehler bei Tastenkürzeln, das Platzieren des Hinweises und die .NET-Seite des kleinen Installers.
- Der Deinstallationseintrag setzt seinen Pfad in Anführungszeichen. So kann Windows kein falsches Programm starten, wenn der Benutzerordner ein Leerzeichen enthält.
- Das Zip und die Installer enthalten die Lizenzhinweise der fremden Komponenten.

## [1.2.2] - 2026-12-25

### Behoben
- Ein in den Einstellungen gewähltes Mikrofon wird sofort benutzt, nicht erst nach einem Neustart.
- Das Mikrofon wird beim Abmelden und Herunterfahren von Windows wieder geöffnet, wie beim normalen Beenden.
- Nach einem Mikrofonwechsel im stummen Zustand wird das alte Mikrofon beim nächsten Einschalten oder beim Beenden wieder geöffnet. Bisher blieb es in Windows stumm.
- Der Status zeigt „unbekannt“, wenn kein Mikrofon mehr da ist.
- *Stumm erzwingen* übersieht keine Freischaltung mehr, die direkt auf eine andere folgt.
- Ein Umschalten aus der Ferne kann das Mikrofon nicht mehr öffnen, wenn das Öffnen aus der Ferne ausgeschaltet ist.
- Eine unlesbare `settings.json` bleibt als `settings.json.broken` erhalten, und ein Absturz beim Speichern beschädigt die Datei nicht mehr.
- Der Uninstaller entfernt den Autostart-Eintrag und löscht keine fremden Dateien mehr, wenn Tacita in einem gemeinsam genutzten Ordner installiert wurde.
- Ein gewähltes Mikrofon, das gerade nicht eingesteckt ist, bleibt beim Speichern der Einstellungen ausgewählt.
- Belegt ein anderes Programm eines deiner Tastenkürzel, funktionieren die übrigen nach dem Start trotzdem.
- Das Speichern der Einstellungen macht keine Änderung mehr rückgängig, die du bei offenem Fenster im Tray-Menü vorgenommen hast. Diese Menüpunkte sind ausgegraut, bis du das Fenster schließt.
- Sind zwei Personen am selben PC angemeldet, erreichen Befehle wie `--toggle` das Tacita der richtigen Person.

## [1.2.1] - 2026-12-12

### Geändert
- Kürzere Namen der Sound-Stile (Pulse, Chime, Pop, Glass, Marimba, Walkie, Eigene Dateien...), damit sie ins Dropdown passen, auch auf Deutsch.

## [1.2.0] - 2026-12-12

### Hinzugefügt
- Deutsche Oberfläche, auch im Tray-Menü. Sie folgt der Windows-Anzeigesprache; `language` in `settings.json` erzwingt `en` oder `de`.
- Tray-Menüeintrag *Einblendung*, um den Hinweis ein- oder auszuschalten.
- Mausrad- und Tastaturbedienung bei den Dropdowns und beim Lautstärke-Regler.

### Geändert
- Einstellungsfenster neu gestaltet: Dropdowns, Lautstärke-Regler und Textfelder sind im App-Design gezeichnet (rund, Dark Mode), alle Elemente haben dieselbe Höhe, das Layout ist kompakter und scrollt auf kleinen Bildschirmen.
- Die Einblendung sitzt standardmäßig oben links (weiterhin standardmäßig aus). Bestehende Einstellungen behalten ihren Wert.
- Das Fernsteuerungs-Fenster folgt demselben Design und funktioniert im Dark Mode.

## [1.1.0] - 2026-12-12

### Hinzugefügt
- Eigene Position der Einblendung: wählbar, ob die linke Kante, die Mitte oder die rechte Kante auf dem gesetzten Punkt sitzt.
- Kommandozeile: `Tacita.exe --mute`, `--unmute`, `--toggle` und `--status` sprechen die laufende Instanz an und beenden sich sofort; `--status` meldet über den Exit-Code.
- Optionale HTTP-Fernsteuerung für ESP32, Home Assistant und Skripte (`GET /state`, `POST /mute`, `/unmute`, `/toggle`). Standardmäßig aus und erst nach einem Neustart aktiv; Token Pflicht, fernes Entmuten ist eine eigene Option, Browser-Anfragen werden abgelehnt, wiederholte falsche Tokens sperren.

## [1.0.0] - 2026-12-12

### Neu
- Weitere Sounds (Glass, Marimba, Walkie) neben Chime, Pop und Pulse (neuer Standard, steht oben). Stumm klingt immer fallend, an immer steigend.
- Lautstärkeregler für die eingebauten Sounds; die eingebauten Sounds sind außerdem lauter.
- Abspiel-Knöpfe für den Stumm- und den An-Sound, auch für eigene Dateien.
- Option für den Startzustand: entmutet, stumm oder wie zuletzt.
- Einblendung (optional), wenn sich der Mikrofon-Zustand ändert; die Position ist wählbar (Mitte, Ecken, oben oder unten) oder frei per Ziehen einer Platzhalter-Pille (*Place...*).
- Doppelklick auf das Tray-Symbol öffnet die Einstellungen.
- Einzeilige Fußzeile in den Einstellungen mit Projekt-Link, Version, Copyright und Lizenz.
- Dunkler Modus für Einstellungen und Tray-Menü.
- Release-Workflow, `SHA256SUMS.txt`, Release-Notes mit Download-Tabelle, Dependabot; CI läuft auf Windows und Linux.
- Mitwirken-Anleitung, Sicherheitsrichtlinie, Issue-Formulare, Pull-Request-Vorlage, `NOTICE`, `THIRD-PARTY-NOTICES.md`, deutsche Dokumentation.

### Geändert
- Der kleine Installer (`-fd`) erkennt die .NET-8-Desktop-Runtime jetzt zuverlässig und bietet an, sie herunterzuladen und zu installieren (von Microsoft signiert, eine Windows-Rückfrage). Stille Installationen (`/S`) tun das automatisch. Die alte Prüfung erkannte eine installierte Runtime nie.
- Einstellungsfenster neu gestaltet: Karten, flache Knöpfe, Tabellenlayout, das mit der DPI skaliert. Die Dateiauswahl für eigene Sounds erscheint nur beim Stil „Custom“.
- Neues Programmsymbol: ein großes Mikrofon mit Stumm-Strich.
- Einstellungen: *Save* übernimmt die Änderungen und lässt den Dialog offen, *Close* verlässt ihn. Das Fenster lässt sich minimieren und erscheint in der Taskleiste.
- README gekürzt; Konfiguration und Entwicklung stehen jetzt unter `docs/`.
- Die Sound-Stile `chirp`, `blip`, `sonar`, `thump`, `tone` und `click` entfallen (zu leise); gespeicherte Einstellungen fallen auf `pulse` zurück.

### Behoben
- Linksklick auf das Tray-Symbol tat nichts: `NotifyIcon.MouseUp` meldet immer `Clicks = 0`. Jetzt wird `MouseClick` genutzt.
- Eigene `.wav`-Sounds wurden nie abgespielt: Die Pfade wurden gespeichert, aber nicht an den Player übergeben.
- Das Programmsymbol war ein schwarzes Quadrat (Farbfehler im Symbol-Generator).
- Deaktivierte Knöpfe waren im dunklen Modus unleserlich, zum Beispiel *Remove* ohne Auswahl.

## [0.3.0] - 2026-12-08

### Neu
- Mehrere Tastenkürzel, alle lösen dasselbe aus.
- Auswahl des Mikrofons; folgt dem Windows-Standard.
- Eigene `.wav`-Sounds für Stumm und An.
- Push-to-Talk-Schalter im Tray-Menü.
- Zwei Installer: klein (framework-dependent) und self-contained, dazu eine framework-dependent Einzeldatei. Der Installer prüft auf .NET 8 und zeigt einen Download-Link, falls es fehlt.
- Programmsymbol in allen ausführbaren Dateien eingebettet.

### Geändert
- Lizenz von AGPL-3.0 auf Apache-2.0 gewechselt.
- Einstellungsformat: der Text `hotkey` wurde durch die Liste `hotkeys` ersetzt.
- `build-release.sh` erzeugt alle fünf Dateien in einem Lauf.

### Behoben
- Der Knopf *Add* las den Platzhaltertext, nachdem das Feld den Fokus verloren hatte.
- *Remove* funktioniert mit nur einem Kürzel (Prüfung bei OK).
- Ziffernblock-`/` (`NumpadDivide`) wird als Einzeltaste akzeptiert.
- Installer-Größe der framework-dependent Variante verkleinert.

## [0.2.0] - 2026-12-08

### Neu
- Push-to-Talk-Modus und optionale Klangrückmeldung.
- Stummschaltung erzwingen (wendet Stumm erneut an, wenn eine andere App freigibt).
- Der Stumm-Wunsch überlebt Wechsel des Standardgeräts.
- Einzelinstanz: ein zweiter Start schaltet die erste um.
- Einstellungen in `%APPDATA%\Tacita\settings.json`, Protokoll mit Rotation bei 512 KB.

### Geändert
- Kürzel nutzen `RegisterHotKey` (kein Low-Level-Hook); Tray-Symbole werden zur Laufzeit gezeichnet.
- Das Mikrofon wird beim Beenden geöffnet, damit du nie unbemerkt stumm bleibst.

## [0.1.0] - 2026-12-08

### Neu
- Erste Version: globales Tastenkürzel (Standard `Ctrl+Alt+M`), Tray-Symbol mit dem echten Gerätezustand (Mint, Rot, Grau), Linksklick schaltet um, Menü per Rechtsklick, xUnit-Tests.

[Unreleased]: https://github.com/JamDevLab/tacita/compare/v1.2.6...HEAD
[1.2.6]: https://github.com/JamDevLab/tacita/compare/v1.2.5...v1.2.6
[1.2.5]: https://github.com/JamDevLab/tacita/compare/v1.2.4...v1.2.5
[1.2.4]: https://github.com/JamDevLab/tacita/compare/v1.2.3...v1.2.4
[1.2.3]: https://github.com/JamDevLab/tacita/compare/v1.2.2...v1.2.3
[1.2.2]: https://github.com/JamDevLab/tacita/compare/v1.2.1...v1.2.2
[1.2.1]: https://github.com/JamDevLab/tacita/compare/v1.2.0...v1.2.1
[1.2.0]: https://github.com/JamDevLab/tacita/compare/v1.1.0...v1.2.0
[1.1.0]: https://github.com/JamDevLab/tacita/compare/v1.0.0...v1.1.0
[1.0.0]: https://github.com/JamDevLab/tacita/releases/tag/v1.0.0
[0.3.0]: https://github.com/JamDevLab/tacita/commits/main
