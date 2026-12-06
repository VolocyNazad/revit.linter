<#
.SYNOPSIS
Creates and trusts a development code signing certificate for the add-in.

.DESCRIPTION
Revit asks for permission to load an unsigned add-in on every start. This certificate signs a Debug
build, so Revit trusts the publisher instead of the file and stops asking after a rebuild.

The certificate lives in the current user's certificate stores; no repository file holds the private
key, and the key cannot be exported. Each machine creates its own certificate, so there is nothing to
back up. The script is idempotent: it reuses a certificate with the same subject and keeps every trust
entry it already finds.

.PARAMETER Subject
Certificate subject. The signing script finds the certificate by this subject. Defaults to the
development subject from `CodeSigningCertificate.psm1`.

.PARAMETER ValidityYears
Lifetime of a newly created certificate in years.
#>
param(
    [string]$Subject,

    [int]$ValidityYears = 10
)

$ErrorActionPreference = 'Stop'

Import-Module (Join-Path $PSScriptRoot 'CodeSigningCertificate.psm1') -Force

if (-not $Subject) {
    $Subject = $DevelopmentCodeSigningSubject
}

$certificate = Get-DevelopmentCodeSigningCertificate -Subject $Subject -MinimumRemainingDays 30

if (-not $certificate) {
    $certificate = New-SelfSignedCertificate `
        -Type CodeSigningCert `
        -Subject $Subject `
        -KeyUsage DigitalSignature `
        -KeyExportPolicy NonExportable `
        -NotAfter (Get-Date).AddYears($ValidityYears) `
        -CertStoreLocation Cert:\CurrentUser\My

    Write-Host "Created the code signing certificate $($certificate.Thumbprint)."
}

foreach ($storeName in $DevelopmentTrustStoreNames) {
    $store = [System.Security.Cryptography.X509Certificates.X509Store]::new(
        $storeName,
        [System.Security.Cryptography.X509Certificates.StoreLocation]::CurrentUser)

    $store.Open([System.Security.Cryptography.X509Certificates.OpenFlags]::ReadWrite)

    try {
        $found = $store.Certificates.Find(
            [System.Security.Cryptography.X509Certificates.X509FindType]::FindByThumbprint,
            $certificate.Thumbprint,
            $false)

        if ($found.Count -eq 0) {
            if ($storeName -eq 'Root') {
                Write-Host 'Windows may ask you to confirm adding the certificate to the trusted root store. Choose Yes; the question appears once.'
            }

            try {
                $store.Add([System.Security.Cryptography.X509Certificates.X509Certificate2]::new($certificate.RawData))
            } catch {
                throw "Could not add the certificate to the current user's $storeName store. Accept the Windows security prompt or add it manually in certmgr.msc. $($_.Exception.Message)"
            }

            Write-Host "Added the certificate to the current user's $storeName store."
        }
    } finally {
        $store.Close()
    }
}

Write-Host "Thumbprint: $($certificate.Thumbprint)"
