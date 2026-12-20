# Produce review artifacts only. No release, tag, draft, commit or push.
param(
    [ValidateSet('dry-run','dispatch','runner')][string]$Mode = 'dry-run',
    [string]$ExpectedCommit,
    [string]$ExpectedVersion
)
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/RunSupport.ps1"
$repo = 'Jed-Tech/anchor-up'
function Invoke-Checked([string]$Program, [string[]]$Arguments) {
    $result = & $Program @Arguments
    if ($LASTEXITCODE) { throw "$Program $($Arguments[0]) failed ($LASTEXITCODE)." }
    $result
}

$commit = Invoke-Checked git @('-C',$RepoRoot,'rev-parse','HEAD')
$version = & "$PSScriptRoot/Version.ps1"
$tag = "v$version"
$dirty = Invoke-Checked git @('-C',$RepoRoot,'status','--porcelain')
if ($Mode -ne 'dry-run' -and $dirty) { throw 'Commit or set aside local changes before dispatch or CI packaging.' }
if ($Mode -eq 'runner' -and ($ExpectedCommit -cne $commit -or $ExpectedVersion -cne $version)) {
    throw 'Checkout does not match the requested release commit and version.'
}
if ($Mode -ne 'dry-run') {
    $remote = Invoke-Checked gh @('api',"repos/$repo/commits/main",'--jq','.sha')
    if ($remote -cne $commit) { throw 'The candidate must match pushed main.' }
    $tags = Invoke-Checked gh @('api',"repos/$repo/git/matching-refs/tags/$tag",'--jq','.[].ref')
    $releases = Invoke-Checked gh @('api',"repos/$repo/releases?per_page=100",'--paginate','--jq','.[].tag_name')
    if (@($tags) -contains "refs/tags/$tag" -or @($releases) -contains $tag) {
        throw "Tag or release $tag already exists."
    }
    if ($Mode -eq 'dispatch') {
        Invoke-Checked gh @('workflow','run','windows-candidate.yml','--repo',$repo,'--ref','main',
            '-f',"commit=$commit",'-f',"version=$version")
        Write-Output "Candidate runs for $commit at https://github.com/$repo/actions/workflows/windows-candidate.yml"
        return
    }
}

$run = New-FoundationRun 'release-rehearsal'
$sourceDir = Join-Path $run.Path 'source'
& "$PSScriptRoot/BuildSourceArchive.ps1" -OutputDirectory $sourceDir | Out-Host
$source = Get-Content "$sourceDir/summary.json" -Raw | ConvertFrom-Json
if ($source.Commit -cne $commit -or $source.Version -cne $version -or
    $source.Sha256 -ne (Get-FileHash "$sourceDir/$($source.Archive)").Hash) {
    throw 'Source archive revision, version or checksum mismatch.'
}
if ($source.Dirty) {
    if ($Mode -eq 'runner') { throw 'Runner checkout changed.' }
    Write-Warning 'Uncommitted changes are included in the binary only. This rehearsal cannot be released.'
}
$build = & "$PSScriptRoot/BuildWindowsPackage.ps1" -TimeoutSeconds 300 | ConvertFrom-Json
if ($build.Outcome -ne 'Passed') { throw $build.Reason }
$summary = Join-Path (Split-Path $build.Manifest) 'summary.json'
$installer = & "$PSScriptRoot/BuildWindowsInstaller.ps1" -Summary $summary | ConvertFrom-Json
$exe = Get-Item "$($build.Payload)/EveWindowArranger.Desktop.exe"
if ($exe.VersionInfo.ProductVersion -cne "$version+$commit" -or $installer.Version -cne $version -or
    $installer.SetupSha256 -ne (Get-FileHash $installer.Setup).Hash) { throw 'Candidate provenance mismatch.' }
$review = New-Item -ItemType Directory -Path (Join-Path $run.Path 'review')
Copy-Item -LiteralPath $installer.Setup,"$($installer.Setup).sha256",$build.Manifest,
    "$sourceDir/$($source.Archive)","$sourceDir/summary.json" -Destination $review.FullName
[IO.File]::WriteAllText("$review/$($source.Archive).sha256", "$($source.Sha256)  $($source.Archive)`n")
$notes = @"
# Anchor Up $tag

Internal rehearsal for $commit. Do not publish. Dependency source review remains open.
The project source archive alone is incomplete for GPL-3.0-only distribution.

Windows x64 Setup is unsigned. Verify its SHA-256 against the official release.
Windows may display SmartScreen or unknown publisher warnings. Keep protections enabled.
Save edits, finish arrangements and choose Exit from the tray before Setup.
Closing the window only hides it. Setup can discard unsaved edits.
"@
[IO.File]::WriteAllText("$review/release-notes.md", $notes)
$record = [ordered]@{
    RehearsalOnly = $true; Commit = $commit; Tag = $tag; Prerelease = ([version]$version).Major -eq 0
    Dirty = $source.Dirty; SetupBytes = $installer.SetupBytes; SetupSha256 = $installer.SetupSha256
    FullPackageSha256 = $installer.FullPackageSha256; PayloadZipSha256 = $installer.PayloadZipSha256
    ProjectSourceSha256 = $source.Sha256
}
$record | ConvertTo-Json | Set-Content "$review/candidate.json" -Encoding utf8
if ($Mode -eq 'runner') { "review=$($review.FullName)" | Out-File $env:GITHUB_OUTPUT -Encoding utf8 -Append }
Write-Output "Review only: $($review.FullName)"
