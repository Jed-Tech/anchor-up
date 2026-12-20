param(
    [Parameter(Mandatory)][ValidateSet('build','run')][string]$Action,
    [Parameter(Mandatory)][ValidateSet('release','debug')][string]$Configuration
)
$ErrorActionPreference = 'Stop'
$env:DOTNET_ADD_GLOBAL_TOOLS_TO_PATH = 'false'
$config = if ($Configuration -eq 'debug') { 'Debug' } else { 'Release' }
$project = 'src/EveWindowArranger.Desktop'
if ($Action -eq 'build') {
    & "$PSScriptRoot/Dotnet.ps1" restore $project --locked-mode
    if ($LASTEXITCODE) { exit $LASTEXITCODE }
    & "$PSScriptRoot/Dotnet.ps1" build $project -c $config --no-restore
    exit $LASTEXITCODE
}

$app = Join-Path $PSScriptRoot "../$project/bin/$config/net10.0/EveWindowArranger.Desktop.exe"
if (!(Test-Path -LiteralPath $app -PathType Leaf)) {
    $build = if ($config -eq 'Debug') { 'just build debug' } else { 'just build' }
    throw "Missing $config executable. Run '$build' first."
}
$env:DOTNET_ROOT = [IO.Path]::GetFullPath("$PSScriptRoot/../../.tools/dotnet")
$env:DOTNET_ROOT_X64 = $env:DOTNET_ROOT
$temp = [IO.Path]::GetTempPath()
$root = Join-Path $temp ("AnchorUp-" + [Guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($root)
try {
    # Wait for actual exit, including time spent hidden in the tray.
    & $app --data-root $root --local | Out-Host
    $code = $LASTEXITCODE
} finally {
    $resolved = (Resolve-Path -LiteralPath $root).ProviderPath
    if ((Split-Path -Parent $resolved) -eq $temp.TrimEnd('\') -and $resolved -eq $root) {
        Remove-Item -LiteralPath $resolved -Recurse -Force
    }
}
exit $code
