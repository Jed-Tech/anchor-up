param([ValidateRange(3, 45)][int]$TimeoutSeconds = 15)
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/RunSupport.ps1"

$run = New-FoundationRun 'uia'
$summary = [ordered]@{
    RunId = $run.Id; Suite = 'UIA'; Outcome = 'Failed'; Evidence = 'Compiled Windows shell with simulated providers'
    Expected = @{ InitialSelection = 'PresetSingle'; FinalSelection = 'PresetTwo'; Status = 'Simulated: Completed'; ArrangeRequests = 1; NativeCalls = 0 }
    Observed = [ordered]@{}; Reason = $null; Log = (Join-Path $run.Path 'commands.log')
    State = (Join-Path $run.Data 'foundation-state.json')
}
$watch = [Diagnostics.Stopwatch]::StartNew()
$mutex = [Threading.Mutex]::new($false, $DesktopReservation)
$held = $false
$app = $null
try {
    $held = Use-DesktopReservation $mutex (Get-RemainingTime $watch $TimeoutSeconds)
    if (!$held) {
        $summary.Outcome = 'Blocked'
        throw 'Desktop reservation timed out.'
    }
    $app = Start-FoundationDesktop $run
    Wait-FoundationWindow $app $watch $TimeoutSeconds
    $null = Invoke-FoundationUi $run $app $watch $TimeoutSeconds @('inspect', '--depth', '8')

    $first = Invoke-FoundationUi $run $app $watch $TimeoutSeconds @('get-property', 'PresetSingle', '--property', 'IsSelected')
    $second = Invoke-FoundationUi $run $app $watch $TimeoutSeconds @('get-property', 'PresetTwo', '--property', 'IsSelected')
    $summary.Observed.InitialSelection = $first.element.automationId
    if ($first.element.automationId -ne $summary.Expected.InitialSelection -or $first.properties.IsSelected -ne 'True' -or
        $second.element.automationId -ne 'PresetTwo' -or $second.properties.IsSelected -ne 'False') {
        throw 'UIA did not report the expected initial selection and alternate item.'
    }

    $null = Invoke-FoundationUi $run $app $watch $TimeoutSeconds @('invoke', $second.element.selector, '--action', 'select')
    $selected = Invoke-FoundationUi $run $app $watch $TimeoutSeconds @('get-property', 'PresetTwo', '--property', 'IsSelected')
    $summary.Observed.FinalSelection = $selected.element.automationId
    if ($selected.element.automationId -ne $summary.Expected.FinalSelection -or $selected.properties.IsSelected -ne 'True') {
        throw 'UIA did not change the sample selection.'
    }

    $idle = Get-Content -LiteralPath $summary.State -Raw | ConvertFrom-Json
    $summary.Observed.BeforeCommand = $idle
    if ($idle.SelectedIndex -ne 1 -or $idle.ArrangeRequests -ne 0 -or $idle.NativeCalls -ne 0 -or $idle.NativeProviderRegistered -ne $false) {
        throw 'Startup or navigation changed arrangement state.'
    }

    $button = Invoke-FoundationUi $run $app $watch $TimeoutSeconds @('get-property', 'RunSample', '--property', 'AutomationId')
    if ($button.element.automationId -ne 'RunSample') { throw 'The sample action has no matching stable UIA ID.' }
    $null = Invoke-FoundationUi $run $app $watch $TimeoutSeconds @('invoke', $button.element.selector, '--action', 'invoke')
    $null = Invoke-FoundationUi $run $app $watch $TimeoutSeconds @('wait-for', 'SampleStatus', '--value', $summary.Expected.Status, '--timeout', '3000')
    $status = Invoke-FoundationUi $run $app $watch $TimeoutSeconds @('get-property', 'SampleStatus', '--property', 'Name')
    if ($status.element.automationId -ne 'SampleStatus') { throw 'The sample status has no matching stable UIA ID.' }
    $state = Get-Content -LiteralPath $summary.State -Raw | ConvertFrom-Json
    $summary.Observed.Status = $status.properties.Name
    $summary.Observed.ArrangeRequests = $state.ArrangeRequests
    $summary.Observed.NativeCalls = $state.NativeCalls
    $summary.Observed.NativeProviderRegistered = $state.NativeProviderRegistered
    if ($status.properties.Name -ne $summary.Expected.Status -or $state.Status -ne $summary.Expected.Status -or
        $state.ArrangeRequests -ne 1 -or $state.NativeCalls -ne 0 -or $state.NativeProviderRegistered -ne $false) {
        throw 'UIA status and simulation evidence did not match the expected result.'
    }

    Close-FoundationDesktop $app
    $summary.Outcome = 'Passed'
} catch {
    $summary.Reason = $_.Exception.Message
} finally {
    try {
        if ($app) {
            try { Stop-OwnedProcess $app } finally { $app.Dispose() }
        }
    } finally {
        if ($held) { $mutex.ReleaseMutex() }
        $mutex.Dispose()
        Write-RunSummary $run $summary
    }
}
if ($summary.Outcome -ne 'Passed') { exit 1 }
exit 0
