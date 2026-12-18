# Install pinned portable Windows toolchain for Grok Build Windows VMs.
# Idempotent. Does not change User/Machine PATH. Does not change Linux bootstrap.
# Do not use winget for PowerShell (MSIX license failure on Server 2022).
# Do not use https://www.autohotkey.com/download/ahk-v2.zip (HTTP 403).
$ErrorActionPreference = 'Stop'
$env:DOTNET_ADD_GLOBAL_TOOLS_TO_PATH = 'false'
$env:DOTNET_GENERATE_ASPNET_CERTIFICATE = 'false'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'

$SdkVersion = '10.0.405'
$SdkUrl = 'https://builds.dotnet.microsoft.com/dotnet/Sdk/10.0.405/dotnet-sdk-10.0.405-win-x64.zip'
$SdkSha512 = '0F6F74B00A3A610520F722AE54EF00FDD5039DF797EAE23F42ED705A0D7D156759CA4AEDBF888F5039D60D75E9A547E330E03E3F73A567A06C519FB09237C282'

$PwshVersion = '7.7.1'
$PwshUrl = 'https://github.com/PowerShell/PowerShell/releases/download/v7.7.1/PowerShell-7.7.1-win-x64.zip'
$PwshSha512 = 'E33DD9E9CA4D32FB76F507BF0DA98B0F68C8ACE45F6D5F4D17723E46CC08D0C1C4055682E227CE2B659532B63B8B9B8ADAA7D6D328F429EE912C9A162C891580'

$AhkVersion = '2.0.19'
$AhkUrl = 'https://github.com/AutoHotkey/AutoHotkey/releases/download/v2.0.19/AutoHotkey_2.0.19.zip'
$AhkSha512 = '1AA759FC118B4E1D8571FBEED575CF77FE572CB867AA0AF36891A4C8A4E76E9E759FB11A43D66462C44AE561DAAC153F64C0503F0EB20CCD47FDEAADB78D6E1D'

$RepoRoot = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path
$ToolsRoot = Join-Path $RepoRoot '.tools'
$SdkRoot = Join-Path $ToolsRoot 'dotnet'
$PwshRoot = Join-Path $ToolsRoot 'pwsh'
$AhkRoot = Join-Path $ToolsRoot 'AutoHotkey'
$CacheRoot = Join-Path $env:TEMP 'anchor-up-windows-setup-cache'
$CliHome = Join-Path $ToolsRoot 'avalonia/cli-home'

function Test-Sha512Equal([string]$Left, [string]$Right) {
    return ($Left.Trim().ToUpperInvariant() -eq $Right.Trim().ToUpperInvariant())
}

function Get-VerifiedArchive {
    param(
        [Parameter(Mandatory)][string]$Url,
        [Parameter(Mandatory)][string]$ZipPath,
        [Parameter(Mandatory)][string]$Sha512
    )
    if ((Test-Path -LiteralPath $ZipPath -PathType Leaf)) {
        $existing = (Get-FileHash -Algorithm SHA512 -LiteralPath $ZipPath).Hash
        if (Test-Sha512Equal $existing $Sha512) {
            Write-Host "Reusing verified archive $ZipPath"
            return
        }
        Remove-Item -LiteralPath $ZipPath -Force
    }
    [IO.Directory]::CreateDirectory((Split-Path -Parent $ZipPath)) | Out-Null
    $partial = "$ZipPath.partial"
    if (Test-Path -LiteralPath $partial) { Remove-Item -LiteralPath $partial -Force }
    Write-Host "Downloading $Url"
    & curl.exe -fsSL -L --retry 3 --retry-delay 2 -o $partial $Url
    if ($LASTEXITCODE -ne 0) { throw "Download failed ($LASTEXITCODE): $Url" }
    $actual = (Get-FileHash -Algorithm SHA512 -LiteralPath $partial).Hash
    if (-not (Test-Sha512Equal $actual $Sha512)) {
        Remove-Item -LiteralPath $partial -Force -ErrorAction SilentlyContinue
        throw "SHA-512 mismatch for $Url`nexpected $Sha512`nactual   $actual"
    }
    Move-Item -LiteralPath $partial -Destination $ZipPath -Force
}

function Install-PinnedZip {
    param(
        [Parameter(Mandatory)][string]$Name,
        [Parameter(Mandatory)][string]$Url,
        [Parameter(Mandatory)][string]$Sha512,
        [Parameter(Mandatory)][string]$ZipName,
        [Parameter(Mandatory)][string]$Destination,
        [Parameter(Mandatory)][scriptblock]$TestInstalled
    )
    if (& $TestInstalled) {
        Write-Host "$Name already installed; skipping"
        return
    }
    if (Test-Path -LiteralPath $Destination) {
        throw "$Name destination exists but is not the pinned version: $Destination"
    }
    $zipPath = Join-Path $CacheRoot $ZipName
    Get-VerifiedArchive -Url $Url -ZipPath $zipPath -Sha512 $Sha512
    $staging = Join-Path $env:TEMP ("anchor-up-" + $Name + "-" + [guid]::NewGuid().ToString('N'))
    [IO.Directory]::CreateDirectory($staging) | Out-Null
    try {
        Expand-Archive -LiteralPath $zipPath -DestinationPath $staging -Force
        [IO.Directory]::CreateDirectory((Split-Path -Parent $Destination)) | Out-Null
        Move-Item -LiteralPath $staging -Destination $Destination
    } catch {
        if (Test-Path -LiteralPath $staging) { Remove-Item -LiteralPath $staging -Recurse -Force -ErrorAction SilentlyContinue }
        throw
    }
    if (-not (& $TestInstalled)) {
        throw "$Name installed but version check failed at $Destination"
    }
    Write-Host "$Name installed at $Destination"
}

$mutex = New-Object System.Threading.Mutex($false, 'Local\EveWindowArranger.WindowsSetup')
$owned = $false
try {
    $owned = $mutex.WaitOne(300000)
    if (-not $owned) { throw 'Timed out waiting for the Windows toolchain setup lock.' }

    [IO.Directory]::CreateDirectory($ToolsRoot) | Out-Null
    [IO.Directory]::CreateDirectory($CacheRoot) | Out-Null
    [IO.Directory]::CreateDirectory($CliHome) | Out-Null

    Install-PinnedZip -Name 'dotnet-sdk' -Url $SdkUrl -Sha512 $SdkSha512 -ZipName 'dotnet-sdk-10.0.405-win-x64.zip' -Destination $SdkRoot -TestInstalled {
        $exe = Join-Path $SdkRoot 'dotnet.exe'
        if (-not (Test-Path -LiteralPath $exe -PathType Leaf)) { return $false }
        $installed = @(& $exe --version 2>&1 | ForEach-Object { "$_".Trim() } | Where-Object { $_ -match '^\d+\.\d+\.\d+' } | Select-Object -First 1)
        return ($installed.Count -gt 0 -and $installed[0] -eq $SdkVersion)
    }

    Install-PinnedZip -Name 'pwsh' -Url $PwshUrl -Sha512 $PwshSha512 -ZipName 'PowerShell-7.7.1-win-x64.zip' -Destination $PwshRoot -TestInstalled {
        $exe = Join-Path $PwshRoot 'pwsh.exe'
        if (-not (Test-Path -LiteralPath $exe -PathType Leaf)) { return $false }
        $installed = @(& $exe -NoLogo -NoProfile -Command '[string]$PSVersionTable.PSVersion' 2>&1 | ForEach-Object { "$_".Trim() } | Where-Object { $_ } | Select-Object -First 1)
        return ($installed.Count -gt 0 -and $installed[0] -eq $PwshVersion)
    }

    Install-PinnedZip -Name 'autohotkey' -Url $AhkUrl -Sha512 $AhkSha512 -ZipName 'AutoHotkey_2.0.19.zip' -Destination $AhkRoot -TestInstalled {
        $exe = Join-Path $AhkRoot 'AutoHotkey64.exe'
        if (-not (Test-Path -LiteralPath $exe -PathType Leaf)) { return $false }
        $info = [Diagnostics.FileVersionInfo]::GetVersionInfo($exe)
        return ($info.FileVersion -like ($AhkVersion + '*'))
    }

    $dotnet = Join-Path $SdkRoot 'dotnet.exe'
    $pwsh = Join-Path $PwshRoot 'pwsh.exe'
    $ahk = Join-Path $AhkRoot 'AutoHotkey64.exe'
    Write-Host ("dotnet " + (& $dotnet --version))
    Write-Host ("pwsh " + (& $pwsh -NoLogo -NoProfile -Command '[string]$PSVersionTable.PSVersion'))
    Write-Host ("autohotkey " + [Diagnostics.FileVersionInfo]::GetVersionInfo($ahk).FileVersion)

    $dotnetWrapper = Join-Path $RepoRoot 'avalonia\tools\Dotnet.ps1'
    $solution = Join-Path $RepoRoot 'avalonia\EveWindowArranger.sln'
    if (-not (Test-Path -LiteralPath $dotnetWrapper -PathType Leaf)) {
        throw "Dotnet wrapper not found: $dotnetWrapper"
    }
    if (-not (Test-Path -LiteralPath $solution -PathType Leaf)) {
        throw "Solution not found: $solution"
    }
    Write-Host "Restoring NuGet packages (locked-mode) for $solution"
    & $pwsh -NoLogo -NoProfile -File $dotnetWrapper restore $solution --locked-mode
    if ($LASTEXITCODE -ne 0) {
        throw "Locked NuGet restore failed ($LASTEXITCODE): $solution"
    }
    Write-Host 'Locked NuGet restore complete.'

    Write-Host 'Windows toolchain ready (workspace .tools; PATH unchanged).'
} finally {
    if ($owned) { $mutex.ReleaseMutex() | Out-Null }
    $mutex.Dispose()
}

exit 0
