# Implementation Plan - avalonia-m3-windows-release

## Summary

[Anchor Up 0.9.0](https://github.com/Jed-Tech/anchor-up/releases/tag/v0.9.0) shipped from `f8daa22` as an unsigned Windows x64 prerelease with matching source, checksums and [notification-only update discovery](../avalonia-m3-1-update-infrastructure/plan.md). The publication and final candidate evidence below supersede earlier experiments.

## Approach

Adopt Velopack 1.2.161 for the unsigned 0.9.0 beta. Package the verified
self-contained x64 payload from `BuildWindowsPackage.ps1` and retain its ZIP
as an internal baseline. Offer one Setup EXE and notification-only checks.
Use the [live prototype results](../../../docs/learnings/velopack-prototype-learnings.md)
for observed behavior and the [original research](../../../docs/learnings/velopack.md)
for background. The prototype shipped no production code.

Keep `just` recipes thin and reuse the pinned PowerShell tools. A local
`just release` dispatches GitHub Actions for a specific pushed commit. Build
on a clean Windows runner and use the same download for local verification,
draft review, and publication.

### Outcome

Jeff approved publication after independent builds, VM checks, the installed restart walkthrough and live EVE testing. The tag points to the tested application commit. Release automation and the generated source introduction were reviewed separately. The only generated source entry changed for release was SOURCE-ARCHIVE.md. See [public verification](#public-release-verification) and [coverage limits](#risks--follow-ups).

## Execution Constraints

Use the pinned SDK with `DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false`. Serialize desktop
checks and isolate test settings. Require Jeff's explicit approval before touching
live EVE, creating a remote draft, tagging, or publishing.
Ask Jeff before running any desktop or focus checks. Background builds and
offline verification can proceed independently.
Use disposable Windows profiles on isolated VMs for lifecycle and Run-key tests. Jeff separately authorized the local install and walkthrough. Setup replaces the install tree. No legacy data
migration or cleanup is planned. Confirm destructive actions with Jeff.

## Local packaging evidence

- `./avalonia/tools/BuildWindowsPackage.ps1` builds a locked, deterministic Release
  payload into `.tools/avalonia/windows-x64-package-*/app/` with `SHA256SUMS.txt`
  using the opt-in `packages.win-x64.lock.json` profile and deterministic path mapping.
- The [dependency review](../../../avalonia/dependency-licenses.md) covers
  20 shipped NuGet packages including Velopack, plus the runtime pack. Seven original notice
  blocks were byte-verified before the SkiaSharp upgrade. Collected supplements
  now cover the Velopack native binaries (81 observed Rust crates plus 120
  potential build inputs, not an exact linker inventory), the WebView2 loader
  and ANGLE's Abseil/libc++/ASTC components. The Visual Studio static CRT
  redistribution basis remains unconfirmed. See the review's remaining-checks list.

## Tasks

### 1. Local build and launch

- [x] Use `%LOCALAPPDATA%\AnchorUp-EVE-Data\` immediately for all user data.
  Reserve `%LOCALAPPDATA%\AnchorUp-EVE\` for installation. Start fresh, keep
  schema-2 save and recovery, and confirm before any destructive cleanup.

- [x] Add a root `justfile`. Use `avalonia/tools/Dotnet.ps1` for locked restore
  and build with `--no-restore`. Build Release with `just build` and Debug with
  `just build debug`. Verify clean and incremental builds without launching.
- [x] Launch only the requested local Desktop output with `just run` (Release)
  or `just run debug` (Debug). Skip restore and compilation. Test with both
  outputs present and with each missing. Report the matching build command
  instead of falling back to another configuration.
- [x] Give each launch a unique temporary `--data-root`. Keep it alive
  through tray hide/restore and clean it up after process exit or launch failure.
  Verify two runs start fresh, normal settings stay untouched, and editing a
  source file does not trigger a rebuild with `just run`. Document the
  single-instance bypass.
  `TestLocalLaunch.ps1` passed 28 isolated probe checks. The explicit
  `--local` switch selects Clients because bare `--data-root` opens the
  foundation sample.
- **Partial.** The 28 probe checks do not establish temporary-directory cleanup after a real local tray hide/restore cycle. The installed restart used persistent settings.

### 2. Versioning and release decisions

- [x] Replace the hard-coded `0.1.0` values with the first public beta version
  `0.9.0` in `avalonia/Version.props`. Import it into
  the shared build and read the About version from assembly metadata. Package
  names use the same value. Release title and tag validation follow below.
- [x] Implement read-only `just version` and local-only `just patch`, `just minor`,
  and `just major`. From `1.2.3` independently verify `1.2.4`, `1.3.0`, and
  `2.0.0`. Reject malformed input without writing. Document how to select a
  bump, review the diff, rebuild, and check About. Verify no automatic Git
  operations or publication occur.
- [x] Verify `0.9.0` across the executable, About, package, and release title.
  Check the proposed tag `v0.9.0`. Set GitHub's `prerelease` flag for versions
  below `1.0.0` and verify the rule in the dry run.
  Offline TestReleaseInputs.ps1 verified 225 entries, tag, title, prerelease,
  license hashes and dependency locks. Wrong tag, bad checksum, incorrect
  manifest size and stale notices failed as expected. Later remote checks are recorded in the publication evidence.
- [x] Jeff chose an unsigned beta with checksums and Windows warning guidance.
  [SignPath terms](https://signpath.org/terms.html) require an existing release,
  reputation, MFA and manual approval. The Foundation is the publisher.
  [GitHub Actions](https://docs.signpath.io/trusted-build-systems/github)
  is supported. No guaranteed timeline or public quota was found. Revisit
  eligibility after release.
- [x] Original baseline (superseded direction). Add [GNU's unmodified GPLv3 text](https://www.gnu.org/licenses/gpl-3.0.txt)
  as the root `LICENSE` and verify it against the original. Declare
  `GPL-3.0-only` in project metadata and documentation. Preserve existing
  notices and document redistribution, dated changes, and source obligations.
  Show `Copyright © 2026 Jed-Tech`, attribution, license, warranty disclaimer,
  and access to notices in About.
- [x] Verify About and both notice links interactively in the packaged app.
  Server 2022 scenario A opened both installed files at 0.9.0.

#### Approved licensing change

- [x] Record Jeff's choice of MPL 2.0 for all project-owned code, including
  legacy AutoHotkey. Keep the prototype out of release artifacts. Jeff
  confirmed sole human authorship and public attribution to Jed-Tech.
- [x] Review project provenance. Jeff confirmed sole human authorship and
  color-only reference for the original icon. Cursor agent credits point to
  Cursor tooling. Preserve prior GPL grants and third-party terms.
- [x] Apply the official MPL 2.0 text, shared metadata, About, repository
  and source archive notices, release notes and license checks. Headless
  passed 105 tests with no failures or skips.
- [x] Verify installed notices and source instructions on the final
  candidate. On the `2cc76a1` VM run, About showed MPL-2.0 and both
  links opened the installed `LICENSE.txt` (official MPL-2.0) and
  third-party notices; the extracted rehearsal source archive rebuilt
  byte-identical artifacts. Public distribution still waits on the
  remaining release gates in Task 5.

### 3. Packaging and release preparation

- [x] Reconcile the actual payload against the lockfiles and runtime packs.
  Review each shipped dependency, native library, font and asset for MPL 2.0
  compatibility, including ANGLE's bundled licenses. Record versions, evidence,
  obligations and review outcome. Preserve full required texts and attributions
  in `THIRD-PARTY-NOTICES.txt`. Block unresolved or incompatible components.
  At `40e3c5c` the pinned-package inventory and notices are reconciled in
  the dependency review, including the SkiaSharp DLL hash pin.
  The final-distribution manifest recheck passed at `2cc76a1`
  (identical payload manifest on the VM, locally, and in Actions).
  The 888b6e2 inventory and manifest checks passed again. The static CRT
  clarification remains conditional under the approved review approach.
  This inventory check does not establish a separate legal conclusion.
- [x] Update the publish profile and packaging script for a portable
  self-contained Windows x64 ZIP. Recheck runtime licenses, include LICENSE
  and third-party notices, and compare `SHA256SUMS.txt` from two clean builds.
  The existing lockfiles passed locked restore unchanged. Clean builds
  `63fa03fb15d34c6bbdc70ab5df653c13` and `f04630e15a604671a18ea0b6b4955068`
  produced identical manifests and 47,357,507-byte ZIPs (110,090,549 extracted).
  All 225 archive entries matched their hashes. ZIP SHA-256
  `91697285A282E8C77CCDD9CD063E08096153B794F1877A410BD0A1E8CAF2B715`.
  This is local rehearsal evidence from the uncommitted workspace.
- [x] Measure the ZIP and compare single-file and folder distribution.
  Initial unsigned size rehearsal excluding PDBs, before final notices:
  self-contained ZIP 47,309,089 bytes (109,847,853 extracted), framework-dependent
  ZIP 11,612,699 bytes (29,430,117 extracted). The current 225-file ZIP
  has a 178,176-byte apphost, 219 DLLs, two JSON files, two notices and
  `createdump.exe`. The apphost needs its neighboring files.
  A fresh compressed single-file preview measured 49,196,656 bytes. With
  only the EXE in its folder and empty .NET lookup roots, the simulated
  workflow reached Ready and exited 0. Three native libraries extracted
  to an isolated cache (18,839,080 bytes). This host has .NET installed.
  A clean VM check, real shell, About links and startup remain unverified.
  The lone EXE lacks the external notice files. A three-file ZIP with that
  EXE, LICENSE.txt and THIRD-PARTY-NOTICES.txt measured 43,654,869 bytes.
  All three entries matched the publish output. This experiment used
  isolated lockfiles for the extra SDK tooling. The production packaging
  profile was unchanged by this experiment. Velopack was selected instead.
  Installer investigation: a local solid LZMA2 compression test (preset 6,
  32 MiB dictionary, sorted file contents) measured 33,939,123 bytes for
  the 225-file payload and 42,414,354 bytes for the single-file build plus
  notices. These exclude setup code and metadata. Both exceed 30 MB.

#### Velopack installation and notifications

- [x] Review [PR #28](https://github.com/Jed-Tech/anchor-up/pull/28) at
  `ac0a7d5`. Jeff accepted the 58,986,426-byte Setup above the 30 MB review
  threshold. The Server 2022 VM measured 167,463,532 bytes installed including
  a 51.46 MB full package cache. Setup embeds a full package even when a
  version-only delta is 142,179 bytes. Remeasure the release candidate.
- [x] Pin the Velopack library and repo-local `vpk` CLI to 1.2.161. Refresh
  and verify both lock profiles. Use SDK 10.0.405 via the pinned wrapper,
  local `--tool-path` and process-only `DOTNET_ROOT` and `DOTNET_ROOT_X64`
  for packing. Include the upstream MIT license in section 9 of the notices.
- [x] Review official Velopack binaries and retain collected Rust and
  Microsoft loader notices. See the dependency review for limits of the
  inventory and the unresolved static CRT question. No WebView2 runtime
  was included in the rehearsal.
- [x] Adopt the official SkiaSharp 4.159.0 packages with Avalonia 12.2.1.
  The Server 2022 experiment on e70ca5f passed 461 tests with two Windows
  skips and produced identical Setup bytes twice. The native recipe and
  binary checks support DNG and piex exclusion. No DNG decoder sample
  was available. Retain both upstream notice files and check the DLL hash.
  Local combined tests passed (213 Contracts, 105 Headless, zero failures or skips).
  The combined MPL candidate at `40e3c5c` also passed all 13 source-archive
  checks and an extracted-source rebuild with identical Setup, full-package
  and payload-ZIP hashes (see Validation Strategy). The `2cc76a1` VM run
  then rechecked the combined candidate: installed About shows MPL-2.0,
  the `libSkiaSharp.dll` pin matched at every stage, and an ASCII scan
  found no DNG/piex markers (see Validation Strategy).
- [x] Run `VelopackApp.Build().SetAutoApplyOnStartup(false).Run();` first in
  Main, wiring uninstall cleanup before Run. Handle lifecycle events before
  single-instance logic or Avalonia startup. Preserve the assembly name.
- **Partial.** Local and fixture launches and installer progress were observed. A separate first-window icon check on the final revision was not recorded.
- [x] Pack the verified ZIP contents into a clean output folder. Read
  `--packVersion` from `avalonia/Version.props`. Use `--packId AnchorUp-EVE`,
  `--packTitle "Anchor Up"`, `--packAuthors Jed-Tech`, channel `win`,
  `--mainExe EveWindowArranger.Desktop.exe`, `--runtime win-x64`,
  `--shortcuts StartMenuRoot` and `--icon assets/eve-window-arranger.ico`.
  The rehearsal used stock progress. Custom branding requires a separate
  `--splashImage`.
- [x] Implement the installed opt-in sign-in command using the quoted absolute path to
  `%LOCALAPPDATA%\AnchorUp-EVE\Anchor Up.exe` with `--startup`. Avoid
  `Environment.ProcessPath` under replaceable `current\`. Remove the app's
  HKCU Run value `AnchorUp-EVE` on opt-out and uninstall. Velopack leaves it
  behind by default. Keep local temporary launches registry-free. Command
  tests passed. Actual registration and removal require the step 4 VM checks.
- [x] Complete [M3.1 pre-release verification](../avalonia-m3-1-update-infrastructure/plan.md) through the final VM run. Task 6 passed. Task 5c records the limits of hosted testing.
  Its single Pages feed and public full package supersede the earlier API and
  internal-only distribution decisions below. Retain the ZIP internally.
- [x] Implement manual and opt-in startup checks in Settings (button
  placement superseded: see next item). Explain the
  GitHub request before enabling it. Use paginated public
  `GET /repos/Jed-Tech/anchor-up/releases`. Velopack's GithubSource reads
  only the first ten releases. Skip drafts and invalid tags, compare parsed
  versions, include prereleases for beta users and select the highest eligible
  newer version. Show **View release** for the official release page only.
  No modal interruptions, asset requests, download, apply or restart calls.
- [x] Move the **Check for updates** button from Settings to About, to
  the right of the version (placement decided 2026-12-21; behavior and
  mock-tested logic above are unchanged). Keep the opt-in startup
  preference in Settings. The status, release link and notification dot now
  follow the manual check into About.
- [x] Place **Check for Updates on startup** directly below **Start Anchor Up
  with Windows** in Tray & startup. Remove the separate Updates section.
  Keep GitHub disclosure in tooltips and accessibility help on both check
  controls. Headless passed 106/106, including no scrolling at 584 × 433.
- [x] Remove the third-party notices **button** from About (decided
  2026-12-21). Keep `THIRD-PARTY-NOTICES.txt` shipped in the payload
  and install directory (and in the source archive) with its
  release-input hash checks unchanged. Removed the warranty line and
  kept Copyright on its own row. Headless passed 106/106 on 2026-12-23,
  including 584 × 166 layout, update results and all three link targets.
- [x] Ensure About links resolve to the correct installed-app sources
  after the About edits above: License opens the `LICENSE.txt` beside
  the installed app (`AppContext.BaseDirectory`, i.e. Velopack
  `current\`), and Website opens
  `https://github.com/Jed-Tech/anchor-up#readme`. Verify from the
  installed layout, not a repo checkout, and keep Headless coverage for
  the License target. Both targets were verified on the VM at `703bb14`.
- [x] Confirm anonymous access to the repository README and Releases API
  (HTTP 200). The M3.1 client now uses Pages exclusively.
- [x] Verify the public release page and feed after first publication under M3.1 task 6.
- [x] Document the manual About check, optional startup check, single Windows
  channel, 15-second timeout, failure versus current status and user-initiated
  release link in user-facing documentation. No package downloads or restarts.
- [x] Verify the single-entry feed replaces the old pagination and prerelease
  selection tests. The 5ba02ad VM passed all 17 discovery scenarios.
- [x] Verify startup and arrangements remain responsive during a slow check.
  The 5ba02ad VM reported responsive navigation, tray and arrangement during
  delayed discovery. Final-commit smoke verification remains in step 4.

#### Release automation

- [x] Implement `just release` using GitHub CLI to dispatch GitHub Actions.
  Check that the intended commit and version are pushed, pass the expected
  SHA and version, and report the workflow run link. Support a local dry run
  without remote writes. Never bump, commit, push, tag, or publish on dispatch.
- [x] Verify dispatch and run URL on pushed main. Run
  [50734482288](https://github.com/Jed-Tech/anchor-up/actions/runs/50734482288)
  on `2cc76a1` succeeded with read-only permissions and review
  artifacts only; a same-commit local build reproduced its Setup and
  full package byte for byte (see Validation Strategy).
- [x] Verify the beta app and Setup are unsigned. Retain the payload manifest
  and hash the actual `AnchorUp-EVE-win-Setup.exe`. Keep portable ZIPs,
  full packages, optional deltas and feed files internal. Revisit signing
  and authenticated updater distribution after the beta.
- [x] On a clean Windows runner, verify the checkout SHA and version before
  packaging. Retain the download, SHA-256 checksum, and proposed release notes
  as workflow artifacts. Reject missing files, mismatched versions or hashes,
  conflicting tags, and existing releases. Rehearse failures locally.
  Run 50734482288 verified the checkout SHA/version in runner mode and
  uploaded the review artifact; failure cases were rehearsed locally
  with mock GitHub CLI responses (see Validation Strategy).
- [x] From the same commit, assemble a versioned source archive
  with preferred source, assets, build and installation scripts, lockfiles,
  instructions for initial online restore of pinned dependencies and a
  clean rebuild. Mirror dependency sources only where separately required.
  Include the unmodified MPL 2.0 text and applicable notices in Setup's payload and the source archive.
- [x] In the dry run and Actions, validate license text, notices, reviewed
  dependency inventory, matching commit and version, and checksums for Setup
  and source. Exercise missing or stale inputs and fail before draft creation.

### 4. Verify the release candidate

Use the [disposable VM checklist](installer-vm-checklist.md) for the installer
rehearsal. Repeat affected checks on the verified Actions candidate.

- [x] Accept prior Grok Build Windows 11 VM coverage for general functionality.
  Jeff confirmed the platform. The [M2 record](../../completed/avalonia-m2-workflows-and-settings/plan.md)
  reports all nine review items and smoke passing at `f19c331`.
- [x] Distinguish those results from M3 package checks and physical Windows 10
  results in the release notes. Record the VM build if available. Leave Windows
  11 hardware, GPU and physical mixed-DPI gaps explicit without blocking release.
  Progress: the `2cc76a1` VM run recorded Windows Server 2022 build
  20348.6019, standard user; carry that build and the consumer-Windows
  and hardware gaps into the release notes.
- [x] Extract the rehearsal source archive into a clean workspace, rebuild with documented
  prerequisites, and compare the rebuilt unsigned payload against the retained
  pre-signing manifest. Compare exact ZIP, full package and Setup SHA-256
  across two clean builds with the production flags.
- [x] Repeat with the final source archive and compare internal
  `assets.win.json` by membership because array order varied. The prototype's
  repeatability pair used a renamed assembly and omitted the runtime flag.
  Verify installed About links and the notices file under `current\`.
  Done at `2cc76a1`: the VM extracted-source rebuild matched the first
  pack byte for byte (payload ZIP under PowerShell 7; contents identical
  in every case, manifest SHA-256 `486B4D84…228C4DD8E`), Actions run
  50734482288 reproduced the same Setup/full package from a clean
  runner, and installed About/notices under `current\` were verified.
- [x] Download the candidate from the selected Actions run and verify its
  checksum before compiled-package checks. Run
  [50734482288](https://github.com/Jed-Tech/anchor-up/actions/runs/50734482288):
  downloaded Setup/source hashes matched `candidate.json`; the VM
  lifecycle then ran against the same commit.
- [x] On a clean standard-user VM without system .NET, verify x64 Setup
  needs no UAC or runtime download. Check interactive progress and visible
  Clients launch, silent install without launch, Start menu only, correct
  shortcut under `current\`, Windows Apps entry/version and no default Run
  value. Record Setup bytes, installed total, `current\` and `packages\`
  before upgrade. Check the old cached full package is retired.
- [x] Record installed, current and cache bytes after upgrade.
- [x] Exercise 0.9.0 → 0.9.1 with disposable data and a local test version.
  Test closed, tray-hidden and unsaved editor states, Update/Downgrade
  prompts and cancellation. Verify saved layouts, visible interactive
  relaunch, quiet stub sign-in and interrupted Setup retry.
- [x] Verify interactive and silent uninstall, removal of the installation,
  shortcut, Apps entry and Run value, and restoration of the saved layout
  and retained sign-in preference on launch after reinstall.
- [x] Verify schema-2 backup recovery and shortcut repair at `703bb14`.
  Only silent same-version Setup restored a deleted Start menu shortcut.
- **Deferred.** Visual tray overflow cleanup and persistence of a known log entry through uninstall were not independently verified.
- **Skipped.** Server 2022 did not provide a consumer browser Mark of the Web test. SmartScreen, unknown publisher and Defender warning behavior on consumer Windows remain unverified.
- [x] Run all five suites and exercise all six compiled invocation paths at
  `703bb14`. See the results and limits under Validation Strategy.
- [x] Repeat Contracts, Headless, archive and publication tests on 888b6e2.
- [x] Record Windows and both native suites on 888b6e2 and all six compiled invocation paths.
- **Partial.** The final candidate verified installation, tray operation, restart and all six invocation paths. Earlier builds covered backup recovery, sign-in and single-instance restore. No complete final-build rerun was recorded for resets, hotkey conflict, normal dirty exit or log privacy. A forced upgrade over a draft does not test normal dirty exit.
- [x] **Baseline memory and idle CPU on the deployed Release build.** Use isolated
  settings and no live clients. Record build, OS, hardware, displays/DPI and
  logging state. For each state, settle for 30 seconds and sample once per
  second for 60 seconds. Measure Clients visible, hidden to tray, then both
  states again after 20 hide/restore cycles. Repeat with an editor draft open
  to measure the incremental cost of preserving it. Report median and peak
  working set, private working set and private bytes separately, plus mean
  process CPU as a percentage of total machine capacity. Investigate sustained
  growth across repeated runs before changing tray behavior. The roughly 68 MB
  development reading in Task Manager is context only.
- [x] Write release/setup/troubleshooting documentation matching the final build and
  verified hardware/OS matrix. Explain official download, SHA-256, unsigned
  warnings, retained settings, reinstall and logs under `%LOCALAPPDATA%\velopack\`.
  In the **View release** tooltip and release notes warn users to save edits, finish arrangements
  and choose **Exit** from the tray before Setup. Closing the window hides it.
  Update or Downgrade can force-close the app without its unsaved-edits prompt.
- [x] **Verify saved layouts survive restarting the deployed application with Jeff.**
  Save a distinctive preset, size, client count and monitor order. Choose Exit
  from the tray and confirm the process ends. Relaunch the deployed executable
  with the same settings and displays. Confirm the saved layout and order return
  without arranging clients. Closing to the tray does not exercise this check.
- [x] **Real-time Windows verification with Jeff:** Jeff tested the installed
  Windows candidate himself with live EVE clients. All five checks passed.
  Wait for Jeff's explicit go-ahead before publishing any release.

### 5. GitHub release

- [x] Document candidate review, tray Exit, Pages publication and recovery in `avalonia/release-workflow.md`.
- [x] Complete the maintainer guide and rehearse local staging using the downloaded candidate.
  Cover prerequisites and permissions, Release and Debug commands, version
  selection and bumps, diff review, commit and push, dry run, `just release`,
  Actions artifacts, size review, MPL 2.0 obligations, compatibility review,
  source archive verification, checksums, Windows verification, release
  notes, draft review, tagging, publication approvals, and failed upload recovery.
  Rehearse the guide against the verified package and correct any gaps.
- [x] Implement and validate draft staging and mocked GitHub operations, including the original candidate record and feed. Live validation remains below.
- [x] Rebuild 0.9.0 in 2027 and verify the staged source reproduces Setup and the full package locally.
- [x] Match the new candidate to an independent Actions run and record its ID in the pin.
- [x] Confirm the replacement Windows VM results and clear the rebuild hold for f8daa22.
- [x] Configure the protected windows-draft environment before dispatch. Restrict it to main with Jed-Tech as the required reviewer. Owner self-review is enabled.
- [x] After approval, have GitHub Actions create the draft for the verified
  commit using the tested artifacts without rebuilding. Attach Setup and
  the matching source archive plus the reviewed full update package with SHA-256 checksums. Identify `MPL-2.0`
  in the notes and give equally prominent download instructions for both at
  no additional charge. Download the draft assets
  and compare hashes with the tested files. Verify the draft targets the tested
  commit and has `prerelease: true` for `v0.9.0`. Leave publication and tag
  creation for explicit approval.

## Validation Strategy

### Public release verification

GitHub published release 507181647 at 2027-01-02 03:12:46 UTC. The v0.9.0 tag resolves to `f8daa22c9ba68dd70b2da0c4b436a2b0c0ae347a`. The signed-out release page returned HTTP 200 and all eight anonymous downloads matched the staged SHA-256 digests. Setup is 59,678,983 bytes with SHA-256 `060DB6ABABD6D5FC93E0BE764FBC0845ADEF5247218740A8184628AB0F68D694`.

### 0.9.0 draft review

[Run 53240006073](https://github.com/Jed-Tech/anchor-up/actions/runs/53240006073) created [draft 507181647](https://github.com/Jed-Tech/anchor-up/releases/tag/untagged-7e6e0015f41b240c3b16) targeting `f8daa22c9ba68dd70b2da0c4b436a2b0c0ae347a`. All eight downloaded assets matched. A second check compared GitHub sizes and SHA-256 digests to local staging and confirmed the exact notes, draft and prerelease flags, and no tag. No publication or Pages deployment occurred.

### 2027-01-01 replacement candidate f8daa22

The [final Server 2022 VM report](https://cursor.com/agents/bc-be7b8a02-1959-5812-8592-1044a32cf9a3) confirmed the Actions Setup, feed, package URL and SkiaSharp pin. Windows passed 141 with two expected skips. Both native suites passed 1/1 without retries. All six compiled invocation paths completed. Together with Contracts and Headless, the five suites passed 456 with zero failures and two skips.

F/G/H passed, including cancellation, interactive and silent upgrades, the unsaved-draft scenario and confirmed downgrade. Forced closure still briefly denied the directory rename. Velopack recovered every time after one second. Save edits and choose **Exit** from the tray before Setup. D (sign-in), I (uninstall) and J (interruption recovery) retain earlier evidence only. K (consumer browser warnings) was skipped on Server 2022. VM cleanup was verified.

[Run 53230262938](https://github.com/Jed-Tech/anchor-up/actions/runs/53230262938) built the exact main commit. Artifact 18437738628 matched all 11 local review files. Verified the unsigned Setup hash before installing on Jeff's PC. Setup exited 0 and opened a responsive Anchor Up window. The installed executable reported the full candidate revision, the cached full package matched its SHA-256, and the Start menu shortcut and uninstall entry were present. Legacy settings and logs were preserved outside the install directory without import.

Jeff reported successful local testing and confirmed the updated copyright.
Jeff exited the installed app from the tray. The process ended and a fresh
launch preserved both monitor records in order (HalvesUpDown, Corners,
each 1040 × 739 with count 4). Jeff confirmed both layouts and monitor
order in the Windows tab. No clients were arranged during the restart check.

Jeff then tested the installed candidate with live EVE clients. He confirmed
that Arrange all placed and sized windows in the saved monitor order, Arrange
new left existing clients undisturbed, both hotkeys worked, the configured
tray left-click action worked and manual adjustments behaved as expected.

Local branch `m3/rc-2027` keeps 0.9.0. The app credits 2026–2027 and Setup credits 2027. Contracts 213 and Headless 100 passed with no skips or failures. Source checks 13/13. The staged release ZIP (`8F12CD2E620F3D5450F6825C0F65FBEEE07ABA4B2BD729A7C7B47E06594C3161`) reproduced the payload ZIP, package, 321-byte feed and 59,678,983-byte Setup (`060DB6ABABD6D5FC93E0BE764FBC0845ADEF5247218740A8184628AB0F68D694`). Earlier Actions and VM evidence applies to 888b6e2 only.

### 2027-01-01 draft rehearsal

The candidate ZIP labels itself rehearsal-only. Staging replaces the generated
introduction in SOURCE-ARCHIVE.md, checks the other 173 entries byte for byte
and preserves all reviewed binaries and metadata. Public source SHA-256
`E84C00536D15BDB278E85B1E12774D4D9D2C21EB71C0AF5EF15FE10F26E6F45B`.
The staged archive rebuilt the exact ZIP payload, full package and feed.
Setup retained its size but differed only at byte offset 7496898 (2026 to
2027 in the copyright resource). [Velopack's fallback](https://github.com/velopack/velopack/blob/92d6a1c91716729d449034df5c50307dcce39493/src/lib-csharp/NuGet/PackageManifest.cs)
uses the current year. No binary was patched. The replacement 2027 candidate met the exact-match requirement.
Actionlint passed. Seven offline draft tests and five Pages tests passed.
No GitHub writes were exercised.

### 2026-12-31 clean candidate at 888b6e2

- Commit `888b6e26f552df42773d5e7f14775717c3d37d04`. Contracts 213 and
  Headless 100 passed with zero failures or skips. Archive checks 13/13,
  offline publication tests 5/5. Earlier negative input checks are recorded below.
- [Actions run 53015879386](https://github.com/Jed-Tech/anchor-up/actions/runs/53015879386)
  produced artifact 18351237379. All 11 files matched local review bytes.
  Setup, source and package checksums passed. Extracted source rebuilt the
  same Setup, full package, payload ZIP, feed and 226-entry payload manifest.
- Unsigned Setup 59,678,969 bytes, SHA-256
  `ED0CDB94AA53124872A1FCA1D5FBF438BEA0E7C92A5014A38F18F39881CFD304`.
  Full package 52,149,497 bytes, source 527,381 bytes, feed 321 bytes.
  These are rehearsal artifacts. Replace rehearsal-only release notes before publishing.

### 2027-01-01 final Windows Server 2022 VM at 888b6e2

- Setup and feed matched the candidate above. The SkiaSharp pin matched.
  Windows passed 141 with two expected skips. NativeFixtures passed after
  focus-check retries and NativeAdaptiveFixtures passed. Combined with
  Contracts and Headless, the five suites passed 456 with two skips.
- All six invocation paths completed with zero EVE clients. This proves
  dispatch only. The later f8daa22 walkthrough covers restart persistence.
- F/G and downgrade checks passed. Cancel preserved the installed version
  in both directions. Interactive and silent upgrades after tray Exit kept
  settings and only the 0.9.1 package. A forced upgrade discarded the
  unsaved draft, retained the saved layout and left one process. Confirmed
  downgrade restored 0.9.0 with data intact.
- Forced closure of a visible or hidden app briefly denied directory rename.
  Velopack retried after one second and completed every time on this build.
  No contention occurred after tray Exit. Keep **Exit before Setup** mandatory.
  K was skipped on Server 2022. Consumer download warnings and physical
  Windows 11 coverage remain nonblocking gaps. VM cleanup was verified.

### 2026-12-23 About candidate at 703bb14

Local rehearsal and [Server 2022 VM](https://cursor.com/agents/bc-bdde546c-752a-536a-8969-4036b7283fb5)
used `703bb14d69ac0cd2d4475f016dad9e690b49d769`. Both produced the same
59,679,417-byte unsigned Setup, SHA-256
`FA5000871667F8C69299D5014C9574692D502DF30A28F9FBFFCE7F55537201A5`.
SkiaSharp matched the reviewed pin. All 13 local archive checks passed.

| Suite | Passed | Failed | Skipped |
|---|---:|---:|---:|
| Contracts (local) | 213 | 0 | 0 |
| Headless (local) | 106 | 0 | 0 |
| Windows (VM) | 141 | 0 | 2 |
| NativeFixtures (VM) | 1 | 0 | 0 |
| NativeAdaptiveFixtures (VM) | 1 | 0 | 0 |

The Windows skips were opt-in fixture placement and active desktop recording.
Lifecycle A–D, F and H–J passed. E and G passed with limits. K lacked a
browser download with Mark of the Web. The VM restored its display and
removed the test installation and data.

- Installed About fit 584 × 166 at 96 DPI in default, checking and failure
  states. License opened the installed MPL text. Notices shipped without a
  button. Website opened the correct README URL but returned 404. The live
  release query failed or was rate-limited. The available state has mock
  coverage only. Startup opt-in defaulted off and survived reinstall.
- Navigation took 888 ms during a check and 11 ms during Arrange All.
  All six button, tray and shortcut routes logged completed batches with
  zero eligible clients. Release correctly ignored the two AHK fixtures.
  Placement evidence comes from the native suites, not live EVE.
- Running upgrade replaced the process and preserved settings. The dirty
  draft badge was not observed. Malformed settings recovered from backup.
  Logs survived interrupted Setup retry. Uninstall log retention and visual
  tray overflow cleanup remain unverified.

### Disposable VM rehearsal at 73ca425

Grok Build reported Windows Server 2022 Datacenter 21H2 x64 build 20348.6019,
standard user, Medium integrity, no global .NET. Tests used uninstall and
restored fixture data between cases because snapshots were unavailable.
SDK 10.0.405, self-contained runtime 10.0.16, Velopack 1.2.161. No consumer
Windows installer coverage follows from this run. The agent reported a
clean checkout and removal of test installations, data, logs and registry entries.

The Windows 10 checkout, Server checkout and Server source rebuild produced
the same 58,940,863-byte unsigned Setup. The local review record confirms
the VM hashes for the following outputs.

| Artifact | SHA-256 |
|---|---|
| Setup | `3F71674C29B678F510AD424FA12005327DBF964F3A440D86B88F209DD1A8ABC9` |
| Full package | `655794FC498AEDAFD0085994682F99893B47DE550B66A8F3E06192C13B37C90D` |
| Payload ZIP | `B2A2E80EE5C766C3484B615940DB2BACB08D0F639484BB9A5B7AEEBBA78F0A12` |
| Payload manifest | `7837308B41F5B0C7D394B88E01DA265DD0171FA370F6391523B2E3EF5084C11B` |

At the same SHA, Git archive with core.autocrlf=true produced 461,748
bytes locally. False produced the VM's 459,880 bytes. Pin conversion off
and core.eol=lf for the archive command. Both modes then matched SHA-256
`CEF557F876D5BB1177BBCC5820AA182671668021C9FF0854640565AF85D668D9`
in the 13-check regression suite. Recheck on the next committed revision.

| Case | Evidence and remaining work |
|---|---|
| A–D | Passed interactive and silent install, Start menu only, Apps entry, schema 2 and backup retention, opt-in stable stub, quiet startup and single-window restore. Initial installed tree 167,391,068 bytes, current 110,271,901, cache 51,411,391. |
| E | Failure handling and opt-in persistence passed. GitHub check failed in 529 ms, navigation took 21 ms. Successful live notification, slow response during arrangement and network trace remain unverified. |
| F, H, J | Update cancellation, interactive and silent upgrade, old cache retirement, downgrade cancellation and completion, saved layout and interrupted Setup retry passed. 0.9.1 was a local fixture only. |
| G | Passed on follow-up. A bounded UI Automation lookup confirmed the unsaved badge before Update. Setup killed 0.9.0 and launched one visible 0.9.1 process. The horizontal tile draft was lost. The saved Corners layout (1014×718, count 4) survived. Keep the save and tray Exit warning. |
| I | Passed on follow-up. Confirming OK in Anchor Up Uninstall returned exit 0. The installation, Start menu shortcut, Apps entry and Run value were removed. Settings retained Corners and the enabled sign-in preference. First launch after silent 0.9.1 reinstall restored the layout and the quoted stable launcher command with --startup. |
| K | Blocked. Local unsigned Setup lacked Zone.Identifier. Defender enabled. SmartScreen remains open for a genuine consumer Windows download. |

The 0.9.1 fixture occupied 167,391,076 bytes after upgrade. The launcher
used 483,840 bytes, Update.exe 5,223,936, current 110,271,901 and packages
51,411,399. Only the 0.9.1 full package and an empty lock remained in cache.
The follow-up used the same detached revision and Server 2022 standard-user
environment. Grok Build reported complete cleanup and a clean Git checkout.

### 2026-12-20 Velopack rehearsal on Windows 10 19045

- Local edits on `ac0a7d5`, SDK 10.0.405, Velopack 1.2.161. Two isolated
  publishes and packs produced identical ZIPs, full packages and unsigned
  58,940,869-byte Setup files. Setup SHA-256
  `BF267E884909E0928D45CAB505F4835473131330A2909D699A9611F1B1581CD1`.
  Installer runs `41d32800a6fd44bc884a8141f2ddaced` and
  `743b230b700d4d379de50182f6ac02b9`. Verified 226 baseline entries.
  Velopack omitted createdump.exe and added sq.version, Squirrel.exe and
  Anchor Up_ExecutionStub.exe. All 225 retained files matched.
- `just release dry-run` produced the same Setup. Both checksum files verified.
  Runner and dispatch rejected dirty inputs. Mock GitHub CLI checks rejected
  stale main, conflicting tags, existing releases, wrong SHA and wrong version.
  The valid simulation passed the expected commit and version. All 13 source
  archive checks passed. The source archive is HEAD-only
  and excludes these edits. No remote workflow, installation, live clients
  or publication tested. Repeat with clean committed sources.
- Contracts 213/0/0 and Headless 105/0/0 (passed/failed/skipped) after the
  notification changes. Windows 141/0/2 on the bootstrap build, including
  Identify passing. The skips cover the separately run fixtures and optional
  monitor evidence. NativeFixtures 1/0/0. NativeAdaptiveFixtures initially
  blocked on Windows final activation, then 1/0/0 on the authorized retry
  with no cleanup errors. Give numbered foreground instructions before
  requesting the operator click in future fixture runs.
- Release performance run `baseline-3c5b495d04454125a6d3b1a6375edc6a`
  ended after 78/480 samples with no captured exception. The reader rejected
  the partial data. Record state transitions and exceptions in progress.log
  and require a fresh uninterrupted desktop reservation.

### Idle Release measurements on 2026-12-20

The dedicated test agent completed `baseline-ac80fd6272744b3cb9c499ad39ef737d`
in 740 seconds with 480 samples and confirmed process cleanup. The isolated
unpacked 0.9.0 payload used local edits on `ac0a7d5`, Desktop DLL SHA-256
`8624C38A7FF411016E08A93E56AF2679E25AA7646340B7C8F9CA4FC05C441435`.
Windows 10 19045, Ryzen 5 5600X, 12 logical processors, 15.9 GiB usable RAM,
two side-by-side 1920×1080 displays, window DPI 96, detailed logging off,
no EVE clients. Each state settled for 30 seconds before 60 one-second samples.
Memory values are median / peak MiB. CPU is the mean percentage of machine
capacity. Zero means the counter recorded no additional CPU time in that interval.

| Page | Cycles | State | Working set | Private working set | Private bytes | CPU % |
|---|---:|---|---:|---:|---:|---:|
| Clients | 0 | Visible | 144.20 / 145.48 | 49.89 / 51.17 | 110.08 / 111.26 | 0.0000 |
| Clients | 0 | Tray | 144.21 / 144.25 | 49.85 / 49.89 | 109.96 / 110.04 | 0.0000 |
| Clients | 20 | Visible | 152.73 / 152.77 | 57.53 / 57.56 | 114.63 / 114.88 | 0.0000 |
| Clients | 20 | Tray | 152.85 / 153.02 | 57.55 / 57.65 | 114.92 / 115.09 | 0.0000 |
| Draft | 0 | Visible | 165.68 / 165.68 | 63.76 / 63.76 | 138.52 / 138.53 | 0.0000 |
| Draft | 0 | Tray | 166.00 / 166.02 | 64.05 / 64.05 | 138.75 / 138.75 | 0.0000 |
| Draft | 20 | Visible | 162.75 / 162.78 | 60.43 / 60.46 | 127.72 / 127.77 | 0.0022 |
| Draft | 20 | Tray | 163.61 / 163.65 | 61.28 / 61.32 | 128.52 / 128.57 | 0.0022 |

Hiding Clients changed median private working set by less than 0.1 MiB
at either cycle count. After 20 cycles, the visible Clients median rose
7.64 MiB. Opening the draft next added 6.23 MiB, then its median fell
3.33 MiB over the next 20 cycles. These are sequential observations in
one process. Repeat before attributing changes to a leak or changing tray
behavior. Installed and live-client performance remain unmeasured.

### 2026-12-20 baseline work from 4b775ab plus local edits

- Contracts 212/0/0, Headless 93/0/0, Windows 140/1/2, NativeFixtures 0/0/1
  and NativeAdaptiveFixtures 1/0/0 (passed/failed/skipped). The off-screen
  Identify test twice lacked WS_EX_TOPMOST. NativeFixtures timed out waiting
  for operator approval. Retain the assertions and resume with Jeff.
- MeasureRelease.ps1 smoke exercised eight states including an unsaved draft.
  Neither interrupted full run counts. ReadReleaseMeasurement.ps1 rejects
  partial samples. Require a reserved desktop and explicit focus approval.
- TestSourceArchive.ps1 passed 13 checks. The local rehearsal archives HEAD
  only. Include assets and the fixture script, and review dependency source
  coverage before preparing a real release.
- **Windows 10 19045 reproducibility rehearsal (SDK 10.0.405).** PR #29
  (`faa654d`) passed the PathMap check and both clean builds produced the same
  47,305,698-byte ZIP. Restoring the previous PathMap also matched. Changing
  only line endings in FoundationWindow, MonitorCard and MonitorEditor AXAML
  reproduced the original Desktop DLL delta at 136–139 and 303144–303159,
  even with the expanded PathMap. All other 224 files matched.
  Closed [PR #29](https://github.com/Jed-Tech/anchor-up/pull/29) without merging.
  Keep the original PathMap and pin AXAML to LF in Git.
  Existing checkouts can retain mixed endings, so use
  a fresh checkout and verify `git ls-files --eol '*.axaml'` shows `w/lf`.
  With the LF rule in a temporary clone, the PR checkout and extracted rehearsal
  archive passed TestReleaseInputs for all 225 files and produced identical
  47,305,699-byte ZIPs (SHA-256
  `F3DDD32905EFD7074893ACEFA0D99F4F8200E1ACA06C90EC40A268229C77C3A0`).
  Local main (`b419656`, original PathMap) and its `git archive --worktree-attributes`
  extract also matched with the pending LF rule. Both passed all 225 entries
  with ZIP SHA-256 `3862F1E926E0634C54B3CF982146A2AF10122226EC548E001E09C2D29B6A8FB6`.
  Repeat the exact hash check on the final committed release inputs.

Headless run `headless-64f189bcda264444bd5bc6b45185a874` passed 93
with zero failures or skips, including About version and notices checks. GNU GPLv3
SHA-256 matches the official 35,149-byte text
(`3972dc9744f6499f0f9b2dbf76696f2ae7ad8af9b23dde66d6af86c9dfb36986`).

### 2026-12-20 combined MPL-2.0 + SkiaSharp candidate at 40e3c5c

Local branch `m3/licensing-decisions`: `733b117` (MPL 2.0) then
`40e3c5c` (official SkiaSharp 4.159.0 via central transitive pinning;
Avalonia stays 12.2.1; only the 18 expected SkiaSharp lock entries
changed). Not pushed, tagged or published. The disposable-VM Option A
experiment behind the upgrade ran on the GPL-era `e70ca5f` tree: all
five suites passed (461 passed, 2 skipped), runtime/UI cases A–L
passed, and two clean experimental builds were bit-identical. It did
not test the combined MPL candidate.

Local verification of `40e3c5c`: Contracts 213/0/0 and Headless 105/0/0,
source-archive checks 13/13, and `TestReleaseInputs.ps1` passed
(including the pinned `libSkiaSharp.dll` hash). Rebuilding from the
extracted rehearsal source archive reproduced every artifact below
byte for byte. Nothing was installed or published in this rehearsal.

| Artifact | Bytes | SHA-256 |
|---|---:|---|
| Setup (`AnchorUp-EVE-win-Setup.exe`) | 59,679,162 | `14DA9AFA99D62EB800533091BF1B75C8CE09DCE6B92F0F59D9ED870F686F5AA3` |
| Full Velopack package | 52,149,690 | `AAB664D5C947ECAF9CED719F8F9A63BCF510726505254AEB6DE96A39F3613202` |
| Payload ZIP (226 files, 112,849,411 extracted) | 49,718,396 | `7C17EA1C649FAAD52A36F84068542B0417530CC855AEE0760F7EDA9319AFD247` |
| Rehearsal source archive (170 files) | 547,247 | `227262EE97C6BD502531D8FD58CCC638F33169840B71048C76AC1D5A82A80CFD` |
| `libSkiaSharp.dll` (in payload) | 13,272,416 | `9F01058A37F223FD03CE5E25CDF7A7D986EA5421CC6F291DC27520E646138A44` |

Remaining evidence gaps for this candidate: installed-About and
lifecycle verification on a disposable VM, a functional DNG-rejection
test (no DNG sample that the 3.119.4 control decodes was available;
exclusion rests on the upstream build recipe plus binary and
seven-stage provenance scans), and the unconfirmed Visual Studio
static CRT redistribution basis. Upstream SkiaSharp 4.159.0 notices
still list DNG/piex material that the Windows binary excludes; both
upstream notice files are retained verbatim and the discrepancy is
documented in the dependency review.

### 2026-12-20 combined-candidate VM and Actions verification at 2cc76a1

`main` @ `2cc76a10ef7781ae69402ce90684eb0a8f5b3108` (merge of PR #31;
tree identical to `5290226`, code identical to `40e3c5c`). Two
independent report-only verifications ran at this commit:

- GitHub Actions run
  [50734482288](https://github.com/Jed-Tech/anchor-up/actions/runs/50734482288)
  (`workflow_dispatch`, windows-2022, read-only permissions): succeeded
  in 10m 05s, uploading the review artifact (Setup, source archive,
  payload manifest, release notes, `candidate.json`). A same-commit
  local package/installer build reproduced the runner Setup and full
  package byte for byte.
- Disposable VM (Windows Server 2022 Datacenter 21H2 x64 build
  20348.6019, standard user, Medium integrity, Defender on, no global
  .NET; SDK 10.0.405, runtime 10.0.16, PowerShell 7.7.1): rebuilt from
  the extracted source archive byte-identical to its first pack, then
  ran the [VM checklist](installer-vm-checklist.md) cases A–K.

| Artifact | Bytes | SHA-256 |
|---|---:|---|
| Setup (`AnchorUp-EVE-win-Setup.exe`) | 59,679,183 | `5D1F2D50FF16786E5F4F5EE98BBB5ABC21D22FE36D5B19AD1D1567587FE7E94E` |
| Full Velopack package | 52,149,711 | `9B8A82C8E6C298DB30EC9A00329BC102E58D09F4B0A5E6853BFE2A71ED4F2853` |
| Payload ZIP (PowerShell 7) | 49,718,416 | `F011DE35A449860C049CF8AC581FE0C2D38952ED15F926792AF77B5ABD1B00A9` |
| Payload ZIP (Windows PowerShell 5.1, incl. Actions) | 48,108,773 | `E326A9C85B10030B7078B1D5301E42884C668AC097387377EB8DE3EDA57F893E` |
| `libSkiaSharp.dll` (in payload) | 13,272,416 | `9F01058A37F223FD03CE5E25CDF7A7D986EA5421CC6F291DC27520E646138A44` |

- Payload contents are identical in every build: extracted payload
  112,849,411 bytes / 226 files, and payload manifest SHA-256
  `486B4D84148BDF7A986EF754D18C55E522D4598A992CC0805430883228C4DD8E`
  reproduced locally, on the VM, and in Actions. ZIP container bytes
  differ between PowerShell 7 and 5.1 `ZipArchive` implementations;
  the Velopack-produced Setup/full package are identical regardless.
- Against the `40e3c5c` baselines above, Setup/full package grew 21
  bytes and the PowerShell 7 payload ZIP 20 bytes, attributed by the
  VM report solely to the embedded 40-character `SourceRevisionId`
  (`2cc76a1…`) in `EveWindowArranger.Desktop.dll`. Extracted payload
  size matches exactly. Source archives hold the same 170 files; their
  hashes differ because `SOURCE-ARCHIVE.md` embeds the commit (VM
  PowerShell 7 archive 547,247 bytes, SHA-256 `3B8FFD9A…5914914A` as
  reported; Actions PowerShell 5.1 archive 520,497 bytes,
  `FA5B755A…EF95`).
- The `libSkiaSharp.dll` pin matched in the published payload,
  extracted payload ZIP, full nupkg, installed `current\`, and the
  running process module. ASCII scans found zero hits for Adobe DNG,
  `dng_sdk`, `DngOpcode`, `dng_host`, `piex`,
  `preview_image_extractor`, or `Adobe Systems Incorporated`. The
  functional DNG-rejection sample gap is unchanged.
- Installed About showed Version 0.9.0 and MPL-2.0; both links opened
  the installed files (`LICENSE.txt` is the official MPL-2.0 text,
  `FAB3DD6B…`, 16,726 bytes).

| Case | Result |
|---|---|
| A | Pass. Interactive install, exit 0, no UAC/runtime download, Clients visible, About/notices verified. |
| B | Pass. Start Menu only, one Apps entry, no default Run. Installed tree 170,635,890 B; `current` 112,778,403 B; `packages` 52,149,711 B. |
| C | Pass. Silent install did not launch; schema-2 settings, layout and `.bak` only under the data root; tray Exit/relaunch restored the saved layout. |
| D | Pass. Quoted stable `--startup` command, tray-only quiet start, single window on normal launch, disable/re-enable. |
| E | Pass with notes. Disclosure/warning present, opt-in persisted; manual check 771 ms with navigation responsive. Offline-firewall subcase skipped (standard-user `netsh` failed); no slow-request trace; `View release` not shown (no releases exist yet). |
| F | Pass. Cancel kept 0.9.0 usable; interactive and silent upgrade to 0.9.1 kept layout/settings and quiet start; old cache retired. |
| G | Pass. Setup force-closed the tray instance, discarded the unsaved tile draft, kept the saved layout, one visible successor process. |
| H | Pass. Downgrade warning, cancel, and confirmed downgrade to 0.9.0 with layout intact. |
| I | Pass with notes. Interactive/silent uninstall removed install, shortcut, Apps entry and Run value while retaining data; reinstall restored layout and sign-in preference. One delayed-completion race orphaned the ARP entry/shortcut and was repaired in the disposable profile. |
| J | Pass. Interrupted Setup rerun offered Repair and produced a working install with data unchanged. |
| K | Blocked. Local Setup has no `Zone.Identifier`; no consumer-Windows Mark-of-the-Web/SmartScreen evidence. |

VM cleanup removed the install, data root, shortcut, Run value, Apps
entry and Velopack leftovers, with HEAD clean at `2cc76a1`. Neither
verification committed, pushed, tagged, or published anything.

Record the commit, version, package hash, suite results, and Windows coverage
together. Verify the checksum of the actual download separately from the
per-file payload manifest. Repeat affected checks if the package changes.

## Risks / Follow-ups

- Preserve the limits recorded under Tasks 1, 3 and 4. Apply focused retests when launch, tray, recovery, hardware or installer behavior changes. No independent geometry, stacking or focus measurement accompanied the owner-run live walkthrough.
- Before Setup save edits and exit from the tray. A forced close can lose drafts and briefly lock the install directory. The final VM recovered on retry.
- Velopack 1.2.161 can stamp the current year in Setup. Repeat exact reproducibility checks across calendar-year changes. Revisit signing eligibility after this public prerelease.
- Keep the published candidate and review records distinct from subsequent workflow changes. Carry performance and test-scope improvements into [release workflow optimization](../../active/avalonia-release-workflow-optimization/avalonia-release-workflow-optimization_spec.md).
- Consumer-Windows Mark-of-the-Web/SmartScreen behavior remains
  untested (the VM Setup had no Zone.Identifier). Do not claim browser
  download trust behavior in release notes; the unsigned warning
  guidance stands.
- The `2cc76a1` VM run skipped the offline-firewall subcase (E) and
  collected no slow-request packet trace; update-check responsiveness
  during arrangements rests on the mock-response tests and navigation
  timings only.
- One uninstall race at `2cc76a1` left an orphan Apps entry/shortcut
  after a delayed completion click; it was repaired in the disposable
  profile. Watch for recurrence in future VM runs.
- Adobe DNG exclusion from the Windows Skia binary rests on the
  upstream build recipe (`skia_use_dng_sdk=false`, `skia_use_piex=false`)
  and binary/provenance scans. No functional DNG-rejection test was
  possible without a sample the old control build decodes.
- The precise Visual Studio static CRT redistribution basis for the
  Velopack native binaries is unconfirmed. Seek clarification only if
  required for future distribution. Do not reopen the wider
  provenance audit without a material concern.

## Sub-Agent Delegation Notes

- **Phase-Dev Lead owns:** release trade-off recommendations, packaging/checksum
  verification, final gap reconciliation, and real-time Windows/EVE verification.
- **Good tasks for Muse Ember 1.1 Max 300K workers:** compiling third-party license
  notices, running isolated non-EVE smoke scripts, and drafting troubleshooting docs.
