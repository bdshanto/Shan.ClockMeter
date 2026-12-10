# Code signing

Windows shows "Windows protected your PC" (SmartScreen) or "Unknown publisher" for programs that are not digitally signed, or are signed with a certificate Windows does not trust. Releases are only as trusted as their signature, so signing is needed to remove that warning for other people.

## What actually removes the warning

| Option | Cost | Notes |
| --- | --- | --- |
| [SignPath Foundation](https://signpath.org/) | Free for open-source projects | Public repository required; they issue and manage the certificate and sign from CI after an approval. Good fit for this project. |
| [Azure Artifact Signing](https://learn.microsoft.com/azure/artifact-signing/) (formerly Trusted Signing) | Low monthly fee | Microsoft-managed identity validation; works from GitHub Actions. |
| OV or EV code-signing certificate from a CA (DigiCert, Sectigo, SSL.com, ...) | Yearly fee | EV gives immediate SmartScreen reputation; OV builds reputation as downloads accumulate. |
| Self-signed certificate | Free | Does **not** remove the warning for other people. Windows only trusts it on machines where you install it. Use it only to test the pipeline. |

Even a properly signed new app can show a SmartScreen warning at first until it has enough download reputation (EV certificates skip this).

## How signing works in this repository

- `scripts/sign.ps1` signs a file with a `.pfx` certificate (SHA-256, trusted timestamp) and verifies the result.
- The release workflow (`.github/workflows/release.yml`) signs `ClockMeter.exe` **before** the smoke test and packaging, and also signs the `Setup.exe` installer, when a certificate is configured. `scripts/build-installer.ps1 -CertificatePath ... -CertificatePassword ...` does the same locally. Without one it still builds, logs a warning, and publishes an unsigned build.

### Configure the release workflow

1. Obtain a code-signing certificate as a `.pfx` file (from one of the providers above that supports exportable `.pfx` files).
2. Encode it: `[Convert]::ToBase64String([IO.File]::ReadAllBytes("codesign.pfx")) | Set-Clipboard`
3. In the GitHub repository go to *Settings > Secrets and variables > Actions* and add:
   - `SIGNING_CERT_BASE64`: the Base64 text from step 2
   - `SIGNING_CERT_PASSWORD`: the certificate password
4. Push a version tag. The release log shows the signing step, and the published exe carries your signature.

Keep the `.pfx` and its password out of the repository. `*.pfx`, `*.p12`, `*.snk`, `*.cer` and `*.key` are in `.gitignore`.

Providers that sign through their own service (SignPath, Azure Artifact Signing) use their own GitHub Action instead of a `.pfx`. Replace the signing step with theirs; the rest of the workflow stays the same.

### Try it locally with a test certificate

```powershell
.\scripts\new-test-certificate.ps1 -Password "choose-a-password"      # creates test-codesign.pfx
dotnet publish src/ClockMeter/ClockMeter.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o publish\signed
.\scripts\sign.ps1 -Path publish\signed\ClockMeter.exe -CertificatePath test-codesign.pfx -CertificatePassword "choose-a-password" -TimestampUrl ""
Get-AuthenticodeSignature publish\signed\ClockMeter.exe
```

With a self-signed test certificate the status reads *UnknownError / root certificate not trusted*, which is expected.

### ClickOnce

ClickOnce installers use their own manifest signing (`SignManifests`, `ManifestCertificateThumbprint`) in `src/ClockMeter/Properties/PublishProfiles/ClickOnce.pubxml`, separate from the exe signature above. Set those to your certificate when you publish with `scripts/publish-clickonce.ps1`.
