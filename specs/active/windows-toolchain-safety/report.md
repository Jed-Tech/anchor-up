# Windows SDK first-use incident | 2026-12-15

**High confidence that SDK first use explains the accumulating User PATH entries.**
The owner reported that removing project-specific tools paths restored normal
operation. The original contaminated value, a registry write trace and a crash
dump were unavailable. We cannot attribute individual writes to agents or prove
that the PATH growth caused memory failures or the blue screen.

## Evidence before the patch

Line references here use revision `898f51b`. Commit `4243cb2` introduced
both home-selection patterns. A search of available Git history found no
earlier global-tools opt-out.

| Entry point | Behavior |
| --- | --- |
| `avalonia/tools/Dotnet.ps1` lines 2–15 | Each call created `sdk-<GUID>`, set it as `DOTNET_CLI_HOME` and ran the workspace SDK. Restoring the process environment could not undo a registry write. |
| `avalonia/tools/RunSupport.ps1` lines 3–24, 40–46 | `DOTNET_ROOT` and `DOTNET_ROOT_X64` selected the local installation. Every unique run directory doubled as a fresh CLI home. |
| `avalonia/tools/Test.ps1` and `BuildWindowsPackage.ps1` | Both use `New-FoundationProcess`. In the incident worktree the calls are at lines 62 and 24 respectively. UI and fixture wrappers also consume RunSupport. |
| `avalonia/global.json` lines 2–5 and `avalonia/README.md` lines 10–22 | Windows provisioning uses a verified ZIP and a fixed `.tools/dotnet` location. The random directories were CLI homes and artifacts, separate from the SDK binaries. |
| `.cursor/environment.json` and `avalonia/tools/InstallLinuxToolchain.sh` | Commits `db5ec4b` and `25a392b` added the Linux VM installer and wrapper support. Both installation hooks use the script. No GitHub Actions workflow was found. |

Searched tracked scripts, agent instructions, CI configuration and history with
`git grep`, `git log --all -S'DOTNET_CLI_HOME'`, `git log --all -S'DOTNET_ADD_GLOBAL_TOOLS_TO_PATH'`
and `git log --all -G` for environment and registry writers. No explicit persistent
PATH edit, `setx`, `SetEnvironmentVariable` PATH write, registry PATH write,
`dotnet tool install` or executable `dotnet-install` workflow was found.
The legacy compiled test changes `LOCALAPPDATA` in process scope.

Of 27 registered checkouts, 13 contained 230 CLI homes with both
`10.0.405.dotnetFirstUseSentinel` and `10.0.405.toolpath.sentinel`. Of those,
170 had test logs, 12 had publish logs, 47 were SDK homes without command logs
and one was unclassified. This checkout had 34 such homes. A local session
sample from December 13 (rollout `01a26894…`, lines 986, 1227, 2946, 3004,
3016) showed `Dotnet.ps1 build EveWindowArranger.sln --artifacts-path …`.
Local `.tools/avalonia/windows-76cb93f6af704eefab1fc6ddc71c4fb6/commands.log`
line 1 records `dotnet.exe test` with the monitor evidence filter. Sampled
sessions also showed SDK copying and version probes. Logs are incomplete.

## Why this can persist

1. SDK 10.0.405 [Program.cs](https://github.com/dotnet/sdk/blob/v10.0.405/src/Cli/dotnet/Program.cs#L154-L196)
   uses a versioned tool-path marker under the CLI home. Top-level `--version`
   and `--info` return early. Ordinary build, test and publish commands enter
   first-use configuration with global-tool PATH addition enabled by default.
2. [CliFolderPathCalculator.cs](https://github.com/dotnet/sdk/blob/v10.0.405/src/Cli/Microsoft.DotNet.Configurer/CliFolderPathCalculator.cs#L20-L41)
   derives the Windows tools directory from the selected home. Each fresh
   home supplies a different `.dotnet\tools` path and a missing marker.
3. [DotnetFirstTimeUseConfigurer.cs](https://github.com/dotnet/sdk/blob/v10.0.405/src/Cli/Microsoft.DotNet.Configurer/DotnetFirstTimeUseConfigurer.cs#L45-L52)
   calls the path adder when enabled and unmarked. The [Windows implementation](https://github.com/dotnet/sdk/blob/v10.0.405/src/Cli/dotnet/ShellShim/WindowsEnvironmentPath.cs#L34-L84)
   checks for an existing entry, appends to the current user's PATH when absent
   and catches security exceptions. Markers show the code path ran. They cannot
   count successful registry writes.

[Microsoft's opt-out documentation](https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-environment-variables#dotnet_add_global_tools_to_path),
[SDK issue 56512](https://github.com/dotnet/sdk/issues/56512) and
[Codex issue 64662](https://github.com/openai/codex/issues/64662) provide context.

## Controls and validation

The sandbox denied the User variable write. The owner applied it in Windows.
The current user hive and the signed-in account's SID hive both returned
`DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false`. The profile matched the signed-in
account. The Machine variable remained unset. A guarded shell and its child
both saw `false`. Existing host processes may retain an older environment.

The [launchers](../../../avalonia/tools/RunSupport.ps1) now enforce the
opt-out in process and child environments. Each worktree reuses one CLI home.
Run artifacts retain unique IDs. The Linux installer exports the opt-out before
probes, serializes VM setup per user and checks the pin under `avalonia/`.
Keep SDK roots workspace-local for sandbox isolation and to avoid concurrent
updates to a shared executable. A verified archive can be reused across
worktrees. No existing SDKs or worktrees were removed.

Both [Windows safety checks](../../../avalonia/README.md#toolchain-safety)
passed. Synthetic mutations of either scope caused rejection. The direct
wrapper returned 10.0.405. Four offline `msbuild -version -nologo` launches
used one installed SDK and two isolated simulated worktree roots, twice each.
Both fresh homes recorded first use without a tool-path marker. The check
compared exact unexpanded strings and registry types before and after each
SDK command, including on errors. No PATH or registry values were restored.

| Scope | Registry type | Before, characters / entries | After, characters / entries |
| --- | --- | --- | --- |
| User | REG_SZ | 1,857 / 41 | 1,857 / 41 |
| Machine | REG_EXPAND_SZ | 716 / 23 | 716 / 23 |

Counts exclude empty entries. SHA-256 of the raw UTF-16LE values matched the
pre-test baseline. Full PATH values and private session logs stay out of Git.
No fresh archive install, parallel stress test, desktop test or Linux install
was run. Git Bash could not start for `bash -n` in the sandbox (signal pipe,
Win32 error 5). Validate Linux setup in its intended VM. Other worktrees still
need the reviewed patch or an explicitly guarded process before use.
