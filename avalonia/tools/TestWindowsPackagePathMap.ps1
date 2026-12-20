# Confirms the Windows package PathMap covers artifacts, avalonia/, and the repo
# root (assets/ lives outside avalonia/). Does not publish.
$ErrorActionPreference = 'Stop'
$env:DOTNET_ADD_GLOBAL_TOOLS_TO_PATH = 'false'
. "$PSScriptRoot/RunSupport.ps1"

$artifacts = Join-Path $RepoRoot '.tools/avalonia/pathmap-check'
$project = 'src/EveWindowArranger.Desktop/EveWindowArranger.Desktop.csproj'
Push-Location $AvaloniaRoot
try {
    $jsonText = & $LocalSdk @(
        'msbuild', $project,
        '-p:AnchorUpWindowsX64Package=true',
        '-p:Configuration=Release',
        "-p:ArtifactsPath=$artifacts",
        '-getProperty:PathMap,AnchorUpRepoRoot,DebugType'
    )
    $code = $LASTEXITCODE
} finally {
    Pop-Location
}
if ($code -ne 0) {
    throw "msbuild -getProperty failed with exit code $code."
}
$json = $jsonText | Out-String | ConvertFrom-Json
$map = [string]$json.Properties.PathMap
$root = [string]$json.Properties.AnchorUpRepoRoot
$debug = [string]$json.Properties.DebugType
if ([string]::IsNullOrWhiteSpace($map)) { throw 'PathMap was empty for a package evaluation.' }
if ($debug -ne 'none' -and $debug -ne 'None') { throw "Expected DebugType none for package builds, got '$debug'." }
if ($map -notlike "$artifacts=/_/build/*") {
    throw "PathMap must map ArtifactsPath first. Got: $map"
}
$avalonia = (Join-Path $RepoRoot 'avalonia').TrimEnd('\') + '\'
if ($map -notlike "*$avalonia=/_/src/*") {
    throw "PathMap must map avalonia/ to /_/src/. Got: $map"
}
if ([string]::IsNullOrWhiteSpace($root)) { throw 'AnchorUpRepoRoot was empty.' }
$rootSlash = $root.TrimEnd('\') + '\'
if ($map -notlike "*$rootSlash=/_/repo/*" -and $map -notlike "*$root=/_/repo/*") {
    throw "PathMap must map the repo root so assets/ is covered. Got: $map"
}
$ico = Join-Path $RepoRoot 'assets/eve-window-arranger.ico'
if (-not $ico.StartsWith($root, [StringComparison]::OrdinalIgnoreCase)) {
    throw "Icon '$ico' is not under repo root '$root'."
}
Write-Output "PathMap covers artifacts, avalonia/, and repo root."
Write-Output "PathMap=$map"
exit 0
