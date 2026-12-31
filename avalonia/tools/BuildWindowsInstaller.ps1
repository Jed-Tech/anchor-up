# Pack a verified BuildWindowsPackage run without launching Setup or publishing.
param(
    [Parameter(Mandatory)][string]$Summary,
    [ValidateRange(15, 600)][int]$TimeoutSeconds = 300
)
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/RunSupport.ps1"
if ([Environment]::OSVersion.Platform -ne [PlatformID]::Win32NT) { throw 'Build Setup on Windows.' }
$verified = & "$PSScriptRoot/TestReleaseInputs.ps1" -Summary $Summary
$build = Get-Content -LiteralPath $Summary -Raw | ConvertFrom-Json
$version = & "$PSScriptRoot/Version.ps1"
$run = New-FoundationRun 'windows-installer'
$log = Join-Path $run.Path 'commands.log'
$output = Join-Path $run.Path 'release'
$inputDir = Join-Path $run.Path 'app'
$pin = ([xml](Get-Content "$AvaloniaRoot/Directory.Packages.props" -Raw)).SelectSingleNode(
    '/Project/ItemGroup/PackageVersion[@Include="Velopack"]').Version
if ($pin -notmatch '^\[(\d+\.\d+\.\d+)\]$') { throw 'Expected an exact Velopack version.' }
$toolVersion = $Matches[1]
$tools = Join-Path $RepoRoot ".tools/avalonia/vpk-$toolVersion"
$vpk = Join-Path $tools 'vpk.exe'
if (!(Test-Path -LiteralPath $vpk -PathType Leaf)) {
    $install = New-FoundationProcess $LocalSdk @('tool','install','vpk','--version',$toolVersion,'--tool-path',$tools) $run
    if ((Invoke-FoundationProcess $install ($TimeoutSeconds * 1000) $log).Code) {
        throw "Local vpk installation failed. See $log"
    }
}
$list = New-FoundationProcess $LocalSdk @('tool','list','--tool-path',$tools) $run
$result = Invoke-FoundationProcess $list 30000 $log
if ($result.Code -or $result.Text -notmatch "(?m)^vpk\s+$([regex]::Escape($toolVersion))\s") {
    throw "Expected vpk $toolVersion. See $log"
}

# Use the checked archive so extra or changed files in the publish tree cannot enter Setup.
Add-Type -AssemblyName System.IO.Compression.FileSystem
[IO.Compression.ZipFile]::ExtractToDirectory($build.Archive, $inputDir)
$arguments = @('pack','--packId','AnchorUp-EVE','--packTitle','Anchor Up','--packAuthors','Jed-Tech',
    '--packVersion',$version,'--packDir',$inputDir,'--outputDir',$output,'--channel','win',
    '--mainExe','EveWindowArranger.Desktop.exe','--runtime','win-x64','--shortcuts','StartMenuRoot',
    '--icon',(Join-Path $RepoRoot 'assets/eve-window-arranger.ico'))
$pack = New-FoundationProcess $vpk $arguments $run
if ((Invoke-FoundationProcess $pack ($TimeoutSeconds * 1000) $log).Code) { throw "Pack failed. See $log" }
$setup = Join-Path $output 'AnchorUp-EVE-win-Setup.exe'
$full = Join-Path $output $verified.FullPackageName
# vpk omits the runtime crash-dump tool and adds three lifecycle files.
# Every other application file must match the checked ZIP byte for byte.
$expected = @{}
foreach ($line in Get-Content -LiteralPath $build.Manifest) {
    $expected[$line.Substring(66)] = $line.Substring(0,64)
}
$expected.Remove('createdump.exe')
$generated = @('Anchor Up_ExecutionStub.exe','Squirrel.exe','sq.version')
$package = [IO.Compression.ZipFile]::OpenRead($full)
try {
    $reader = [IO.StreamReader]::new($package.GetEntry('AnchorUp-EVE.nuspec').Open())
    try { $metadata = ([xml]$reader.ReadToEnd()).package.metadata } finally { $reader.Dispose() }
    if ($metadata.id -cne 'AnchorUp-EVE' -or $metadata.version -cne $version -or
        $metadata.title -cne 'Anchor Up' -or $metadata.channel -cne 'win' -or
        $metadata.mainExe -cne 'EveWindowArranger.Desktop.exe' -or $metadata.rid -cne 'win-x64' -or
        $metadata.shortcutLocations -cne 'StartMenuRoot' -or $metadata.runtimeDependencies) {
        throw 'Unexpected Velopack package metadata.'
    }
    foreach ($entry in $package.Entries) {
        if (!$entry.FullName.StartsWith('lib/app/')) { continue }
        $name = $entry.FullName.Substring(8)
        if ($name -cin $generated -and $entry.Length -gt 0) {
            $generated = @($generated | Where-Object { $_ -cne $name })
            continue
        }
        $stream = $entry.Open()
        try {
            if ((Get-FileHash -InputStream $stream).Hash -ne $expected[$name]) {
                throw "Unexpected or changed installer file: $name"
            }
        } finally { $stream.Dispose() }
        $expected.Remove($name)
    }
    if ($expected.Count -or $generated.Count) { throw 'Incomplete installer payload.' }
} finally { $package.Dispose() }
if ((Get-AuthenticodeSignature -LiteralPath $setup).Status -ne 'NotSigned') {
    throw 'Expected unsigned beta Setup.'
}
# Unsigned vpk 1.2.161 appends the full package to the Setup stub.
# Check the actual user download, independently of releases.win.json.
$fullHash = (Get-FileHash -LiteralPath $full).Hash
$bundle = [IO.File]::OpenRead($setup)
try {
    $offset = $bundle.Length - (Get-Item -LiteralPath $full).Length
    if ($offset -le 0) { throw 'Missing Setup stub or truncated package.' }
    $bundle.Position = $offset
    if ((Get-FileHash -InputStream $bundle).Hash -cne $fullHash) {
        throw 'Setup does not contain the verified full package.'
    }
} finally { $bundle.Dispose() }
$feed = Join-Path $run.Path $verified.FeedName
& "$PSScriptRoot/New-WindowsUpdateFeed.ps1" -InputFeed (Join-Path $output $verified.FeedName) `
    -Package $full -Tag $verified.Tag -ExpectedHash $fullHash -Destination $feed
$hash = (Get-FileHash -LiteralPath $setup).Hash
[IO.File]::WriteAllText("$setup.sha256", "$hash  $(Split-Path $setup -Leaf)`n")
Write-RunSummary $run ([ordered]@{
    Outcome = 'Passed'; RunId = $run.Id; Log = $log; Version = $version; Velopack = $toolVersion
    PayloadZipSha256 = $verified.SHA256; PayloadManifest = $build.Manifest
    Setup = $setup; SetupBytes = (Get-Item -LiteralPath $setup).Length; SetupSha256 = $hash
    FullPackage = $full; FullPackageSha256 = $fullHash
    Feed = $feed; FeedSha256 = (Get-FileHash -LiteralPath $feed).Hash
})
