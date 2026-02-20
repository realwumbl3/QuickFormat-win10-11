# ONE COMMAND: Build everything and install "Convert to" in the new Windows 11 context menu.
# Run from repo root:  .\Install-NewMenu.ps1
# Requires: Visual Studio (C++), Windows SDK, .NET 8.

$ErrorActionPreference = "Stop"
$root = $PSScriptRoot

Write-Host "1/4 Building shell extension (QuickFormatShell.dll)..." -ForegroundColor Cyan
& "$root\build-shell.ps1"
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

Write-Host "2/4 Building identity package (QuickFormat.Identity.msix)..." -ForegroundColor Cyan
& "$root\build-identity-package.ps1"
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

Write-Host "3/4 Publishing app..." -ForegroundColor Cyan
$publishDir = Join-Path $root "QuickFormat\bin\Release\net8.0-windows\win-x64\publish"
$binDir = Join-Path $root "QuickFormat\bin\Release\net8.0-windows\win-x64"

# If QuickFormat.exe is running from a previous test, publish can fail due to file locks.
Get-Process -Name "QuickFormat" -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue

dotnet publish (Join-Path $root "QuickFormat\QuickFormat.csproj") -c Release -r win-x64 --no-self-contained false
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

# Copy DLL, MSIX, and signing cert next to the exe so --install-new-menu finds them
Copy-Item (Join-Path $binDir "QuickFormatShell.dll") -Destination $publishDir -Force
Copy-Item (Join-Path $binDir "QuickFormat.Identity.msix") -Destination $publishDir -Force
Copy-Item (Join-Path $binDir "QuickFormatCert.pfx") -Destination $publishDir -Force

Write-Host "4/4 Installing in new Windows 11 context menu..." -ForegroundColor Cyan
$exe = Join-Path $publishDir "QuickFormat.exe"
& $exe --install-new-menu
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

Write-Host ""
Write-Host "Done. Right-click any image file and choose ""Quick Format"" in the menu." -ForegroundColor Green
Write-Host "App folder: $publishDir (keep it - the context menu uses it)." -ForegroundColor Gray
