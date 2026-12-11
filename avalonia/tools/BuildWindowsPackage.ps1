param(
    [ValidateRange(15, 600)][int]$TimeoutSeconds = 180
)
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/RunSupport.ps1"

$run = New-FoundationRun 'windows-x64-package'
$payload = Join-Path $run.Path 'app'
$build = Join-Path $run.Path 'build'
$log = Join-Path $run.Path 'commands.log'
$manifest = Join-Path $run.Path 'SHA256SUMS.txt'
$summary = [ordered]@{
    RunId = $run.Id; Outcome = 'Failed'; Payload = $payload; Log = $log
    Manifest = $manifest; Runtime = $null; FileCount = 0; Bytes = 0; Reason = $null
}
$exitCode = 1
try {
    if ([Environment]::OSVersion.Platform -ne [PlatformID]::Win32NT) {
        throw 'Build the local Windows package on Windows.'
    }
    $arguments = @('publish', 'src/EveWindowArranger.Desktop', '-c', 'Release',
        '-p:AnchorUpWindowsX64Package=true', '-p:RestoreLockedMode=true', '--disable-build-servers',
        '--artifacts-path', $build, '-o', $payload)
    $start = New-FoundationProcess $LocalSdk $arguments $run
    $result = Invoke-FoundationProcess $start ($TimeoutSeconds * 1000) $log
    if ($result.Code -ne 0) { throw "Locked publish failed with exit code $($result.Code). See commands.log." }

    $app = Join-Path $payload 'EveWindowArranger.Desktop.exe'
    $dependencies = Get-Content -LiteralPath (Join-Path $payload 'EveWindowArranger.Desktop.deps.json') -Raw | ConvertFrom-Json
    $config = Get-Content -LiteralPath (Join-Path $payload 'EveWindowArranger.Desktop.runtimeconfig.json') -Raw | ConvertFrom-Json
    if ($dependencies.runtimeTarget.name -notlike '*/win-x64' -or $config.runtimeOptions.framework.name -ne 'Microsoft.NETCore.App') {
        throw 'Expected a framework-dependent win-x64 package.'
    }
    $reader = [IO.BinaryReader]::new([IO.File]::OpenRead($app))
    try {
        $reader.BaseStream.Position = 0x3c
        $reader.BaseStream.Position = $reader.ReadInt32()
        if ($reader.ReadUInt32() -ne 0x00004550 -or $reader.ReadUInt16() -ne 0x8664) {
            throw 'Expected a Windows x64 PE apphost.'
        }
    } finally {
        $reader.Dispose()
    }
    if ((Get-AuthenticodeSignature -LiteralPath $app).Status -ne 'NotSigned') {
        throw 'The local rehearsal expects an unsigned apphost.'
    }

    [string[]]$paths = Get-ChildItem -LiteralPath $payload -Recurse -File -Force | Select-Object -ExpandProperty FullName
    [Array]::Sort($paths, [StringComparer]::Ordinal)
    $summary.Bytes = [long](($paths | ForEach-Object { (Get-Item -LiteralPath $_).Length } | Measure-Object -Sum).Sum)
    $lines = foreach ($path in $paths) {
        $relative = $path.Substring($payload.Length + 1).Replace('\', '/')
        if ($relative -match '(?i)(\.ahk$|(^|/)AutoHotkey[^/]*\.exe$|(^|/)settings\.json$|\.trx$)') {
            throw "Unexpected test or user data in the local package: $relative"
        }
        $hash = (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash
        "$hash  $relative"
    }
    [IO.File]::WriteAllLines($manifest, [string[]]$lines)
    $summary.Runtime = $config.runtimeOptions.framework
    $summary.FileCount = $paths.Count
    $summary.Outcome = 'Passed'
    $exitCode = 0
} catch {
    $summary.Reason = $_.Exception.Message
} finally {
    Write-RunSummary $run $summary
}
exit $exitCode
