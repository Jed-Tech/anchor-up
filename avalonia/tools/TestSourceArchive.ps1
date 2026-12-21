param()
$ErrorActionPreference = 'Stop'

# Verifies BuildSourceArchive.ps1 in an isolated .tools directory:
# reproducible ZIP bytes, HEAD-only contents, committed version/commit
# reporting, and generated rebuild notes. Read-only against Git.

$RepoRoot = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../..')).Path
$ForbiddenPattern = '(^|/)(\.git|bin|obj|\.tools|TestResults)(/|$)|(^|/)settings\.json$|(^|/)\.env(\..*)?$|\.(pfx|p12|pem|key|log|trx|user|suo)$'
$ExpectedLicenseSha256 = 'FAB3DD6BDAB226F1C08630B1DD917E11FCB4EC5E1E020E2C16F83A0A13863E85'
$GeneratedEntry = 'SOURCE-ARCHIVE.md'
$results = [Collections.Generic.List[object]]::new()

function Add-Check {
    param([string]$Name, [bool]$Passed, [string]$Detail = '')
    $status = if ($Passed) { 'PASS' } else { 'FAIL' }
    $results.Add([pscustomobject]@{ Name = $Name; Passed = $Passed })
    $suffix = if ($Detail) { " - $Detail" } else { '' }
    Write-Output "[$status] $Name$suffix"
}

function Invoke-GitText {
    param([Parameter(Mandatory = $true)][string[]]$GitArgs)
    $output = & git -C $RepoRoot @GitArgs
    if ($LASTEXITCODE -ne 0) { throw "git $($GitArgs -join ' ') failed ($LASTEXITCODE)." }
    return [string]::Join("`n", @($output)).Trim()
}

function Test-HeadPath {
    param([string]$Path)
    $null = & git -C $RepoRoot cat-file -t "HEAD:$Path" 2>$null
    return ($LASTEXITCODE -eq 0)
}

function Get-ZipEntries {
    param([string]$Path)
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    Add-Type -AssemblyName System.IO.Compression
    $list = [Collections.Generic.List[object]]::new()
    $reader = [IO.Compression.ZipFile]::OpenRead($Path)
    try {
        foreach ($entry in $reader.Entries) {
            if ($entry.FullName.EndsWith('/')) { continue }
            $stream = $entry.Open()
            try {
                $memory = [IO.MemoryStream]::new()
                try {
                    $stream.CopyTo($memory)
                    $bytes = $memory.ToArray()
                } finally { $memory.Dispose() }
            } finally { $stream.Dispose() }
            $list.Add([pscustomobject]@{ Name = $entry.FullName; Bytes = $bytes })
        }
    } finally { $reader.Dispose() }
    return $list
}

function Get-EntryHash {
    param($Entry)
    $sha = [Security.Cryptography.SHA256]::Create()
    try {
        return ([BitConverter]::ToString(
            $sha.ComputeHash($Entry.Bytes)) -replace '-', '')
    } finally { $sha.Dispose() }
}

$isoRoot = Join-Path $RepoRoot ('.tools/avalonia/source-archive-test-' +
    [Guid]::NewGuid().ToString('N'))
$sentinelName = '.source-archive-sentinel-' + [Guid]::NewGuid().ToString('N').Substring(0, 8) + '.txt'
$sentinelPath = Join-Path $RepoRoot "avalonia/tools/$sentinelName"
try {
    [IO.File]::WriteAllText($sentinelPath, "sentinel-do-not-archive`n",
        [Text.UTF8Encoding]::new($false))
    $headBefore = Invoke-GitText @('rev-parse', 'HEAD')
    $statusBefore = Invoke-GitText @('status', '--porcelain=v1', '--untracked-files=normal')
    $doc = [xml]::new()
    $doc.LoadXml((& git -C $RepoRoot show 'HEAD:avalonia/Version.props' | Out-String))
    $committedVersion = $doc.SelectSingleNode('/Project/PropertyGroup/Version').InnerText

    $run1 = Join-Path $isoRoot 'run1'
    $run2 = Join-Path $isoRoot 'run2'
    $savedParameters = $env:GIT_CONFIG_PARAMETERS
    try {
        foreach ($dir in $run1, $run2) {
            $mode = if ($dir -eq $run1) { 'true' } else { 'false' }
            $env:GIT_CONFIG_PARAMETERS = "$savedParameters 'core.autocrlf=$mode'".Trim()
            if ((Invoke-GitText @('config','--get','core.autocrlf')) -ne $mode) { throw 'Git override failed.' }
            $null = & "$PSScriptRoot/BuildSourceArchive.ps1" -OutputDirectory $dir
            if ($LASTEXITCODE -ne 0) { throw "Archive failed with core.autocrlf=$mode." }
        }
    } finally {
        $env:GIT_CONFIG_PARAMETERS = $savedParameters
    }
    $summary1 = Get-Content -LiteralPath (Join-Path $run1 'summary.json') -Raw | ConvertFrom-Json
    $summary2 = Get-Content -LiteralPath (Join-Path $run2 'summary.json') -Raw | ConvertFrom-Json

    $headAfter = Invoke-GitText @('rev-parse', 'HEAD')
    $statusAfter = Invoke-GitText @('status', '--porcelain=v1', '--untracked-files=normal')
    Add-Check 'Reproducible ZIP bytes with core.autocrlf true and false' `
        ($summary1.Sha256 -eq $summary2.Sha256 -and $summary1.ArchiveBytes -eq $summary2.ArchiveBytes) `
        "$($summary1.Sha256)"
    Add-Check 'No Git writes (HEAD and status unchanged)' `
        ($headBefore -eq $headAfter -and $statusBefore -eq $statusAfter)

    $archive1 = Join-Path $run1 $summary1.Archive
    $actualHash = (Get-FileHash -LiteralPath $archive1 -Algorithm SHA256).Hash
    $sidecar = (Get-Content -LiteralPath "$archive1.sha256" -Raw).Trim()
    Add-Check 'Committed version and commit reported' `
        ($summary1.Version -eq $committedVersion -and $summary1.Commit -eq $headBefore -and
         $summary1.ShortCommit -eq $headBefore.Substring(0, 7) -and $summary1.RehearsalOnly -eq $true) `
        "version=$($summary1.Version) commit=$($summary1.Commit)"
    Add-Check 'SHA256 matches file and sidecar' `
        ($actualHash -eq $summary1.Sha256 -and $sidecar -eq "$actualHash  $($summary1.Archive)")
    Add-Check 'Dirty working tree reported (untracked sentinel present)' `
        ($summary1.Dirty -eq $true -and $summary1.DirtyPathCount -ge 1) `
        "dirty=$($summary1.Dirty) paths=$($summary1.DirtyPathCount)"

    $entries = Get-ZipEntries $archive1
    [string[]]$names = @($entries | ForEach-Object { $_.Name })
    Add-Check 'Generated notes entry present' ($names -contains $GeneratedEntry) `
        "$($names.Count) entries"
    $required = @('LICENSE', 'justfile', 'avalonia/Version.props', 'avalonia/global.json',
        'avalonia/THIRD-PARTY-NOTICES.txt', 'avalonia/dependency-licenses.md',
        'assets/eve-window-arranger.ico','tests/Fixture.ahk','avalonia/tools/BuildWindowsPackage.ps1')
    $missing = @($required | Where-Object { $names -notcontains $_ })
    $hasProject = @($names | Where-Object { $_ -match '^avalonia/src/.*\.csproj$' }).Count -ge 1
    $hasLock = @($names | Where-Object { $_ -match 'packages\.lock\.json$' }).Count -ge 1
    $hasTest = @($names | Where-Object { $_ -match '^avalonia/tests/.*Tests\.cs$' }).Count -ge 1
    Add-Check 'Required sources, lockfiles, tests and notices present' `
        ($missing.Count -eq 0 -and $hasProject -and $hasLock -and $hasTest) `
        ($(if ($missing.Count) { 'missing: ' + ($missing -join ', ') } else { 'all present' }))

    $forbidden = @($names | Where-Object {
        $_ -match $ForbiddenPattern -or $_.StartsWith('/') -or
        $_.Contains('\') -or $_.Split('/') -contains '..' })
    Add-Check 'No private, build-output or unsafe entries' ($forbidden.Count -eq 0) `
        ($(if ($forbidden.Count) { $forbidden -join ', ' } else { 'clean' }))
    Add-Check 'Untracked sentinel excluded (HEAD tree only)' `
        ($names -notcontains "avalonia/tools/$sentinelName")

    $notInHead = @()
    foreach ($name in $names) {
        if ($name -eq $GeneratedEntry) { continue }
        if (-not (Test-HeadPath $name)) { $notInHead += $name }
    }
    Add-Check 'Every non-generated entry exists in HEAD' ($notInHead.Count -eq 0) `
        ($(if ($notInHead.Count) { $notInHead -join ', ' } else { 'all tracked at HEAD' }))

    $licenseEntry = $entries | Where-Object { $_.Name -eq 'LICENSE' }
    Add-Check 'LICENSE bytes are the unmodified MPL 2.0 text' `
        ((Get-EntryHash $licenseEntry) -eq $ExpectedLicenseSha256)

    $notesEntry = $entries | Where-Object { $_.Name -eq $GeneratedEntry }
    $notes = [Text.Encoding]::UTF8.GetString($notesEntry.Bytes)
    Add-Check 'Rebuild notes carry version, commit, rehearsal and online restore instructions' `
        ($notes.Contains($committedVersion) -and $notes.Contains($headBefore) -and
         $notes.Contains('REHEARSAL ONLY') -and
         $notes.Contains('MPL-2.0') -and $notes.Contains('Internet access') -and
         $notes.Contains('SourceRevisionId'))

    $propsEntry = $entries | Where-Object { $_.Name -eq 'avalonia/Version.props' }
    $propsDoc = [xml]::new()
    $propsDoc.LoadXml([Text.Encoding]::UTF8.GetString($propsEntry.Bytes))
    Add-Check 'Archived Version.props matches committed version' `
        ($propsDoc.SelectSingleNode('/Project/PropertyGroup/Version').InnerText -eq $committedVersion)
} catch {
    Add-Check 'Source archive test completed without errors' $false $_.Exception.Message
} finally {
    if (Test-Path -LiteralPath $sentinelPath) {
        Remove-Item -LiteralPath $sentinelPath -Force
    }
    if (Test-Path -LiteralPath $isoRoot) {
        if ((Resolve-Path -LiteralPath $isoRoot).Path -eq $isoRoot -and
            (Split-Path $isoRoot -Parent) -eq (Join-Path $RepoRoot '.tools\avalonia')) {
            Remove-Item -LiteralPath $isoRoot -Recurse -Force
        }
    }
}

$failed = @($results | Where-Object { -not $_.Passed })
if ($failed.Count -gt 0) {
    Write-Output "SOURCE ARCHIVE TEST: FAIL ($($failed.Count)/$($results.Count) checks failed)"
    exit 1
}
Write-Output "SOURCE ARCHIVE TEST: PASS ($($results.Count) checks)"
exit 0
