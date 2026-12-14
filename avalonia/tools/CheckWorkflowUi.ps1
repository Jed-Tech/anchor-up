param(
    [ValidateRange(10, 90)][int]$TimeoutSeconds = 40,
    [ValidateRange(1, 900)][int]$RequireIdleSeconds = 60,
    [switch]$NativeFixtures,
    [string]$AutoHotkeyPath = "$PSScriptRoot/../../.tools/AutoHotkey/AutoHotkey64.exe"
)
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/RunSupport.ps1"

$run = New-FoundationRun $(if ($NativeFixtures) { 'native-workflow-uia' } else { 'workflow-uia' })
$windowTitle = if ($NativeFixtures) { 'Anchor Up native fixture workflows' } else { 'Anchor Up fixture workflows' }
$provenance = if ($NativeFixtures) { 'Native' } else { 'Simulated' }
$statePath = Join-Path $run.Data 'workflow-state.json'
$settingsPath = Join-Path $run.Data 'workflow-settings/settings.json'
$summary = [ordered]@{
    RunId = $run.Id; Outcome = 'Failed'; Evidence = "Live UI Automation with $provenance fixture providers"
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

function Get-FixtureBounds($State) {
    @($State.FixtureFrame.Windows | Sort-Object { $_.Target.ProcessStarted } | ForEach-Object VisibleBounds) |
        ConvertTo-Json -Compress
}

function Measure-NativePlacement($State) {
    $windows = @($State.FixtureFrame.Windows | Sort-Object { $_.Target.ProcessStarted })
    if ($windows.Count -ne 2 -or @($windows | Where-Object { !$_.Present -or !$_.VisibleBounds }).Count) {
        throw 'The native observer did not report both owned fixture windows.'
    }
    $work = $State.SelectedWorkArea
    $actual = @($windows | ForEach-Object VisibleBounds)
    $expectedXs = @($work.X, ($work.X + $work.Width - 1200))
    for ($i = 0; $i -lt 2; $i++) {
        $rect = $actual[$i]
        if ([Math]::Abs($rect.X - $expectedXs[$i]) -gt 2 -or [Math]::Abs($rect.Y - $work.Y) -gt 2 -or
            [Math]::Abs($rect.Width - 1200) -gt 2 -or [Math]::Abs($rect.Height - $work.Height) -gt 2 -or
            $rect.X -lt $work.X -or $rect.Y -lt $work.Y -or $rect.X + $rect.Width -gt $work.X + $work.Width -or
            $rect.Y + $rect.Height -gt $work.Y + $work.Height) {
            throw "Fixture $($i + 1) missed its independently expected work-area rectangle."
        }
    }
    $overlap = $actual[0].X + $actual[0].Width - $actual[1].X
    if ($overlap -le 0 -or $windows[1].Foreground -ne $true -or
        $null -eq $windows[0].StackPosition -or $null -eq $windows[1].StackPosition -or
        $windows[1].StackPosition -ge $windows[0].StackPosition) {
        throw 'Independent observations did not confirm overlap, final focus and later-above-earlier stacking.'
    }
    [ordered]@{ WorkArea = $work; Frames = $actual; HorizontalOverlap = $overlap
        StackPositions = @($windows | ForEach-Object StackPosition); FinalForeground = $windows[1].Target.ProcessId }
}

function Assert-OptionalChord($Chord, [string]$Name) {
    if ($null -eq $Chord) { return }
    $fields = @($Chord.PSObject.Properties.Name)
    $modifiers = @($Chord.modifiers)
    $allowed = @('Control', 'Alt', 'Shift')
    if ($fields -notcontains 'modifiers' -or $fields -notcontains 'key' -or
        @($fields | Where-Object { $_ -notin @('modifiers', 'key') }).Count -or
        $null -eq $Chord.modifiers -or
        @($modifiers | Where-Object { $_ -notin $allowed }).Count -or
        $modifiers.Count -ne @($modifiers | Select-Object -Unique).Count -or
        [string]::IsNullOrWhiteSpace([string]$Chord.key)) {
        throw "Fixture preferences.$Name is not a valid shortcut object or null."
    }
}

function Assert-Schema2Settings($Saved) {
    $root = @($Saved.PSObject.Properties.Name)
    if ($Saved.schemaVersion -ne 2) {
        throw 'Fixture settings did not round-trip schema 2 to the isolated root.'
    }
    if ($root -contains 'monitors') {
        throw 'Fixture settings persisted monitors instead of omitting them.'
    }
    $obsolete = @($root | Where-Object { $_ -in @('game', 'layout') -or $_ -notin @('schemaVersion', 'preferences') })
    if ($obsolete) {
        throw "Fixture settings contained obsolete or unexpected fields: $($obsolete -join ', ')."
    }
    $prefs = $Saved.preferences
    if ($null -eq $prefs) {
        throw 'Fixture settings did not persist preferences.'
    }
    $names = @($prefs.PSObject.Properties.Name)
    foreach ($required in @('arrangeAll', 'arrangeNew', 'trayAction', 'startWithWindows', 'detailedLogging')) {
        if ($names -notcontains $required) {
            throw "Fixture preferences omitted $required."
        }
    }
    $unexpected = @($names | Where-Object {
        $_ -notin @('arrangeAll', 'arrangeNew', 'trayAction', 'startWithWindows', 'detailedLogging')
    })
    if ($unexpected) {
        throw "Fixture preferences contained unexpected fields: $($unexpected -join ', ')."
    }
    Assert-OptionalChord $prefs.arrangeAll 'arrangeAll'
    Assert-OptionalChord $prefs.arrangeNew 'arrangeNew'
    if ($null -ne $prefs.arrangeAll -and $null -ne $prefs.arrangeNew) {
        $all = "$(@($prefs.arrangeAll.modifiers) -join '+')|$([string]$prefs.arrangeAll.key)"
        $next = "$(@($prefs.arrangeNew.modifiers) -join '+')|$([string]$prefs.arrangeNew.key)"
        if ($all -eq $next) {
            throw 'Fixture preferences used the same chord for All and New.'
        }
    }
    if ($prefs.trayAction -ne 'OpenPanel' -or $prefs.detailedLogging -ne $false -or
        $prefs.startWithWindows -isnot [bool]) {
        throw 'Fixture preferences did not persist OpenPanel, a boolean startup flag, and detailed logging false.'
    }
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
    $mode = if ($NativeFixtures) { '--native-workflow-fixture' } else { '--workflow-fixture' }
    $start = New-FoundationProcess $exe @($mode, '--data-root', $run.Data) $run
    if ($NativeFixtures) {
        if (!(Test-Path -LiteralPath $AutoHotkeyPath -PathType Leaf)) {
            $summary.Outcome = 'Blocked'
            throw 'The native workflow needs the AutoHotkey executable for its synthetic fixtures.'
        }
        $start.EnvironmentVariables['EVE_NATIVE_WORKFLOW_INTERPRETER'] = (Resolve-Path -LiteralPath $AutoHotkeyPath).Path
        $start.EnvironmentVariables['EVE_NATIVE_WORKFLOW_SCRIPT'] = Join-Path $RepoRoot 'tests/Fixture.ahk'
        Add-Type -TypeDefinition @"
using System;
using System.Runtime.InteropServices;
public static class WorkflowForeground {
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr window, out uint pid);
}
"@
    }
    $app = [Diagnostics.Process]::Start($start)
    $summary.Observed.Initial = Wait-WorkflowState { param($state) $state.Preview -eq 'NeedsInformation' }
    if ($summary.Observed.Initial.ActiveAssignments -ne 0 -or $summary.Observed.Initial.Discoveries -gt 0 -or $summary.Observed.Initial.SettingsSaved) {
        throw 'Fixture startup requested a batch or wrote settings.'
    }
    do {
        $app.Refresh()
        if ($app.HasExited) { throw "Workflow fixture exited early with code $($app.ExitCode)." }
        if ($app.MainWindowHandle -and $app.MainWindowTitle -eq $windowTitle) { break }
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
    if ($summary.Observed.Assigned.ActiveAssignments -ne 0 -or $summary.Observed.Assigned.Discoveries -gt 0) {
        throw 'Display assignment implicitly started the engine.'
    }
    if ($NativeFixtures) {
        if (@($summary.Observed.Initial.FixtureFrame.Windows | Where-Object Present).Count -ne 2 -or
            (Get-FixtureBounds $summary.Observed.Initial) -ne (Get-FixtureBounds $summary.Observed.Assigned) -or
            @($summary.Observed.Assigned.Findings | Where-Object { $_ -eq 'Overlap' }).Count -ne 2) {
            throw 'Display assignment did not preserve both baseline frames and report the permitted overlap.'
        }
        $foregroundOwner = 0u
        [void][WorkflowForeground]::GetWindowThreadProcessId([WorkflowForeground]::GetForegroundWindow(), [ref]$foregroundOwner)
        if ($foregroundOwner -ne $app.Id) {
            $summary.Outcome = 'Blocked'
            throw 'The owned WorkflowWindow did not receive foreground access through normal activation.'
        }
    }
    $null = Invoke-WorkflowUi @('invoke', 'ArrangeAll', '--action', 'invoke')
    $summary.Observed.Arranged = Wait-WorkflowState {
        param($state) $state.Status -like "${provenance}: Completed*" -or $state.Status -like "${provenance}: Failed*"
    }
    if ($NativeFixtures) {
        if ($summary.Observed.Arranged.Status -notlike 'Native: Completed. 2 completed.*') {
            $failed = @($summary.Observed.Arranged.Outcome.Windows | Where-Object { $_.Reason })
            if (@($failed | Where-Object Reason -eq 'Activation request was denied.').Count) {
                $summary.Outcome = 'Blocked'
            }
            $reasons = ($failed | ForEach-Object Reason) -join ', '
            throw "The native workflow did not complete both placements: $($summary.Observed.Arranged.Status) $reasons"
        }
        $summary.Observed.NativeGeometry = Measure-NativePlacement $summary.Observed.Arranged
    } elseif ($summary.Observed.Arranged.Discoveries -ne 1 -or $summary.Observed.Arranged.Moves -ne 1 -or
        $summary.Observed.Arranged.Activations -ne 1) {
        throw 'The explicit arrange command did not complete exactly one simulated fixture placement.'
    }

    $null = Invoke-WorkflowUi @('invoke', 'SettingsTab', '--action', 'select')
    $null = Invoke-WorkflowUi @('invoke', 'SaveSettings', '--action', 'invoke')
    $summary.Observed.Saved = Wait-WorkflowState { param($state) $state.SettingsSaved }
    $saved = Get-Content -LiteralPath $settingsPath -Raw | ConvertFrom-Json
    Assert-Schema2Settings $saved

    $null = Invoke-WorkflowUi @('invoke', 'LoadSettings', '--action', 'invoke')
    $summary.Observed.Reloaded = Wait-WorkflowState {
        param($state) $state.SettingsFeedback -eq 'Settings loaded.' -and $state.Preview -eq 'NeedsInformation'
    }
    $disabledAfterLoad = Invoke-WorkflowUi @('get-property', 'ArrangeAll', '--property', 'IsEnabled')
    if ($disabledAfterLoad.properties.IsEnabled -ne 'False' -or
        ($NativeFixtures -and (Get-FixtureBounds $summary.Observed.Arranged) -ne (Get-FixtureBounds $summary.Observed.Reloaded)) -or
        (!$NativeFixtures -and $summary.Observed.Reloaded.Discoveries -ne 1)) {
        throw 'Reloading settings did not leave placement blocked and fixture windows unchanged.'
    }

    Close-FoundationDesktop $app
    if ($NativeFixtures) {
        foreach ($fixture in $summary.Observed.Initial.FixtureFrame.Windows) {
            $child = Get-Process -Id $fixture.Target.ProcessId -ErrorAction SilentlyContinue
            if ($child -and $child.StartTime.ToUniversalTime() -eq [datetime]$fixture.Target.ProcessStarted) {
                throw "Owned fixture $($fixture.Target.ProcessId) remained alive after the workflow closed."
            }
        }
        $summary.Observed.FixtureCleanup = 'Both owned fixtures exited.'
    }
    $summary.Outcome = 'Passed'
    $code = 0
} catch {
    $summary.Reason = $_.Exception.Message
    $blockedPath = Join-Path $run.Data 'workflow-blocked.txt'
    if (Test-Path -LiteralPath $blockedPath -PathType Leaf) {
        $summary.Outcome = 'Blocked'
        $summary.Reason = Get-Content -LiteralPath $blockedPath -Raw
    }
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
    $evidenceWarning = Join-Path $run.Data 'workflow-evidence-warning.txt'
    if (Test-Path -LiteralPath $evidenceWarning -PathType Leaf) {
        $summary.EvidenceWarning = 'One or more workflow snapshots were missed. See workflow-evidence-warning.txt.'
    }
    Write-RunSummary $run $summary
}
exit $code
