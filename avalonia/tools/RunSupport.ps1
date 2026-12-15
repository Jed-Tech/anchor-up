$env:DOTNET_ADD_GLOBAL_TOOLS_TO_PATH = 'false'
$RepoRoot = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$AvaloniaRoot = Join-Path $RepoRoot 'avalonia'
$LocalSdkRoot = Join-Path $RepoRoot '.tools/dotnet'
$DesktopReservation = 'Local\EveWindowArranger.DesktopTests'

function Get-LocalDotnet {
    $windows = Join-Path $LocalSdkRoot 'dotnet.exe'
    $unix = Join-Path $LocalSdkRoot 'dotnet'
    if (Test-Path -LiteralPath $windows -PathType Leaf) { return $windows }
    if (Test-Path -LiteralPath $unix -PathType Leaf) { return $unix }
    if ($PSVersionTable.PSVersion.Major -ge 6 -and -not $IsWindows) { return $unix }
    return $windows
}

$LocalSdk = Get-LocalDotnet

function Get-FoundationCliHome {
    $path = Join-Path $RepoRoot '.tools/avalonia/cli-home'
    [IO.Directory]::CreateDirectory($path).FullName
}

function New-FoundationRun([string]$Kind) {
    $id = "$Kind-" + [Guid]::NewGuid().ToString('N')
    $path = Join-Path $RepoRoot ".tools/avalonia/$id"
    [IO.Directory]::CreateDirectory($path) | Out-Null
    $data = Join-Path $path 'data'
    [IO.Directory]::CreateDirectory($data) | Out-Null
    [pscustomobject]@{ Id = $id; Path = $path; Data = $data }
}

function Join-ProcessArguments([string[]]$Values) {
    # Escape quotes and trailing backslashes according to Windows argv rules.
    ($Values | ForEach-Object { '"' + ($_ -replace '(\\*)"', '$1$1\"' -replace '(\\+)$', '$1$1') + '"' }) -join ' '
}

function New-FoundationProcess([string]$File, [string[]]$CommandArgs, $Run) {
    $start = [Diagnostics.ProcessStartInfo]::new($File)
    if ($PSVersionTable.PSVersion.Major -ge 6 -and -not $IsWindows) {
        foreach ($value in @($CommandArgs)) { [void]$start.ArgumentList.Add($value) }
    } else {
        $start.Arguments = Join-ProcessArguments $CommandArgs
    }
    $start.UseShellExecute = $false
    $start.WorkingDirectory = $AvaloniaRoot
    $start.EnvironmentVariables['DOTNET_ROOT'] = $LocalSdkRoot
    $start.EnvironmentVariables['DOTNET_ROOT_X64'] = $LocalSdkRoot
    $start.EnvironmentVariables['DOTNET_ADD_GLOBAL_TOOLS_TO_PATH'] = 'false'
    $start.EnvironmentVariables['DOTNET_CLI_HOME'] = Get-FoundationCliHome
    $start.EnvironmentVariables['DOTNET_CLI_TELEMETRY_OPTOUT'] = '1'
    $start.EnvironmentVariables['DOTNET_GENERATE_ASPNET_CERTIFICATE'] = 'false'
    $start.EnvironmentVariables['DOTNET_NOLOGO'] = 'true'
    $start.EnvironmentVariables['MSBUILDDISABLENODEREUSE'] = '1'
    $start.EnvironmentVariables['EVE_FOUNDATION_TEST_ROOT'] = $Run.Data
    $start
}

function Stop-OwnedProcess($Process) {
    if ($Process -and !$Process.HasExited) {
        if ($PSVersionTable.PSVersion.Major -ge 7) { $Process.Kill($true) } else { $Process.Kill() }
        if (!$Process.WaitForExit(2000)) { throw "Owned process $($Process.Id) did not exit." }
    }
}

function Invoke-FoundationProcess($Start, [int]$TimeoutMs, [string]$Log) {
    $Start.CreateNoWindow = $true
    $Start.RedirectStandardOutput = $true
    $Start.RedirectStandardError = $true
    $rendered = if ($PSVersionTable.PSVersion.Major -ge 6 -and -not $IsWindows -and $Start.ArgumentList.Count -gt 0) {
        ($Start.ArgumentList -join ' ')
    } else {
        $Start.Arguments
    }
    Add-Content -LiteralPath $Log -Value "$($Start.FileName) $rendered"
    $process = [Diagnostics.Process]::Start($Start)
    try {
        $stdout = $process.StandardOutput.ReadToEndAsync()
        $stderr = $process.StandardError.ReadToEndAsync()
        if (!$process.WaitForExit($TimeoutMs)) {
            Stop-OwnedProcess $process
            Add-Content -LiteralPath $Log -Value "Timed out after $TimeoutMs ms."
            throw "$($Start.FileName) timed out after $TimeoutMs ms."
        }
        if (![Threading.Tasks.Task]::WaitAll([Threading.Tasks.Task[]]@($stdout, $stderr), 1000)) {
            throw "Output streams did not close after $($Start.FileName) exited."
        }
        Add-Content -LiteralPath $Log -Value ($stdout.Result + [Environment]::NewLine + $stderr.Result)
        [pscustomobject]@{ Code = $process.ExitCode; Text = $stdout.Result; ErrorText = $stderr.Result }
    } finally {
        $process.Dispose()
    }
}

function Use-DesktopReservation([Threading.Mutex]$Mutex, [int]$TimeoutMs) {
    try { return $Mutex.WaitOne($TimeoutMs) }
    catch [Threading.AbandonedMutexException] { return $true }
}

function Get-RemainingTime($Watch, [int]$TimeoutSeconds) {
    $remaining = $TimeoutSeconds * 1000 - $Watch.ElapsedMilliseconds
    if ($remaining -le 0) { throw "Desktop operation timed out after $TimeoutSeconds seconds." }
    [int]$remaining
}

function Start-FoundationDesktop($Run) {
    $exe = Join-Path $AvaloniaRoot 'src/EveWindowArranger.Desktop/bin/Debug/net10.0/EveWindowArranger.Desktop.exe'
    if (!(Test-Path -LiteralPath $exe -PathType Leaf)) { throw 'Build the Debug solution before running a desktop check.' }
    $start = New-FoundationProcess $exe @('--data-root', $Run.Data) $Run
    Add-Content -LiteralPath (Join-Path $Run.Path 'commands.log') -Value "$exe $($start.Arguments)"
    [Diagnostics.Process]::Start($start)
}

function Wait-FoundationWindow($App, $Watch, [int]$TimeoutSeconds) {
    do {
        $App.Refresh()
        if ($App.HasExited) { throw "Compiled shell exited early with code $($App.ExitCode)." }
        if ($App.MainWindowHandle -and $App.MainWindowTitle -eq 'Eve Window Arranger Foundation') { return }
        $left = Get-RemainingTime $Watch $TimeoutSeconds
        Start-Sleep -Milliseconds ([Math]::Min(75, $left))
    } while ($true)
}

function Close-FoundationDesktop($App) {
    if (!$App.HasExited) {
        if (!$App.CloseMainWindow() -or !$App.WaitForExit(2000)) {
            Stop-OwnedProcess $App
            throw 'The compiled shell did not close normally.'
        }
    }
    if ($App.ExitCode -ne 0) { throw "Compiled shell exited with code $($App.ExitCode)." }
}

function Invoke-FoundationUi($Run, $App, $Watch, [int]$TimeoutSeconds, [string[]]$CommandArgs) {
    $cli = (Get-Command winapp -CommandType Application).Source
    $allArgs = @('ui') + $CommandArgs + @('-a', [string]$App.Id, '--json')
    $start = New-FoundationProcess $cli $allArgs $Run
    $result = Invoke-FoundationProcess $start (Get-RemainingTime $Watch $TimeoutSeconds) (Join-Path $Run.Path 'commands.log')
    if ($result.Code -ne 0) {
        throw "winapp ui $($CommandArgs -join ' ') failed ($($result.Code)): $($result.ErrorText) $($result.Text)"
    }
    $result.Text | ConvertFrom-Json
}

function Write-RunSummary($Run, $Summary) {
    $path = Join-Path $Run.Path 'summary.json'
    $Summary | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $path -Encoding utf8
    Get-Content -LiteralPath $path -Raw
}
