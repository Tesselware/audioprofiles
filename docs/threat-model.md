# Threat model 0.2.0

## Assets

- Core Audio endpoint and session state
- User profile rules and local history
- Preferences and tray behavior
- Stability of the audio service boundary

## Trust boundaries

```text
User action
  -> WPF controls and preview
  -> ViewModel write coordinator
  -> NAudio adapter
  -> Windows Core Audio

Local JSON
  -> atomic store
  -> application state
```

There is no network boundary or telemetry channel.

## Threats and mitigations

| Threat | Mitigation |
| --- | --- |
| Accidental volume change | Preview, confirmation by default, history and undo |
| Malformed local JSON | Schema validation, clear error banner, atomic writes |
| Session disappears between preview and write | Re-resolve session, fail the operation, keep profile intact |
| Device invalidation | Refresh after writes and user-visible error state |
| Process name mismatch | Preview lists affected sessions before write |
| Excessive privileges | `asInvoker`, no elevation, local app data only |
| Hidden persistence | Preferences, profiles and history use explicit local files |
| Hotkey collision | Register only three fixed IDs and unregister on close |
| Exclusive-mode incompatibility | Shared-mode limitation documented and surfaced as write error |
| Startup side effect | Launch-at-login is disabled and not registered in this release |

## Write boundaries

- endpoint volume and mute are allowed
- shared audio session volume and mute are allowed
- default device switching is out of scope
- launch-at-login is out of scope
- no registry or scheduled-task writes are performed
- no network calls are performed

## Recovery

Each write records before and after values. Undo replays before values through the same controller. JSON updates use temporary files and replacement. A failed write does not remove a profile or history entry.
