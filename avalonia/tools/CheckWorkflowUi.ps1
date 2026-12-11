param(
    [ValidateRange(10, 90)][int]$TimeoutSeconds = 40,
    [ValidateRange(1, 900)][int]$RequireIdleSeconds = 60
)
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/RunSupport.ps1"

$run = New-FoundationRun 'workflow-uia'
$statePath = Join-Path $run.Data 'workflow-state.json'
$settingsPath = Join-Path $run.Data 'workflow-settings/settings.json'
$summary = [ordered]@{
    RunId = $run.Id; Outcome = 'Failed'; Evidence = 'Live UI Automation with simulated fixture providers'
    State = $statePath; Settings = $settingsPath; Observed = [ordered]@{}; Reason = $null
}
$watch = [Diagnostics.Stopwatch]::StartNew()
$mutex = [Threading.Mutex]::new($false, $DesktopReservation)
$held = $false
$app = $null
$code = 1

function Invoke-WorkflowUi([string[]]$Arguments) {
    $reason = $readiness.Invoke($null, @($RequireIdleSeconds))
    if ($reason) {
        $summary.Outcome = 'Blocked'
        throw $reason
    }
    Invoke-FoundationUi $run $app $watch $TimeoutSeconds $Arguments
}

function Wait-WorkflowState([scriptblock]$Condition) {
    do {
        if ($app.HasExited) { throw "Workflow fixture exited early with code $($app.ExitCode)." }
        if (Test-Path -LiteralPath $statePath -PathType Leaf) {
            $state = Get-Content -LiteralPath $statePath -Raw | ConvertFrom-Json
            if (& $Condition $state) { return $state }
        }
        $remaining = Get-RemainingTime $watch $TimeoutSeconds
        Start-Sleep -Milliseconds ([Math]::Min(70, $remaining))
    } while ($true)
}

try {
    $held = Use-DesktopReservation $mutex (Get-RemainingTime $watch $TimeoutSeconds)
    if (!$held) {
        $summary.Outcome = 'Blocked'
        throw 'Desktop reservation timed out.'
    }
    $readinessPath = Join-Path $AvaloniaRoot 'tests/EveWindowArranger.Windows.Tests/FixtureDesktopReadiness.cs'
    $readinessSource = "using System;`n" + (Get-Content -LiteralPath $readinessPath -Raw)
    $readinessType = Add-Type -PassThru -CompilerOptions '/nullable:enable' -TypeDefinition $readinessSource |
        Where-Object Name -eq 'FixtureDesktopReadiness'
    $readiness = $readinessType.GetMethod('GetBlockReason', [Reflection.BindingFlags]'Static, NonPublic')
    $reason = $readiness.Invoke($null, @($RequireIdleSeconds))
    if ($reason) {
        $summary.Outcome = 'Blocked'
        throw $reason
    }
    $exe = Join-Path $AvaloniaRoot 'src/EveWindowArranger.Desktop/bin/Debug/net10.0/EveWindowArranger.Desktop.exe'
    if (!(Test-Path -LiteralPath $exe -PathType Leaf)) { throw 'Build the Debug solution first.' }
    $start = New-FoundationProcess $exe @('--workflow-fixture', '--data-root', $run.Data) $run
    $app = [Diagnostics.Process]::Start($start)
    $summary.Observed.Initial = Wait-WorkflowState { param($state) $state.Preview -eq 'NeedsInformation' }
    if ($summary.Observed.Initial.Discoveries -ne 0 -or $summary.Observed.Initial.SettingsSaved) {
        throw 'Fixture startup requested a batch or wrote settings.'
    }
    do {
        $app.Refresh()
        if ($app.HasExited) { throw "Workflow fixture exited early with code $($app.ExitCode)." }
        if ($app.MainWindowHandle -and $app.MainWindowTitle -eq 'Anchor Up fixture workflows') { break }
        $remaining = Get-RemainingTime $watch $TimeoutSeconds
        Start-Sleep -Milliseconds ([Math]::Min(70, $remaining))
    } while ($true)

    $display = Invoke-WorkflowUi @('get-property', 'DisplaySelection', '--property', 'Name')
    $preview = Invoke-WorkflowUi @('get-property', 'PreviewSummary', '--property', 'IsEnabled')
    $blocked = Invoke-WorkflowUi @('get-property', 'ArrangeAll', '--property', 'IsEnabled')
    $summary.Observed.Accessibility = @{
        Display = $display.properties.Name; Preview = $preview.element.automationId; ArrangeInitiallyEnabled = $blocked.properties.IsEnabled
    }
    if ($display.properties.Name -ne 'Display' -or $preview.element.automationId -ne 'PreviewSummary' -or
        $blocked.properties.IsEnabled -ne 'False') { throw 'The expected accessible name, preview or disabled arrangement was absent.' }

    $null = Invoke-WorkflowUi @('invoke', 'AssignDisplay', '--action', 'invoke')
    $summary.Observed.Assigned = Wait-WorkflowState { param($state) $state.Preview -eq 'Ready' }
    if ($summary.Observed.Assigned.Discoveries -ne 0) { throw 'Display assignment implicitly started the engine.' }
    $null = Invoke-WorkflowUi @('invoke', 'ArrangeAll', '--action', 'invoke')
    $summary.Observed.Arranged = Wait-WorkflowState { param($state) $state.Status -like 'Simulated: Completed*' }
    if ($summary.Observed.Arranged.Discoveries -ne 1 -or $summary.Observed.Arranged.Moves -ne 1 -or
        $summary.Observed.Arranged.Activations -ne 1) { throw 'The explicit arrange command did not complete exactly one fixture placement.' }

    $null = Invoke-WorkflowUi @('invoke', 'SettingsTab', '--action', 'select')
    $null = Invoke-WorkflowUi @('invoke', 'SaveSettings', '--action', 'invoke')
    $summary.Observed.Saved = Wait-WorkflowState { param($state) $state.SettingsSaved }
    $saved = Get-Content -LiteralPath $settingsPath -Raw | ConvertFrom-Json
    if ($saved.schemaVersion -ne 1 -or $saved.game.executable -ne 'anchor-up-fixture.exe' -or
        $summary.Observed.Saved.Discoveries -ne 1) { throw 'Fixture settings did not round-trip to the isolated root.' }

    $null = Invoke-WorkflowUi @('invoke', 'LoadSettings', '--action', 'invoke')
    $summary.Observed.Reloaded = Wait-WorkflowState {
        param($state) $state.SettingsFeedback -eq 'Settings loaded.' -and $state.Preview -eq 'NeedsInformation'
    }
    if ($summary.Observed.Reloaded.Discoveries -ne 1) { throw 'Reloading settings implicitly started the engine.' }

    Close-FoundationDesktop $app
    $summary.Outcome = 'Passed'
    $code = 0
} catch {
    $summary.Reason = $_.Exception.Message
} finally {
    if ($app) {
        try { Stop-OwnedProcess $app }
        catch {
            $summary.Outcome = 'Failed'
            $summary.Reason = "Workflow fixture cleanup failed: $($_.Exception.Message)"
            $code = 1
        }
        finally { $app.Dispose() }
    }
    if ($held) { $mutex.ReleaseMutex() }
    $mutex.Dispose()
    Write-RunSummary $run $summary
}
exit $code
