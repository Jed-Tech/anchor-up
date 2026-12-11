$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$sdk = Join-Path $root '.tools/dotnet/dotnet.exe'
$run = Join-Path $root ('.tools/avalonia/sdk-' + [guid]::NewGuid().ToString('N'))
[IO.Directory]::CreateDirectory($run) | Out-Null
$previousHome = $env:DOTNET_CLI_HOME
$previousCertificate = $env:DOTNET_GENERATE_ASPNET_CERTIFICATE
$previousTelemetry = $env:DOTNET_CLI_TELEMETRY_OPTOUT
Push-Location (Join-Path $root 'avalonia')
try {
    $env:DOTNET_CLI_HOME = $run
    $env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
    $env:DOTNET_GENERATE_ASPNET_CERTIFICATE = 'false'
    Write-Host "$sdk $args"
    & $sdk @args
    $code = $LASTEXITCODE
} finally {
    Pop-Location
    $env:DOTNET_CLI_HOME = $previousHome
    $env:DOTNET_CLI_TELEMETRY_OPTOUT = $previousTelemetry
    $env:DOTNET_GENERATE_ASPNET_CERTIFICATE = $previousCertificate
}
exit $code
