# Refresh team appsettings in dist folder and rebuild ZIP (no dotnet publish).
# Use when Release build already exists but ZIP had localhost/1234.
#
# Usage:
#   powershell -ExecutionPolicy Bypass -File tools/repack-team-zip.ps1
#   powershell -ExecutionPolicy Bypass -File tools/repack-team-zip.ps1 -ServerHost 192.168.0.188

param(
    [string]$ServerHost,
    [int]$PostgresPort = 5433,
    [string]$PostgresPassword,
    [string]$PostgresDatabase = "patternpro",
    [string]$PostgresUser = "postgres"
)

$ErrorActionPreference = "Stop"
$repoRoot = Split-Path $PSScriptRoot -Parent
$distRoot = Join-Path $repoRoot "dist"
$folderName = "PatternPro-Desktop-win-x64"
$outDir = Join-Path $distRoot $folderName
$zipPath = Join-Path $distRoot "PatternPro-Desktop-1.0-win-x64.zip"
$releaseDir = Join-Path $repoRoot "PatternPro.Desktop/bin/Release/net8.0-windows10.0.19041.0/win10-x64"
$devSettings = Join-Path $repoRoot "Pattern.Web/appsettings.Development.json"

if (-not $ServerHost) {
    $ServerHost = & (Join-Path $PSScriptRoot "allow-lan-postgres.ps1") -ShowIpOnly
    if (-not $ServerHost) { throw "Could not detect LAN IP. Pass -ServerHost." }
}

if ([string]::IsNullOrWhiteSpace($PostgresPassword) -and (Test-Path $devSettings)) {
    $dev = Get-Content $devSettings -Raw | ConvertFrom-Json
    $conn = [string]$dev.ConnectionStrings.Postgres
    if ($conn -match 'Password=([^;]+)') { $PostgresPassword = $Matches[1] }
}
if ([string]::IsNullOrWhiteSpace($PostgresPassword)) {
    throw "PostgresPassword required (or set Pattern.Web/appsettings.Development.json)."
}

Get-Process -Name PatternPro.Desktop -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
Start-Sleep -Seconds 2

if (-not (Test-Path $outDir)) { New-Item -ItemType Directory -Force -Path $outDir | Out-Null }

if (Test-Path $releaseDir) {
    Write-Host "Syncing Release build -> $outDir" -ForegroundColor Cyan
    robocopy $releaseDir $outDir /MIR /XD "*.WebView2" /NFL /NDL /NJH /NJS /nc /ns /np | Out-Null
    if ($LASTEXITCODE -ge 8) { throw "robocopy failed with exit $LASTEXITCODE" }
} elseif (-not (Test-Path (Join-Path $outDir "PatternPro.Desktop.exe"))) {
    throw "No Release build at $releaseDir and no exe in $outDir. Run dotnet publish first."
}

$conn = "Host=$ServerHost;Port=$PostgresPort;Database=$PostgresDatabase;Username=$PostgresUser;Password=$PostgresPassword"
$settings = @{
    Logging = @{
        LogLevel = @{
            Default = "Information"
            "Microsoft.AspNetCore" = "Warning"
        }
    }
    ConnectionStrings = @{ Postgres = $conn }
}
$json = $settings | ConvertTo-Json -Depth 5

foreach ($name in @("appsettings.Development.json", "appsettings.Development.example.json")) {
    $p = Join-Path $outDir $name
    if (Test-Path $p) { Remove-Item -Force $p }
}

Set-Content -Path (Join-Path $outDir "appsettings.json") -Value $json -Encoding UTF8
Set-Content -Path (Join-Path $outDir "appsettings.Team.json") -Value $json -Encoding UTF8

@(
    "PatternPro Desktop 1.0 (team package)"
    "Built: $(Get-Date -Format o)"
    "Server: ${ServerHost}:${PostgresPort}"
) | Set-Content -Path (Join-Path $outDir "VERSION.txt") -Encoding UTF8

foreach ($src in @(
        @{ From = "docs/DELIVERY_HANDOVER.md"; To = "DELIVERY_HANDOVER.md" }
        @{ From = "docs/MULTI_PC_SETUP.md"; To = "MULTI_PC_SETUP.md" }
        @{ From = "dist/HANDOVER_SEND_WITH_ZIP.txt"; To = "HANDOVER_SEND_WITH_ZIP.txt" }
    )) {
    $from = Join-Path $repoRoot $src.From
    if (Test-Path $from) {
        Copy-Item $from (Join-Path $outDir $src.To) -Force
    }
}

Get-Process -Name PatternPro.Desktop -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
Start-Sleep -Seconds 2
if (Test-Path $zipPath) { Remove-Item -Force $zipPath }
Compress-Archive -Path (Join-Path $outDir "*") -DestinationPath $zipPath -Force

Write-Host ""
Write-Host "Team folder: $outDir" -ForegroundColor Green
Write-Host "Team ZIP:    $zipPath" -ForegroundColor Green
Write-Host "Host=$ServerHost (verify not localhost)" -ForegroundColor Yellow
Write-Host ""

if ($json -match "Admin@123" -or $json -match "Host=localhost") {
    throw "Config still looks like dev defaults. Fix and rerun."
}
