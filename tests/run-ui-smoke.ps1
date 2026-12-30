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
$testExe = Join-Path $bin 'VideoProjectGeneratorUiTests.exe'
$sources = @(Get-ChildItem -LiteralPath (Join-Path $root 'src\Core') -Filter '*.cs' | ForEach-Object { $_.FullName })
$sources += (Join-Path $root 'src\AppIcon.cs')
$sources += (Join-Path $root 'src\AssemblyInfo.cs')
$sources += (Join-Path $root 'src\TrayIconController.cs')
$sources += (Join-Path $root 'src\MainForm.cs')
$sources += (Join-Path $root 'src\TemplateEditorForm.cs')
$sources += (Join-Path $root 'src\SyncPreviewForm.cs')
$sources += (Join-Path $PSScriptRoot 'UiSmokeTests.cs')
$resource = Join-Path $root 'templates\default-template.json'
$icon = Join-Path $root 'assets\app.ico'

$compilerArgs = @(
    '/nologo',
    '/target:exe',
    '/optimize+',
    '/platform:anycpu',
    '/codepage:65001',
    "/out:$testExe",
    "/win32icon:$icon",
    '/reference:System.dll',
    '/reference:System.Core.dll',
    '/reference:System.Drawing.dll',
    '/reference:System.Windows.Forms.dll',
    '/reference:System.Runtime.Serialization.dll',
    "/resource:$resource,VideoProjectGenerator.DefaultTemplate.json",
    "/resource:$icon,VideoProjectGenerator.app.ico"
) + $sources

& $csc @compilerArgs
if ($LASTEXITCODE -ne 0) {
    exit $LASTEXITCODE
}

& $testExe (Join-Path $bin 'ui-screens')
exit $LASTEXITCODE
