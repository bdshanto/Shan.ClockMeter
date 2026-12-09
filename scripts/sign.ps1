<#
.SYNOPSIS
  Digitally signs a file (Authenticode, SHA-256, with a trusted timestamp) and verifies the result.
.EXAMPLE
  .\scripts\sign.ps1 -Path publish\win-x64\DesktopClock.exe -CertificatePath codesign.pfx -CertificatePassword "..."
#>
param(
    [Parameter(Mandatory)][string]$Path,
    [Parameter(Mandatory)][string]$CertificatePath,
    [string]$CertificatePassword = "",
    [string]$TimestampUrl = "http://timestamp.digicert.com"
)

$ErrorActionPreference = "Stop"

if (-not (Test-Path $Path)) { throw "File to sign not found: $Path" }
if (-not (Test-Path $CertificatePath)) { throw "Certificate not found: $CertificatePath" }

# signtool ships with the Windows SDK (present on GitHub's Windows runners and with Visual Studio).
$kits = Join-Path ${env:ProgramFiles(x86)} "Windows Kits\10\bin"
$signtool = Get-ChildItem -Path $kits -Filter signtool.exe -Recurse -ErrorAction SilentlyContinue |
    Where-Object { $_.FullName -match '\\x64\\' } |
    Sort-Object FullName -Descending |
    Select-Object -First 1 -ExpandProperty FullName
if (-not $signtool) { throw "signtool.exe not found. Install the Windows SDK." }

$signArgs = @("sign", "/fd", "SHA256", "/f", $CertificatePath)
if ($CertificatePassword) { $signArgs += @("/p", $CertificatePassword) }
if ($TimestampUrl) { $signArgs += @("/tr", $TimestampUrl, "/td", "SHA256") }
$signArgs += $Path

& $signtool @signArgs
if ($LASTEXITCODE -ne 0) { throw "signtool sign failed (exit code $LASTEXITCODE)" }

$sig = Get-AuthenticodeSignature -FilePath $Path
if (-not $sig.SignerCertificate) { throw "No signature found on $Path after signing." }
Write-Host "Signed: $Path"
Write-Host "Signer: $($sig.SignerCertificate.Subject)"
Write-Host "Status: $($sig.Status)  ($($sig.StatusMessage))"
