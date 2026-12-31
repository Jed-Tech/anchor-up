# Offline rehearsal for the baseline package. No dispatch, tagging or publication.
param(
    [Parameter(Mandatory)][string]$Summary,
    [string]$Tag
)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path "$PSScriptRoot/..").Path
$version = & "$PSScriptRoot/Version.ps1"
if (!$PSBoundParameters.ContainsKey('Tag')) { $Tag = "v$version" }
if ($Tag -cne "v$version") { throw "Expected tag v$version." }
$build = Get-Content -LiteralPath $Summary -Raw | ConvertFrom-Json
if ($build.Outcome -ne 'Passed') { throw 'A passing package build is required.' }
$name = Split-Path $build.Archive -Leaf
if ($name -cne "AnchorUp-$version-win-x64.zip") { throw 'Unexpected package name.' }
$hash = (Get-FileHash -LiteralPath $build.Archive).Hash
if ($hash -ne $build.ArchiveSha256 -or
    (Get-Content -LiteralPath "$($build.Archive).sha256" -Raw).Trim() -cne "$hash  $name") {
    throw 'Package hash mismatch.'
}
$expected = @{}
foreach ($line in Get-Content -LiteralPath $build.Manifest) {
    if ($line -notmatch '^([a-f0-9]{64})  (.+)$') { throw 'Malformed file manifest.' }
    $expected.Add($Matches[2],$Matches[1])
}
if ($expected.Count -ne $build.FileCount) { throw 'Unexpected manifest size.' }
if ($expected['LICENSE.txt'] -ne 'FAB3DD6BDAB226F1C08630B1DD917E11FCB4EC5E1E020E2C16F83A0A13863E85' -or
    $expected['LICENSE.txt'] -ne (Get-FileHash "$root/../LICENSE").Hash -or
    $expected['THIRD-PARTY-NOTICES.txt'] -ne (Get-FileHash "$root/THIRD-PARTY-NOTICES.txt").Hash) {
    throw 'Missing or stale license texts.'
}
# The archive loop below verifies each file against this manifest.
if ($expected['libSkiaSharp.dll'] -ne '9F01058A37F223FD03CE5E25CDF7A7D986EA5421CC6F291DC27520E646138A44') {
    throw 'Unexpected Windows Skia binary. Review the native build and notices before release.'
}
$exe = Join-Path $build.Payload 'EveWindowArranger.Desktop.exe'
if ((Get-FileHash $exe).Hash -ne $expected[(Split-Path $exe -Leaf)] -or
    ((Get-Item $exe).VersionInfo.ProductVersion -split '\+')[0] -ne $version) {
    throw 'Executable mismatch.'
}
Add-Type -AssemblyName System.IO.Compression.FileSystem
$archive = [IO.Compression.ZipFile]::OpenRead($build.Archive)
try {
    foreach ($entry in $archive.Entries) {
        $path = $entry.FullName
        if ($path -match '(^[\\/]|:|(^|[\\/])\.\.([\\/]|$)|\.(ahk|pdb|trx|log)$|settings\.json$)') {
            throw "Unexpected entry $path"
        }
        $stream = $entry.Open()
        try {
            if ((Get-FileHash -InputStream $stream).Hash -ne $expected[$path]) { throw "Unexpected or changed entry $path" }
        } finally { $stream.Dispose() }
        $expected.Remove($path)
    }
    if ($expected.Count) { throw 'Missing archive entries.' }
    $reader = [IO.StreamReader]::new($archive.GetEntry('EveWindowArranger.Desktop.deps.json').Open())
    try { $deps = $reader.ReadToEnd() | ConvertFrom-Json } finally { $reader.Dispose() }
} finally { $archive.Dispose() }

# Keep this list aligned with dependency-licenses.md. New packages require review.
$reviewed = @(
    'Avalonia','Avalonia.Desktop','Avalonia.FreeDesktop','Avalonia.FreeDesktop.AtSpi',
    'Avalonia.HarfBuzz','Avalonia.Native','Avalonia.Remote.Protocol','Avalonia.Skia',
    'Avalonia.Themes.Fluent','Avalonia.Win32','Avalonia.X11'
) | ForEach-Object { "$_/12.2.1" }
$reviewed += @(
    'Avalonia.Angle.Windows.Natives/2.1.27548.20260419','CommunityToolkit.Mvvm/8.4.2',
    'SkiaSharp/4.159.0','SkiaSharp.NativeAssets.Win32/4.159.0','MicroCom.Runtime/0.11.7',
    'HarfBuzzSharp/8.3.1.3','HarfBuzzSharp.NativeAssets.Win32/8.3.1.3','Tmds.DBus.Protocol/0.94.1',
    'Velopack/1.2.161','runtimepack.Microsoft.NETCore.App.Runtime.win-x64/10.0.16',
    "EveWindowArranger.Core/$version","EveWindowArranger.Windows/$version","EveWindowArranger.Desktop/$version"
)
if (Compare-Object $reviewed $deps.libraries.PSObject.Properties.Name) { throw 'Dependency inventory changed. Review licenses.' }
$lock = Get-Content "$root/src/EveWindowArranger.Desktop/packages.win-x64.lock.json" -Raw | ConvertFrom-Json
foreach ($lib in $deps.libraries.PSObject.Properties) {
    if ($lib.Value.type -ne 'package') { continue }
    $id,$v = $lib.Name.Split('/')
    $pin = $lock.dependencies.'net10.0'.$id
    if ($pin.resolved -ne $v -or "sha512-$($pin.contentHash)" -cne $lib.Value.sha512) { throw "Lock mismatch for $id" }
}
[pscustomobject]@{
    RehearsalOnly = $true
    Title = "Anchor Up $Tag"
    Tag = $Tag
    FullPackageName = "AnchorUp-EVE-$version-full.nupkg"
    FeedName = 'releases.win.json'
    Prerelease = ([version]$version).Major -eq 0
    Files = $build.FileCount
    SHA256 = $hash
}
