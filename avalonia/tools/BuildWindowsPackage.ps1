param(
    [ValidateRange(15, 600)][int]$TimeoutSeconds = 180
)
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/RunSupport.ps1"

$run = New-FoundationRun 'windows-x64-package'
$payload = Join-Path $run.Path 'app'
$build = Join-Path $run.Path 'build'
$publish = Join-Path $run.Path 'publish'
$version = & "$PSScriptRoot/Version.ps1"
$archive = Join-Path $run.Path "AnchorUp-$version-win-x64.zip"
$log = Join-Path $run.Path 'commands.log'
$manifest = Join-Path $run.Path 'SHA256SUMS.txt'
$summary = [ordered]@{
    RunId = $run.Id; Outcome = 'Failed'; Payload = $payload; Log = $log
    Manifest = $manifest; Runtime = $null; FileCount = 0; Bytes = 0; Reason = $null
    Archive = $archive; ArchiveBytes = 0; ArchiveSha256 = $null
}
$exitCode = 1
try {
    if ([Environment]::OSVersion.Platform -ne [PlatformID]::Win32NT) {
        throw 'Build the local Windows package on Windows.'
    }
    $arguments = @('publish', 'src/EveWindowArranger.Desktop', '-c', 'Release',
        '-p:AnchorUpWindowsX64Package=true', '-p:RestoreLockedMode=true', '--disable-build-servers',
        '--artifacts-path', $build, '-o', $publish)
    $start = New-FoundationProcess $LocalSdk $arguments $run
    $result = Invoke-FoundationProcess $start ($TimeoutSeconds * 1000) $log
    if ($result.Code -ne 0) { throw "Locked publish failed with exit code $($result.Code). See commands.log." }

    # Native NuGet packages publish large debugging symbols alongside the DLLs.
    [void][IO.Directory]::CreateDirectory($payload)
    foreach ($file in Get-ChildItem -LiteralPath $publish -Recurse -File -Force) {
        if ($file.Extension -eq '.pdb') { continue }
        $destination = Join-Path $payload $file.FullName.Substring($publish.Length + 1)
        [void][IO.Directory]::CreateDirectory((Split-Path $destination -Parent))
        Copy-Item -LiteralPath $file.FullName -Destination $destination
    }
    $app = Join-Path $payload 'EveWindowArranger.Desktop.exe'
    if (((Get-Item $app).VersionInfo.ProductVersion -split '\+')[0] -ne $version) {
        throw 'Executable version differs from Version.props.'
    }
    $license = (Get-FileHash -LiteralPath (Join-Path $payload 'LICENSE.txt')).Hash
    if ($license -ne 'FAB3DD6BDAB226F1C08630B1DD917E11FCB4EC5E1E020E2C16F83A0A13863E85') {
        throw 'Expected the unmodified MPL 2.0 text.'
    }
    if ((Get-FileHash "$payload/THIRD-PARTY-NOTICES.txt").Hash -ne
        (Get-FileHash "$AvaloniaRoot/THIRD-PARTY-NOTICES.txt").Hash) {
        throw 'Packaged third-party notices differ from source.'
    }
    $dependencies = Get-Content -LiteralPath (Join-Path $payload 'EveWindowArranger.Desktop.deps.json') -Raw | ConvertFrom-Json
    $config = Get-Content -LiteralPath (Join-Path $payload 'EveWindowArranger.Desktop.runtimeconfig.json') -Raw | ConvertFrom-Json
    if ($dependencies.runtimeTarget.name -notlike '*/win-x64' -or
        $config.runtimeOptions.includedFrameworks.name -notcontains 'Microsoft.NETCore.App' -or
        !(Test-Path "$payload/coreclr.dll")) {
        throw 'Expected a self-contained win-x64 package.'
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
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    Add-Type -AssemblyName System.IO.Compression
    $zip = [IO.Compression.ZipFile]::Open($archive, [IO.Compression.ZipArchiveMode]::Create)
    try {
        foreach ($path in $paths) {
            $name = $path.Substring($payload.Length + 1).Replace('\', '/')
            $entry = $zip.CreateEntry($name)
            $entry.LastWriteTime = [DateTimeOffset]::new(2000,1,1,0,0,0,[TimeSpan]::Zero)
            $stream = $entry.Open()
            try {
                $source = [IO.File]::OpenRead($path)
                try { $source.CopyTo($stream) } finally { $source.Dispose() }
            } finally { $stream.Dispose() }
        }
    } finally { $zip.Dispose() }
    $summary.ArchiveBytes = (Get-Item $archive).Length
    $summary.ArchiveSha256 = (Get-FileHash $archive).Hash
    [IO.File]::WriteAllText("$archive.sha256", "$($summary.ArchiveSha256)  $(Split-Path $archive -Leaf)`n")
    $summary.Runtime = $config.runtimeOptions.includedFrameworks
    $summary.FileCount = $paths.Count
    $summary.Outcome = 'Passed'
    $exitCode = 0
} catch {
    $summary.Reason = $_.Exception.Message
} finally {
    Write-RunSummary $run $summary
}
exit $exitCode
