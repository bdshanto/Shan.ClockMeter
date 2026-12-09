<#
.SYNOPSIS
  Creates a SELF-SIGNED code-signing certificate for testing the signing pipeline.
.DESCRIPTION
  A self-signed certificate does NOT remove Windows SmartScreen or "unknown publisher" warnings for
  other people: Windows only trusts it on machines where you install it yourself. Use it to test
  scripts/sign.ps1 and the release workflow. For real distribution, use a certificate from a trusted
  authority (see docs/SIGNING.md).
.EXAMPLE
  .\scripts\new-test-certificate.ps1 -Password "choose-a-password"
#>
param(
    [Parameter(Mandatory)][string]$Password,
    [string]$Subject = "CN=Shan Desktop Clock (test)",
    [string]$OutFile = "test-codesign.pfx"
)

$ErrorActionPreference = "Stop"

$cert = New-SelfSignedCertificate -Type CodeSigningCert -Subject $Subject `
    -CertStoreLocation "Cert:\CurrentUser\My" -KeyAlgorithm RSA -KeyLength 3072 `
    -HashAlgorithm SHA256 -NotAfter (Get-Date).AddYears(1)

$secure = ConvertTo-SecureString -String $Password -Force -AsPlainText
Export-PfxCertificate -Cert $cert -FilePath $OutFile -Password $secure | Out-Null
Remove-Item "Cert:\CurrentUser\My\$($cert.Thumbprint)" -Force

Write-Host "Created test certificate: $OutFile"
Write-Host "Subject: $Subject"
Write-Host "This file is gitignored. Never commit a real certificate."
