$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $PSScriptRoot
$distExe = Join-Path $root 'dist\VideoProjectGenerator.exe'
if (-not (Test-Path -LiteralPath $distExe)) {
    throw "Built executable not found: $distExe"
}

$installDir = Join-Path $env:LOCALAPPDATA 'Programs\VideoProjectGenerator'
$installExe = Join-Path $installDir 'VideoProjectGenerator.exe'
New-Item -ItemType Directory -Force -Path $installDir | Out-Null
Copy-Item -LiteralPath $distExe -Destination $installExe -Force

$sourceHash = (Get-FileHash -LiteralPath $distExe -Algorithm SHA256).Hash
$installedHash = (Get-FileHash -LiteralPath $installExe -Algorithm SHA256).Hash
if ($sourceHash -ne $installedHash) {
    throw 'Installed executable hash does not match the built executable.'
}

$sums = Join-Path $root 'dist\SHA256SUMS.txt'
if (Test-Path -LiteralPath $sums) {
    Copy-Item -LiteralPath $sums -Destination (Join-Path $installDir 'SHA256SUMS.txt') -Force
}

& (Join-Path $PSScriptRoot 'create-shortcut.ps1') -ExePath $installExe

Write-Host ('Installed: ' + $installExe)
Write-Host ('SHA-256 : ' + $installedHash.ToLowerInvariant())
