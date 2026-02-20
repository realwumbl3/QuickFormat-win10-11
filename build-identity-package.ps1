# Build and sign the sparse identity package for the new Windows 11 context menu.
# Requires: Windows SDK (MakeAppx, SignTool), run from repo root.
# Output: QuickFormat\bin\Release\net8.0-windows\win-x64\QuickFormat.Identity.msix

$ErrorActionPreference = "Stop"

$sdkRoots = @(
    "${env:ProgramFiles(x86)}\Windows Kits\10",
    "${env:ProgramFiles}\Windows Kits\10"
) | Where-Object { Test-Path $_ }

$makeAppx = $null
$signTool = $null
foreach ($root in $sdkRoots) {
    $makeAppx = Get-ChildItem -Path $root -Recurse -Filter "makeappx.exe" -ErrorAction SilentlyContinue | Select-Object -First 1
    $signTool = Get-ChildItem -Path $root -Recurse -Filter "signtool.exe" -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($makeAppx -and $signTool) { break }
}

if (-not $makeAppx) {
    Write-Host "MakeAppx.exe not found." -ForegroundColor Red
    Write-Host "Install the Windows SDK: https://developer.microsoft.com/en-us/windows/downloads/windows-sdk/"
    Write-Host "Or in Visual Studio Installer: modify your installation and add 'Windows 10/11 SDK' under Individual components."
    exit 1
}
if (-not $signTool) {
    Write-Host "SignTool.exe not found." -ForegroundColor Red
    Write-Host "Install the Windows SDK (see above)."
    exit 1
}

$packageDir = Join-Path $PSScriptRoot "Package"
$assetsDir = Join-Path $packageDir "Assets"
$logoPath = Join-Path $assetsDir "StoreLogo.png"
$outDir = Join-Path $PSScriptRoot "QuickFormat\bin\Release\net8.0-windows\win-x64"
$msix = Join-Path $outDir "QuickFormat.Identity.msix"
$certPath = Join-Path $outDir "QuickFormatCert.pfx"

function Test-IsPackageSigningCert {
    param([string]$Path)
    if (-not (Test-Path $Path)) { return $false }
    try {
        $cert = New-Object System.Security.Cryptography.X509Certificates.X509Certificate2($Path, "")
        $basicConstraints = $cert.Extensions | Where-Object { $_.Oid.Value -eq "2.5.29.19" } | Select-Object -First 1
        if (-not $basicConstraints) { return $false }
        if ($basicConstraints.Format($true) -match "Subject Type=CA") { return $false }
        $eku = $cert.Extensions | Where-Object { $_.Oid.Value -eq "2.5.29.37" } | Select-Object -First 1
        if (-not $eku) { return $false }
        return $eku.Format($true) -match "1.3.6.1.5.5.7.3.3|Code Signing"
    }
    catch {
        return $false
    }
}

# Create logo if missing (manifest requires it)
if (-not (Test-Path $logoPath)) {
    New-Item -ItemType Directory -Path $assetsDir -Force | Out-Null
    Add-Type -AssemblyName System.Drawing
    $bmp = New-Object System.Drawing.Bitmap(50, 50)
    $bmp.Save($logoPath, [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
}

# Pack
& $makeAppx.FullName pack /o /d $packageDir /nv /p $msix
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

# Create (or replace) signing cert. Must include Basic Constraints + Code Signing EKU.
if (-not (Test-IsPackageSigningCert -Path $certPath)) {
    if (Test-Path $certPath) {
        Remove-Item $certPath -Force
    }
    $cert = New-SelfSignedCertificate `
        -Type Custom `
        -Subject "CN=QuickFormat" `
        -CertStoreLocation "Cert:\CurrentUser\My" `
        -NotAfter (Get-Date).AddYears(5) `
        -KeyAlgorithm RSA `
        -KeyLength 2048 `
        -HashAlgorithm SHA256 `
        -KeyUsage DigitalSignature `
        -KeyExportPolicy Exportable `
        -TextExtension @(
            "2.5.29.19={critical}{text}",
            "2.5.29.37={text}1.3.6.1.5.5.7.3.3"
        )
    Export-PfxCertificate -Cert $cert -FilePath $certPath -Password (New-Object System.Security.SecureString)
}

# Sign (empty password: omit /p so the next arg is the file to sign)
& $signTool.FullName sign /fd SHA256 /f $certPath $msix
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

# Trust the signing cert so Add-AppxPackage will accept the package (required for self-signed)
$password = New-Object System.Security.SecureString
Import-PfxCertificate -FilePath $certPath -CertStoreLocation Cert:\CurrentUser\TrustedPeople -Password $password -ErrorAction Stop | Out-Null
Import-PfxCertificate -FilePath $certPath -CertStoreLocation Cert:\CurrentUser\Root -Password $password -ErrorAction Stop | Out-Null
Import-PfxCertificate -FilePath $certPath -CertStoreLocation Cert:\CurrentUser\TrustedPublisher -Password $password -ErrorAction Stop | Out-Null
Write-Host "Certificate added to TrustedPeople, Root, and TrustedPublisher (Current User)."

# Some machines require LocalMachine trust for Add-AppxPackage.
try {
    Import-PfxCertificate -FilePath $certPath -CertStoreLocation Cert:\LocalMachine\TrustedPeople -Password $password -ErrorAction Stop | Out-Null
    Import-PfxCertificate -FilePath $certPath -CertStoreLocation Cert:\LocalMachine\Root -Password $password -ErrorAction Stop | Out-Null
    Import-PfxCertificate -FilePath $certPath -CertStoreLocation Cert:\LocalMachine\TrustedPublisher -Password $password -ErrorAction Stop | Out-Null
    Write-Host "Certificate added to TrustedPeople, Root, and TrustedPublisher (Local Machine)."
}
catch {
    Write-Host "Could not import cert to LocalMachine stores (likely not elevated). If new-menu install reports 0x800B0109, rerun this script as Administrator once." -ForegroundColor Yellow
}

Write-Host "Created: $msix"
Write-Host "Copy QuickFormat.exe and QuickFormatShell.dll to the same folder, then run Install and choose ""New Windows 11 menu""."
