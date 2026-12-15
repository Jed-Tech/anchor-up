param(
    [ValidateSet('Contracts', 'Headless', 'Windows', 'NativeFixtures', 'NativeAdaptiveFixtures')]
    [string]$Suite = 'Contracts',
    [ValidateRange(5, 300)]
    [int]$TimeoutSeconds = 120,
    [string]$AutoHotkeyPath = "$PSScriptRoot/../../.tools/AutoHotkey/AutoHotkey64.exe",
    [ValidateRange(3, 120)][int]$ForegroundWaitSeconds = 60,
    [ValidateRange(0, 900)][int]$RequireIdleSeconds = 0,
    [switch]$MonitorSequence
)
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/RunSupport.ps1"

$run = New-FoundationRun $Suite.ToLowerInvariant()
$project = @{ Contracts = 'Core.Tests'; Headless = 'Desktop.Tests'; Windows = 'Windows.Tests'; NativeFixtures = 'Windows.Tests'; NativeAdaptiveFixtures = 'Windows.Tests' }[$Suite]
$trx = Join-Path $run.Path 'results.trx'
$log = Join-Path $run.Path 'commands.log'
$summary = [ordered]@{
    RunId = $run.Id; Suite = $Suite; Outcome = 'Failed'; Sdk = '10.0.405'
    Evidence = @{ Contracts = 'Simulated contract'; Headless = 'Simulated headless'; Windows = 'Windows availability and adapter checks'; NativeFixtures = 'Native separate-process fixture'; NativeAdaptiveFixtures = 'Native adaptive fixture' }[$Suite]
    Passed = 0; Failed = 0; Skipped = 0; FailureReasons = @(); SkipReasons = @()
    Data = $run.Data; Build = (Join-Path $run.Path 'build'); Trx = $null; Log = $log
}
$code = 1
$desktopSuite = $Suite -in @('NativeFixtures', 'NativeAdaptiveFixtures')
$monitorEvidence = $Suite -eq 'Windows' -and $env:EVE_MONITOR_NATIVE_EVIDENCE -eq '1'
$reserved = $desktopSuite -or $monitorEvidence
$mutex = $null
$held = $false
try {
    $windowsOnly = $Suite -in @('Windows', 'NativeFixtures', 'NativeAdaptiveFixtures')
    if ($windowsOnly -and $PSVersionTable.PSVersion.Major -ge 6 -and -not $IsWindows) {
        $summary.Outcome = 'Blocked'
        throw "$Suite requires Windows. Cloud Linux VMs run Contracts and Headless only."
    }
    if ($MonitorSequence -and !$monitorEvidence) {
        throw 'MonitorSequence requires -Suite Windows and EVE_MONITOR_NATIVE_EVIDENCE=1.'
    }
    if ($reserved) {
        $watch = [Diagnostics.Stopwatch]::StartNew()
        if (![Environment]::UserInteractive -or [Diagnostics.Process]::GetCurrentProcess().SessionId -eq 0 -or
            ($desktopSuite -and !(Test-Path -LiteralPath $AutoHotkeyPath -PathType Leaf))) {
            $summary.Outcome = 'Blocked'
            if ($monitorEvidence) { throw 'Monitor evidence requires an interactive desktop.' }
            throw 'The native fixture check requires an interactive desktop and an AutoHotkey v2 executable.'
        }
        $mutex = [Threading.Mutex]::new($false, $DesktopReservation)
        $held = Use-DesktopReservation $mutex (Get-RemainingTime $watch $TimeoutSeconds)
        if (!$held) {
            $summary.Outcome = 'Blocked'
            throw 'Desktop reservation timed out.'
        }
    }
    $commandArgs = @('test', "tests/EveWindowArranger.$project", '--artifacts-path', $summary.Build,
        '--results-directory', $run.Path, '--logger', 'trx;LogFileName=results.trx', '-p:RestoreLockedMode=true',
        '--disable-build-servers')
    if ($desktopSuite) {
        $commandArgs += @('--filter', 'FullyQualifiedName~NativeFixturePlacementTests')
    } elseif ($MonitorSequence) {
        $commandArgs += @('--filter', 'FullyQualifiedName~ReadsAndRecordsTheActiveWindowsDesktop')
    }
    $invocation = New-FoundationProcess $LocalSdk $commandArgs $run
    $invocation.EnvironmentVariables.Remove('EVE_MONITOR_SEQUENCE')
    if ($MonitorSequence) {
        $invocation.EnvironmentVariables['EVE_MONITOR_SEQUENCE'] = '1'
        $summary.Evidence = 'Supervised Extend / Duplicate / Extend'
        Write-Host ('Reserved desktop; monitor stage records: ' + $run.Data)
    }
    if ($desktopSuite) {
        $invocation.EnvironmentVariables['EVE_NATIVE_FIXTURE_INTERPRETER'] = (Resolve-Path -LiteralPath $AutoHotkeyPath).Path
        $invocation.EnvironmentVariables['EVE_NATIVE_FIXTURE_SCRIPT'] = Join-Path $RepoRoot 'tests/Fixture.ahk'
        $invocation.EnvironmentVariables['EVE_NATIVE_FIXTURE_CONTROLLER'] = Join-Path $PSScriptRoot 'FixtureForegroundController.ahk'
        $invocation.EnvironmentVariables['EVE_NATIVE_FIXTURE_FOREGROUND_WAIT'] = [string]$ForegroundWaitSeconds
        $invocation.EnvironmentVariables['EVE_NATIVE_FIXTURE_SCENARIO'] = $Suite
        $invocation.EnvironmentVariables['EVE_NATIVE_FIXTURE_IDLE_SECONDS'] = [string]$RequireIdleSeconds
        Write-Host 'The Anchor Up fixture controller confirms foreground access for this run.'
        $summary.FixtureEvidence = Join-Path $run.Data 'native-fixture.json'
    } else {
        $invocation.EnvironmentVariables.Remove('EVE_NATIVE_FIXTURE_INTERPRETER')
        $invocation.EnvironmentVariables.Remove('EVE_NATIVE_FIXTURE_SCRIPT')
        $invocation.EnvironmentVariables.Remove('EVE_NATIVE_FIXTURE_CONTROLLER')
        $invocation.EnvironmentVariables.Remove('EVE_NATIVE_FIXTURE_SCENARIO')
        $invocation.EnvironmentVariables.Remove('EVE_NATIVE_FIXTURE_IDLE_SECONDS')
        $invocation.EnvironmentVariables.Remove('EVE_NATIVE_FIXTURE_FOREGROUND_WAIT')
    }
    $remaining = if ($reserved) { Get-RemainingTime $watch $TimeoutSeconds } else { $TimeoutSeconds * 1000 }
    $result = Invoke-FoundationProcess $invocation $remaining $log
    if (Test-Path -LiteralPath $trx -PathType Leaf) {
        $summary.Trx = $trx
        [xml]$report = Get-Content -LiteralPath $trx -Raw
        $counters = $report.TestRun.ResultSummary.Counters
        $summary.Passed = [int]$counters.passed
        $summary.Failed = [int]$counters.failed + [int]$counters.error + [int]$counters.timeout + [int]$counters.aborted
        foreach ($test in $report.TestRun.Results.UnitTestResult) {
            if ($test.outcome -eq 'NotExecuted') {
                $summary.Skipped++
                $message = $test.Output.ErrorInfo.Message
                if (!$message) { $message = $test.Output.StdOut }
                if (!$message) { $message = 'See TRX result.' }
                $summary.SkipReasons += "$($test.testName): $message"
            } elseif ($test.outcome -ne 'Passed') {
                $summary.FailureReasons += "$($test.testName): $($test.Output.ErrorInfo.Message)"
            }
        }
    }
    if ($result.Code -ne 0 -or $summary.Failed -gt 0) {
        $summary.FailureReasons += "VSTest exit code $($result.Code). See commands.log and TRX."
    } elseif (!$summary.Trx) {
        $summary.FailureReasons += 'VSTest did not produce a TRX.'
    } elseif (($desktopSuite -or $MonitorSequence) -and ($summary.Passed + $summary.Skipped -ne 1)) {
        $summary.FailureReasons += 'The native filter did not yield exactly one test result.'
    } elseif (($desktopSuite -or $MonitorSequence) -and $summary.Skipped -gt 0) {
        $summary.Outcome = 'Blocked'
    } elseif ($MonitorSequence -and !(Test-Path -LiteralPath (Join-Path $run.Data 'extend-restored.json') -PathType Leaf)) {
        $summary.FailureReasons += 'Missing final supervised monitor record.'
    } elseif ($summary.Passed -eq 0) {
        $summary.Outcome = 'Skipped'
        if ($summary.Skipped -eq 0) { $summary.SkipReasons += 'No runnable tests executed.' }
        $code = 0
    } else {
        $summary.Outcome = 'Passed'
        $code = 0
    }
} catch {
    $summary.FailureReasons += $_.Exception.Message
} finally {
    if ($held) { $mutex.ReleaseMutex() }
    if ($mutex) { $mutex.Dispose() }
    Write-RunSummary $run $summary
}
exit $code
