# Eve Window Arranger Avalonia foundation

The no-argument Windows shell opens the private Clients screen with navigation
for Clients, Windows, and Settings. The earlier Phase 1 foundation shell uses
simulated presets and outcomes. See the [roadmap](../specs/AVALONIA-ROADMAP.md)
for the archived Windows release and update verification records.

## Build and run

On Windows, install `just` and provision the pinned SDK as described below.
From the repository root, use `just build` followed by `just run` for Release,
or `just build debug` followed by `just run debug` for Debug. Builds restore
locked dependencies. Runs launch the existing executable without compiling.

Each run opens Clients with fresh temporary settings. The process bypasses
single-instance handling, blocks sign-in registration, and keeps the settings
until you choose Exit from the tray. Closing to the tray keeps the command
running. This is the real Windows backend. Arrangement can affect live clients.

Use `just version` to inspect the current version. Choose `just patch` for a
fix, `just minor` for a feature, or `just major` for an incompatible change.
Review `git diff -- avalonia/Version.props`, rebuild, and confirm the version
in About. Bumps edit only that file. Commit and push separately.

### Manual build and SDK setup

Run these commands from the repository root in PowerShell. The wrappers select
the workspace SDK from `.tools/dotnet/` (`dotnet.exe` on Windows, `dotnet` on
Linux) and run it with `avalonia/` as its working directory. On a fresh Windows
workspace, provision the pinned Windows x64 SDK using Microsoft’s release
metadata and verify the published SHA-512 before extraction, or run
`.cursor/windows-setup.ps1` (Grok Build Windows attach:
`.cursor/environment.windows.json`; see `.cursor/README.md`). Grok Build Linux
VMs install the same SDK 10.0.405 plus PowerShell 7 through
`.cursor/environment.json`. See the [toolchain evidence](../specs/completed/avalonia-01-foundation/handoff.md#toolchain-and-coverage).

```powershell
./avalonia/tools/Dotnet.ps1 --version
./avalonia/tools/Dotnet.ps1 restore EveWindowArranger.sln --locked-mode
./avalonia/tools/Dotnet.ps1 build EveWindowArranger.sln --no-restore
./avalonia/tools/Dotnet.ps1 run --project src/EveWindowArranger.Desktop --no-build
```

The desktop verification wrappers use the foundation sample and pass an explicit
per-run data root for the state evidence.

## License

Copyright © 2026–2027 Jed-Tech. The project-owned source code and original app
artwork are available under the [Mozilla Public License 2.0](../LICENSE)
(`MPL-2.0`), without warranty. Preserve the notices. Commercial redistribution
is allowed. When distributing binaries, make the covered source files,
including modifications, available under MPL 2.0 and explain how to get them.
Separate additions may use other terms. See [third-party notices](THIRD-PARTY-NOTICES.txt).

Each published [GitHub release](https://github.com/Jed-Tech/anchor-up/releases)
provides the matching source archive and SHA-256 checksums alongside Setup.
Follow SOURCE-ARCHIVE.md in the archive. Initial builds download pinned
dependencies. The installed application is self-contained.

## Windows beta rehearsal

Use `just release dry-run` from the repository root for a local rehearsal.
It builds Setup from the working tree and archives committed project sources.
Dirty results cannot demonstrate a matching rebuild. The review folder is
internal until licensing and final artifact checks pass.

See the [maintainer release guide](release-workflow.md). `just release` dispatches a Windows candidate
for a clean checkout matching pushed main. This requires an authenticated
GitHub CLI with Actions dispatch permission. It does not create a draft,
tag or public release.

On Windows x64, build the internal self-contained ZIP first. The installer
script verifies that ZIP, provisions the pinned local Velopack CLI if needed,
and creates unsigned Setup and a SHA-256 file without installing or publishing.

```powershell
$build = ./avalonia/tools/BuildWindowsPackage.ps1 -TimeoutSeconds 300 | ConvertFrom-Json
if ($build.Outcome -ne 'Passed') { throw $build.Reason }
$summary = Join-Path (Split-Path $build.Manifest) 'summary.json'
./avalonia/tools/BuildWindowsInstaller.ps1 -Summary $summary
```

### Installing and updating the Windows beta

1. Download `AnchorUp-EVE-win-Setup.exe` and its checksum
   from the [official 0.9.0 prerelease](https://github.com/Jed-Tech/anchor-up/releases/tag/v0.9.0).
   Compare `Get-FileHash -Algorithm SHA256 .\AnchorUp-EVE-win-Setup.exe`
   with the published SHA-256. Stop if they differ or the source is unclear.
   The beta is unsigned. Windows may warn about an unknown publisher or
   SmartScreen reputation. Keep Windows security protections enabled.
2. **Before an upgrade, save edits, finish arrangements and choose Exit
   from the tray.** Closing the window only hides it. Setup can force-close
   the app and discard unsaved edits. Check the hidden icons menu if needed.
3. Run Setup as your own user. Expect Anchor Up to open on Clients. Use
   the Start menu to launch it again. Sign-in launch is optional in Settings.
4. In **About**, choose **Check for updates** beside the version. Anchor Up
   reads one small file from GitHub Pages. All Windows users share one
   channel, including releases marked as prereleases. In **Settings → Tray
   & startup**, **Check for Updates on startup** is off by default.
   A dot beside About indicates a newer version. Choose **View release**
   to open GitHub and download Setup yourself. The check never downloads
   packages, installs updates or restarts the app.

An up-to-date result means the feed lists no newer version. A failed check
means the version could not be verified. Checks time out after 15 seconds.
Retry later or visit the official releases page. The first feed may take
time to appear after publication.

**About → License** opens the installed MPL 2.0 text. Third-party notices are
in `%LOCALAPPDATA%\AnchorUp-EVE\current\THIRD-PARTY-NOTICES.txt`.

Settings are stored separately in `%LOCALAPPDATA%\AnchorUp-EVE-Data\settings.json`.
The first launch starts fresh if that directory has no settings.
Keep `%LOCALAPPDATA%\AnchorUp-EVE\` reserved for application installation.
Setup may replace everything in that installation directory. There is no
migration from development builds. Uninstall through Windows Settings → Apps.
Uninstall removes the sign-in entry but keeps your settings and saved layouts.
If **Start Anchor Up with Windows** was enabled, the first launch after
reinstall enables it again. Turn it off in Settings before uninstalling if
you want it to stay off. For setup issues, check
`%LOCALAPPDATA%\velopack\velopack.log` and `velopack_AnchorUp-EVE.log`.

If Setup reports access denied, confirm that Anchor Up has exited from the
tray, then retry the same verified installer. Preserve the data directory.
When detailed logging is enabled, the app log is
`%LOCALAPPDATA%\AnchorUp-EVE-Data\logs\anchor-up.log`. Review logs for
private information before sharing them.

The 0.9.0 installer was exercised on Windows Server 2022. Earlier Windows 11
VM testing covered general behavior. Physical Windows 11, mixed-DPI, GPU
and consumer browser warning behavior remain unverified for this build.

## Toolchain safety

Use the wrappers above for every SDK command. They set
`DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false` in the process before calling the SDK
and reuse `.tools/avalonia/cli-home` within each worktree. Leave the opt-out
enabled for child processes. Never add the SDK or a tools directory to
persistent PATH. Restart stale agent hosts after a User environment change.

On Windows, first reuse the verified local SDK when `Dotnet.ps1 --version`
matches `global.json`. For a missing SDK, assign one installer per worktree.
Verify the archive, extract to a fresh staging directory, then rename it to
`.tools/dotnet` only if that destination is absent. Stop on a version conflict.
Parallel agents may reuse a verified archive and read the finished installation.
Use separate build output and test data for concurrent runs. Linux VM setup
uses `flock` from util-linux to serialize installs for the VM user.

Run these checks in Windows PowerShell from the repository root after tooling changes.

```powershell
./avalonia/tools/TestToolchainSafety.ps1
./avalonia/tools/TestToolchainSafety.ps1 -UseInstalledSdk
```

The default checks launch settings and synthetic PATH changes without running
the SDK. The optional offline check requires an existing User opt-out and pinned
SDK. It checks first use twice in each of two simulated worktrees. Both checks
stop on persistent PATH drift. Never restore a saved PATH automatically.
See the [incident report](../specs/active/windows-toolchain-safety/report.md).

Tests must leave no persistent Windows changes. Capture, restore and verify the
original display configuration for display tests, including on failure. Follow
[host safety rules](../AGENTS.md#safety-guardrails) for all system changes.

## Verification

```powershell
./avalonia/tools/Test.ps1 -Suite Contracts
./avalonia/tools/Test.ps1 -Suite Headless
./avalonia/tools/Test.ps1 -Suite Windows
./avalonia/tools/TestDesktopReservation.ps1
./avalonia/tools/CheckUi.ps1
./avalonia/tools/Preview.ps1
```

Contracts and Headless are the Linux cloud-agent suites. Windows,
NativeFixtures, NativeAdaptiveFixtures, CheckUi, CheckWorkflowUi, Preview,
desktop reservation, and fixture handshake stay Windows-only.

Each check writes a `summary.json` and, where applicable, `commands.log`, TRX, or
a PNG under `.tools/avalonia/<run-id>/`. Tests have separate data, binaries, and
MSBuild intermediates. The locked restores share NuGet's workspace package cache.
Run the desktop checks one at a time, including alongside the legacy UI scripts,
which do not participate in the Avalonia mutex.

See the [contract baseline](../specs/completed/avalonia-01-foundation/contracts.md)
and [Phase 1 handoff](../specs/completed/avalonia-01-foundation/handoff.md) for the
exact ownership table, scenario inventory, local evidence, and remaining
Windows 11, mixed-DPI, and macOS coverage.
