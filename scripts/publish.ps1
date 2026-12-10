<#
.SYNOPSIS
  Publishes ClockMeter as a self-contained single-file Windows build and zips it.
.EXAMPLE
  .\scripts\publish.ps1                      # win-x64, framework-included
  .\scripts\publish.ps1 -Runtime win-arm64   # other runtime
  .\scripts\publish.ps1 -FrameworkDependent  # small build, requires the .NET runtime
#>
param(
    [string]$Runtime = "win-x64",
    [string]$Version = "dev",
    [switch]$FrameworkDependent
)

$ErrorActionPreference = "Stop"
$root = Split-Path $PSScriptRoot -Parent
Set-Location $root

$out = Join-Path $root "publish\$Runtime"
if (Test-Path $out) { Remove-Item $out -Recurse -Force }

$selfContained = if ($FrameworkDependent) { "false" } else { "true" }

dotnet publish src\ClockMeter\ClockMeter.csproj `
    --configuration Release `
    --runtime $Runtime `
    --self-contained $selfContained `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:EnableCompressionInSingleFile=$(if ($FrameworkDependent) {'false'} else {'true'}) `
    -p:DebugType=none `
    --output $out
if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed" }

$zip = Join-Path $root "publish\shan-clockmeter-$Version-$Runtime.zip"
if (Test-Path $zip) { Remove-Item $zip -Force }
Compress-Archive -Path (Join-Path $out "ClockMeter.exe") -DestinationPath $zip

Write-Host "Published: $out"
Write-Host "Package:   $zip"
