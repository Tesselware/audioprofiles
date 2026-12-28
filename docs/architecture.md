# Архитектура Tesselware AudioProfiles 0.2.0

## Слои

```text
WPF shell
  -> MainViewModel and commands
  -> application write coordinator
  -> IAudioController / IAudioStateProvider
  -> NAudio WASAPI adapters
  -> Windows Core Audio

MainViewModel
  -> JsonProfileStore
  -> JsonHistoryStore
  -> JsonUserPreferencesStore
  -> %LocalAppData%\\Tesselware\\AudioProfiles
```

`Domain` содержит устройства, сессии, профили, правила, изменения истории и настройки.

`Application` управляет навигацией, загрузкой, preview, подтверждением, записью истории и undo.

`Infrastructure` содержит NAudio state provider, endpoint/session controller, atomic JSON stores, theme service, tray host и global hotkeys.

## Windows Core Audio

- `MMDeviceEnumerator` перечисляет активные render endpoints.
- `AudioEndpointVolume` читает и меняет master volume и mute.
- `AudioSessionManager.Sessions` перечисляет shared-mode sessions.
- `SimpleAudioVolume` читает и меняет громкость и mute процесса.
- `ProcessId` и индекс сессии сохраняются в snapshot для write-back.

Устройство и сессия перечитываются перед каждым write. Если сессия исчезла, контроллер возвращает ошибку, а профиль остаётся сохранённым.

`ISimpleAudioVolume` и NAudio session volume рассчитаны на shared-mode streams. Exclusive-mode streams требуют отдельного поведения endpoint API.

## Persistence

Хранилище находится в `%LocalAppData%\\Tesselware\\AudioProfiles`.

- `profiles.json` профили и правила
- `history.json` последние 100 операций
- `preferences.json` тема, tray, hotkeys и подтверждения

Профили можно создавать и редактировать в диалоге, удалять с подтверждением, экспортировать в JSON и импортировать с лимитом размера и проверкой обязательных полей.

JSON пишется во временный файл и заменяется атомарно. Повреждённые файлы поднимают `AudioDataException`, UI показывает error banner.

## Write-flow

1. Пользователь двигает slider, нажимает mute или выбирает профиль.
2. ViewModel строит `AudioChange` с before/after.
3. Профиль показывает preview с именами приложений и уровнями.
4. При включённом подтверждении пользователь подтверждает действие.
5. Controller вызывает Core Audio.
6. History store сохраняет операцию.
7. Refresh перечитывает устройства и сессии.
8. Undo применяет before values для последней операции.

## Tray и hotkeys

Tray menu открывает приложение, меняет master volume на ±5, переключает mute и закрывает процесс. Горячие клавиши по умолчанию используют `Ctrl+Alt+Up`, `Ctrl+Alt+Down` и `Ctrl+Alt+M`. Они регистрируются только после загрузки preferences и снимаются при закрытии окна.

## Ограничения

- Default device switching не выполняется.
- Launch-at-login хранится как настройка, но выключен и disabled в UI до отдельного review.
- Профили применяют правила по process name или app name. AppUserModelId будет добавлен позже.
- UI обновляет состояние через явный refresh после write. Event-driven Core Audio notifications остаются отдельным hardening шагом.

## Проверки

```powershell
dotnet build AudioProfiles.slnx -c Release
dotnet test AudioProfiles.slnx -c Release
pwsh -STA -File scripts/layout-smoke.ps1 -Configuration Release
```

## API references

- [IAudioSessionManager2](https://learn.microsoft.com/windows/desktop/api/audiopolicy/nn-audiopolicy-iaudiosessionmanager2)
- [ISimpleAudioVolume](https://learn.microsoft.com/windows/win32/api/audioclient/nn-audioclient-isimpleaudiovolume)
- [GetSimpleAudioVolume](https://learn.microsoft.com/windows/desktop/api/audiopolicy/nf-audiopolicy-iaudiosessionmanager-getsimpleaudiovolume)
