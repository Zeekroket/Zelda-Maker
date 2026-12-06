[CmdletBinding()]
param(
    [switch]$Sign,
    [string]$CertificateThumbprint,
    [string]$EvidenceRoot = (Join-Path $env:LOCALAPPDATA 'Zeekroket\Zelda-Maker\build-evidence')
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
Push-Location $root
$run = $null
$report = [ordered]@{ schema = 1; product = 'Zelda Maker'; workPackage = 'WP-07'; startUtc = [DateTime]::UtcNow.ToString('o'); commit = $null; clean = $false; sdk = $null; signRequested = [bool]$Sign; steps = @(); artifacts = @(); status = 'FAILED'; error = $null }
function Invoke-Logged {
    param([string]$Name,[string]$Command,[string[]]$Arguments)
    $log = Join-Path $run ($Name + '.log')
    $started = [DateTime]::UtcNow
    # Native stderr is captured separately: a nonzero process exit is the failure criterion.
    $previous = $ErrorActionPreference
    try {
        $ErrorActionPreference = 'Continue'
        & $Command @Arguments 2>&1 | Out-File -LiteralPath $log -Encoding utf8
        $code = $LASTEXITCODE
    } finally { $ErrorActionPreference = $previous }
    $report.steps += [ordered]@{ name = $Name; command = $Command; arguments = $Arguments; exitCode = $code; elapsedSeconds = ([DateTime]::UtcNow - $started).TotalSeconds }
    if ($code -ne 0) { throw "$Name failed (exit $code). See $log" }
    Write-Host "PASS $Name"
}
try {
    if ($env:OS -ne 'Windows_NT') { throw 'Windows is required.' }
    if ($Sign -and $CertificateThumbprint -notmatch '^[0-9A-Fa-f]{40}$') { throw 'Signing requires an explicit 40-character certificate thumbprint.' }
    if (-not $Sign -and $CertificateThumbprint) { throw 'Specify -Sign to use a certificate.' }
    foreach ($tool in @('git','dotnet')) { Get-Command $tool -ErrorAction Stop | Out-Null }
    $commit = & git rev-parse HEAD
    if ($LASTEXITCODE -ne 0) { throw 'Cannot determine Git commit.' }
    $dirty = @(& git status --porcelain --untracked-files=all)
    if ($LASTEXITCODE -ne 0 -or $dirty.Count -ne 0) { throw 'An exact clean Git checkout is required.' }
    $report.commit = [string]$commit
    $report.clean = $true
    $run = Join-Path ([System.IO.Path]::GetFullPath($EvidenceRoot)) ('WP07-' + [Guid]::NewGuid().ToString('N'))
    if (Test-Path -LiteralPath $run) { throw 'Run directory already exists.' }
    New-Item -ItemType Directory -Path $run | Out-Null
    Write-Host "Evidence directory: $run"
    $report.sdk = [string](& dotnet --version)
    if ($LASTEXITCODE -ne 0 -or $report.sdk -ne '10.0.404') { throw 'Expected SDK 10.0.404; no installation attempted.' }
    Invoke-Logged 'environment' 'dotnet' @('--info')
    Invoke-Logged 'runtime-list' 'dotnet' @('--list-runtimes')
    # Export only tracked files to an isolated build tree, so obj/bin and local files
    # in the checkout cannot change the candidate. No checkout files are modified.
    $archive = Join-Path $run 'source.zip'
    Invoke-Logged 'source-export' 'git' @('archive','--format=zip',"--output=$archive",$report.commit)
    $report.sourceSha256 = (Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash
    $source = Join-Path $run 'source'
    Expand-Archive -LiteralPath $archive -DestinationPath $source
    $project = Join-Path $source 'src\ZeldaMaker\ZeldaMaker.csproj'
    $candidate = Join-Path $run 'candidate'
    Push-Location $source
    try {
        Invoke-Logged 'restore' 'dotnet' @('restore',$project,'--configfile',(Join-Path $source 'NuGet.Config'))
        Invoke-Logged 'publish' 'dotnet' @('publish',$project,'-c','Release','--no-restore','--self-contained','false','-o',$candidate)
    } finally { Pop-Location }
    $exe = Join-Path $candidate 'ZeldaMaker.exe'
    if (-not (Test-Path -LiteralPath $exe -PathType Leaf)) { throw 'Expected Windows apphost missing.' }
    $assets = Join-Path $source 'src\ZeldaMaker\obj\project.assets.json'
    Copy-Item -LiteralPath $assets -Destination (Join-Path $run 'project.assets.json')
    $graph = Get-Content -LiteralPath $assets -Raw | ConvertFrom-Json
    $packages = @($graph.libraries.PSObject.Properties | Where-Object { $_.Value.type -eq 'package' })
    if ($packages.Count -ne 0) { throw 'Unexpected resolved NuGet package dependency.' }
    $report.resolvedNuGetPackages = $packages.Count
    $report.unsignedExeSha256 = (Get-FileHash -LiteralPath $exe -Algorithm SHA256).Hash
    if ($Sign) {
        $cert = Get-Item -LiteralPath ('Cert:\CurrentUser\My\' + $CertificateThumbprint)
        $now = Get-Date
        $eku = @($cert.EnhancedKeyUsageList | Where-Object { $_.ObjectId -eq '1.3.6.1.5.5.7.3.3' })
        if ($cert.Subject -ne 'CN=Zeekroket' -or -not $cert.HasPrivateKey -or $cert.NotBefore -gt $now -or $cert.NotAfter -lt $now -or $eku.Count -eq 0) { throw 'Selected certificate failed identity, validity or code-signing checks.' }
        $signed = Set-AuthenticodeSignature -FilePath $exe -Certificate $cert -HashAlgorithm SHA256 -TimestampServer 'http://timestamp.digicert.com'
        $verified = Get-AuthenticodeSignature -FilePath $exe
        if ($signed.Status -ne 'Valid' -or $verified.Status -ne 'Valid' -or $verified.SignerCertificate.Thumbprint -ne $cert.Thumbprint -or -not $verified.TimeStamperCertificate) { throw 'Authenticode verification failed.' }
        $report.signature = [ordered]@{ status = [string]$verified.Status; subject = $verified.SignerCertificate.Subject; thumbprint = $verified.SignerCertificate.Thumbprint; timestampSubject = $verified.TimeStamperCertificate.Subject; timestampThumbprint = $verified.TimeStamperCertificate.Thumbprint }
        Write-Host 'PASS Authenticode'
    }
    foreach ($file in Get-ChildItem -LiteralPath $candidate -File -Recurse) {
        $report.artifacts += [ordered]@{ path = $file.FullName.Substring($candidate.Length + 1); bytes = $file.Length; sha256 = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash }
    }
    # Bound the actual apphost smoke test to 30 seconds; do not kill other processes.
    $p = Start-Process -FilePath $exe -ArgumentList '--smoke-test' -PassThru
    try {
        if (-not $p.WaitForExit(30000)) { $p.Kill(); throw 'Smoke test timed out.' }
        $report.steps += [ordered]@{ name = 'apphost-smoke'; exitCode = $p.ExitCode }
        if ($p.ExitCode -ne 0) { throw "Smoke test failed: $($p.ExitCode)" }
    } finally { $p.Dispose() }
    Write-Host 'PASS apphost-smoke'
    $report.status = 'PASS'
    Write-Host "Candidate: $candidate"
} catch {
    $report.error = $_.Exception.Message
    throw
} finally {
    $report.endUtc = [DateTime]::UtcNow.ToString('o')
    if ($run -and (Test-Path -LiteralPath $run -PathType Container)) {
        $report | ConvertTo-Json -Depth 10 | Set-Content -LiteralPath (Join-Path $run 'build-result.json') -Encoding UTF8
        Write-Host "Evidence directory: $run"
        Write-Host "Result: $($report.status)"
    }
    Pop-Location
}
