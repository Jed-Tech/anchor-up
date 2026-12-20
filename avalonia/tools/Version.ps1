param([ValidateSet('show','patch','minor','major')][string]$Action = 'show')
$ErrorActionPreference = 'Stop'
$path = (Resolve-Path -LiteralPath "$PSScriptRoot/../Version.props").Path
$doc = [xml]::new()
$doc.PreserveWhitespace = $true
$doc.Load($path)
$nodes = $doc.SelectNodes('/Project/PropertyGroup/Version')
$pattern = '^(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\z'
if ($nodes.Count -ne 1 -or $nodes[0].InnerText -notmatch $pattern) {
    throw 'Expected one numeric major.minor.patch version in Version.props.'
}
$version = [version]$nodes[0].InnerText
if ($Action -eq 'show') { return $version.ToString() }
$next = switch ($Action) {
    'major' { [version]::new(($version.Major + 1), 0, 0) }
    'minor' { [version]::new($version.Major, ($version.Minor + 1), 0) }
    'patch' { [version]::new($version.Major, $version.Minor, ($version.Build + 1)) }
}
$nodes[0].InnerText = $next.ToString()
$doc.Save($path)
"$version -> $next"
