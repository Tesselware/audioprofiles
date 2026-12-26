# Архитектура Tesselware AudioProfiles

Статус: MVP 0.1

## Текущая реализация

MVP использует WPF на .NET 8. Такой вариант доступен в текущей среде без Windows App SDK workload и позволяет сохранить нативное desktop-окно, keyboard navigation и два режима темы.

```text
AudioProfiles.slnx
  src/AudioProfiles.App
    Domain/             модели снимка, устройств, сессий и профилей
    Application/        ViewModel, команды, состояние экранов
    Infrastructure/     локальный JSON provider и ThemeService
    Themes/             light и dark ResourceDictionary
    MainWindow.xaml     Fluent-подобный Windows 11 shell
  tests/AudioProfiles.Tests
    Program.cs          smoke и domain checks без внешнего test runner
  data/audio-state.json seed для локального read-only режима
```

## Слои

`Domain` содержит простые модели данных без зависимости от WPF. Модели описывают устройства, аудиосессии, профили и настройки пользователя.

`Application` хранит `MainViewModel`, команды навигации и загрузки, преобразование состояния в счётчики и понятные статусы для интерфейса.

`Infrastructure` реализует `IReadOnlyAudioStateProvider` через `LocalSnapshotAudioStateProvider`. Provider читает JSON, проверяет схему и сообщает ошибку, если файл отсутствует или не содержит устройств. `ThemeService` меняет ResourceDictionary приложения.

`App` создаёт зависимости, открывает главное окно и запускает загрузку снимка после показа окна.

## Поток данных MVP

```text
data/audio-state.json
        -> LocalSnapshotAudioStateProvider
        -> MainViewModel.RefreshAsync
        -> ObservableCollection<Device, Session, Profile>
        -> MainWindow.xaml bindings
```

Обновление имеет явное loading state. Ошибка provider отображается в баннере и не закрывает окно. Основное устройство выбирается по `defaultOutputDeviceId`, затем по `isDefault`.

## План Windows Core Audio adapter

Read-only MVP не обращается к системному микшеру. Для следующего этапа предусмотрена отдельная реализация `IReadOnlyAudioStateProvider` и event bridge.

- `IMMDeviceEnumerator` перечисляет endpoint устройства.
- `IAudioEndpointVolume` читает master volume и mute для endpoint.
- `IAudioSessionManager2` получает аудиосессии устройства.
- `ISimpleAudioVolume` читает master volume и mute отдельной сессии.
- `IMMNotificationClient` отслеживает подключение и отключение устройств.
- `IAudioSessionNotification` и `IAudioSessionEvents` отслеживают появление сессий и изменения состояния.

COM-вызовы должны находиться в `AudioProfiles.Audio.Windows`, вне ViewModel. Нужен отдельный worker с явным COM apartment, преобразованием HRESULT и корректным освобождением COM-объектов. UI получает immutable snapshot через очередь событий.

Ограничения API учитываются в модели. `ISimpleAudioVolume` работает с shared-mode сессиями. Exclusive-mode потоки требуют отдельного поведения endpoint API. Исчезнувшее устройство должно оставаться в профиле с признаком недоступности.

## Данные и хранение

На этапе подключения реальных устройств формат снимка становится внутренним DTO. Пользовательские профили будут храниться отдельно в `%LocalAppData%\\Tesselware\\AudioProfiles` с `schemaVersion`, атомарной записью через временный файл и backup перед миграцией.

Первая версия не требует учётной записи, сервера или телеметрии. Импорт и экспорт профилей используют JSON с проверкой размера, версии и обязательных полей.

## Сборка и распространение

Основная ветка сборки рассчитана на MSIX для Windows 11. Для ранних тестов достаточно framework-dependent WPF build и запуск `dotnet run`. Unpackaged publishing может использоваться как ZIP fallback, если package identity пока не нужна.

## Проверки

- `dotnet build AudioProfiles.slnx -c Debug`
- `dotnet run --project tests/AudioProfiles.Tests/AudioProfiles.Tests.csproj -c Debug`
- сценарий повреждённого JSON должен показывать error banner и сохранять окно работоспособным
- сценарий отсутствующего файла должен показывать понятную локальную ошибку

## Ссылки на API

- [IAudioSessionManager2](https://learn.microsoft.com/windows/desktop/api/audiopolicy/nn-audiopolicy-iaudiosessionmanager2)
- [ISimpleAudioVolume](https://learn.microsoft.com/windows/win32/api/audioclient/nn-audioclient-isimpleaudiovolume)
- [GetSimpleAudioVolume](https://learn.microsoft.com/windows/desktop/api/audiopolicy/nf-audiopolicy-iaudiosessionmanager-getsimpleaudiovolume)
- [Unpackaged WinUI distribution](https://learn.microsoft.com/windows/apps/package-and-deploy/unpackage-winui-app)
