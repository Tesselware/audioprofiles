[CmdletBinding()]
param(
    [string]$Version = "0.2.0",
    [string]$Runtime = 'win-x64',
    [switch]$FrameworkDependent
)

$ErrorActionPreference = 'Stop'

$scriptRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$repoRoot = [System.IO.Path]::GetFullPath((Join-Path $scriptRoot '..'))
$publishScript = Join-Path $scriptRoot 'publish.ps1'
$publishRoot = [System.IO.Path]::GetFullPath((Join-Path $repoRoot "release\publish\$Runtime"))
$releaseRoot = [System.IO.Path]::GetFullPath((Join-Path $repoRoot 'release'))
$zipPath = Join-Path $releaseRoot "Tesselware.AudioProfiles-$Version-$Runtime.zip"

if (-not $publishScript.StartsWith($repoRoot, [System.StringComparison]::OrdinalIgnoreCase)) {
    throw "Publish script is outside the project folder. Packaging stopped."
}

$publishParameters = @{
    Runtime = $Runtime
    SelfContained = (-not $FrameworkDependent)
    CleanOutput = $true
}
& $publishScript @publishParameters
if ($LASTEXITCODE -ne 0) {
    throw "Publish step failed with exit code $LASTEXITCODE"
}

if (-not (Test-Path -LiteralPath $publishRoot)) {
    throw "Publish output was not created at $publishRoot"
}

New-Item -ItemType Directory -Force -Path $releaseRoot | Out-Null
@"
Tesselware AudioProfiles $Version
Portable build for Windows 11, $Runtime

Run Tesselware.AudioProfiles.exe.
The build is read-only and uses a local audio snapshot.
"@ | Set-Content -Encoding UTF8 (Join-Path $publishRoot 'Tesselware AudioProfiles.txt')

if (Test-Path -LiteralPath $zipPath) {
    Remove-Item -LiteralPath $zipPath -Force
}
Add-Type -AssemblyName System.IO.Compression.FileSystem
[System.IO.Compression.ZipFile]::CreateFromDirectory(
    $publishRoot,
    $zipPath,
    [System.IO.Compression.CompressionLevel]::Optimal,
    $false)

Write-Host "Portable ZIP: $zipPath"

