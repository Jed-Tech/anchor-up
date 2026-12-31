# Convert vpk's local index into the single-entry public Windows feed.
param(
    [Parameter(Mandatory)][string]$InputFeed,
    [Parameter(Mandatory)][string]$Package,
    [Parameter(Mandatory)][string]$Tag,
    [Parameter(Mandatory)][string]$ExpectedHash,
    [Parameter(Mandatory)][string]$Destination
)
$ErrorActionPreference = 'Stop'
$version = & "$PSScriptRoot/Version.ps1"
$name = "AnchorUp-EVE-$version-full.nupkg"
$file = Get-Item -LiteralPath $Package
$index = Get-Content -LiteralPath $InputFeed -Raw -Encoding UTF8 | ConvertFrom-Json
$entries = @($index.Assets | Where-Object { $_.Version -ceq $version -and $_.Type -ceq 'Full' })
if ($Tag -cne "v$version" -or $file.Name -cne $name -or $entries.Count -ne 1) {
    throw 'Expected a unique full package for the reviewed tag.'
}
$asset = $entries[0]
$sha256 = (Get-FileHash -LiteralPath $Package).Hash
$sha1 = (Get-FileHash -LiteralPath $Package -Algorithm SHA1).Hash
if ($asset.PackageId -cne 'AnchorUp-EVE' -or $asset.FileName -cne $name -or
    $asset.Size -ne $file.Length -or $file.Length -le 0 -or $sha256 -ne $ExpectedHash -or
    $sha256 -ne $asset.SHA256 -or $sha1 -ne $asset.SHA1) {
    throw 'Velopack feed does not match the verified full package.'
}
$entry = [ordered]@{
    PackageId = 'AnchorUp-EVE'; Version = $version; Type = 'Full'
    FileName = "https://github.com/Jed-Tech/anchor-up/releases/download/$Tag/$name"
    SHA1 = $sha1; SHA256 = $sha256; Size = $file.Length
}
$json = @{ Assets = @($entry) } | ConvertTo-Json -Depth 4 -Compress
[IO.File]::WriteAllText($Destination, $json)
