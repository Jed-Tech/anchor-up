<#
.SYNOPSIS
    Launch regression for M3 step 1 (local build and launch).

.DESCRIPTION
    Copies the real root justfile and avalonia/tools/LocalApp.ps1 into a
    temporary fake repo whose Desktop outputs are tiny Add-Type console
    probes (no SDK, no real GUI). Exercises `just run` and `just run debug`
    for both configurations present, each configuration missing, fresh
    --data-root per run with cleanup, no-rebuild, and exit-code propagation.
    The real repo, build outputs, and settings are never touched.

    Run: powershell.exe -NoProfile -ExecutionPolicy Bypass -File avalonia/tools/TestLocalLaunch.ps1
#>
$ErrorActionPreference = 'Stop'

$RepoRoot = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..\..')).Path

function Assert-True([bool]$Condition, [string]$Message) {
    if (-not $Condition) { throw $Message }
    Write-Host "PASS: $Message"
}

function Invoke-Just([string[]]$JustArgs) {
    $previous = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    try {
        $text = (& $script:Just @JustArgs 2>&1 | Out-String)
        $code = $LASTEXITCODE
    } finally {
        $ErrorActionPreference = $previous
    }
    [pscustomobject]@{ Code = [int]$code; Text = [string]$text }
}

function Get-Probe([string]$Text) {
    $match = [regex]::Match($Text, 'FAKE-PROBE config=(?<config>\S+) data-root=(?<root>.*?) existed=(?<existed>True|False) entries=(?<entries>-?\d+)')
    Assert-True $match.Success 'fake probe reported on stdout'
    [pscustomobject]@{
        Config  = $match.Groups['config'].Value
        Root    = $match.Groups['root'].Value.Trim()
        Existed = $match.Groups['existed'].Value -eq 'True'
        Entries = [int]$match.Groups['entries'].Value
    }
}

function Assert-Launched($Result, [string]$Config) {
    $script:LastText = $Result.Text
    Assert-True ($Result.Code -eq 0) "just run ($Config) exits 0"
    $probe = Get-Probe $Result.Text
    Assert-True ($probe.Config -eq $Config) "just run ($Config) launched the $Config fake"
    Assert-True ($probe.Existed -and $probe.Entries -eq 0) "just run ($Config) got a fresh empty --data-root"
    Assert-True (-not (Test-Path -LiteralPath $probe.Root)) "just run ($Config) cleaned up --data-root after exit"
    $probe.Root
}

function Get-ExeStamp([string]$Path) {
    $item = Get-Item -LiteralPath $Path
    [pscustomobject]@{ Hash = (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash; Length = $item.Length; Ticks = $item.LastWriteTimeUtc.Ticks }
}

function Assert-ExeUnchanged([string]$Path, $Stamp, [string]$Config) {
    $now = Get-ExeStamp $Path
    Assert-True ($now.Hash -eq $Stamp.Hash -and $now.Length -eq $Stamp.Length -and $now.Ticks -eq $Stamp.Ticks) "just run never rebuilt the $Config fake"
}

function New-FakeProbe([string]$Config, [string]$ExePath) {
    $class = "FakeProbe$Config"
    $source = @"
using System;
using System.IO;
public static class $class {
    public static int Main(string[] args) {
        if (args.Length != 3 || args[0] != "--data-root" || args[2] != "--local") return 2;
        string root = args[1];
        bool existed = root != null && Directory.Exists(root);
        int entries = existed ? Directory.GetFileSystemEntries(root).Length : -1;
        if (existed) File.WriteAllText(Path.Combine(root, "probe.txt"), "$Config");
        Console.WriteLine("FAKE-PROBE config=$Config data-root=" + root + " existed=" + existed + " entries=" + entries);
        string forced = Environment.GetEnvironmentVariable("FAKE_PROBE_EXIT_CODE");
        return String.IsNullOrEmpty(forced) ? 0 : Int32.Parse(forced);
    }
}
"@
    Add-Type -TypeDefinition $source -OutputAssembly $ExePath -OutputType ConsoleApplication -Language CSharp
}

$exitCode = 1
$fakeRoot = $null
$script:LastText = ''
try {
    if ($PSVersionTable.PSVersion.Major -ge 6) { throw 'Run with Windows PowerShell 5.1 (powershell.exe); Add-Type -OutputAssembly is required.' }
    foreach ($required in @((Join-Path $RepoRoot 'justfile'), (Join-Path $RepoRoot 'avalonia/tools/LocalApp.ps1'))) {
        if (!(Test-Path -LiteralPath $required -PathType Leaf)) { throw "Missing prerequisite: $required" }
    }
    $script:Just = (Get-Command just -CommandType Application -ErrorAction Stop).Source

    $fakeRoot = Join-Path $env:TEMP ('eve-local-launch-' + [Guid]::NewGuid().ToString('N'))
    $exe = @{
        Release = Join-Path $fakeRoot 'avalonia/src/EveWindowArranger.Desktop/bin/Release/net10.0/EveWindowArranger.Desktop.exe'
        Debug   = Join-Path $fakeRoot 'avalonia/src/EveWindowArranger.Desktop/bin/Debug/net10.0/EveWindowArranger.Desktop.exe'
    }
    New-Item -ItemType Directory -Force -Path @(
        (Join-Path $fakeRoot 'avalonia/tools'),
        (Split-Path -Parent $exe.Release),
        (Split-Path -Parent $exe.Debug)
    ) | Out-Null
    Copy-Item -LiteralPath (Join-Path $RepoRoot 'justfile') -Destination $fakeRoot
    Copy-Item -LiteralPath (Join-Path $RepoRoot 'avalonia/tools/LocalApp.ps1') -Destination (Join-Path $fakeRoot 'avalonia/tools/LocalApp.ps1')
    New-FakeProbe 'Release' $exe.Release
    New-FakeProbe 'Debug' $exe.Debug
    $dummySource = Join-Path $fakeRoot 'avalonia/src/EveWindowArranger.Desktop/Program.cs'
    Set-Content -LiteralPath $dummySource -Value '// fake v1' -Encoding ascii
    $stamps = @{ Release = Get-ExeStamp $exe.Release; Debug = Get-ExeStamp $exe.Debug }

    Push-Location $fakeRoot
    try {
        $releaseRoot = Assert-Launched (Invoke-Just @('run')) 'Release'
        $debugRoot = Assert-Launched (Invoke-Just @('run', 'debug')) 'Debug'
        Assert-True ($debugRoot -ne $releaseRoot) 'Release and Debug runs use different --data-root values'

        Set-Content -LiteralPath $dummySource -Value '// fake v2 edited' -Encoding ascii
        $releaseRoot2 = Assert-Launched (Invoke-Just @('run')) 'Release'
        Assert-True ($releaseRoot2 -ne $releaseRoot) 'second Release run starts fresh in a new --data-root'

        Move-Item -LiteralPath $exe.Release -Destination ($exe.Release + '.bak')
        $missing = Invoke-Just @('run')
        $script:LastText = $missing.Text
        Move-Item -LiteralPath ($exe.Release + '.bak') -Destination $exe.Release
        Assert-True ($missing.Code -ne 0) 'missing Release exits non-zero'
        Assert-True ($missing.Text -match 'just build(?!\s+debug)') 'missing Release reports the Release build command'
        Assert-True ($missing.Text -notmatch 'FAKE-PROBE') 'missing Release does not fall back to Debug'

        Move-Item -LiteralPath $exe.Debug -Destination ($exe.Debug + '.bak')
        $missing = Invoke-Just @('run', 'debug')
        $script:LastText = $missing.Text
        Move-Item -LiteralPath ($exe.Debug + '.bak') -Destination $exe.Debug
        Assert-True ($missing.Code -ne 0) 'missing Debug exits non-zero'
        Assert-True ($missing.Text -match 'just build debug') 'missing Debug reports the Debug build command'
        Assert-True ($missing.Text -notmatch 'FAKE-PROBE') 'missing Debug does not fall back to Release'

        $env:FAKE_PROBE_EXIT_CODE = '7'
        $failed = Invoke-Just @('run')
        $script:LastText = $failed.Text
        $env:FAKE_PROBE_EXIT_CODE = $null
        Assert-True ($failed.Code -ne 0) 'app failure exit code propagates through just run as non-zero'
        $failedProbe = Get-Probe $failed.Text
        Assert-True (-not (Test-Path -LiteralPath $failedProbe.Root)) '--data-root cleaned up after a failed run'
    } finally {
        Pop-Location
    }

    Assert-ExeUnchanged $exe.Release $stamps.Release 'Release'
    Assert-ExeUnchanged $exe.Debug $stamps.Debug 'Debug'
    Write-Host 'All TestLocalLaunch checks passed.'
    $exitCode = 0
} catch {
    Write-Host "FAIL: $($_.Exception.Message)"
    if ($script:LastText) {
        Write-Host '--- last just output ---'
        Write-Host $script:LastText
    }
    $exitCode = 1
} finally {
    $env:FAKE_PROBE_EXIT_CODE = $null
    if ($fakeRoot -and (Test-Path -LiteralPath $fakeRoot)) {
        $resolved = (Resolve-Path -LiteralPath $fakeRoot).ProviderPath
        if ($resolved -eq $fakeRoot -and (Split-Path $resolved -Parent) -eq $env:TEMP.TrimEnd('\')) {
            Remove-Item -LiteralPath $resolved -Recurse -Force
        }
    }
}
exit $exitCode
