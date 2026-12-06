<#
.SYNOPSIS
Signs the add-in assembly with the development code signing certificate.

.DESCRIPTION
Runs in a Debug build after ILRepack has produced the final assembly. Revit then sees a signature from
a trusted publisher and loads the add-in without the security prompt, including after a rebuild.

Without a certificate the script leaves the assembly unsigned and the build continues, so a fresh
clone and CI can build without the certificate.

.PARAMETER Path
Assembly to sign.

.PARAMETER Thumbprint
Certificate thumbprint. When omitted, the script takes the newest valid certificate with the subject.

.PARAMETER Subject
Subject used to find the certificate when Thumbprint is omitted. Defaults to the development subject
from `CodeSigningCertificate.psm1`.
#>
param(
    [Parameter(Mandatory)][string]$Path,

    [string]$Thumbprint,

    [string]$Subject
)

$ErrorActionPreference = 'Stop'

Import-Module (Join-Path $PSScriptRoot 'CodeSigningCertificate.psm1') -Force

if (-not $Subject) {
    $Subject = $DevelopmentCodeSigningSubject
}

if (-not (Test-Path -LiteralPath $Path)) {
    throw "Assembly not found: $Path"
}

$certificate = Get-DevelopmentCodeSigningCertificate -Subject $Subject -Thumbprint $Thumbprint

if (-not $certificate) {
    Write-Host "No code signing certificate ($Subject). The assembly stays unsigned. Run scripts/Install-CodeSigningCertificate.ps1 to stop the Revit add-in security prompt."
    return
}

$signature = Set-AuthenticodeSignature -FilePath $Path -Certificate $certificate -HashAlgorithm SHA256

if ($signature.Status -ne 'Valid') {
    throw "Signing $Path failed: $($signature.Status) $($signature.StatusMessage)"
}

Write-Host "Signed $(Split-Path -Leaf $Path) with $($certificate.Thumbprint)."
