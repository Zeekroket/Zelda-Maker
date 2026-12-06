[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$CompilerPath,
    [switch]$Sign,
    [string]$CertificateThumbprint,
    [switch]$TestInstall,
    [string]$EvidenceRoot = (Join-Path $env:LOCALAPPDATA 'Zeekroket\Zelda-Maker\package-evidence')
)
$ErrorActionPreference = 'Stop'
& (Join-Path $PSScriptRoot 'package.ps1') @PSBoundParameters
