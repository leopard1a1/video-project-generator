param(
    [string]$TemplateReadme = ''
)

$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $PSScriptRoot
$candidates = @(
    'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe',
    'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe'
)
$csc = $candidates | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
if (-not $csc) {
    throw '.NET Framework 4.x csc.exe was not found.'
}

$bin = Join-Path $PSScriptRoot 'bin'
New-Item -ItemType Directory -Force -Path $bin | Out-Null
$testExe = Join-Path $bin 'VideoProjectGeneratorTests.exe'
$sources = @(Get-ChildItem -LiteralPath (Join-Path $root 'src\Core') -Filter '*.cs' | ForEach-Object { $_.FullName })
$sources += (Join-Path $PSScriptRoot 'VideoProjectGeneratorTests.cs')
$resource = Join-Path $root 'templates\default-template.json'

$compilerArgs = @(
    '/nologo',
    '/target:exe',
    '/optimize+',
    '/platform:anycpu',
    '/codepage:65001',
    "/out:$testExe",
    '/reference:System.dll',
    '/reference:System.Core.dll',
    '/reference:System.Runtime.Serialization.dll',
    "/resource:$resource,VideoProjectGenerator.DefaultTemplate.json"
) + $sources

& $csc @compilerArgs
if ($LASTEXITCODE -ne 0) {
    exit $LASTEXITCODE
}

if ($TemplateReadme) {
    & $testExe $TemplateReadme
} else {
    & $testExe
}
exit $LASTEXITCODE
