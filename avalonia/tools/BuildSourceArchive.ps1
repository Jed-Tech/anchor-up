param(
    [string]$OutputDirectory
)
$ErrorActionPreference = 'Stop'

# Local rehearsal only: archives the committed HEAD tree with git archive.
# No remotes are contacted and no Git state is written. The ZIP contains
# committed project sources only; it is not complete dependency source
# coverage and it is not a release asset.

$RepoRoot = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../..')).Path
$PathSpecs = @('LICENSE', 'justfile', 'avalonia', 'assets', 'tests/Fixture.ahk')
$GeneratedEntry = 'SOURCE-ARCHIVE.md'
$ForbiddenPattern = '(^|/)(\.git|bin|obj|\.tools|TestResults)(/|$)|(^|/)settings\.json$|(^|/)\.env(\..*)?$|\.(pfx|p12|pem|key|log|trx|user|suo)$'

function Invoke-Git {
    param([Parameter(Mandatory = $true)][string[]]$GitArgs)
    $output = & git -C $RepoRoot @GitArgs
    if ($LASTEXITCODE -ne 0) {
        throw "git $($GitArgs -join ' ') failed with exit code $LASTEXITCODE."
    }
    return $output
}

function Get-CommittedVersion {
    $lines = Invoke-Git @('show', "${commit}:avalonia/Version.props")
    $doc = [xml]::new()
    $doc.LoadXml([string]::Join("`n", @($lines)))
    $nodes = $doc.SelectNodes('/Project/PropertyGroup/Version')
    $pattern = '^(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\z'
    if ($nodes.Count -ne 1 -or $nodes[0].InnerText -notmatch $pattern) {
        throw 'Expected one numeric major.minor.patch version in committed Version.props.'
    }
    return $nodes[0].InnerText
}

function New-RebuildNotes {
    param([string]$Version, [string]$Commit)
    $lines = @(
        '# Anchor Up source archive - REHEARSAL ONLY',
        '',
        'This file was generated when the accompanying ZIP was created; it is not',
        'part of the committed source tree. The ZIP is a local rehearsal artifact,',
        'not a release download.',
        '',
        "- Version (committed avalonia/Version.props): $Version",
        "- Source commit: $Commit",
        '- Contents: LICENSE, justfile, assets/, tests/Fixture.ahk and avalonia/',
        '  (project sources, build scripts, documentation, tests, assets,',
        '  lockfiles, third-party notices and the GPL-3.0-only LICENSE).',
        '- Not included: uncommitted or untracked changes, build outputs, settings',
        '  or other private data, and dependency binaries or third-party source',
        '  code. This archive is not complete dependency source coverage.',
        '- Contents are the committed HEAD tree even if the working tree was dirty',
        '  when the archive was created; the dirty state is reported beside the',
        '  archive (console and summary.json), not stored inside it, so rebuilding',
        '  the same commit reproduces the same ZIP bytes.',
        '',
        '## Rebuilding to match',
        '',
        '1. Verify the ZIP against the SHA-256 published beside it before use.',
        '2. Extract into a fresh directory. Provision the SDK pinned in',
        '   avalonia/global.json under .tools/dotnet as described in avalonia/README.md.',
        '3. Set the revision for this PowerShell session before building:',
        "       `$env:SourceRevisionId = '$Commit'",
        '       just build',
        '   or the Windows package rehearsal:',
        '       $build = ./avalonia/tools/BuildWindowsPackage.ps1 -TimeoutSeconds 300 | ConvertFrom-Json',
        '       if ($build.Outcome -ne "Passed") { throw $build.Reason }',
        '       $summary = Join-Path (Split-Path $build.Manifest) "summary.json"',
        '4. If this revision includes the installer tool, build unsigned Setup:',
        '       ./avalonia/tools/BuildWindowsInstaller.ps1 -Summary $summary',
        '   Compare the ZIP, full package and Setup SHA-256 with the review record.'
    )
    return ([string]::Join("`n", $lines) + "`n")
}

$staging = $null
$tmpZip = $null
try {
    if (-not (Get-Command git -CommandType Application -ErrorAction SilentlyContinue)) {
        throw 'git was not found on PATH.'
    }
    $commitLines = Invoke-Git @('rev-parse', 'HEAD')
    $commit = [string]::Join('', @($commitLines)).Trim()
    if ($commit -notmatch '^[0-9a-f]{40}$') { throw "Unexpected HEAD commit: $commit" }
    $shortCommit = $commit.Substring(0, 7)
    $version = Get-CommittedVersion
    foreach ($required in @('LICENSE', 'avalonia/Version.props',
            'avalonia/THIRD-PARTY-NOTICES.txt', 'avalonia/dependency-licenses.md',
            'avalonia/global.json','assets/eve-window-arranger.ico')) {
        $null = Invoke-Git @('cat-file', '-t', "${commit}:$required")
    }

    $previousLocks = $env:GIT_OPTIONAL_LOCKS
    try {
        $env:GIT_OPTIONAL_LOCKS = '0'
        $statusLines = Invoke-Git @('status', '--porcelain=v1', '--untracked-files=normal')
    } finally {
        if ($null -eq $previousLocks) {
            Remove-Item Env:GIT_OPTIONAL_LOCKS -ErrorAction SilentlyContinue
        } else {
            $env:GIT_OPTIONAL_LOCKS = $previousLocks
        }
    }
    $dirtyLines = @(@($statusLines) | Where-Object { -not [string]::IsNullOrEmpty($_) })
    $isDirty = $dirtyLines.Count -gt 0

    if ([string]::IsNullOrWhiteSpace($OutputDirectory)) {
        $OutputDirectory = Join-Path $RepoRoot '.tools/avalonia/source-archive'
    }
    [void][IO.Directory]::CreateDirectory($OutputDirectory)
    $OutputDirectory = (Resolve-Path -LiteralPath $OutputDirectory).Path
    $leaf = "AnchorUp-$version-source-$shortCommit-rehearsal.zip"
    $archivePath = Join-Path $OutputDirectory $leaf
    $staging = Join-Path $OutputDirectory ('.work-' + [Guid]::NewGuid().ToString('N'))
    [void][IO.Directory]::CreateDirectory($staging)

    $headZip = Join-Path $staging 'head.zip'
    # Git archive otherwise applies the operator's checkout line-ending policy.
    $archiveArgs = @('-c', 'core.autocrlf=false', '-c', 'core.eol=lf',
        'archive', '--format=zip', "--output=$headZip", $commit, '--') + $PathSpecs
    $null = Invoke-Git $archiveArgs

    Add-Type -AssemblyName System.IO.Compression.FileSystem
    Add-Type -AssemblyName System.IO.Compression
    $entries = [Collections.Generic.List[object]]::new()
    $reader = [IO.Compression.ZipFile]::OpenRead($headZip)
    try {
        foreach ($entry in $reader.Entries) {
            $name = $entry.FullName
            if ($name.EndsWith('/')) { continue }
            if ($name.StartsWith('/') -or $name.Contains('\') -or $name.Split('/') -contains '..') {
                throw "Unsafe archive entry: $name"
            }
            if ($name -match $ForbiddenPattern) {
                throw "Forbidden entry in source archive: $name"
            }
            $allowed = ($name -in $PathSpecs -or $name.StartsWith('assets/') -or
                $name.StartsWith('avalonia/'))
            if (-not $allowed) { throw "Entry outside the restricted pathspecs: $name" }
            $stream = $entry.Open()
            try {
                $memory = [IO.MemoryStream]::new()
                try {
                    $stream.CopyTo($memory)
                    $bytes = $memory.ToArray()
                } finally { $memory.Dispose() }
            } finally { $stream.Dispose() }
            $entries.Add([pscustomobject]@{ Name = $name; Bytes = $bytes })
        }
    } finally { $reader.Dispose() }
    if (-not ($entries | Where-Object { $_.Name -eq 'LICENSE' })) {
        throw 'LICENSE is missing from the committed tree.'
    }

    $notesText = New-RebuildNotes $version $commit
    $entries.Add([pscustomobject]@{
        Name = $GeneratedEntry
        Bytes = [Text.Encoding]::UTF8.GetBytes($notesText)
    })
    $byName = @{}
    foreach ($item in $entries) {
        if ($byName.ContainsKey($item.Name)) {
            throw "Duplicate archive entry: $($item.Name)"
        }
        $byName[$item.Name] = $item
    }
    [string[]]$names = @($byName.Keys)
    [Array]::Sort($names, [StringComparer]::Ordinal)

    # Fixed timestamps and ordinal ordering make the same HEAD rebuild to
    # the same ZIP bytes on this toolchain.
    $tmpZip = Join-Path $OutputDirectory (".$leaf.tmp-" + [Guid]::NewGuid().ToString('N'))
    $fixedTime = [DateTimeOffset]::new(2000, 1, 1, 0, 0, 0, [TimeSpan]::Zero)
    $zip = [IO.Compression.ZipFile]::Open($tmpZip, [IO.Compression.ZipArchiveMode]::Create)
    try {
        foreach ($name in $names) {
            $outEntry = $zip.CreateEntry($name, [IO.Compression.CompressionLevel]::Optimal)
            $outEntry.LastWriteTime = $fixedTime
            $outStream = $outEntry.Open()
            try {
                $bytes = $byName[$name].Bytes
                $outStream.Write($bytes, 0, $bytes.Length)
            } finally { $outStream.Dispose() }
        }
    } finally { $zip.Dispose() }
    Move-Item -LiteralPath $tmpZip -Destination $archivePath -Force
    $tmpZip = $null

    $hash = (Get-FileHash -LiteralPath $archivePath -Algorithm SHA256).Hash
    $archiveBytes = (Get-Item -LiteralPath $archivePath).Length
    $utf8NoBom = [Text.UTF8Encoding]::new($false)
    [IO.File]::WriteAllText("$archivePath.sha256", "$hash  $leaf`n", $utf8NoBom)
    $summary = [ordered]@{
        RehearsalOnly = $true
        Version = $version
        Commit = $commit
        ShortCommit = $shortCommit
        Dirty = $isDirty
        DirtyPathCount = $dirtyLines.Count
        Archive = $leaf
        ArchiveBytes = $archiveBytes
        Sha256 = $hash
        FileCount = $names.Count
        IncludedPathspecs = $PathSpecs
        GeneratedEntry = $GeneratedEntry
        Contents = 'Committed files listed in IncludedPathspecs plus generated SOURCE-ARCHIVE.md'
        Note = 'Project sources only; not complete dependency source coverage.'
    }
    [IO.File]::WriteAllText(
        (Join-Path $OutputDirectory 'summary.json'),
        (($summary | ConvertTo-Json -Depth 4) + "`n"), $utf8NoBom)

    Write-Output 'Anchor Up source archive (REHEARSAL ONLY - not a release asset)'
    Write-Output "Version:  $version"
    Write-Output "Commit:   $commit"
    Write-Output ("Dirty:    {0} ({1} path(s) differ from HEAD; archive uses HEAD only)" -f $isDirty, $dirtyLines.Count)
    Write-Output "Archive:  $archivePath"
    Write-Output "Files:    $($names.Count)   Bytes: $archiveBytes"
    Write-Output "SHA256:   $hash"
    Write-Output 'Scope: committed project sources only; not complete dependency source coverage.'
} finally {
    if ($staging -and (Test-Path -LiteralPath $staging)) {
        if ((Resolve-Path -LiteralPath $staging).Path -eq $staging -and
            (Split-Path $staging -Parent) -eq $OutputDirectory) {
            Remove-Item -LiteralPath $staging -Recurse -Force
        }
    }
    if ($tmpZip -and (Test-Path -LiteralPath $tmpZip)) {
        Remove-Item -LiteralPath $tmpZip -Force
    }
}
