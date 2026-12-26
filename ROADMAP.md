# Roadmap

## 0.1 Read-only MVP

- WPF shell и Fluent-подобная тема
- русская навигация
- светлая и тёмная тема
- local JSON provider
- loading и error states
- smoke checks
- документация архитектуры и угроз

## 0.2 Core Audio read path

- `IMMDeviceEnumerator` и endpoint enumeration
- чтение master volume и mute
- чтение shared-mode audio sessions
- обработка device invalidation
- fake adapter и integration harness

## 0.3 Profiles

- локальное хранилище `%LocalAppData%`
- создание, редактирование и дублирование профиля
- правила по AppUserModelId и process name
- отчёт о применимости правила
- import/export с schema validation

## 0.4 System integration

- tray host
- startup option
- global hotkeys
- device switch read path
- keyboard and Narrator audit

## 0.5 Release hardening

- MSIX packaging
- code signing pipeline
- crash-safe migration
- performance test на большом числе сессий
- light, dark и high contrast visual QA
