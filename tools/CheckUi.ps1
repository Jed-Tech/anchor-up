param(
    [string]$AutoHotkeyPath = "$PSScriptRoot\..\.tools\AutoHotkey\AutoHotkey64.exe",
    [string]$WinAppPath = 'winapp',
    [ValidateRange(3, 45)]
    [int]$TimeoutSeconds = 15
)
$ErrorActionPreference = 'Stop'
$taskRuntime = (Resolve-Path -LiteralPath $AutoHotkeyPath).Path
$taskWinApp = (Get-Command $WinAppPath -CommandType Application -ErrorAction Stop).Source
$taskWatch = [Diagnostics.Stopwatch]::StartNew()
$taskRun = Join-Path $PSScriptRoot ('..\.tools\ui-check-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $taskRun | Out-Null
$taskRun = (Resolve-Path -LiteralPath $taskRun).Path
$taskApp = $null

function Get-RemainingTime {
    $remaining = $TimeoutSeconds * 1000 - $taskWatch.ElapsedMilliseconds
    if ($remaining -le 0) { throw "UI smoke check timed out after $TimeoutSeconds seconds." }
    return [int]$remaining
}

function Invoke-Ui {
    param([string[]]$CommandArgs)
    $process = New-Object Diagnostics.Process
    $started = $false
    try {
        $process.StartInfo.FileName = $taskWinApp
        $arguments = @('ui') + $CommandArgs + @('-a', [string]$taskApp.Id, '--json')
        $process.StartInfo.Arguments = ($arguments | ForEach-Object { '"' + $_ + '"' }) -join ' '
        $process.StartInfo.UseShellExecute = $false
        $process.StartInfo.CreateNoWindow = $true
        $process.StartInfo.RedirectStandardOutput = $true
        $process.StartInfo.RedirectStandardError = $true
        $null = $process.Start()
        $started = $true
        $stdout = $process.StandardOutput.ReadToEndAsync()
        $stderr = $process.StandardError.ReadToEndAsync()
        if (-not $process.WaitForExit((Get-RemainingTime))) {
            $process.Kill()
            $process.WaitForExit()
            throw "winapp ui $($CommandArgs[0]) timed out."
        }
        $output = $stdout.GetAwaiter().GetResult()
        $errors = $stderr.GetAwaiter().GetResult()
        if ($process.ExitCode -ne 0) { throw "winapp ui $($CommandArgs -join ' ') failed: $errors $output" }
        return $output | ConvertFrom-Json
    } finally {
        if ($started -and -not $process.HasExited) { $process.Kill(); $process.WaitForExit() }
        $process.Dispose()
    }
}

function Assert-SelectedPage {
    param([string]$Page)
    $state = Invoke-Ui -CommandArgs @('get-property', $Page, '--type', 'RadioButton', '--property', 'IsSelected')
    if ($state.properties.IsSelected -ne 'True') { throw "$Page is not selected." }
}

function Select-Page {
    param([string]$Page)
    # v0.7.1 supports type filters for reads, but not for invoke. Use the
    # selector from the typed query rather than an ambiguous text match.
    $tab = Invoke-Ui -CommandArgs @('get-property', $Page, '--type', 'RadioButton', '--property', 'IsSelected')
    $null = Invoke-Ui -CommandArgs @('invoke', $tab.element.selector)
    Assert-SelectedPage $Page
}

function Assert-Control {
    param([string]$Name, [string]$Type)
    $state = Invoke-Ui -CommandArgs @('get-property', $Name, '--type', $Type)
    if (-not $state.element.isEnabled -or $state.element.isOffscreen) {
        throw "$Name must be visible and enabled."
    }
}

try {
    $taskApp = Start-Process -FilePath $taskRuntime -ArgumentList @('/ErrorStdOut', ('"' + "$PSScriptRoot\CheckUi.ahk" + '"'), ('"' + $taskRun + '"')) -WindowStyle Hidden -RedirectStandardOutput "$taskRun\stdout.txt" -RedirectStandardError "$taskRun\stderr.txt" -PassThru
    # The UIA wait handles startup; no fixed multi-second sleeps or screenshots.
    $null = Invoke-Ui -CommandArgs @('wait-for', '0 EVE clients open.', '--timeout', '3000')
    Assert-SelectedPage Clients
    Assert-Control 'Arrange all clients' Button
    Assert-Control 'Arrange new clients' Button
    Write-Output 'PASS Clients: count and arrangement buttons'

    Select-Page Windows
    Assert-Control 'Monitors...' Button
    Write-Output 'PASS Windows: Monitors visible and enabled'

    Select-Page Settings
    $taskDefault = Invoke-Ui -CommandArgs @('get-value', 'Tray default action:', '--type', 'ComboBox')
    if ($taskDefault.text -ne 'Arrange all clients') { throw "Unexpected fresh default: $($taskDefault.text)" }
    Write-Output 'PASS Settings: default action is Arrange all clients'

    Select-Page Clients
    $taskState = @(Get-Content -LiteralPath "$taskRun\state.txt")
    if ($taskState.Count -ne 5 -or ($taskState[0..3] -join ',') -ne '0,0,0,0' -or $taskState[4] -ne 'Clients') {
        throw "Navigation changed arrangement state: $($taskState -join ',')"
    }
    $taskStatus = Invoke-Ui -CommandArgs @('get-value', 'Ready.', '--type', 'Text')
    if ($taskStatus.text -ne 'Ready.') { throw 'Expected idle status after navigation.' }
    Write-Output 'PASS Navigation: zero app/engine Arrange calls, no jobs or arrangement timer'
    Write-Output ('PASS UI smoke check ({0:N2}s)' -f $taskWatch.Elapsed.TotalSeconds)
} catch {
    $taskErrors = Get-Content -LiteralPath "$taskRun\stderr.txt" -Raw -ErrorAction SilentlyContinue
    $taskDetails = Get-Content -LiteralPath "$taskRun\stdout.txt" -Raw -ErrorAction SilentlyContinue
    throw "UI smoke check failed: $($_.Exception.Message) $taskErrors $taskDetails"
} finally {
    if ($taskApp) {
        if (-not $taskApp.HasExited) { $taskApp.Kill(); $taskApp.WaitForExit() }
        $taskApp.Dispose()
    }
    # This private run directory contains only these known generated files.
    foreach ($name in @('stdout.txt', 'stderr.txt', 'settings.ini', 'state.txt')) {
        $taskFile = Join-Path $taskRun $name
        if (Test-Path -LiteralPath $taskFile) { Remove-Item -LiteralPath $taskFile }
    }
    [IO.Directory]::Delete($taskRun, $false)
}
