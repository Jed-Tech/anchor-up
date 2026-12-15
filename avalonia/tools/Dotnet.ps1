$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/RunSupport.ps1"
$previousHome = $env:DOTNET_CLI_HOME
$previousCertificate = $env:DOTNET_GENERATE_ASPNET_CERTIFICATE
$previousTelemetry = $env:DOTNET_CLI_TELEMETRY_OPTOUT
Push-Location $AvaloniaRoot
try {
    $env:DOTNET_CLI_HOME = Get-FoundationCliHome
    $env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
    $env:DOTNET_GENERATE_ASPNET_CERTIFICATE = 'false'
    Write-Host "$LocalSdk $args"
    & $LocalSdk @args
    $code = $LASTEXITCODE
} finally {
    Pop-Location
    $env:DOTNET_CLI_HOME = $previousHome
    $env:DOTNET_CLI_TELEMETRY_OPTOUT = $previousTelemetry
    $env:DOTNET_GENERATE_ASPNET_CERTIFICATE = $previousCertificate
}
exit $code
