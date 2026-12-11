param(
    [string]$AutoHotkeyPath = "$PSScriptRoot\..\.tools\AutoHotkey\AutoHotkey64.exe",
    [ValidateSet('All', 'Main', 'CrossProcess', 'AppTimer', 'Settings', 'PanelDesign')]
    [string[]]$Suite = @('All')
)
$ErrorActionPreference = 'Stop'
if (-not (Test-Path -LiteralPath $AutoHotkeyPath)) {
    throw 'Pass -AutoHotkeyPath with the path to an AutoHotkey v2 executable.'
}
$suites = [ordered]@{
    Main = @('RunTests.ahk', 'PASS: \d+ assertions')
    CrossProcess = @('CrossProcessTests.ahk', 'PASS: six independent processes')
    AppTimer = @('AppTimerTests.ahk', 'PASS: \d+ app timer assertions')
    Settings = @('SettingsTests.ahk', 'PASS: \d+ settings and tray assertions')
    PanelDesign = @('PanelDesignTests.ahk', 'PASS: \d+ panel design assertions')
}
# Keep desktop suites sequential: they share focus and window stacking.
foreach ($name in $suites.Keys) {
    if ($Suite -notcontains 'All' -and $Suite -notcontains $name) {
        continue
    }
    $definition = $suites[$name]
    Write-Output "Running $name suite..."
    $taskResult = & $AutoHotkeyPath /ErrorStdOut "$PSScriptRoot\$($definition[0])" 2>&1 | Out-String
    Write-Output $taskResult
    # Explicit result text also detects parse failures from a Windows GUI executable.
    if ($taskResult -notmatch $definition[1] -or $taskResult -match 'FAIL:|==>') {
        exit 1
    }
}
exit 0
