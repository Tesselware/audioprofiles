# Release notes 0.2.0

## Added

- Live NAudio Core Audio provider for playback endpoints and shared sessions.
- Endpoint volume and mute write-flow.
- Per-session volume and mute write-flow.
- Persistent profiles under `%LocalAppData%\\Tesselware\\AudioProfiles`.
- Profile editor, delete flow and JSON import/export with size validation.
- Profile preview, confirmation, history and undo.
- Preferences for theme, tray, hotkeys and write confirmation.
- Tray menu and global hotkeys.
- xUnit coverage for write-flow, profile application and undo.
- Portable ZIP and 7-Zip SFX installer fallback.

## Safety

- No elevation.
- No network calls or telemetry.
- No registry writes for startup.
- Default-device switching remains disabled.
- Exclusive-mode streams may not support per-session writes.
