param([ValidateRange(3, 45)][int]$TimeoutSeconds = 10)
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/RunSupport.ps1"

function Assert-PreviewImage([string]$Path) {
    if (!(Test-Path -LiteralPath $Path -PathType Leaf) -or (Get-Item -LiteralPath $Path).Length -eq 0) {
        throw 'The capture produced no image.'
    }
    Add-Type -AssemblyName System.Drawing
    $bitmap = [Drawing.Bitmap]::new($Path)
    try {
        $colors = [Collections.Generic.HashSet[int]]::new()
        for ($y = 1; $y -le 16; $y++) {
            for ($x = 1; $x -le 16; $x++) {
                $null = $colors.Add($bitmap.GetPixel([int]($bitmap.Width * $x / 17), [int]($bitmap.Height * $y / 17)).ToArgb())
            }
        }
        if ($colors.Count -lt 2) { throw 'The capture is a blank image.' }
    } finally {
        $bitmap.Dispose()
    }
}
$run = New-FoundationRun 'preview'
$png = Join-Path $run.Path 'foundation.png'
$summary = [ordered]@{
    RunId = $run.Id; Suite = 'Preview'; Outcome = 'Failed'; Evidence = 'Compiled Windows shell render'
    Capture = $null; Reason = $null; Log = (Join-Path $run.Path 'commands.log')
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
    try {
        $null = Invoke-FoundationUi $run $app $watch $TimeoutSeconds @('screenshot', '-o', $png)
        Assert-PreviewImage $png
    } catch {
        $summary.Reason = "Window capture failed: $($_.Exception.Message)"
        $window = $app.MainWindowHandle.ToInt64().ToString([Globalization.CultureInfo]::InvariantCulture)
        $null = Invoke-FoundationUi $run $app $watch $TimeoutSeconds @('screenshot', '--capture-screen', '-w', $window, '-o', $png)
        Assert-PreviewImage $png
    }

    Close-FoundationDesktop $app
    $summary.Capture = $png
    $summary.Outcome = 'Passed'
} catch {
    $summary.Reason = "$($summary.Reason) $($_.Exception.Message)".Trim()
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
