param(
    [string]$AutoHotkeyPath = "$PSScriptRoot/../../.tools/AutoHotkey/AutoHotkey64.exe",
    [ValidateRange(3, 45)][int]$TimeoutSeconds = 15
)
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/RunSupport.ps1"

$run = New-FoundationRun 'fixture-handshake'
$runId = [guid]::NewGuid()
$summary = [ordered]@{
    RunId = $runId; RunDirectory = $run.Path
    Suite = 'Fixture handshake'; Outcome = 'Failed'
    Evidence = 'Separate-process fixture observation'
    Target = $null; VisibleBounds = $null; Foreground = $null; ObservedAt = $null
    Exited = $null; Reason = $null
}
$fixture = $null
$held = $false
$mutex = $null
$status = 1
try {
    if (![Environment]::UserInteractive -or [Diagnostics.Process]::GetCurrentProcess().SessionId -eq 0) {
        $summary.Outcome = 'Blocked'
        throw 'An interactive Windows desktop is required.'
    }
    if (!(Test-Path -LiteralPath $AutoHotkeyPath -PathType Leaf)) {
        $summary.Outcome = 'Blocked'
        throw 'Pass -AutoHotkeyPath to the AutoHotkey v2 executable used by the legacy fixture.'
    }

    Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;

namespace EveWindowArranger.FixtureProbe
{
    [StructLayout(LayoutKind.Sequential)]
    public struct Rect { public int Left, Top, Right, Bottom; }

    public static class Native
    {
        public const uint ExtendedFrameBounds = 9;

        [DllImport("user32.dll")]
        public static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);

        [DllImport("user32.dll")]
        public static extern IntPtr GetForegroundWindow();

        [DllImport("dwmapi.dll")]
        public static extern int DwmGetWindowAttribute(IntPtr window, uint attribute, out Rect value, uint size);
    }
}
'@
    $watch = [Diagnostics.Stopwatch]::StartNew()
    $mutex = [Threading.Mutex]::new($false, $DesktopReservation)
    $held = Use-DesktopReservation $mutex (Get-RemainingTime $watch $TimeoutSeconds)
    if (!$held) {
        $summary.Outcome = 'Blocked'
        throw 'Desktop reservation timed out.'
    }

    $ready = Join-Path $run.Data 'fixture-window.txt'
    $script = Join-Path $RepoRoot 'tests/Fixture.ahk'
    $start = New-FoundationProcess (Resolve-Path -LiteralPath $AutoHotkeyPath).Path @('/ErrorStdOut', $script, $ready, '1') $run
    $fixture = [Diagnostics.Process]::Start($start)
    $processStarted = $fixture.StartTime.ToUniversalTime()
    $rawHandle = 0L
    do {
        if ($fixture.HasExited) { throw "Fixture exited before its handshake with code $($fixture.ExitCode)." }
        if ((Test-Path -LiteralPath $ready -PathType Leaf) -and
            [long]::TryParse((Get-Content -LiteralPath $ready -Raw), [ref]$rawHandle) -and $rawHandle -gt 0) {
            break
        }
        $remaining = Get-RemainingTime $watch $TimeoutSeconds
        Start-Sleep -Milliseconds ([Math]::Min(50, $remaining))
    } while ($true)

    $window = [IntPtr]$rawHandle
    $owner = 0u
    $thread = [EveWindowArranger.FixtureProbe.Native]::GetWindowThreadProcessId($window, [ref]$owner)
    if ($thread -eq 0 -or $fixture.HasExited -or $owner -ne $fixture.Id) {
        throw 'The handshake window does not belong to the process launched for this run.'
    }
    $rect = [EveWindowArranger.FixtureProbe.Rect]::new()
    $native = [EveWindowArranger.FixtureProbe.Native]
    $result = $native::DwmGetWindowAttribute($window, $native::ExtendedFrameBounds, [ref]$rect, 16)
    if ($result -ne 0 -or $rect.Right -le $rect.Left -or $rect.Bottom -le $rect.Top) {
        throw "DWM did not return a usable visible rectangle (result $result)."
    }
    if ($native::GetWindowThreadProcessId($window, [ref]$owner) -ne $thread -or
        $fixture.HasExited -or $owner -ne $fixture.Id) {
        throw 'The fixture identity changed while collecting evidence.'
    }
    $summary.Target = [ordered]@{
        RunId = $runId; ProcessId = $fixture.Id; ProcessStarted = $processStarted
        Window = @{ Token = [guid]::NewGuid().ToString('N') }
    }
    $summary.VisibleBounds = [ordered]@{
        X = $rect.Left; Y = $rect.Top
        Width = $rect.Right - $rect.Left; Height = $rect.Bottom - $rect.Top
        Space = 'WindowsPhysicalPixels'
    }
    $summary.Foreground = $native::GetForegroundWindow() -eq $window
    $summary.ObservedAt = [DateTimeOffset]::UtcNow
    $summary.Outcome = 'Passed'
    $status = 0
} catch {
    $summary.Reason = $_.Exception.Message
} finally {
    if ($fixture) {
        try {
            Stop-OwnedProcess $fixture
            $summary.Exited = $true
        } catch {
            $summary.Outcome = 'Failed'
            $summary.Exited = $false
            $summary.Reason = "Fixture cleanup failed. $($summary.Reason) $($_.Exception.Message)".Trim()
            $status = 1
        } finally {
            $fixture.Dispose()
        }
    }
    if ($held) { $mutex.ReleaseMutex() }
    if ($mutex) { $mutex.Dispose() }
    Write-RunSummary $run $summary
}
exit $status
