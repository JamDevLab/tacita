# Development

**English** · [Deutsch](DEVELOPMENT.de.md)

## Build and test

You need the .NET 8 SDK. The core and its 110 xUnit tests are platform independent and run on Linux and Windows:

```bash
dotnet build Tacita.sln -c Release
dotnet test Tacita.sln -c Release
```

The Windows Forms app cross-compiles on Linux (`EnableWindowsTargeting` is set). Single files:

```bash
dotnet publish src/Tacita.App/Tacita.App.csproj -c Release -r win-x64 \
  --self-contained false -p:PublishSingleFile=true -o publish
```

Use `--self-contained true -p:IncludeNativeLibrariesForSelfExtract=true` for the variant that needs no runtime. Do not enable `PublishTrimmed`: trimming breaks Windows Forms.

All five download files, the checksums and the release notes at once:

```bash
sudo apt-get install nsis zip
./build-release.sh
```

The audio backend and the UI cannot run on Linux; the manual checks are in [TESTING.md](../TESTING.md).

## Structure

| Path | Contents |
| --- | --- |
| `src/Tacita.Core` | State machine (`MuteCoordinator`), device abstraction, hotkey parser, tone synthesiser. No Windows dependency. |
| `src/Tacita.App` | Tray app: Core Audio backend (NAudio), hotkey window, settings dialog, sounds, overlay, single-instance IPC. |
| `tests/Tacita.Core.Tests` | xUnit tests for the core. |
| `assets`, `tools/make_icons.py` | Icon files and the generator (standard library only). |
| `installer/tacita.nsi` | NSIS installer, framework-dependent and self-contained. |
| `build-release.sh`, `tools/release-notes.sh` | Release files, checksums, release notes. |

## Architecture

`MuteCoordinator` serialises all device access behind one lock and raises events outside it. COM callbacks are marshalled to the UI thread, so a notification from an audio thread cannot interleave with a toggle. After every write the state is read back.

`HotkeyWindow` uses `RegisterHotKey` on a message-only window. Only the bound key is polled for release detection in push-to-talk mode.

`EndpointAudio` wraps NAudio (`MMDeviceEnumerator`, `AudioEndpointVolume`); `IMMNotificationClient` reports device changes.

`ToneSynth` (Core) renders notes to WAV bytes; `FeedbackTone` defines the styles and plays them with `SoundPlayer`.

## Icons

`assets/tacita.ico` is embedded in the exe; the tray icons are drawn at runtime. `python3 tools/make_icons.py d` regenerates everything (variants a to d; `assets/preview.html` compares them at 16 to 256 px). The generator draws the mark with signed distance functions, so no image editor is needed.

## Social preview

`node tools/make-social.mjs` renders `docs/social-preview.png` (1280x640, needs Chrome; texts and colours are in the config block at the top). Upload it under Settings > General > Social preview. Switch `variant` to `window` once there is a settings screenshot.

## Releasing

1. Set `<Version>` in `src/Tacita.App/Tacita.App.csproj`, move `[Unreleased]` in `CHANGELOG.md` and `CHANGELOG.de.md` to `## [X.Y.Z] - YYYY-MM-DD`.
2. Commit, tag `vX.Y.Z` and push the tag after approval.
3. `.github/workflows/release.yml` checks tag and version, runs the tests, builds the five files, creates a draft release with the changelog section, the download table and `SHA256SUMS.txt`, uploads everything and publishes.
4. Check the release: notes, download, `sha256sum -c SHA256SUMS.txt`, installation.

## Limitations

* Mute happens at the endpoint, so it mutes every app that uses that microphone.
* Only one capture device is controlled: the one chosen in the settings, otherwise the default device (communications role first, multimedia as fallback).
* Windows only. The core would port to PipeWire, the backend would have to be rewritten.
* Windows ignores `RegisterHotKey` while an elevated window has focus. Run Tacita elevated too if you need the hotkey there.
* A push-to-talk release can be up to 25 ms late (polling).
* The exe is not code-signed, so SmartScreen may warn.
* No deafen mode and no per-app profiles yet.
