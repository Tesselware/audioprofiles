[CmdletBinding()]
param(
    [string]$Version = "0.2.0",
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Release',
    [string]$Runtime = 'win-x64',
    [switch]$SelfContained,
    [switch]$CleanOutput
)

$ErrorActionPreference = 'Stop'

$scriptRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$repoRoot = [System.IO.Path]::GetFullPath((Join-Path $scriptRoot '..'))
$projectPath = Join-Path $repoRoot 'src\AudioProfiles.App\AudioProfiles.App.csproj'
$outputRoot = [System.IO.Path]::GetFullPath((Join-Path $repoRoot "release\publish\$Runtime"))

if (-not (Test-Path -LiteralPath $projectPath)) {
    throw "Project file was not found at $projectPath"
}

if (-not $outputRoot.StartsWith($repoRoot, [System.StringComparison]::OrdinalIgnoreCase)) {
    throw "Output path is outside the project folder. Packaging stopped."
}

if ($CleanOutput -and (Test-Path -LiteralPath $outputRoot)) {
    Remove-Item -LiteralPath $outputRoot -Recurse -Force
}

New-Item -ItemType Directory -Force -Path $outputRoot | Out-Null

$selfContainedValue = if ($SelfContained) { 'true' } else { 'false' }
$publishArguments = @(
    'publish',
    $projectPath,
    '--configuration', $Configuration,
    '--runtime', $Runtime,
    '--self-contained', $selfContainedValue,
    '--output', $outputRoot,
    '-p:PublishTrimmed=false',
    "-p:Version=$Version",
    "-p:AssemblyVersion=$Version.0",
    "-p:FileVersion=$Version.0",
    '--nologo'
)

Write-Host "Publishing Tesselware AudioProfiles $Version for $Runtime"
& dotnet @publishArguments
if ($LASTEXITCODE -ne 0) {
    throw "dotnet publish failed with exit code $LASTEXITCODE"
}

Write-Host "Publish output: $outputRoot"

