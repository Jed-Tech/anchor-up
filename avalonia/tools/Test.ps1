param(
    [ValidateSet('Contracts', 'Headless', 'Windows')]
    [string]$Suite = 'Contracts',
    [ValidateRange(5, 300)]
    [int]$TimeoutSeconds = 120
)
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/RunSupport.ps1"

$run = New-FoundationRun $Suite.ToLowerInvariant()
$project = @{ Contracts = 'Core.Tests'; Headless = 'Desktop.Tests'; Windows = 'Windows.Tests' }[$Suite]
$trx = Join-Path $run.Path 'results.trx'
$log = Join-Path $run.Path 'commands.log'
$summary = [ordered]@{
    RunId = $run.Id; Suite = $Suite; Outcome = 'Failed'; Sdk = '10.0.405'
    Evidence = @{ Contracts = 'Simulated contract'; Headless = 'Simulated headless'; Windows = 'Native availability boundary' }[$Suite]
    Passed = 0; Failed = 0; Skipped = 0; FailureReasons = @(); SkipReasons = @()
    Data = $run.Data; Build = (Join-Path $run.Path 'build'); Trx = $null; Log = $log
}
$code = 1
try {
    $commandArgs = @('test', "tests/EveWindowArranger.$project", '--artifacts-path', $summary.Build,
        '--results-directory', $run.Path, '--logger', 'trx;LogFileName=results.trx', '-p:RestoreLockedMode=true',
        '--disable-build-servers')
    $invocation = New-FoundationProcess $LocalSdk $commandArgs $run
    $result = Invoke-FoundationProcess $invocation ($TimeoutSeconds * 1000) $log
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
    } elseif ($summary.Passed -eq 0) {
        $summary.Outcome = 'Skipped'
        $summary.SkipReasons += 'No runnable tests executed.'
        $code = 0
    } else {
        $summary.Outcome = 'Passed'
        $code = 0
    }
} catch {
    $summary.FailureReasons += $_.Exception.Message
} finally {
    Write-RunSummary $run $summary
}
exit $code
