<#
.SYNOPSIS
  Publishes Desktop Clock as a self-contained single-file Windows build and zips it.
.EXAMPLE
  .\publish.ps1                      # win-x64, framework-included
  .\publish.ps1 -Runtime win-arm64   # other runtime
  .\publish.ps1 -FrameworkDependent  # small build, requires the .NET runtime
#>
param(
    [string]$Runtime = "win-x64",
    [string]$Version = "dev",
    [switch]$FrameworkDependent
)

$ErrorActionPreference = "Stop"
Set-Location $PSScriptRoot

$out = Join-Path $PSScriptRoot "publish\$Runtime"
if (Test-Path $out) { Remove-Item $out -Recurse -Force }

$selfContained = if ($FrameworkDependent) { "false" } else { "true" }

dotnet publish DesktopClock.csproj `
    --configuration Release `
    --runtime $Runtime `
    --self-contained $selfContained `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:EnableCompressionInSingleFile=$(if ($FrameworkDependent) {'false'} else {'true'}) `
    -p:DebugType=none `
    --output $out
if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed" }

$zip = Join-Path $PSScriptRoot "publish\shan-desktop-clock-$Version-$Runtime.zip"
if (Test-Path $zip) { Remove-Item $zip -Force }
Compress-Archive -Path (Join-Path $out "DesktopClock.exe") -DestinationPath $zip

Write-Host "Published: $out"
Write-Host "Package:   $zip"
