param(
    [switch]$SkipSign,
    [switch]$RequireSignature,
    [string]$Thumbprint = '',
    [string]$PfxPath = '',
    [string]$TimestampServer = ''
)

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$candidates = @(
    'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe',
    'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe'
)
$csc = $candidates | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
if (-not $csc) {
    throw '.NET Framework 4.x csc.exe was not found.'
}
if ($SkipSign -and $RequireSignature) {
    throw '-SkipSign and -RequireSignature cannot be used together.'
}

$dist = Join-Path $root 'dist'
New-Item -ItemType Directory -Force -Path $dist | Out-Null
$out = Join-Path $dist 'VideoProjectGenerator.exe'
$templateResource = Join-Path $root 'templates\default-template.json'
$iconPath = Join-Path $root 'assets\app.ico'
if (-not (Test-Path -LiteralPath $templateResource)) {
    throw "Default template resource not found: $templateResource"
}
if (-not (Test-Path -LiteralPath $iconPath)) {
    throw "Application icon not found: $iconPath"
}
$sources = @(Get-ChildItem -LiteralPath (Join-Path $root 'src') -Recurse -Filter '*.cs' | ForEach-Object { $_.FullName })

$compilerArgs = @(
    '/nologo',
    '/target:winexe',
    '/optimize+',
    '/platform:anycpu',
    '/codepage:65001',
    '/debug-',
    "/out:$out",
    "/win32icon:$iconPath",
    '/reference:System.dll',
    '/reference:System.Core.dll',
    '/reference:System.Drawing.dll',
    '/reference:System.Windows.Forms.dll',
    '/reference:System.Runtime.Serialization.dll',
    "/resource:$templateResource,VideoProjectGenerator.DefaultTemplate.json",
    "/resource:$iconPath,VideoProjectGenerator.app.ico"
) + $sources

& $csc @compilerArgs
if ($LASTEXITCODE -ne 0) {
    throw "Build failed. csc exit code: $LASTEXITCODE"
}

$signed = $false
if ($SkipSign) {
    Write-Warning 'Signing skipped as requested (-SkipSign). The output executable is unsigned.'
} else {
    $infoPath = Join-Path $env:LOCALAPPDATA 'VideoProjectGenerator\signing\local-signing-info.json'
    $hasSigningInput = (Test-Path -LiteralPath $infoPath) -or $Thumbprint -or $PfxPath
    if (-not $hasSigningInput) {
        $localCert = Get-ChildItem -Path Cert:\CurrentUser\My -ErrorAction SilentlyContinue |
            Where-Object {
                $_.Subject -eq 'CN=Video Project Generator (Local)' -and
                $_.HasPrivateKey -and
                $_.NotAfter -gt (Get-Date) -and
                (@($_.EnhancedKeyUsageList.ObjectId) -contains '1.3.6.1.5.5.7.3.3')
            } |
            Select-Object -First 1
        if ($localCert) {
            $hasSigningInput = $true
        }
    }
    if ($hasSigningInput) {
        $signScript = Join-Path $root 'scripts\sign.ps1'
        $signArgs = @{ ExePath = $out }
        if ($Thumbprint) { $signArgs.Thumbprint = $Thumbprint }
        if ($PfxPath) { $signArgs.PfxPath = $PfxPath }
        if ($TimestampServer) { $signArgs.TimestampServer = $TimestampServer }
        & $signScript @signArgs
        if ($LASTEXITCODE -ne 0) {
            throw "Signing script failed with exit code $LASTEXITCODE"
        }
        $verification = Get-AuthenticodeSignature -LiteralPath $out
        if ($verification.Status -ne 'Valid') {
            throw ('Signing verification failed: ' + $verification.Status + ' ' + $verification.StatusMessage)
        }
        $signed = $true
    } else {
        Write-Warning 'No local signing certificate or signing parameters were found. The output executable is unsigned; run scripts\setup-local-signing.ps1 first.'
    }
}

if ($RequireSignature -and -not $signed) {
    throw 'A valid code signature is required, but signing was not performed successfully.'
}

Write-Host "Built: $out"
if ($signed) {
    $finalSignature = Get-AuthenticodeSignature -LiteralPath $out
    Write-Host ("Signature: " + $finalSignature.Status + " (" + $finalSignature.SignerCertificate.Subject + ")")
}
