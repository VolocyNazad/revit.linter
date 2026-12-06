<#
.SYNOPSIS
Shared certificate pieces for the development code signing scripts.

.DESCRIPTION
`Install-CodeSigningCertificate.ps1`, `Set-AddinAssemblySignature.ps1` and
`Remove-CodeSigningCertificate.ps1` work with the same subject, certificate and stores. This module
keeps them in one place, so the scripts cannot drift apart.
#>

$DevelopmentCodeSigningSubject = 'CN=Revit Linter Development'

$DevelopmentCertificateStoreNames = @('My', 'Root', 'TrustedPublisher')

$DevelopmentTrustStoreNames = @('Root', 'TrustedPublisher')

function Get-DevelopmentCodeSigningCertificate {
    <#
    .SYNOPSIS
    Finds the development code signing certificate in the current user's personal store.

    .PARAMETER Subject
    Certificate subject to match. Defaults to the development subject.

    .PARAMETER Thumbprint
    Returns this certificate instead of searching by subject.

    .PARAMETER MinimumRemainingDays
    Rejects certificates that expire sooner. The install script passes 30, so it replaces a
    certificate before the certificate becomes unusable.
    #>
    [CmdletBinding()]
    param(
        [string]$Subject = $DevelopmentCodeSigningSubject,

        [string]$Thumbprint,

        [int]$MinimumRemainingDays = 0
    )

    if ($Thumbprint) {
        return Get-Item -LiteralPath "Cert:\CurrentUser\My\$Thumbprint"
    }

    $notAfter = (Get-Date).AddDays($MinimumRemainingDays)

    Get-ChildItem Cert:\CurrentUser\My -CodeSigningCert |
        Where-Object {
            $_.Subject -eq $Subject -and
            $_.HasPrivateKey -and
            $_.NotAfter -gt $notAfter
        } |
        Sort-Object NotAfter -Descending |
        Select-Object -First 1
}

Export-ModuleMember -Function Get-DevelopmentCodeSigningCertificate `
    -Variable DevelopmentCodeSigningSubject, DevelopmentCertificateStoreNames, DevelopmentTrustStoreNames
