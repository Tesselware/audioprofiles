# Release 0.2.0

Этот каталог содержит артефакты локальной сборки Tesselware AudioProfiles.

## Portable ZIP

```powershell
pwsh -File .\scripts\package.ps1
```

Результат появляется в `release/Tesselware.AudioProfiles-0.2.0-win-x64.zip`. Self-contained build не требует установленного .NET runtime.

## Installer

```powershell
pwsh -File .\scripts\build-installer.ps1
```

При установленном Inno Setup 6 результат появляется в `release/installer`. Без Inno Setup остаётся portable ZIP и исходник `installer/Tesselware.AudioProfiles.iss`.

## Содержимое

Артефакт запускает `Tesselware.AudioProfiles.exe` и содержит локальный runtime. Приложение изменяет громкость только после действия пользователя и не требует elevation.