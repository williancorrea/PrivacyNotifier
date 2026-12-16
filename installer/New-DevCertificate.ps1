<#
.SYNOPSIS
    Creates a self-signed code signing certificate to install the MSIX package on the development machine (ATV-29).

.DESCRIPTION
    The certificate goes to Cert:\CurrentUser\My (no administrator) and its public part is exported as a .cer file.
    Windows installs an MSIX only when its signer is trusted, so the .cer must be imported once into
    Cert:\LocalMachine\TrustedPeople, which needs an administrator; the script only prints that command, it never runs it.

    The package of the Microsoft Store is signed by the Store: this certificate is only for local tests.

.PARAMETER Subject
    Subject of the certificate. Must be equal to the -Publisher of build-msix.ps1.

.PARAMETER OutputDirectory
    Where the .cer file goes. Default: publish\msix in the repository.

.EXAMPLE
    ./installer/New-DevCertificate.ps1
#>
[CmdletBinding()]
param(
    [string] $Subject = 'CN=CamMicIndicator Dev',
    [string] $OutputDirectory
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

if (-not $OutputDirectory) {
    $OutputDirectory = Join-Path (Split-Path -Parent $PSScriptRoot) 'publish\msix'
}

New-Item -ItemType Directory -Force -Path $OutputDirectory | Out-Null

# 1.3.6.1.5.5.7.3.3 = code signing; "2.5.29.19={text}" = basic constraints of an end entity (not a CA).
$certificate = New-SelfSignedCertificate `
    -Type Custom `
    -Subject $Subject `
    -FriendlyName 'CamMic Indicator (dev)' `
    -KeyUsage DigitalSignature `
    -KeyAlgorithm RSA `
    -KeyLength 3072 `
    -HashAlgorithm SHA256 `
    -NotAfter (Get-Date).AddYears(2) `
    -CertStoreLocation 'Cert:\CurrentUser\My' `
    -TextExtension @('2.5.29.37={text}1.3.6.1.5.5.7.3.3', '2.5.29.19={text}')

$cer = Join-Path $OutputDirectory 'CamMicIndicator-dev.cer'
Export-Certificate -Cert $certificate -FilePath $cer | Out-Null

Write-Host "Certificate: $($certificate.Thumbprint) ($Subject)"
Write-Host "Public part: $cer"
Write-Host ''
Write-Host 'Once, in a PowerShell opened as administrator, trust it to install the package:'
Write-Host "  Import-Certificate -FilePath '$cer' -CertStoreLocation Cert:\LocalMachine\TrustedPeople"
Write-Host ''
Write-Host 'Then build and install the signed package:'
Write-Host "  ./installer/build-msix.ps1 -CertificateThumbprint $($certificate.Thumbprint)"
Write-Host '  Add-AppxPackage -Path <package .msix> -ForceApplicationShutdown'
