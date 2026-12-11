param(
    [ValidateSet('Clients', 'Windows', 'Settings')]
    [string]$Page = 'Clients',
    [string]$AutoHotkeyPath = "$PSScriptRoot\..\.tools\AutoHotkey\AutoHotkey64.exe",
    [ValidateRange(1, 60)]
    [int]$TimeoutSeconds = 10
)
$ErrorActionPreference = 'Stop'
$taskRuntime = (Resolve-Path -LiteralPath $AutoHotkeyPath).Path
$taskFolder = Join-Path $PSScriptRoot '..\.tools\preview'
New-Item -ItemType Directory -Path $taskFolder -Force | Out-Null
$taskFolder = (Resolve-Path -LiteralPath $taskFolder).Path
$taskRun = Join-Path $taskFolder ([guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $taskRun | Out-Null
$taskCapture = Join-Path $taskRun ($Page.ToLowerInvariant() + '.png')
$taskOutput = Join-Path $taskFolder ($Page.ToLowerInvariant() + '.png')
$taskProcess = New-Object System.Diagnostics.Process
try {
    $taskProcess.StartInfo.FileName = $taskRuntime
    $taskProcess.StartInfo.Arguments = '/ErrorStdOut "{0}" "{1}" "{2}"' -f (Join-Path $PSScriptRoot 'Preview.ahk'), $Page, $taskCapture
    $taskProcess.StartInfo.UseShellExecute = $false
    $taskProcess.StartInfo.CreateNoWindow = $true
    $taskProcess.StartInfo.RedirectStandardOutput = $true
    $taskProcess.StartInfo.RedirectStandardError = $true
    $null = $taskProcess.Start()
    $taskStdout = $taskProcess.StandardOutput.ReadToEndAsync()
    $taskStderr = $taskProcess.StandardError.ReadToEndAsync()
    if (-not $taskProcess.WaitForExit($TimeoutSeconds * 1000)) {
        $taskProcess.Kill()
        $taskProcess.WaitForExit()
        throw "Preview timed out after $TimeoutSeconds seconds."
    }
    $taskMessages = $taskStdout.GetAwaiter().GetResult() + $taskStderr.GetAwaiter().GetResult()
    if ($taskProcess.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $taskCapture) -or $taskMessages -match 'FAIL:|==>') {
        throw "Preview capture failed: $taskMessages"
    }
    if ((Get-Item -LiteralPath $taskCapture).Length -eq 0) {
        throw 'Preview produced an empty image.'
    }
    Move-Item -LiteralPath $taskCapture -Destination $taskOutput -Force
    Write-Output $taskOutput
} finally {
    $taskProcess.Dispose()
    # Only remove known files from this invocation's private directory.
    foreach ($taskFile in @($taskCapture, (Join-Path $taskRun 'settings.ini'))) {
        if (Test-Path -LiteralPath $taskFile) {
            Remove-Item -LiteralPath $taskFile
        }
    }
    [System.IO.Directory]::Delete($taskRun, $false)
}
