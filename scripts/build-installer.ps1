<#
.SYNOPSIS
  Builds the Windows installer (Setup.exe) for ClockMeter.
.DESCRIPTION
  Publishes the app as a small framework-dependent single-file exe (the installer downloads the .NET runtime when it is missing), then compiles installer\ClockMeter.iss
  with Inno Setup. The installer registers the app in Programs and Features (with an uninstaller),
  adds a Start menu entry, and can add a desktop shortcut and start-with-Windows.
  Optionally signs the exe and the installer.
.EXAMPLE
  .\scripts\build-installer.ps1 -Version 1.0.1
  .\scripts\build-installer.ps1 -Version 1.0.1 -CertificatePath codesign.pfx -CertificatePassword "..."
#>
param(
    [string]$Version = "1.0.0",
    [string]$Runtime = "win-x64",
    [string]$CertificatePath = "",
    [string]$CertificatePassword = ""
)

$ErrorActionPreference = "Stop"
$root = Split-Path $PSScriptRoot -Parent
Set-Location $root

# Locate Inno Setup's compiler.
$iscc = @(
    (Get-Command iscc -ErrorAction SilentlyContinue).Source,
    "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe",
    "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe",
    "$env:ProgramFiles\Inno Setup 6\ISCC.exe"
) | Where-Object { $_ -and (Test-Path $_) } | Select-Object -First 1
if (-not $iscc) { throw "Inno Setup not found. Install it with: winget install JRSoftware.InnoSetup" }

$src = Join-Path $root "publish\installer-src"
if (Test-Path $src) { Remove-Item $src -Recurse -Force }

dotnet publish src\ClockMeter\ClockMeter.csproj `
    --configuration Release `
    --runtime $Runtime `
    --self-contained false `
    -p:PublishSingleFile=true `
    -p:DebugType=none `
    --output $src
if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed" }

$signing = $CertificatePath -ne ""
if ($signing) {
    & "$PSScriptRoot\sign.ps1" -Path "$src\ClockMeter.exe" -CertificatePath $CertificatePath -CertificatePassword $CertificatePassword
}

& $iscc "installer\ClockMeter.iss" "/DMyAppVersion=$Version" "/DSourceDir=$src"
if ($LASTEXITCODE -ne 0) { throw "Inno Setup compile failed" }

$setup = Join-Path $root "publish\installer\Shan.ClockMeter-setup-$Version.exe"
if ($signing) {
    & "$PSScriptRoot\sign.ps1" -Path $setup -CertificatePath $CertificatePath -CertificatePassword $CertificatePassword
}

Write-Host "Installer: $setup"
