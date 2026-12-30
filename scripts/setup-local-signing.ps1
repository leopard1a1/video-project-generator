$ErrorActionPreference = 'Stop'

$subject = 'CN=Video Project Generator (Local)'
$signingDir = Join-Path $env:LOCALAPPDATA 'VideoProjectGenerator\signing'
$infoPath = Join-Path $signingDir 'local-signing-info.json'
$cerPath = Join-Path $signingDir 'local-code-signing.cer'
$codeSigningEku = '1.3.6.1.5.5.7.3.3'

New-Item -ItemType Directory -Force -Path $signingDir | Out-Null

function Find-LocalCodeSigningCert {
    $now = Get-Date
    return Get-ChildItem -Path Cert:\CurrentUser\My |
        Where-Object {
            $_.Subject -eq $subject -and
            $_.HasPrivateKey -and
            $_.NotBefore -le $now -and
            $_.NotAfter -gt $now -and
            (@($_.EnhancedKeyUsageList.ObjectId) -contains $codeSigningEku)
        } |
        Sort-Object NotAfter -Descending |
        Select-Object -First 1
}

$cert = Find-LocalCodeSigningCert
if (-not $cert) {
    Write-Host 'Creating current-user code signing certificate...'
    $cert = New-SelfSignedCertificate `
        -Type CodeSigningCert `
        -Subject $subject `
        -KeyAlgorithm RSA `
        -KeyLength 3072 `
        -HashAlgorithm SHA256 `
        -CertStoreLocation Cert:\CurrentUser\My `
        -NotAfter (Get-Date).AddYears(5)
    if (-not $cert) {
        throw 'Failed to create the local code signing certificate.'
    }
} else {
    Write-Host 'Reusing existing current-user code signing certificate.'
}

Export-Certificate -Cert $cert -FilePath $cerPath -Type CERT -Force | Out-Null

$rootCert = Get-ChildItem -Path Cert:\CurrentUser\Root -ErrorAction SilentlyContinue |
    Where-Object { $_.Thumbprint -eq $cert.Thumbprint } | Select-Object -First 1
if (-not $rootCert) {
    Write-Host 'Installing the certificate into the current-user Trusted Root store.'
    Write-Host 'Windows may show a security confirmation; approve it to trust the local publisher.'
    Import-Certificate -FilePath $cerPath -CertStoreLocation Cert:\CurrentUser\Root -ErrorAction Stop | Out-Null
}

$publisherCert = Get-ChildItem -Path Cert:\CurrentUser\TrustedPublisher -ErrorAction SilentlyContinue |
    Where-Object { $_.Thumbprint -eq $cert.Thumbprint } | Select-Object -First 1
if (-not $publisherCert) {
    Write-Host 'Installing the certificate into the current-user Trusted Publishers store.'
    Import-Certificate -FilePath $cerPath -CertStoreLocation Cert:\CurrentUser\TrustedPublisher -ErrorAction Stop | Out-Null
}

$rootCert = Get-ChildItem -Path Cert:\CurrentUser\Root -ErrorAction SilentlyContinue |
    Where-Object { $_.Thumbprint -eq $cert.Thumbprint } | Select-Object -First 1
$publisherCert = Get-ChildItem -Path Cert:\CurrentUser\TrustedPublisher -ErrorAction SilentlyContinue |
    Where-Object { $_.Thumbprint -eq $cert.Thumbprint } | Select-Object -First 1
if (-not $rootCert -or -not $publisherCert) {
    throw 'The local signing certificate is not trusted in both current-user stores.'
}

$sha256 = [System.Security.Cryptography.SHA256]::Create()
try {
    $sha256Fingerprint = -join ($sha256.ComputeHash($cert.RawData) | ForEach-Object { $_.ToString('x2') })
} finally {
    $sha256.Dispose()
}

$info = [ordered]@{
    Subject = $cert.Subject
    Thumbprint = $cert.Thumbprint
    Sha256Fingerprint = $sha256Fingerprint
    NotBefore = $cert.NotBefore.ToString('o')
    NotAfter = $cert.NotAfter.ToString('o')
    CertificatePath = $cerPath
    TrustedRoot = $true
    TrustedPublisher = $true
}
$info | ConvertTo-Json | Set-Content -LiteralPath $infoPath -Encoding UTF8

Write-Host ''
Write-Host 'Local code signing certificate is ready:'
Write-Host ('  Subject          : ' + $cert.Subject)
Write-Host ('  Thumbprint       : ' + $cert.Thumbprint)
Write-Host ('  SHA-256 fingerprint: ' + $sha256Fingerprint)
Write-Host ('  Valid until      : ' + $cert.NotAfter.ToString('yyyy-MM-dd HH:mm:ss'))
Write-Host ('  Public cert      : ' + $cerPath)
Write-Host ('  Info             : ' + $infoPath)
Write-Host 'Private key remains in Cert:\CurrentUser\My and is not exported.'
