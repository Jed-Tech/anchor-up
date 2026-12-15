#!/usr/bin/env bash
# Install pinned PowerShell 7 and the workspace-local .NET SDK 10.0.405 for
# Grok Build Linux VMs. Idempotent. Does not change Windows bootstrap.
set -euo pipefail
export DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false
export DOTNET_GENERATE_ASPNET_CERTIFICATE=false
export DOTNET_CLI_TELEMETRY_OPTOUT=1

SDK_VERSION='10.0.405'
SDK_URL='https://builds.dotnet.microsoft.com/dotnet/Sdk/10.0.405/dotnet-sdk-10.0.405-linux-x64.tar.gz'
SDK_SHA512='04194d97c08e371b9a91fa0617ad23dc6b228d3f7c776201c01af1433d569f95f3f30c88c6617c3bbc70f54eb8b4c4333a8b02bdb3ec80fb684dce54e2a37da5'

PWSH_VERSION='7.7.1'
PWSH_URL='https://github.com/PowerShell/PowerShell/releases/download/v7.7.1/powershell-7.7.1-linux-x64.tar.gz'
PWSH_SHA256='A65A8C81E51DBC4D4F492C737B0A0C635444107748BFB470B04819932DDE79EB'
PWSH_ROOT='/usr/local/share/powershell'
PWSH_BIN='/usr/local/bin/pwsh'

script_dir="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
repo_root="$(cd "$script_dir/../.." && pwd)"
sdk_root="$repo_root/.tools/dotnet"
sdk_bin="$sdk_root/dotnet"
export DOTNET_CLI_HOME="$repo_root/.tools/avalonia/cli-home"
mkdir -p "$DOTNET_CLI_HOME" "$HOME/.cache"
exec 9>>"$HOME/.cache/eve-avalonia-toolchain.lock"
flock -w 300 9 || exit 1
cd "$repo_root/avalonia"

need_pwsh=1
if [[ -x "$PWSH_BIN" ]]; then
  installed_pwsh="$("$PWSH_BIN" -NoLogo -Command '[string]$PSVersionTable.PSVersion' | tr -d '\r')"
  if [[ "$installed_pwsh" == "$PWSH_VERSION" ]]; then
    need_pwsh=0
  fi
fi

if [[ "$need_pwsh" -eq 1 ]]; then
  tmp="$(mktemp -d)"
  trap 'rm -rf "$tmp"' EXIT
  curl -fsSL "$PWSH_URL" -o "$tmp/powershell.tar.gz"
  echo "$PWSH_SHA256  $tmp/powershell.tar.gz" | sha256sum -c -
  sudo rm -rf "$PWSH_ROOT"
  sudo mkdir -p "$PWSH_ROOT"
  sudo tar -xzf "$tmp/powershell.tar.gz" -C "$PWSH_ROOT"
  sudo chmod a+x "$PWSH_ROOT/pwsh"
  sudo ln -sfn "$PWSH_ROOT/pwsh" "$PWSH_BIN"
  rm -rf "$tmp"
  trap - EXIT
fi

need_sdk=1
if [[ -x "$sdk_bin" ]]; then
  installed_sdk="$("$sdk_bin" --version | tr -d '\r')" || installed_sdk=''
  if [[ "$installed_sdk" == "$SDK_VERSION" ]]; then
    need_sdk=0
  fi
fi

if [[ "$need_sdk" -eq 1 ]]; then
  tmp="$(mktemp -d)"
  trap 'rm -rf "$tmp"' EXIT
  curl -fsSL "$SDK_URL" -o "$tmp/dotnet-sdk.tar.gz"
  echo "$SDK_SHA512  $tmp/dotnet-sdk.tar.gz" | sha512sum -c -
  mkdir -p "$sdk_root"
  tar -xzf "$tmp/dotnet-sdk.tar.gz" -C "$sdk_root"
  chmod a+x "$sdk_bin"
  rm -rf "$tmp"
  trap - EXIT
fi

"$PWSH_BIN" -NoLogo -Command "Write-Host ('pwsh ' + [string]\$PSVersionTable.PSVersion)"
installed_sdk="$("$sdk_bin" --version | tr -d '\r')"
echo "$installed_sdk"
[[ "$installed_sdk" == "$SDK_VERSION" ]]
