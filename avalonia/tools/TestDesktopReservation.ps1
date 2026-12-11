$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/RunSupport.ps1"

$run = New-FoundationRun 'reservation'
$log = Join-Path $run.Path 'commands.log'
$summary = [ordered]@{
    RunId = $run.Id; Suite = 'Desktop reservation'; Outcome = 'Failed'; Evidence = 'Windows interprocess mutex'
    Contender = $null; Reacquired = $false; Reason = $null; Log = $log
}
$mutex = [Threading.Mutex]::new($false, $DesktopReservation)
$held = $false
try {
    $held = Use-DesktopReservation $mutex 3000
    if (!$held) { throw 'The reservation was already held.' }

    $shell = (Get-Process -Id $PID).Path
    $start = New-FoundationProcess $shell @('-NoProfile', '-File', (Join-Path $PSScriptRoot 'CheckUi.ps1'), '-TimeoutSeconds', '3') $run
    $child = Invoke-FoundationProcess $start 12000 $log
    $summary.Contender = $child.Text | ConvertFrom-Json
    if ($child.Code -ne 1 -or $summary.Contender.Outcome -ne 'Blocked' -or
        $summary.Contender.Reason -notlike '*Desktop reservation timed out*' -or (Test-Path $summary.Contender.State)) {
        throw 'The second process did not time out before shell startup.'
    }

    $mutex.ReleaseMutex()
    $held = $false
    $mutex.Dispose()
    $mutex = [Threading.Mutex]::new($false, $DesktopReservation)
    $held = Use-DesktopReservation $mutex 1000
    if (!$held) { throw 'The desktop reservation could not be reacquired after release.' }
    $summary.Reacquired = $true
    $summary.Outcome = 'Passed'
} catch {
    $summary.Reason = $_.Exception.Message
} finally {
    if ($held) { $mutex.ReleaseMutex() }
    $mutex.Dispose()
    Write-RunSummary $run $summary
}
if ($summary.Outcome -ne 'Passed') { exit 1 }
exit 0
