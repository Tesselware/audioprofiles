[CmdletBinding()]
param(
    [string]$Version = "0.2.0",
    [string]$Runtime = 'win-x64',
    [switch]$SkipPackage
)

$ErrorActionPreference = 'Stop'

$scriptRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$repoRoot = [System.IO.Path]::GetFullPath((Join-Path $scriptRoot '..'))
$packageScript = Join-Path $scriptRoot 'package.ps1'
$publishRoot = [System.IO.Path]::GetFullPath((Join-Path $repoRoot "release\publish\$Runtime"))
$installerRoot = [System.IO.Path]::GetFullPath((Join-Path $repoRoot 'release\installer'))
$issPath = Join-Path $repoRoot 'installer\Tesselware.AudioProfiles.iss'

if (-not $SkipPackage) {
    & $packageScript -Runtime $Runtime
    if ($LASTEXITCODE -ne 0) {
        throw "Package step failed with exit code $LASTEXITCODE"
    }
}

New-Item -ItemType Directory -Force -Path $installerRoot | Out-Null

$compilerCandidates = @(
    (Get-Command iscc.exe -ErrorAction SilentlyContinue).Source,
    'C:\Program Files (x86)\Inno Setup 6\ISCC.exe',
    'C:\Program Files\Inno Setup 6\ISCC.exe'
) | Where-Object { $_ -and (Test-Path -LiteralPath $_) } | Select-Object -Unique

if ($compilerCandidates.Count -eq 0) {
    $sevenZipCandidates = @(
        (Get-Command 7z.exe -ErrorAction SilentlyContinue).Source,
        'C:\Program Files\7-Zip\7z.exe',
        'C:\Program Files (x86)\7-Zip\7z.exe'
    ) | Where-Object { $_ -and (Test-Path -LiteralPath $_) } | Select-Object -Unique
    $sfxCandidates = @(
        'C:\Program Files\7-Zip\7z.sfx',
        'C:\Program Files (x86)\7-Zip\7z.sfx'
    ) | Where-Object { Test-Path -LiteralPath $_ }

    if ($sevenZipCandidates.Count -eq 0 -or $sfxCandidates.Count -eq 0) {
        Write-Warning 'Inno Setup and 7-Zip SFX were not found. The .iss source remains available in installer/. The portable ZIP is the release artifact.'
        exit 0
    }

    $sevenZip = $sevenZipCandidates | Select-Object -First 1
    $sfxModule = $sfxCandidates | Select-Object -First 1
    $payloadPath = Join-Path $installerRoot "Tesselware.AudioProfiles-$Version-payload.7z"
    $configPath = Join-Path $installerRoot "Tesselware.AudioProfiles-$Version-sfx-config.txt"
    $setupPath = Join-Path $installerRoot "Tesselware.AudioProfiles-$Version-setup.exe"

    if (Test-Path -LiteralPath $payloadPath) { Remove-Item -LiteralPath $payloadPath -Force }
    if (Test-Path -LiteralPath $configPath) { Remove-Item -LiteralPath $configPath -Force }
    if (Test-Path -LiteralPath $setupPath) { Remove-Item -LiteralPath $setupPath -Force }

    & $sevenZip a -t7z -mx=9 $payloadPath (Join-Path $publishRoot '*') | Out-Host
    if ($LASTEXITCODE -ne 0) {
        throw "7-Zip payload creation failed with exit code $LASTEXITCODE"
    }

    @"
;!@Install@!UTF-8!
Title="Tesselware AudioProfiles $Version"
InstallPath="%LOCALAPPDATA%\Programs\Tesselware AudioProfiles"
GUIMode="1"
;!@InstallEnd@!
"@ | Set-Content -Encoding UTF8 $configPath

    $sfxBytes = [System.IO.File]::ReadAllBytes($sfxModule)
    $configBytes = [System.Text.Encoding]::UTF8.GetBytes((Get-Content -Raw $configPath))
    $payloadBytes = [System.IO.File]::ReadAllBytes($payloadPath)
    $combinedBytes = New-Object byte[] ($sfxBytes.Length + $configBytes.Length + $payloadBytes.Length)
    [System.Array]::Copy($sfxBytes, 0, $combinedBytes, 0, $sfxBytes.Length)
    [System.Array]::Copy($configBytes, 0, $combinedBytes, $sfxBytes.Length, $configBytes.Length)
    [System.Array]::Copy($payloadBytes, 0, $combinedBytes, $sfxBytes.Length + $configBytes.Length, $payloadBytes.Length)
    [System.IO.File]::WriteAllBytes($setupPath, $combinedBytes)

    Remove-Item -LiteralPath $payloadPath -Force
    Remove-Item -LiteralPath $configPath -Force
    Write-Host "7-Zip SFX installer output: $setupPath"
    exit 0
}

$compiler = $compilerCandidates | Select-Object -First 1
& $compiler "/DAppVersion=$Version" "/DSourceDir=$publishRoot" "/DOutputDir=$installerRoot" $issPath
if ($LASTEXITCODE -ne 0) {
    throw "Inno Setup failed with exit code $LASTEXITCODE"
}

Write-Host "Installer output: $installerRoot"

