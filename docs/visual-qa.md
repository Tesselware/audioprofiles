# Visual QA 0.2.0

Дата проверки: 26.12.2026

## Среда

- Windows 11, build 10.0.26100
- WPF на .NET 8
- Release build `win-x64`
- Главный размер окна: 1240 × 820
- Минимальный размер окна: 980 × 660

## Проверено вручную через computer-use

| Состояние | Результат | Наблюдение |
| --- | --- | --- |
| Главное окно в светлой теме | Пройдено | Шапка, навигация, карточки и master volume видны без обрезки |
| Главное окно в тёмной теме | Пройдено | Контраст текста, teal accent и границы карточек сохраняются |
| Навигация «Обзор» | Пройдено | Заголовок раздела и содержимое обновляются |
| Навигация «Профили» | Пройдено | Показываются 3 профиля, disabled preview buttons не выглядят активными |
| Навигация «Устройства» | Пройдено | Показываются 3 устройства, типы отображаются по-русски |
| Навигация «Настройки» | Пройдено | Переключение темы доступно из экрана |
| Portable EXE | Пройдено | `release/publish/win-x64/Tesselware.AudioProfiles.exe` открыл главное окно и загрузил snapshot |
| Клавиатурный Tab order | Пройдено | Фокус переходит с theme button на refresh и «Все профили» без ловушки |
| История и undo | Пройдено | Раздел истории и кнопка отмены доступны после write-flow |
| Настройки и tray | Пройдено | preferences загружаются из LocalAppData, tray и hotkeys настраиваются |
| Profiles create/edit/apply | Smoke | Диалог, сохранение, preview и apply прошли Release build и automated flow checks |
| Accessible names | Пройдено | Навигация и верхние кнопки имеют читаемые имена в accessibility tree |

После QA добавлен явный focus ring для `NavButtonStyle` и `TopButtonStyle` в светлой и тёмной темах. Кнопки просмотра профилей оставлены disabled до появления Core Audio adapter, чтобы не было пустого действия.

В 0.2.0 preview-кнопки профилей заменены на рабочее `Применить`. Для каждой операции записываются before/after значения, а последнее изменение доступно в разделе «История».

## Масштаб и размеры

Для безопасной проверки без изменения глобального Windows Display Scaling выполнен `scripts/layout-smoke.ps1` в STA-процессе. Скрипт показывает окно и проверяет layout при логических коэффициентах 1.0, 1.25 и 2.0.

```text
1.0x   requested 1240 × 820   actual 1240 × 820
1.25x  requested 992 × 656    actual 992 × 660
2.0x   requested 620 × 410    actual 980 × 660
```

При 1.25x высота корректно ограничивается `MinHeight=660`. При 2.0x окно сохраняет `MinWidth=980` и `MinHeight=660`, а контент прокручивается через ScrollViewer.

## Автоматические состояния

- Loading overlay проверяется через `LocalSnapshotAudioStateProvider` с задержкой чтения.
- Повреждённый JSON показывает `AudioDataException` и error banner через ViewModel.
- Snapshot без устройств отклоняется отдельным тестом.
- `dotnet test` обнаруживает и выполняет 5 xUnit тестов.

## Ограничения проверки

Глобальная настройка Windows DPI не изменялась, поэтому 125% и 200% проверены как логические размеры WPF layout, а не как отдельные системные профили монитора. Это сохраняет пользовательскую среду без временных изменений. Полный high contrast pass и проверка Narrator требуют отдельного ручного сеанса.

В текущей desktop-сессии computer-use не всегда возвращал accessibility tree для AudioProfiles из-за нескольких одновременно открытых Tesselware окон. Для профилей использованы кодовой smoke-flow, Release запуск и xUnit checks. Ручной кликовый pass диалога профиля остаётся отдельной проверкой.

## Команды QA

```powershell
dotnet build .\AudioProfiles.slnx -c Release
dotnet test .\AudioProfiles.slnx -c Release
pwsh -STA -File .\scripts\layout-smoke.ps1 -Configuration Release
pwsh -File .\scripts\package.ps1
pwsh -File .\scripts\build-installer.ps1
& 'C:\Program Files\7-Zip\7z.exe' t .\release\installer\Tesselware.AudioProfiles-0.2.0-setup.exe
```