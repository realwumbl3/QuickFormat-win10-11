# Build QuickFormatShell.dll (C++ project). Run from repo root in PowerShell.
# Requires: Visual Studio with "Desktop development with C++" workload.

$ErrorActionPreference = "Stop"

$vswhere = "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe"
if (-not (Test-Path $vswhere)) {
    Write-Host "vswhere.exe not found. Install Visual Studio first." -ForegroundColor Red
    exit 1
}

$msbuild = & $vswhere -latest -requires Microsoft.Component.MSBuild -find "MSBuild\**\Bin\MSBuild.exe" | Select-Object -First 1
if (-not $msbuild) {
    Write-Host "MSBuild not found. Install Visual Studio with 'Desktop development with C++' workload." -ForegroundColor Red
    exit 1
}

$project = Join-Path $PSScriptRoot "QuickFormatShell\QuickFormatShell.vcxproj"
if (-not (Test-Path $project)) {
    Write-Host "Project not found: $project" -ForegroundColor Red
    exit 1
}

Write-Host "Building QuickFormatShell (Release x64)..." -ForegroundColor Cyan
& $msbuild $project /p:Configuration=Release /p:Platform=x64 /v:minimal
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

$dll = Join-Path $PSScriptRoot "QuickFormat\bin\Release\net8.0-windows\win-x64\QuickFormatShell.dll"
if (Test-Path $dll) {
    Write-Host "OK: $dll" -ForegroundColor Green
} else {
    Write-Host "Build reported success but DLL not found at expected path." -ForegroundColor Yellow
}
