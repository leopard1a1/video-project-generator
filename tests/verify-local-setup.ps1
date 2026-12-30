$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$root = Split-Path -Parent $PSScriptRoot
$exe = Join-Path $root 'dist\VideoProjectGenerator.exe'
$installedExe = Join-Path $env:LOCALAPPDATA 'Programs\VideoProjectGenerator\VideoProjectGenerator.exe'
$ico = Join-Path $root 'assets\app.ico'
$infoPath = Join-Path $env:LOCALAPPDATA 'VideoProjectGenerator\signing\local-signing-info.json'
$failures = 0

function Check {
    param([bool]$Condition, [string]$Name)
    if ($Condition) {
        Write-Host ('  [通过] ' + $Name)
    } else {
        $script:failures++
        Write-Host ('  [失败] ' + $Name)
    }
}

function Get-Sha256Fingerprint {
    param([byte[]]$Bytes)
    $sha = [System.Security.Cryptography.SHA256]::Create()
    try {
        return (-join ($sha.ComputeHash($Bytes) | ForEach-Object { $_.ToString('x2') }))
    } finally {
        $sha.Dispose()
    }
}

Write-Host '== 本地签名 =='
Check (Test-Path -LiteralPath $infoPath) ('本机签名信息存在：' + $infoPath)
if (Test-Path -LiteralPath $infoPath) {
    $info = Get-Content -LiteralPath $infoPath -Raw -Encoding UTF8 | ConvertFrom-Json
    $cert = Get-Item -LiteralPath ('Cert:\CurrentUser\My\' + $info.Thumbprint) -ErrorAction SilentlyContinue
    Check ($null -ne $cert) '证书存在于 Cert:\CurrentUser\My'
    if ($cert) {
        Check $cert.HasPrivateKey '证书含当前用户可用的私钥'
        Check (@($cert.EnhancedKeyUsageList.ObjectId) -contains '1.3.6.1.5.5.7.3.3') '证书具有 Code Signing 用途'
        Check ($cert.NotAfter -gt (Get-Date)) '证书尚未过期'
        Check ($cert.Subject -eq $info.Subject) '证书主题与记录一致'
        Check ((Get-Sha256Fingerprint $cert.RawData) -eq $info.Sha256Fingerprint) '证书 SHA-256 指纹与记录一致'
        $chain = New-Object System.Security.Cryptography.X509Certificates.X509Chain
        $chain.ChainPolicy.RevocationMode = [System.Security.Cryptography.X509Certificates.X509RevocationMode]::NoCheck
        $chainOk = $chain.Build($cert)
        Check $chainOk '证书链验证通过'
        $chain.Dispose()
    }
    $rootCert = Get-ChildItem -Path Cert:\CurrentUser\Root -ErrorAction SilentlyContinue | Where-Object { $_.Thumbprint -eq $info.Thumbprint } | Select-Object -First 1
    $publisherCert = Get-ChildItem -Path Cert:\CurrentUser\TrustedPublisher -ErrorAction SilentlyContinue | Where-Object { $_.Thumbprint -eq $info.Thumbprint } | Select-Object -First 1
    Check ($null -ne $rootCert) '公钥证书位于当前用户受信任根'
    Check ($null -ne $publisherCert) '公钥证书位于当前用户受信任发布者'

    Check (Test-Path -LiteralPath $exe) '程序 exe 存在'
    if (Test-Path -LiteralPath $exe) {
        $signature = Get-AuthenticodeSignature -LiteralPath $exe
        Check ($signature.Status -eq 'Valid') ('exe 签名状态为 Valid（实际：' + $signature.Status + '）')
        Check ($signature.SignerCertificate -and $signature.SignerCertificate.Thumbprint -eq $info.Thumbprint) 'exe 签名者证书指纹匹配'
        if ($signature.SignerCertificate) {
            Check ($signature.SignerCertificate.Subject -eq $info.Subject) 'exe 签名者主题匹配'
            Check ((Get-Sha256Fingerprint $signature.SignerCertificate.RawData) -eq $info.Sha256Fingerprint) 'exe 签名者 SHA-256 指纹匹配'
        }
        $zone = Get-Item -LiteralPath $exe -Stream * -ErrorAction SilentlyContinue | Where-Object { $_.Stream -eq 'Zone.Identifier' }
        if ($zone) {
            Write-Warning 'exe 带有 Zone.Identifier；本机来源策略提示可能与签名无关。'
        } else {
            Check $true 'exe 无 Zone.Identifier'
        }
    }

    Write-Host ''
    Write-Host '== 本机安装副本 =='
    Check (Test-Path -LiteralPath $installedExe) ('安装副本存在：' + $installedExe)
    if (Test-Path -LiteralPath $installedExe) {
        $installedSignature = Get-AuthenticodeSignature -LiteralPath $installedExe
        Check ($installedSignature.Status -eq 'Valid') ('安装副本签名状态为 Valid（实际：' + $installedSignature.Status + '）')
        if (Test-Path -LiteralPath $exe) {
            $distHash = (Get-FileHash -LiteralPath $exe -Algorithm SHA256).Hash
            $installedHash = (Get-FileHash -LiteralPath $installedExe -Algorithm SHA256).Hash
            Check ($distHash -eq $installedHash) '安装副本与构建产物 SHA-256 一致'
        }
    }
}

Write-Host ''
Write-Host '== 图标 =='
Check (Test-Path -LiteralPath $ico) 'assets\app.ico 存在'
if (Test-Path -LiteralPath $ico) {
    $bytes = [System.IO.File]::ReadAllBytes($ico)
    $count = [int]$bytes[4] + ([int]$bytes[5] -shl 8)
    $sizes = @()
    for ($i = 0; $i -lt $count; $i++) {
        $offset = 6 + ($i * 16)
        $w = [int]$bytes[$offset]
        if ($w -eq 0) { $w = 256 }
        $sizes += $w
    }
    Write-Host ('  ICO 尺寸：' + (($sizes | Sort-Object) -join ', '))
    foreach ($expected in 16, 20, 24, 32, 48, 64, 128, 256) {
        Check ($sizes -contains $expected) ('ICO 包含 ' + $expected + ' 像素')
    }
}
if (Test-Path -LiteralPath $exe) {
    try {
        $associated = [System.Drawing.Icon]::ExtractAssociatedIcon($exe)
        Check ($null -ne $associated) '可从 exe 提取关联图标'
        if ($associated) { $associated.Dispose() }
    } catch {
        Check $false ('可从 exe 提取关联图标：' + $_.Exception.Message)
    }
}

Write-Host ''
Write-Host '== 快捷方式 =='
$exePath = if (Test-Path -LiteralPath $installedExe) { (Resolve-Path -LiteralPath $installedExe).Path } elseif (Test-Path -LiteralPath $exe) { (Resolve-Path -LiteralPath $exe).Path } else { $exe }
$dist = Split-Path -Parent $exePath
$desktop = [Environment]::GetFolderPath('Desktop')
$locations = @((Join-Path $root '视频工程创建器.lnk'), (Join-Path $desktop '视频工程创建器.lnk'))
$shell = New-Object -ComObject WScript.Shell
foreach ($link in $locations) {
    Check (Test-Path -LiteralPath $link) ('快捷方式存在：' + $link)
    if (Test-Path -LiteralPath $link) {
        $shortcut = $shell.CreateShortcut($link)
        Check ([string]::Equals([System.IO.Path]::GetFullPath($shortcut.TargetPath), $exePath, [System.StringComparison]::OrdinalIgnoreCase)) ('目标正确：' + $link)
        Check ([string]::Equals([System.IO.Path]::GetFullPath($shortcut.WorkingDirectory), $dist, [System.StringComparison]::OrdinalIgnoreCase)) ('工作目录正确：' + $link)
        Check ($shortcut.IconLocation -like ($exePath + '*')) ('图标路径正确：' + $link)
        Check ($shortcut.Description -eq '视频工程创建器') ('描述正确：' + $link)
    }
}

Write-Host ''
if ($failures -eq 0) {
    Write-Host '本机签名、图标和快捷方式验收全部通过。'
    exit 0
} else {
    Write-Host ('本机验收失败 ' + $failures + ' 项。')
    exit 1
}
