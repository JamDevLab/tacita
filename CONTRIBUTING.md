# Contributing / Mitwirken

**English** · [Deutsch](#deutsch)

## English

Thanks for helping out! For larger changes, please open an issue first so we can agree on the idea.

### Development

- Requirements and build commands: see [Development](docs/DEVELOPMENT.md).
- Keep it small: please don't add libraries unless there is a strong reason (the only dependency today is NAudio).
- Run `dotnet test Tacita.sln -c Release` before opening a pull request. Core logic (`src/Tacita.Core`) gets a unit test; the tests run on Linux and Windows.
- UI strings are English and German; the English text is the key, the German one goes into `src/Tacita.App/Loc.cs`.
- If your change affects the look, run the manual checks in [TESTING.md](TESTING.md) (the audio part only runs on Windows).
- Add changes to `CHANGELOG.md` (English) and `CHANGELOG.de.md` (German) under `[Unreleased]`.

### License of contributions

Contributions are accepted under the [Apache License 2.0](LICENSE), see section 5 ("Submission of Contributions"): unless you state otherwise, a contribution you submit is licensed under Apache-2.0 without further terms. You wrote it yourself or have the right to submit it. If you used AI tools, you reviewed the result and say so in the pull request.

## Deutsch

Danke, dass du mithelfen möchtest! Bitte öffne bei größeren Änderungen zuerst ein Issue, damit wir die Idee abstimmen können.

### Entwicklung

- Voraussetzungen und Build-Befehle: siehe [Entwicklung](docs/DEVELOPMENT.de.md).
- Klein halten: bitte keine Bibliotheken hinzufügen, außer es gibt einen guten Grund.
- Vor dem Pull Request `dotnet test Tacita.sln -c Release` ausführen. Kernlogik (`src/Tacita.Core`) bekommt einen Unit-Test; die Tests laufen unter Linux und Windows.
- Oberflächentexte gibt es auf Englisch und Deutsch; der englische Text ist der Schlüssel, der deutsche kommt in `src/Tacita.App/Loc.cs`.
- Wenn sich das Aussehen ändert, die manuellen Prüfungen in [TESTING.md](TESTING.md) durchgehen (der Audio-Teil läuft nur unter Windows).
- Änderungen in `CHANGELOG.md` (Englisch) und `CHANGELOG.de.md` (Deutsch) unter `[Unreleased]` eintragen.

### Lizenz der Beiträge

Beiträge werden unter der [Apache License 2.0](LICENSE) angenommen, siehe Abschnitt 5 („Submission of Contributions“): Sofern du nichts anderes angibst, steht ein eingereichter Beitrag ohne weitere Bedingungen unter Apache-2.0. Du hast ihn selbst geschrieben oder hast das Recht, ihn einzureichen. Wenn du KI-Werkzeuge genutzt hast, hast du das Ergebnis geprüft und kennzeichnest das im Pull Request.
