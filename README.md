# Tesselware AudioProfiles
[Product page](https://tesselware.github.io/site/apps/audioprofiles/) · [Latest release](https://github.com/Tesselware/audioprofiles/releases/latest) · [Actions](https://github.com/Tesselware/audioprofiles/actions)


Премиальный Windows 11 менеджер громкости и аудиопрофилей от Tesselware Labs.

Релиз: `0.1.0`

Текущий релиз читает живое состояние Windows Core Audio и позволяет менять громкость основного устройства и mute без elevation. Профили и маршрутизация по приложениям остаются отдельным следующим шагом.

## Требования

- Windows 11 22H2 или новее, x64
- .NET SDK 8.0 или новее

Текущая среда использует WPF на .NET 8. WinUI 3 не выбран для MVP, потому что Windows App SDK workload отсутствует. Такой fallback сохраняет нативный desktop UI и не добавляет внешних runtime-зависимостей.

## Запуск

Из корня проекта:

```powershell
dotnet restore .\AudioProfiles.slnx
dotnet build .\AudioProfiles.slnx -c Debug
dotnet run --project .\src\AudioProfiles.App\AudioProfiles.App.csproj -c Debug --no-restore
```

## Проверки

```powershell
dotnet test .\AudioProfiles.slnx -c Release
```

Тесты проверяют чтение валидного JSON, ошибки повреждённого снимка, обновление ViewModel, навигацию и переключение темы.

## Portable ZIP и installer

```powershell
pwsh -File .\scripts\package.ps1
pwsh -File .\scripts\build-installer.ps1
```

Portable ZIP появляется в `release/Tesselware.AudioProfiles-0.1.0-win-x64.zip`. Установщик собирается через Inno Setup 6, если `ISCC.exe` установлен. Без Inno Setup сохраняются ZIP и исходник `installer/Tesselware.AudioProfiles.iss`.

В текущей среде Inno Setup отсутствует, поэтому `scripts/build-installer.ps1` использует 7-Zip SFX и создаёт `release/installer/Tesselware.AudioProfiles-0.1.0-setup.exe`.

## Структура

- `src/AudioProfiles.App` приложение WPF
- `tests/AudioProfiles.Tests` xUnit tests
- `scripts/publish.ps1` Release publish для win-x64
- `scripts/package.ps1` self-contained portable ZIP
- `scripts/build-installer.ps1` Inno Setup wrapper
- `scripts/layout-smoke.ps1` layout checks for 100%, 125% and 200% logical sizes
- `installer/Tesselware.AudioProfiles.iss` reproducible installer source
- `LICENSE` MIT License
- `PRIVACY.md` privacy note
- `data/audio-state.json` локальный seed
- `docs/architecture.md` техническая архитектура
- `docs/ux-ui.md` UI/UX и accessibility
- `docs/threat-model.md` threat model и MVP boundaries
- `ROADMAP.md` план следующих этапов

## Изменить локальный snapshot

Файл `data/audio-state.json` копируется в output при сборке. Некорректный JSON или отсутствие устройств намеренно показываются в интерфейсе как ошибка. Это помогает проверить failure state без изменения системного аудио.

## Ограничения

MVP не меняет громкость, не переключает устройства, не создаёт системный tray host и не использует elevation. Все эти возможности требуют отдельной проверки Core Audio adapter и security review.


