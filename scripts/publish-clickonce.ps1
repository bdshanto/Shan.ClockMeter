<#
.SYNOPSIS
  Publishes ClockMeter as a ClickOnce installer (Start menu entry, desktop shortcut, auto-update).
.DESCRIPTION
  ClickOnce needs the .NET Framework version of MSBuild, which ships with Visual Studio,
  so `dotnet publish` alone cannot produce it. This script locates MSBuild through vswhere.
.EXAMPLE
  .\scripts\publish-clickonce.ps1
  .\scripts\publish-clickonce.ps1 -Version 1.2.0.0
#>
param(
    [string]$Version = "1.0.0.0"
)

$ErrorActionPreference = "Stop"
$root = Split-Path $PSScriptRoot -Parent
Set-Location $root

$vswhere = Join-Path ${env:ProgramFiles(x86)} "Microsoft Visual Studio\Installer\vswhere.exe"
if (-not (Test-Path $vswhere)) { throw "Visual Studio (vswhere) not found. Install Visual Studio with the .NET desktop workload." }

$msbuild = & $vswhere -latest -prerelease -products * -requires Microsoft.Component.MSBuild -find "MSBuild\**\Bin\MSBuild.exe" | Select-Object -First 1
if (-not $msbuild) { throw "MSBuild not found in Visual Studio." }

& $msbuild src\ClockMeter\ClockMeter.csproj -restore -t:Publish -p:PublishProfile=ClickOnce -p:ApplicationVersion=$Version -v:m -nologo
if ($LASTEXITCODE -ne 0) { throw "ClickOnce publish failed" }

Write-Host "ClickOnce output: $(Join-Path $root 'publish\clickonce\app.publish')"
Write-Host "Install by running ClockMeter.application from that folder."
