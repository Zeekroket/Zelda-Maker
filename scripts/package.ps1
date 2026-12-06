[CmdletBinding()]
param(
    [switch]$Sign,
    [string]$CertificateThumbprint,
    [string]$CompilerPath,
    [switch]$TestInstall,
    [string]$EvidenceRoot = (Join-Path $env:LOCALAPPDATA 'Zeekroket\Zelda-Maker\package-evidence')
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$run = $null
$report = [ordered]@{
    schema = 1; product = 'Zelda Maker'; workPackage = 'WP-10'
    startUtc = [DateTime]::UtcNow.ToString('o')
    status = 'FAILED'; commit = $null; signed = [bool]$Sign
    checks = @(); packages = @(); installerTest = 'NOT_RUN'; error = $null
}
$payloadNames = @('ZeldaMaker.exe','ZeldaMaker.dll','ZeldaMaker.Core.dll','ZeldaMaker.GameBoy.dll','ZeldaMaker.deps.json','ZeldaMaker.runtimeconfig.json')
function Assert-Package {
    param([string]$Name,[bool]$Condition)
    $state = if ($Condition) { 'PASS' } else { 'FAIL' }
    $report.checks += [ordered]@{ name = $Name; status = $state }
    Write-Host "$state $Name"
    if (-not $Condition) { throw "Packaging verification failed: $Name" }
}
function Invoke-Smoke {
    param([string]$Name,[string]$Directory,[string]$Mode,[int]$Expected = 0)
    $p = Start-Process -FilePath (Join-Path $Directory 'ZeldaMaker.exe') -ArgumentList "--smoke-test-$Mode" -PassThru
    try {
        if (-not $p.WaitForExit(30000)) { $p.Kill(); throw 'Package smoke test timed out.' }
        Assert-Package $Name ($p.ExitCode -eq $Expected)
    } finally { $p.Dispose() }
}
function Test-Payload {
    param([string]$Name,[string]$Directory,[string]$Mode)
    foreach ($filename in $payloadNames) {
        $path = Join-Path $Directory $filename
        $expected = @($buildResult.artifacts | Where-Object { $_.path -ceq $filename })
        Assert-Package "$Name-$filename" ((Test-Path -LiteralPath $path -PathType Leaf) -and $expected.Count -eq 1 -and (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash -eq $expected[0].sha256)
    }
    $sig = Get-AuthenticodeSignature -FilePath (Join-Path $Directory 'ZeldaMaker.exe')
    if ($Sign) {
        Assert-Package "$Name-signature" ($sig.Status -eq 'Valid' -and $sig.SignerCertificate.Thumbprint -eq $CertificateThumbprint -and $null -ne $sig.TimeStamperCertificate)
    } else {
        Assert-Package "$Name-unsigned" ($sig.Status -eq 'NotSigned')
    }
    Invoke-Smoke "$Name-mode-smoke" $Directory $Mode
}
function Invoke-Setup {
    param([string]$Name,[string]$File,[string[]]$Arguments,[bool]$Reject = $false)
    $p = Start-Process -FilePath $File -ArgumentList $Arguments -Wait -PassThru
    try {
        $report.checks += [ordered]@{ name = "$Name-exit"; exitCode = $p.ExitCode }
        Assert-Package $Name ($(if ($Reject) { $p.ExitCode -ne 0 } else { $p.ExitCode -eq 0 }))
    } finally { $p.Dispose() }
}
Push-Location $root
try {
    if ($env:OS -ne 'Windows_NT' -or $env:PROCESSOR_ARCHITECTURE -ne 'AMD64') { throw 'Windows x64 PowerShell is required.' }
    if ($Sign -and $CertificateThumbprint -notmatch '^[0-9A-Fa-f]{40}$') { throw 'Explicit signing certificate thumbprint required.' }
    if (-not $Sign -and $CertificateThumbprint) { throw 'Specify -Sign to use a certificate.' }
    if ($TestInstall -and -not $CompilerPath) { throw 'Installer testing requires an explicitly selected compiler.' }
    $commit = [string](& git rev-parse HEAD)
    if ($LASTEXITCODE -ne 0) { throw 'Git identity unavailable.' }
    $dirty = @(& git status --porcelain --untracked-files=all)
    if ($LASTEXITCODE -ne 0 -or $dirty.Count -ne 0) { throw 'An exact clean Git checkout is required.' }
    $report.commit = $commit
    if ($CompilerPath) {
        $compiler = Get-Item -LiteralPath $CompilerPath
        if ($compiler.PSIsContainer -or $compiler.Name -ine 'ISCC.exe') { throw 'Select the actual Inno Setup ISCC.exe.' }
        $signature = Get-AuthenticodeSignature -FilePath $compiler.FullName
        if ($signature.Status -ne 'Valid' -or $signature.SignerCertificate.Subject -notmatch '(Jordan Russell|Pyrsys B\.V\.)') { throw 'Compiler publisher or Authenticode verification failed.' }
        $report.compiler = [ordered]@{ fileVersion = $compiler.VersionInfo.FileVersion; productVersion = $compiler.VersionInfo.ProductVersion; engineVersion = $null; sha256 = (Get-FileHash -LiteralPath $compiler.FullName -Algorithm SHA256).Hash; publisher = $signature.SignerCertificate.Subject; signature = [string]$signature.Status }
        Write-Host "Compiler file version: $($report.compiler.fileVersion); product version: $($report.compiler.productVersion); publisher: $($report.compiler.publisher); SHA256: $($report.compiler.sha256)"
    }
    if ($TestInstall) {
        foreach ($reg in @('HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\Zeekroket.ZeldaMaker_is1','HKCU:\Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\Zeekroket.ZeldaMaker_is1','HKLM:\Software\Microsoft\Windows\CurrentVersion\Uninstall\Zeekroket.ZeldaMaker_is1','HKLM:\Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\Zeekroket.ZeldaMaker_is1')) {
            if (Test-Path -LiteralPath $reg) { throw 'An existing Zelda Maker installation was detected. Use a separate test account or VM.' }
        }
        if (Test-Path -LiteralPath (Join-Path $env:LOCALAPPDATA 'Programs\Zeekroket\Zelda Maker')) { throw 'Existing default installation folder detected.' }
    }
    $run = Join-Path ([System.IO.Path]::GetFullPath($EvidenceRoot)) ('WP10-' + [Guid]::NewGuid().ToString('N'))
    if (Test-Path -LiteralPath $run) { throw 'Run directory already exists.' }
    New-Item -ItemType Directory -Path $run | Out-Null
    Write-Host "Evidence directory: $run"
    $buildRoot = Join-Path $run 'build'
    $buildArgs = @{ EvidenceRoot = $buildRoot }
    if ($Sign) { $buildArgs.Sign = $true; $buildArgs.CertificateThumbprint = $CertificateThumbprint }
    & (Join-Path $root 'scripts\build.ps1') @buildArgs
    $buildRuns = @(Get-ChildItem -LiteralPath $buildRoot -Directory)
    Assert-Package 'single-owned-build' ($buildRuns.Count -eq 1)
    $buildRun = $buildRuns[0].FullName
    $buildResult = Get-Content -LiteralPath (Join-Path $buildRun 'build-result.json') -Raw | ConvertFrom-Json
    Assert-Package 'exact-build-evidence' ($buildResult.status -eq 'PASS' -and $buildResult.commit -eq $commit -and $buildResult.clean -and $buildResult.signRequested -eq [bool]$Sign -and $buildResult.resolvedNuGetPackages -eq 0)
    $candidate = Join-Path $buildRun 'candidate'
    $candidateFiles = @(Get-ChildItem -LiteralPath $candidate -File -Recurse)
    Assert-Package 'candidate-manifest-count' ($candidateFiles.Count -eq @($buildResult.artifacts).Count)
    foreach ($file in $candidateFiles) {
        $relative = $file.FullName.Substring($candidate.Length + 1)
        $entry = @($buildResult.artifacts | Where-Object { $_.path -ceq $relative })
        Assert-Package "candidate:$relative" ($entry.Count -eq 1 -and $entry[0].bytes -eq $file.Length -and $entry[0].sha256 -eq (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash)
    }
    $portable = Join-Path $run 'portable-payload'
    New-Item -ItemType Directory -Path $portable | Out-Null
    foreach ($filename in $payloadNames) {
        Copy-Item -LiteralPath (Join-Path $candidate $filename) -Destination (Join-Path $portable $filename)
    }
    Set-Content -LiteralPath (Join-Path $portable 'portable.flag') -Value 'ZeldaMaker-portable-v1' -Encoding ASCII -NoNewline
    @(
        'Zelda Maker 0.1.0-dev - local development validation only'
        "Source commit: $commit"
        'Requires separately installed official Microsoft .NET 10 Desktop Runtime (x64).'
        'No ROM editor functionality, ROMs, emulator or runtime included.'
        'No public distribution or software license granted by this package.'
        'Portable state belongs to this directory; installed state is separate.'
        'No project or settings persistence implemented in this foundation.'
    ) | Set-Content -LiteralPath (Join-Path $portable 'PACKAGE-README.txt') -Encoding UTF8
    $zip = Join-Path $run 'ZeldaMaker-0.1.0-dev-win-x64-portable.zip'
    Compress-Archive -Path (Join-Path $portable '*') -DestinationPath $zip
    $extracted = Join-Path $run 'portable-extracted'
    Expand-Archive -LiteralPath $zip -DestinationPath $extracted
    $portableFiles = @(Get-ChildItem -LiteralPath $extracted -File -Recurse)
    $expectedNames = @($payloadNames + @('portable.flag','PACKAGE-README.txt'))
    Assert-Package 'portable-exact-file-set' ($portableFiles.Count -eq $expectedNames.Count -and @($portableFiles | Where-Object { $_.DirectoryName -ne $extracted -or $_.Name -cnotin $expectedNames }).Count -eq 0)
    foreach ($filename in $expectedNames) {
        Assert-Package "zip:$filename" ((Get-FileHash -LiteralPath (Join-Path $portable $filename) -Algorithm SHA256).Hash -eq (Get-FileHash -LiteralPath (Join-Path $extracted $filename) -Algorithm SHA256).Hash)
    }
    Test-Payload 'portable' $extracted 'portable'
    Invoke-Smoke 'portable-rejects-installed-mode' $extracted 'installed' 1
    Set-Content -LiteralPath (Join-Path $extracted 'installed.flag') -Value 'Synthetic conflicting mode' -Encoding ASCII
    Invoke-Smoke 'conflicting-markers-rejected' $extracted 'portable' 1
    Remove-Item -LiteralPath (Join-Path $extracted 'installed.flag')
    $report.packages += [ordered]@{ name = (Split-Path $zip -Leaf); sha256 = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash; bytes = (Get-Item -LiteralPath $zip).Length }
    if ($CompilerPath) {
        $installed = Join-Path $run 'installed-payload'
        New-Item -ItemType Directory -Path $installed | Out-Null
        foreach ($filename in $payloadNames) {
            Copy-Item -LiteralPath (Join-Path $portable $filename) -Destination (Join-Path $installed $filename)
        }
        Set-Content -LiteralPath (Join-Path $installed 'installed.flag') -Value 'ZeldaMaker-installed-v1' -Encoding ASCII -NoNewline
        @('Zelda Maker 0.1.0-dev - local development validation only',"Source commit: $commit",'Requires official .NET 10 Desktop Runtime (x64), installed separately.','No ROMs, emulator, runtime or public distribution permission included.','Installed data belongs to LocalApplicationData; no project persistence yet.') | Set-Content -LiteralPath (Join-Path $installed 'PACKAGE-README.txt') -Encoding UTF8
        Test-Payload 'installer-staged' $installed 'installed'
        $recipe = Join-Path $root 'installer\ZeldaMaker.iss'
        $compileLog = Join-Path $run 'installer-compile.log'
        $previous = $ErrorActionPreference
        try {
            $ErrorActionPreference = 'Continue'
            & $compiler.FullName "/DPayloadDir=$installed" "/DPackageDir=$run" $recipe 2>&1 |
                Out-File -LiteralPath $compileLog -Encoding UTF8
            $code = $LASTEXITCODE
        } finally { $ErrorActionPreference = $previous }
        $report.compiler.exitCode = $code
        $logText = Get-Content -LiteralPath $compileLog -Raw
        $engine = [regex]::Match($logText, '(?im)^Compiler engine version:\s+Inno Setup\s+(\d+\.\d+\.\d+(?:\.\d+)?)\b')
        if (-not $engine.Success) { throw "Cannot verify compiler engine version. See $compileLog" }
        $report.compiler.engineVersion = $engine.Groups[1].Value
        $engineVersion = [version]$report.compiler.engineVersion
        Write-Host "Compiler engine: $engineVersion"
        if ($engineVersion.Major -ne 6 -or $engineVersion.Minor -lt 3) { throw 'Expected Inno Setup engine 6.3 or later in the 6.x family.' }
        if ($code -ne 0) {
            # Print compiler errors, not the complete potentially identifying compiler log.
            $logText -split '\r?\n' | Where-Object { $_ -match '^\s*(Error|Fatal|Compile aborted)' } | ForEach-Object { Write-Host $_ }
            throw "Inno Setup compilation failed (exit $code). See $compileLog"
        }
        $setup = Join-Path $run 'ZeldaMaker-0.1.0-dev-win-x64-setup.exe'
        Assert-Package 'installer-created' (Test-Path -LiteralPath $setup -PathType Leaf)
        if ($Sign) {
            $cert = Get-Item -LiteralPath ('Cert:\CurrentUser\My\' + $CertificateThumbprint)
            $null = Set-AuthenticodeSignature -FilePath $setup -Certificate $cert -HashAlgorithm SHA256 -TimestampServer 'http://timestamp.digicert.com'
            $sig = Get-AuthenticodeSignature -FilePath $setup
            Assert-Package 'installer-signature' ($sig.Status -eq 'Valid' -and $sig.SignerCertificate.Thumbprint -eq $CertificateThumbprint -and $null -ne $sig.TimeStamperCertificate)
            $report.installerSignature = [ordered]@{ status = [string]$sig.Status; signer = $sig.SignerCertificate.Subject; thumbprint = $sig.SignerCertificate.Thumbprint; timestamp = $sig.TimeStamperCertificate.Subject }
        } else {
            Assert-Package 'installer-unsigned' ((Get-AuthenticodeSignature -FilePath $setup).Status -eq 'NotSigned')
        }
        $report.packages += [ordered]@{ name = (Split-Path $setup -Leaf); sha256 = (Get-FileHash -LiteralPath $setup -Algorithm SHA256).Hash; bytes = (Get-Item -LiteralPath $setup).Length }
        if ($TestInstall) {
            $report.installerTest = 'FAILED'
            $target = Join-Path $run 'installed-test'
            $common = @('/VERYSILENT','/SUPPRESSMSGBOXES','/NORESTART','/NOICONS','/SP-')
            Invoke-Setup 'reject-portable-target' $setup ($common + @("/DIR=""$extracted""","/LOG=""$(Join-Path $run 'reject-portable.log')""")) $true
            Assert-Package 'portable-rejection-reason' ((Get-Content -LiteralPath (Join-Path $run 'reject-portable.log') -Raw).Contains('this contains a portable copy.'))
            Test-Payload 'portable-after-rejection' $extracted 'portable'
            $unowned = Join-Path $run 'unowned-target'
            New-Item -ItemType Directory -Path $unowned | Out-Null
            $unownedFile = Join-Path $unowned 'unrelated.txt'
            Set-Content -LiteralPath $unownedFile -Value 'Synthetic unrelated directory' -Encoding ASCII
            $unownedHash = (Get-FileHash -LiteralPath $unownedFile -Algorithm SHA256).Hash
            Invoke-Setup 'reject-unowned-target' $setup ($common + @("/DIR=""$unowned""","/LOG=""$(Join-Path $run 'reject-unowned.log')""")) $true
            Assert-Package 'unowned-rejection-reason' ((Get-Content -LiteralPath (Join-Path $run 'reject-unowned.log') -Raw).Contains('Choose an empty folder or an existing Zelda Maker installation.'))
            Assert-Package 'unowned-preserved' ((Get-FileHash -LiteralPath $unownedFile -Algorithm SHA256).Hash -eq $unownedHash -and @(Get-ChildItem -LiteralPath $unowned -Force).Count -eq 1)
            Invoke-Setup 'install' $setup ($common + @("/DIR=""$target""","/LOG=""$(Join-Path $run 'install.log')"""))
            Test-Payload 'installed' $target 'installed'
            $sentinel = Join-Path $target 'unrelated-fixture.txt'
            Set-Content -LiteralPath $sentinel -Value 'Preserve this synthetic unrelated file.' -Encoding ASCII
            $sentinelHash = (Get-FileHash -LiteralPath $sentinel -Algorithm SHA256).Hash
            Invoke-Setup 'same-version-reinstall' $setup ($common + @("/DIR=""$target""","/LOG=""$(Join-Path $run 'reinstall.log')"""))
            Test-Payload 'reinstalled' $target 'installed'
            Assert-Package 'reinstall-preserves-unrelated' ((Get-FileHash -LiteralPath $sentinel -Algorithm SHA256).Hash -eq $sentinelHash)
            $uninstallers = @(Get-ChildItem -LiteralPath $target -Filter 'unins*.exe' -File)
            Assert-Package 'one-owned-uninstaller' ($uninstallers.Count -eq 1)
            Invoke-Setup 'uninstall' $uninstallers[0].FullName @('/VERYSILENT','/SUPPRESSMSGBOXES','/NORESTART',"/LOG=""$(Join-Path $run 'uninstall.log')""")
            Assert-Package 'uninstall-preserves-unrelated' ((Get-FileHash -LiteralPath $sentinel -Algorithm SHA256).Hash -eq $sentinelHash)
            foreach ($filename in ($payloadNames + @('installed.flag','PACKAGE-README.txt'))) {
                Assert-Package "uninstall:$filename" (-not (Test-Path -LiteralPath (Join-Path $target $filename)))
            }
            $report.installerTest = 'PASS'
        }
    }
    $after = @(& git status --porcelain --untracked-files=all)
    Assert-Package 'source-still-clean' ($LASTEXITCODE -eq 0 -and $after.Count -eq 0)
    foreach ($package in $report.packages) {
        Write-Host "Package: $($package.name); bytes: $($package.bytes); SHA256: $($package.sha256)"
    }
    $report.status = 'PASS'
} catch {
    $report.error = $_.Exception.Message
    throw
} finally {
    $report.endUtc = [DateTime]::UtcNow.ToString('o')
    if ($run -and (Test-Path -LiteralPath $run -PathType Container)) {
        $report | ConvertTo-Json -Depth 10 | Set-Content -LiteralPath (Join-Path $run 'package-result.json') -Encoding UTF8
        Write-Host "Evidence directory: $run"
        Write-Host "Result: $($report.status); installer test: $($report.installerTest)"
    }
    Pop-Location
}
