[CmdletBinding()]
param(
    [string]$EvidenceRoot = (Join-Path $env:LOCALAPPDATA 'Zeekroket\Zelda-Maker\test-evidence')
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$run = $null
$report = [ordered]@{
    schema = 1; product = 'Zelda Maker'; workPackage = 'WP-09'
    startUtc = [DateTime]::UtcNow.ToString('o')
    commit = $null; clean = $false; tests = @(); status = 'FAILED'; error = $null
}
function Assert-Test {
    param([string]$Name,[bool]$Condition)
    $state = if ($Condition) { 'PASS' } else { 'FAIL' }
    $report.tests += [ordered]@{ name = $Name; status = $state }
    Write-Host "$state $Name"
    if (-not $Condition) { throw "Regression failed: $Name" }
}
function Invoke-RejectedBuild {
    param([string]$Name,[string]$Script,[string[]]$Arguments,[string]$Expected)
    $log = Join-Path $run ($Name + '.log')
    $previous = $ErrorActionPreference
    try {
        $ErrorActionPreference = 'Continue'
        & powershell.exe -NoProfile -NonInteractive -File $Script @Arguments 2>&1 |
            Out-File -LiteralPath $log -Encoding utf8
        $code = $LASTEXITCODE
    } finally { $ErrorActionPreference = $previous }
    $report.tests += [ordered]@{ name = "$Name-exit"; exitCode = $code; status = $(if ($code -ne 0) { 'PASS' } else { 'FAIL' }) }
    Assert-Test "$Name-rejected" ($code -ne 0 -and (Get-Content -LiteralPath $log -Raw).Contains($Expected))
}
Push-Location $root
try {
    if ($env:OS -ne 'Windows_NT') { throw 'Windows is required.' }
    $commit = [string](& git rev-parse HEAD)
    if ($LASTEXITCODE -ne 0) { throw 'Git identity unavailable.' }
    $dirty = @(& git status --porcelain --untracked-files=all)
    if ($LASTEXITCODE -ne 0 -or $dirty.Count -ne 0) { throw 'An exact clean Git checkout is required.' }
    $report.commit = $commit
    $report.clean = $true
    $run = Join-Path ([System.IO.Path]::GetFullPath($EvidenceRoot)) ('WP09-' + [Guid]::NewGuid().ToString('N'))
    if (Test-Path -LiteralPath $run) { throw 'Run directory already exists.' }
    New-Item -ItemType Directory -Path $run | Out-Null
    Write-Host "Evidence directory: $run"
    $build = Join-Path $root 'scripts\build.ps1'
    $buildRoot = Join-Path $run 'build'
    & $build -EvidenceRoot $buildRoot
    $runs = @(Get-ChildItem -LiteralPath $buildRoot -Directory)
    Assert-Test 'single-owned-build' ($runs.Count -eq 1)
    $buildRun = $runs[0].FullName
    $result = Get-Content -LiteralPath (Join-Path $buildRun 'build-result.json') -Raw | ConvertFrom-Json
    Assert-Test 'exact-clean-commit' ($result.commit -eq $commit -and $result.clean)
    Assert-Test 'unsigned-build-pass' ($result.status -eq 'PASS' -and -not $result.signRequested)
    Assert-Test 'pinned-sdk-and-no-packages' ($result.sdk -eq '10.0.404' -and $result.resolvedNuGetPackages -eq 0)
    $expectedSteps = @('environment','runtime-list','source-export','restore','publish','apphost-smoke')
    Assert-Test 'expected-build-steps' ((@($result.steps.name) -join ',') -eq ($expectedSteps -join ',') -and @($result.steps | Where-Object { $_.exitCode -ne 0 }).Count -eq 0)
    $candidate = Join-Path $buildRun 'candidate'
    $exe = Join-Path $candidate 'ZeldaMaker.exe'
    Assert-Test 'unsigned-apphost' ((Get-AuthenticodeSignature -FilePath $exe).Status -eq 'NotSigned')
    $files = @(Get-ChildItem -LiteralPath $candidate -File -Recurse)
    $entries = @($result.artifacts)
    Assert-Test 'manifest-file-count' ($entries.Count -eq $files.Count -and $entries.Count -gt 0)
    foreach ($file in $files) {
        $relative = $file.FullName.Substring($candidate.Length + 1)
        $entry = @($entries | Where-Object { $_.path -ceq $relative })
        Assert-Test "manifest:$relative" ($entry.Count -eq 1 -and $entry[0].bytes -eq $file.Length -and $entry[0].sha256 -eq (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash)
    }
    $p = Start-Process -FilePath $exe -ArgumentList '--invalid-test-argument' -PassThru
    try {
        if (-not $p.WaitForExit(30000)) { $p.Kill(); throw 'Invalid argument test timed out.' }
        Assert-Test 'invalid-argument-exit-2' ($p.ExitCode -eq 2)
    } finally { $p.Dispose() }
    # Compile and exercise the independent libraries from the same owned exact source.
    $source = Join-Path $buildRun 'source'
    $coreProject = Join-Path $source 'tests\ZeldaMaker.Core.Regression\ZeldaMaker.Core.Regression.csproj'
    $coreLog = Join-Path $run 'core-regression.log'
    $previous = $ErrorActionPreference
    Push-Location $source
    try {
        $ErrorActionPreference = 'Continue'
        & dotnet restore $coreProject --configfile (Join-Path $source 'NuGet.Config') 2>&1 |
            Out-File -LiteralPath $coreLog -Encoding utf8
        $restoreCode = $LASTEXITCODE
        Assert-Test 'core-regression-restore' ($restoreCode -eq 0)
        & dotnet run --project $coreProject -c Release --no-restore 2>&1 |
            Out-File -LiteralPath $coreLog -Encoding utf8 -Append
        $coreCode = $LASTEXITCODE
    } finally { $ErrorActionPreference = $previous; Pop-Location }
    if ($coreCode -ne 0) { Get-Content -LiteralPath $coreLog | Write-Host }
    Assert-Test 'core-regression-exit' ($coreCode -eq 0)
    $expectedCore = @('assembly-boundaries','profile-and-room-identity','invalid-identities','snapshot-ownership','empty-history','place','move','replace','remove','undo-redo','navigation-preserves-state','noop-preserves-redo','stale-atomic-rejection','invalid-atomic-rejection','multi-record-command','atomic-undo-redo','original-snapshot-preserved','native-bank-ownership','native-bank-bounds','native-pointer','native-pointer-rejection','native-room-command-framing','native-room-repeatable','native-room-malformed','native-warp-truncation','native-entity-framing','native-entity-malformed','native-primary-slot-boundary','native-identity-rejects-impostor','native-identity-rejects-revision','native-identity-rejects-header','model-room-group-boundaries','model-room-variant-identity','model-map-contexts','model-map-zero-and-boundaries','model-warp-structural-targets','model-object-namespaces','model-storage-aliases','model-storage-overlaps','model-primary-pointer-and-storage','model-unresolved-candidates','model-alternate-candidates','model-alternate-opcode-guard','model-reward-event-namespaces','model-layout-records','model-handler-table','model-dialogue-bounds-and-flags','model-sprite-configurations','model-overworld-overlay-context','model-overlay-ownership','cgb-2bpp','cgb-tile-addressing','cgb-tile-bounds','cgb-color-words','cgb-attributes','cgb-vram-bank-palette','cgb-flips','cgb-transparency','cgb-object-8x16','cgb-priority','cgb-metatile-composition','cgb-room-composition','cgb-graphics-ownership','cgb-integer-scale-and-pointer','ladx-graphics-room-and-addresses','ladx-graphics-metatile-context','ladx-graphics-frame-page','ladx-graphics-warp-bank-prefix','ladx-graphics-warp-prefix-rejection','ladx-graphics-explicit-context','ladx-graphics-keep-previous','ladx-graphics-explicit-inherited-tileset','ladx-graphics-unresolved-animation','ladx-graphics-unresolved-bank','ladx-graphics-bounds','native-macro-footprints','native-macro-malformed','native-alternate-overworld-overlay','native-alternate-overworld-guard','catalog-native-identities','catalog-context-search','catalog-authored-overlay-match','catalog-reference-context','workspace-adjacent-rooms','workspace-cell-navigation','workspace-project-session','workspace-footprint-bounds','draft-place-hit','draft-atomic-rejection','draft-move-history','draft-remove-history','draft-pixel-composition','draft-drag-anchor','native-footprint-observations','native-overworld-physics-guard','project-document-roundtrip','project-document-rejection','project-file-save-replace','project-file-conflict','project-recovery-verification','native-build-noop','native-build-deterministic','native-build-rejection','native-cell-plan','native-cell-plan-rejection','native-output-new-file','native-run-cell-split','native-run-combined','native-room-relocation','native-tree-placement','native-tree-rejection','native-original-tree-removal','native-original-tree-removal-rejection','native-tree-edge-removal','native-tree-run-removal','native-tree-vertical-run-removal','native-tree-clipped-removal','native-tree-border-guard','native-tree-left-top-removal','native-tree-address-mapping','native-room-ordered-overlap','native-room-replay-guards','draft-left-top-removal-preview','draft-clipped-removal','draft-original-removal-history','emulator-local-settings','emulator-safe-arguments','emulator-changed-input-rejection')
    $actualCore = @(Get-Content -LiteralPath $coreLog | Where-Object { $_ -cmatch '^PASS ' })
    foreach ($name in $expectedCore) {
        Assert-Test "core:$name" (@($actualCore | Where-Object { $_ -ceq "PASS $name" }).Count -eq 1)
    }
    Assert-Test 'core-regression-count' ($actualCore.Count -eq $expectedCore.Count)
    $rejectedRoot = Join-Path $run 'rejected'
    Invoke-RejectedBuild 'sign-without-thumbprint' $build @('-Sign','-EvidenceRoot',$rejectedRoot) 'Signing requires an explicit 40-character certificate thumbprint.'
    Invoke-RejectedBuild 'thumbprint-without-sign' $build @('-CertificateThumbprint',('0' * 40),'-EvidenceRoot',$rejectedRoot) 'Specify -Sign to use a certificate.'
    # Dirty-source rejection is exercised only in a disposable local clone.
    $fixture = Join-Path $run 'dirty-fixture'
    & git clone --quiet --no-hardlinks --no-checkout -- $root $fixture
    if ($LASTEXITCODE -ne 0) { throw 'Fixture clone failed.' }
    & git -C $fixture checkout --quiet --detach $commit
    if ($LASTEXITCODE -ne 0) { throw 'Fixture checkout failed.' }
    Set-Content -LiteralPath (Join-Path $fixture 'wp09-dirty-fixture.txt') -Value 'Synthetic dirty fixture'
    Invoke-RejectedBuild 'dirty-source' (Join-Path $fixture 'scripts\build.ps1') @('-EvidenceRoot',$rejectedRoot) 'An exact clean Git checkout is required.'
    Assert-Test 'no-rejected-build-output' (-not (Test-Path -LiteralPath $rejectedRoot))
    $after = @(& git status --porcelain --untracked-files=all)
    Assert-Test 'source-still-clean' ($LASTEXITCODE -eq 0 -and $after.Count -eq 0)
    $report.status = 'PASS'
} catch {
    $report.error = $_.Exception.Message
    throw
} finally {
    $report.endUtc = [DateTime]::UtcNow.ToString('o')
    if ($run -and (Test-Path -LiteralPath $run -PathType Container)) {
        $report | ConvertTo-Json -Depth 10 | Set-Content -LiteralPath (Join-Path $run 'test-result.json') -Encoding UTF8
        Write-Host "Evidence directory: $run"
        Write-Host "Result: $($report.status)"
    }
    Pop-Location
}
