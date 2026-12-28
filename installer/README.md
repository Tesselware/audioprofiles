# Installer

Релизный установщик описан в `Tesselware.AudioProfiles.iss` для Inno Setup 6.

## Сборка

Из корня проекта:

```powershell
pwsh -File .\scripts\build-installer.ps1
```

Скрипт сначала публикует self-contained `win-x64` build и создаёт portable ZIP. При наличии `ISCC.exe` он затем собирает установщик в `release/installer`. Если Inno Setup отсутствует, используется локальный 7-Zip SFX fallback и создаётся `Tesselware.AudioProfiles-0.2.0-setup.exe`.

Можно собрать только исходник установщика без повторной публикации:

```powershell
pwsh -File .\scripts\build-installer.ps1 -SkipPackage
```

## Установка и удаление

По умолчанию приложение устанавливается в `%LocalAppData%\Programs\Tesselware AudioProfiles`. Администраторские права не требуются. Удаление выполняется через «Приложения» Windows или созданный uninstall entry.

## Ограничения

Inno Setup не входит в репозиторий. При его отсутствии 7-Zip SFX устанавливает файлы в `%LocalAppData%\Programs\Tesselware AudioProfiles`. Если нет ни Inno Setup, ни 7-Zip, скрипт сохраняет корректный `.iss` исходник и завершает portable ZIP. В текущем MVP приложение остаётся write-aware и использует локальный audio snapshot.