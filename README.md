<p align="center">
  <img src="https://raw.githubusercontent.com/Tesselware/.github/main/assets/tesselware-mark.svg" width="72" alt="Tesselware" />
</p>
# Tesselware AudioProfiles
[Product page](https://tesselware.github.io/site/apps/audioprofiles/) · [Latest release](https://github.com/Tesselware/audioprofiles/releases/latest)

Tesselware AudioProfiles 0.2.0 is a Windows 11 Fluent desktop volume manager built around Windows Core Audio.

## Release 0.2.0

- Reads live playback devices and shared audio sessions through NAudio WASAPI adapters.
- Changes endpoint volume and mute without elevation.
- Changes per-application session volume and mute.
- Stores profile definitions, history and preferences under `%LocalAppData%\\Tesselware\\AudioProfiles`.
- Applies profiles with preview, confirmation, history and undo.
- Creates, edits, deletes, imports and exports profiles from the UI.
- Provides a tray menu and global hotkeys for volume and mute.
- Keeps launch-at-login disabled until a separate system startup review.

## Requirements

- Windows 11 22H2 or newer, x64
- .NET 8 Windows Desktop Runtime for framework-dependent builds
- Self-contained portable ZIP includes the runtime

The app uses WPF on .NET 8. WinUI 3 was not selected because the Windows App SDK workload is unavailable in the current build environment.

## Run from source

```powershell
dotnet restore .\\AudioProfiles.slnx
dotnet build .\\AudioProfiles.slnx -c Debug
dotnet run --project .\\src\\AudioProfiles.App\\AudioProfiles.App.csproj -c Debug --no-restore
```

## Test and layout checks

```powershell
dotnet test .\\AudioProfiles.slnx -c Release
pwsh -STA -File .\\scripts\\layout-smoke.ps1 -Configuration Release
```

The test suite covers persistence seams, malformed data, navigation, write-flow, profile application and undo. Layout smoke checks logical 100%, 125% and 200% window sizes.

## Portable ZIP and installer

```powershell
pwsh -File .\\scripts\\package.ps1
pwsh -File .\\scripts\\build-installer.ps1
```

Artifacts are written to `release/Tesselware.AudioProfiles-0.2.0-win-x64.zip` and `release/installer/Tesselware.AudioProfiles-0.2.0-setup.exe`. Inno Setup is preferred. The current environment uses the 7-Zip SFX fallback.

## Structure

- `src/AudioProfiles.App` WPF application
- `tests/AudioProfiles.Tests` xUnit tests
- `scripts/publish.ps1` Release publish for win-x64
- `scripts/package.ps1` self-contained portable ZIP
- `scripts/build-installer.ps1` installer builder
- `scripts/layout-smoke.ps1` logical DPI layout checks
- `installer/Tesselware.AudioProfiles.iss` Inno Setup source
- `data/audio-state.json` test fixture
- `docs/architecture.md` current architecture
- `docs/ux-ui.md` UI and accessibility plan
- `docs/threat-model.md` threat model and write boundaries
- `docs/visual-qa.md` visual QA record
- `RELEASE_NOTES.md` release notes

## Safety boundaries

Write actions are local and visible. Profile apply shows a preview, asks for confirmation by default, records changes and supports undo. Core Audio uses shared-mode session APIs. Exclusive-mode streams may not accept per-session changes. The app does not switch the default device or enable launch-at-login in this release.

The privacy policy is in [PRIVACY.md](PRIVACY.md). The project is MIT licensed.

