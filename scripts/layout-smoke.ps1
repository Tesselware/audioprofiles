[CmdletBinding()]
param(
    [string]$Configuration = 'Release'
)

$ErrorActionPreference = 'Stop'
$scriptRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$repoRoot = [System.IO.Path]::GetFullPath((Join-Path $scriptRoot '..'))
$outputRoot = Join-Path $repoRoot "src\AudioProfiles.App\bin\$Configuration\net8.0-windows"
$assemblyPath = Join-Path $outputRoot 'Tesselware.AudioProfiles.dll'
$snapshotPath = Join-Path $outputRoot 'data\audio-state.json'

if (-not (Test-Path -LiteralPath $assemblyPath)) {
    throw "Build the app before running layout-smoke.ps1"
}

[System.Reflection.Assembly]::LoadFrom($assemblyPath) | Out-Null
$app = [Tesselware.AudioProfiles.App]::new()
$app.InitializeComponent()
$provider = [Tesselware.AudioProfiles.Infrastructure.LocalSnapshotAudioStateProvider]::new($snapshotPath, [System.TimeSpan]::Zero)
$viewModel = [Tesselware.AudioProfiles.Application.MainViewModel]::new($provider, [Tesselware.AudioProfiles.Infrastructure.ThemeService]::new())
$window = [Tesselware.AudioProfiles.MainWindow]::new($viewModel)
$window.Show()

foreach ($scale in @(1.0, 1.25, 2.0)) {
    $width = [Math]::Round(1240 / $scale, 0)
    $height = [Math]::Round(820 / $scale, 0)
    $window.Width = $width
    $window.Height = $height
    $window.Measure([System.Windows.Size]::new($width, $height))
    $window.Arrange([System.Windows.Rect]::new(0, 0, $width, $height))
    $window.UpdateLayout()
    [pscustomobject]@{
        Scale = "$scale`x"
        RequestedWidth = $width
        RequestedHeight = $height
        ActualWidth = [Math]::Round($window.ActualWidth, 0)
        ActualHeight = [Math]::Round($window.ActualHeight, 0)
        MinWidth = $window.MinWidth
        MinHeight = $window.MinHeight
    } | ConvertTo-Json -Compress
}

$window.Close()
$app.Shutdown()
