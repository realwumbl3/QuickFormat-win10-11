# Build a single MSI that installs QuickFormat + Start Menu manager entry.
# Run from repo root: .\build-msi.ps1

$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
$project = Join-Path $root "QuickFormat\QuickFormat.csproj"
$binDir = Join-Path $root "QuickFormat\bin\Release\net8.0-windows\win-x64"
$publishDir = Join-Path $binDir "publish"
$installerDir = Join-Path $root "Installer"
$outputDir = Join-Path $root "dist"
$msiPath = Join-Path $outputDir "QuickFormat-Setup-x64.msi"

Write-Host "1/5 Build shell extension..." -ForegroundColor Cyan
& (Join-Path $root "build-shell.ps1")
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

Write-Host "2/5 Build identity package..." -ForegroundColor Cyan
& (Join-Path $root "build-identity-package.ps1")
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

Write-Host "3/5 Publish app..." -ForegroundColor Cyan
Get-Process -Name "QuickFormat" -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
dotnet publish $project -c Release -r win-x64
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

# Ensure supporting files are next to QuickFormat.exe for manager install/uninstall actions.
Copy-Item (Join-Path $binDir "QuickFormatShell.dll") -Destination $publishDir -Force
Copy-Item (Join-Path $binDir "QuickFormat.Identity.msix") -Destination $publishDir -Force
Copy-Item (Join-Path $binDir "QuickFormatCert.pfx") -Destination $publishDir -Force

Write-Host "4/5 Ensure WiX CLI is installed..." -ForegroundColor Cyan
if (-not (Get-Command wix -ErrorAction SilentlyContinue)) {
    dotnet tool install --global wix
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
}

New-Item -ItemType Directory -Path $outputDir -Force | Out-Null

Write-Host "5/5 Build MSI..." -ForegroundColor Cyan
wix build (Join-Path $installerDir "Product.wxs") -arch x64 -d PublishDir="$publishDir" -o "$msiPath"
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

Write-Host ""
Write-Host "MSI created: $msiPath" -ForegroundColor Green
Write-Host "Install it, then open Start Menu -> QuickFormat -> QuickFormat Manager." -ForegroundColor Gray
