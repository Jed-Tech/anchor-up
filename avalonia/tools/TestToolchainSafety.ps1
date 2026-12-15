param([switch]$UseInstalledSdk)

$ErrorActionPreference = 'Stop'
$env:DOTNET_ADD_GLOBAL_TOOLS_TO_PATH = 'false'
if ($env:OS -ne 'Windows_NT') { throw 'This safety check needs the Windows registry.' }

function Read-PersistentPaths {
    foreach ($key in @('HKCU:\Environment', 'HKLM:\SYSTEM\CurrentControlSet\Control\Session Manager\Environment')) {
        $registry = Get-Item -LiteralPath $key
        $raw = $registry.GetValue('Path', $null, [Microsoft.Win32.RegistryValueOptions]::DoNotExpandEnvironmentNames)
        if ($null -eq $raw) { throw "Cannot verify PATH at $key." }
        "$($registry.GetValueKind('Path'))|$raw"
    }
}

function Assert-UnchangedPaths($Before, $After) {
    foreach ($index in 0, 1) {
        if (![string]::Equals($Before[$index], $After[$index], [StringComparison]::Ordinal)) {
            $scope = @('User', 'Machine')[$index]
            throw "STOP: persistent $scope PATH changed."
        }
    }
}

function Invoke-Checked([scriptblock]$Action) {
    $before = @(Read-PersistentPaths)
    Assert-UnchangedPaths $baseline $before
    try { & $Action }
    finally { Assert-UnchangedPaths $before @(Read-PersistentPaths) }
}

$baseline = @(Read-PersistentPaths)
foreach ($index in 0, 1) {
    $simulated = $baseline.Clone()
    $simulated[$index] += ';simulated'
    try {
        Assert-UnchangedPaths $baseline $simulated
        throw 'PATH mutation went undetected.'
    } catch {
        if ($_.Exception.Message -notlike 'STOP: persistent * PATH changed.') { throw }
    }
}

$support = Get-Content "$PSScriptRoot/RunSupport.ps1" -Raw
$wrapper = Get-Content "$PSScriptRoot/Dotnet.ps1" -Raw
$linux = Get-Content "$PSScriptRoot/InstallLinuxToolchain.sh" -Raw
if (!$support.StartsWith('$env:DOTNET_ADD_GLOBAL_TOOLS_TO_PATH = ''false''') -or
    !$support.Contains('$start.EnvironmentVariables[''DOTNET_ADD_GLOBAL_TOOLS_TO_PATH''] = ''false''') -or
    $wrapper -notmatch '(?s)^\$ErrorActionPreference = ''Stop''\s+\. "\$PSScriptRoot/RunSupport.ps1".*\$env:DOTNET_CLI_HOME = Get-FoundationCliHome.*& \$LocalSdk @args' -or
    $linux -notmatch '(?s)\A(?:#[^\n]*\n)*set -euo pipefail\s+export DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false\s') {
    throw 'Review first-use protection before launching the SDK.'
}

. "$PSScriptRoot/RunSupport.ps1"
$pin = (Get-Content "$AvaloniaRoot/global.json" -Raw | ConvertFrom-Json).sdk
if ($pin.rollForward -ne 'disable' -or $pin.allowPrerelease) { throw 'SDK pin is not strict.' }
if ($UseInstalledSdk) {
    if ([Environment]::GetEnvironmentVariable('DOTNET_ADD_GLOBAL_TOOLS_TO_PATH', 'User') -ne 'false') {
        throw 'Verify the Windows User opt-out before running real first-use checks.'
    }
    Invoke-Checked {
        $version = & "$PSScriptRoot/Dotnet.ps1" --version
        if ($LASTEXITCODE -ne 0 -or "$version".Trim() -ne $pin.version) { throw 'Pinned SDK unavailable.' }
    }
}

$fixture = New-FoundationRun 'toolchain-safety'
foreach ($tree in 'first', 'second') {
    $homePath = Join-Path $fixture.Path "$tree/.tools/avalonia/cli-home"
    foreach ($attempt in 1, 2) {
        Invoke-Checked {
            $RepoRoot = Join-Path $fixture.Path $tree
            $start = New-FoundationProcess $LocalSdk @('msbuild', '-version', '-nologo') $fixture
            $settings = $start.EnvironmentVariables
            if ($settings['DOTNET_ADD_GLOBAL_TOOLS_TO_PATH'] -cne 'false' -or
                $settings['DOTNET_GENERATE_ASPNET_CERTIFICATE'] -cne 'false' -or
                $settings['DOTNET_CLI_HOME'] -ne [IO.Path]::GetFullPath($homePath) -or
                $settings['DOTNET_ROOT'] -ne $LocalSdkRoot -or $start.WorkingDirectory -ne $AvaloniaRoot) {
                throw 'Unsafe SDK launch settings.'
            }
            if ($UseInstalledSdk) {
                $settings['DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE'] = 'true'
                $result = Invoke-FoundationProcess $start 30000 (Join-Path $fixture.Path 'commands.log')
                if ($result.Code -ne 0) { throw "SDK probe failed. See $($fixture.Path)/commands.log." }
                $markers = Join-Path $homePath ".dotnet/$($pin.version)"
                if (!(Test-Path "$markers.dotnetFirstUseSentinel") -or (Test-Path "$markers.toolpath.sentinel")) {
                    throw 'Expected protected SDK initialization without a tool PATH marker.'
                }
            }
        }
        Write-Host "Verified $tree workspace, attempt $attempt. Real SDK = $UseInstalledSdk"
    }
}
Assert-UnchangedPaths $baseline @(Read-PersistentPaths)
Write-Host 'Persistent User and Machine PATH values and types are unchanged.'
