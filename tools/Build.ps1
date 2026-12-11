param(
    [string]$CompilerPath = "$PSScriptRoot\..\.tools\Ahk2Exe-1.1.37.02a2\Ahk2Exe.exe",
    [string]$BasePath = "$PSScriptRoot\..\.tools\AutoHotkey\AutoHotkey64.exe",
    [string]$OutputDirectory = "$PSScriptRoot\..\dist",
    [switch]$Bootstrap
)
$ErrorActionPreference = 'Stop'
$taskRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$taskDefaultCompiler = Join-Path $taskRoot '.tools\Ahk2Exe-1.1.37.02a2\Ahk2Exe.exe'
$CompilerPath = [IO.Path]::GetFullPath($CompilerPath)
$BasePath = [IO.Path]::GetFullPath($BasePath)
$OutputDirectory = [IO.Path]::GetFullPath($OutputDirectory)
$taskCompilerUrl = 'https://github.com/AutoHotkey/Ahk2Exe/releases/download/Ahk2Exe1.1.37.02a2/Ahk2Exe1.1.37.02a2.zip'
$taskArchiveHash = 'c29b8c3a5124850d79fc9e66e2ca79677c377d7f31631ad3022ba159c5d9e3be'
$taskCompilerHash = 'e54a599b19baa5c1688849bbae7a9cf049eefccd4f704c67941b40da13a625b2'
if (-not (Test-Path -LiteralPath $CompilerPath)) {
    if (-not $Bootstrap -or $CompilerPath -ne $taskDefaultCompiler) {
        throw 'Compiler missing. Use -Bootstrap for the pinned portable compiler, or pass -CompilerPath.'
    }
    $taskArchive = Join-Path $taskRoot '.tools\Ahk2Exe1.1.37.02a2.zip'
    New-Item -ItemType Directory -Path (Split-Path -Parent $taskArchive) -Force | Out-Null
    Invoke-WebRequest -Uri $taskCompilerUrl -OutFile $taskArchive
    if ((Get-FileHash -LiteralPath $taskArchive -Algorithm SHA256).Hash -ne $taskArchiveHash) {
        throw 'Compiler archive checksum differs from the official release.'
    }
    Expand-Archive -LiteralPath $taskArchive -DestinationPath (Split-Path -Parent $CompilerPath) -Force
}
if ($CompilerPath -eq $taskDefaultCompiler -and
    (Get-FileHash -LiteralPath $CompilerPath -Algorithm SHA256).Hash -ne $taskCompilerHash) {
    throw 'Pinned compiler executable checksum differs from the official release.'
}
if (-not (Test-Path -LiteralPath $BasePath)) {
    throw 'AutoHotkey v2 64-bit base missing. Pass -BasePath with AutoHotkey64.exe.'
}
$taskBaseVersion = [Diagnostics.FileVersionInfo]::GetVersionInfo($BasePath).FileVersion
$taskBaseBytes = [IO.File]::ReadAllBytes($BasePath)
$taskPeOffset = [BitConverter]::ToInt32($taskBaseBytes, 0x3c)
if ($taskBaseVersion -notmatch '^2\.' -or
    [BitConverter]::ToUInt16($taskBaseBytes, $taskPeOffset + 4) -ne 0x8664) {
    throw 'The supplied base must be AutoHotkey v2 for x64.'
}
$taskSource = Join-Path $taskRoot 'EveWindowArranger.ahk'
$taskStage = Join-Path $taskRoot '.tools\build'
New-Item -ItemType Directory -Path $taskStage -Force | Out-Null
New-Item -ItemType Directory -Path $OutputDirectory -Force | Out-Null
$taskStagedExe = Join-Path $taskStage 'EveWindowArranger.exe'
$taskOutput = Join-Path $OutputDirectory 'EveWindowArranger.exe'
$taskArguments = @('/in', ('"{0}"' -f $taskSource), '/out', ('"{0}"' -f $taskStagedExe),
    '/base', ('"{0}"' -f $BasePath), '/compress', '0', '/silent', 'verbose')
$taskBuild = Start-Process -FilePath $CompilerPath -ArgumentList $taskArguments -WorkingDirectory $taskRoot `
    -WindowStyle Hidden -Wait -PassThru -RedirectStandardOutput (Join-Path $taskStage 'stdout.log') `
    -RedirectStandardError (Join-Path $taskStage 'stderr.log')
if ($taskBuild.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $taskStagedExe)) {
    Get-Content -LiteralPath (Join-Path $taskStage 'stdout.log'), (Join-Path $taskStage 'stderr.log')
    throw "Ahk2Exe failed with exit code $($taskBuild.ExitCode)."
}
try {
    Copy-Item -LiteralPath $taskStagedExe -Destination $taskOutput -Force
} catch {
    throw "Could not replace $taskOutput. Close the compiled app before rebuilding. $($_.Exception.Message)"
}
$taskSources = @('EveWindowArranger.ahk', 'lib\Windows.ahk', 'lib\Distributor.ahk',
    'lib\Settings.ahk', 'lib\App.ahk', 'lib\PanelTheme.ahk', 'assets\eve-window-arranger.ico')
$taskInputs = foreach ($taskInput in $taskSources) {
    [ordered]@{ Path = $taskInput; SHA256 = (Get-FileHash -LiteralPath (Join-Path $taskRoot $taskInput) -Algorithm SHA256).Hash }
}
$taskInfo = [ordered]@{
    Product = 'Eve Window Arranger'
    Version = [Diagnostics.FileVersionInfo]::GetVersionInfo($taskOutput).FileVersion
    BuiltAtUtc = [DateTime]::UtcNow.ToString('o')
    Architecture = 'x64'
    Compression = 'none'
    ExeSHA256 = (Get-FileHash -LiteralPath $taskOutput -Algorithm SHA256).Hash
    Compiler = [ordered]@{ Version = '1.1.37.02a2'; URL = $taskCompilerUrl; SHA256 = (Get-FileHash -LiteralPath $CompilerPath -Algorithm SHA256).Hash }
    Runtime = [ordered]@{ Version = $taskBaseVersion; SHA256 = (Get-FileHash -LiteralPath $BasePath -Algorithm SHA256).Hash }
    Inputs = @($taskInputs)
}
$taskInfo | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $OutputDirectory 'build-info.json') -Encoding UTF8
$taskRuntimeLicense = Join-Path (Split-Path -Parent $BasePath) 'license.txt'
if (Test-Path -LiteralPath $taskRuntimeLicense) {
    $taskLicenses = Join-Path $OutputDirectory 'licenses'
    New-Item -ItemType Directory -Path $taskLicenses -Force | Out-Null
    Copy-Item -LiteralPath $taskRuntimeLicense -Destination (Join-Path $taskLicenses 'AutoHotkey-GPL-2.0.txt') -Force
}
$taskReadme = @'
Eve Window Arranger - portable test build

Double-click EveWindowArranger.exe. AutoHotkey does not need to be installed.
Run only one copy: exit the source-script app before testing the EXE.
Settings/logs: %LOCALAPPDATA%\Eve Window Arranger
The existing settings are reused. First-time users choose Windows > Monitors.
Clients contains the arrangement actions. Settings contains the tray default action.
Single-left-click the tray icon to run the saved default action.
Right-click for Arrange Clients, Control Panel, or Exit.
Close the panel to hide it. Use Exit in the tray menu to stop the app.
Optional --tray starts with the panel hidden. Startup is not enabled automatically.

This is a local test build. Source, documentation, and the repeatable build command
are in the project workspace. build-info.json records the exact inputs and hashes.
The bundled AutoHotkey runtime license is in licenses/AutoHotkey-GPL-2.0.txt.
Application licensing/public distribution preparation remains a separate task.
'@
Set-Content -LiteralPath (Join-Path $OutputDirectory 'README.txt') -Value $taskReadme -Encoding UTF8
Write-Output "Built $taskOutput"
Write-Output "SHA256: $($taskInfo.ExeSHA256)"
