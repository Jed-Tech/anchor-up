# Implementation Plan - avalonia-m3-windows-release

## Summary

Make the app easy to run locally, establish its version, then package and verify
the exact Windows build that will be offered on GitHub.

## Approach

Keep the self-contained ZIP as a baseline. Work on paths, baseline checks,
license evidence, local release rehearsal and documentation independently.
Grok Build owns the [Velopack prototype](../../../docs/learnings/velopack.md).
After its results, review adoption with Jeff before production integration,
installer-specific automation, update UI or final distribution verification.

Keep `just` recipes thin and reuse the pinned PowerShell tools. A local
`just release` dispatches GitHub Actions for a specific pushed commit. Build
on a clean Windows runner and use the same download for local verification,
draft review, and publication.

## Execution Constraints

Use the pinned SDK with `DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false`. Serialize desktop
checks and isolate test settings. Require Jeff's explicit approval before touching
live EVE, creating a remote draft, tagging, or publishing.
Ask Jeff before running any desktop or focus checks. Background builds and
offline verification can proceed independently.

## Local packaging evidence

- `./avalonia/tools/BuildWindowsPackage.ps1` builds a locked, deterministic Release
  payload into `.tools/avalonia/windows-x64-package-*/app/` with `SHA256SUMS.txt`
  using the opt-in `packages.win-x64.lock.json` profile and deterministic path mapping.
- The [dependency review](../../../avalonia/dependency-licenses.md) covers
  19 shipped NuGet packages plus the runtime pack. Seven original notice
  blocks were byte-verified. Native component provenance remains open.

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
- [ ] Give each launch a unique temporary `--data-root`. Keep it alive
  through tray hide/restore and clean it up after process exit or launch failure.
  Verify two runs start fresh, normal settings stay untouched, and editing a
  source file does not trigger a rebuild with `just run`. Document the
  single-instance bypass.
  `TestLocalLaunch.ps1` passed 28 isolated probe checks. The explicit
  `--local` switch selects Clients because bare `--data-root` opens the
  foundation sample. Real tray lifetime verification remains pending.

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
  manifest size and stale notices failed as expected. Remote checks remain deferred.
- [x] Jeff chose an unsigned beta with checksums and Windows warning guidance.
  [SignPath terms](https://signpath.org/terms.html) require an existing release,
  reputation, MFA and manual approval. The Foundation is the publisher.
  [GitHub Actions](https://docs.signpath.io/trusted-build-systems/github)
  is supported. No guaranteed timeline or public quota was found. Revisit
  eligibility after release.
- [x] Add [GNU's unmodified GPLv3 text](https://www.gnu.org/licenses/gpl-3.0.txt)
  as the root `LICENSE` and verify it against the original. Declare
  `GPL-3.0-only` in project metadata and documentation. Preserve existing
  notices and document redistribution, dated changes, and source obligations.
  Show `Copyright © 2026 Jed-Tech`, attribution, license, warranty disclaimer,
  and access to notices in About.
- [ ] Verify About and both notice links interactively in the packaged app.

### 3. Packaging and release preparation

- [ ] Reconcile the actual payload against the lockfiles and runtime packs.
  Review each shipped dependency, native library, font and asset for GPLv3
  compatibility, including ANGLE's bundled licenses. Record versions, evidence,
  obligations and review outcome. Preserve full required texts and attributions
  in `THIRD-PARTY-NOTICES.txt`. Block unresolved or incompatible components.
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
  profile is unchanged pending review.
  Installer investigation: a local solid LZMA2 compression test (preset 6,
  32 MiB dictionary, sorted file contents) measured 33,939,123 bytes for
  the 225-file payload and 42,414,354 bytes for the single-file build plus
  notices. These exclude setup code and metadata. Both exceed 30 MB.
- [ ] After prototype review, decide on Velopack with notifications. Verify
  the stable launcher, shortcuts, sign-in opt-in, data retention and size.
  Test manual and optional startup checks, offline errors, beta-to-stable
  selection and release links. No automatic download, apply or restart.
- [ ] Implement `just release` using GitHub CLI to dispatch GitHub Actions.
  Check that the intended commit and version are pushed, pass the expected
  SHA and version, and report the workflow run link. Support a local dry run
  without remote writes. Never bump, commit, push, tag, or publish on dispatch.
- [ ] If signing is approved, retain the unsigned manifest, sign and timestamp
  the app, then verify the publisher and signature before creating the ZIP
  and final checksums. Block the draft if required signing fails.
- [ ] On a clean Windows runner, verify the checkout SHA and version before
  packaging. Retain the download, SHA-256 checksum, and proposed release notes
  as workflow artifacts. Reject missing files, mismatched versions or hashes,
  conflicting tags, and existing releases. Rehearse failures locally.
- [ ] From the same commit, assemble a versioned Corresponding Source archive
  with preferred source, assets, build and installation scripts, lockfiles,
  instructions and any required dependency sources. Include `LICENSE` and
  applicable notices in both archives. For a standalone executable, provide
  accessible embedded notices and ship the texts alongside it.
- [ ] In the dry run and Actions, validate license text, notices, reviewed
  dependency inventory, matching commit and version, and checksums for both
  archives. Exercise missing or stale inputs and fail before draft creation.

### 4. Verify the release candidate

- [x] Accept prior Grok Build Windows 11 VM coverage for general functionality.
  Jeff confirmed the platform. The [M2 record](../../completed/avalonia-m2-workflows-and-settings/plan.md)
  reports all nine review items and smoke passing at `f19c331`.
- [ ] Distinguish those results from M3 package checks and physical Windows 10
  results in the release notes. Record the VM build if available. Leave Windows
  11 hardware, GPU and physical mixed-DPI gaps explicit without blocking release.
- [ ] Extract the source archive into a clean workspace, rebuild with documented
  prerequisites, and compare the rebuilt unsigned payload against the retained
  pre-signing manifest.
  Verify About and bundled notices against the reviewed inventory.
- [ ] Download the candidate from the selected Actions run and verify its
  checksum before compiled-package checks. Record the run URL with the results.
- [ ] Run full automated suites (`Contracts`, `Headless`, `Windows`, `NativeFixtures`,
  `NativeAdaptiveFixtures`) plus compiled-package smoke tests (first run, backup
  recovery, resets, tray, startup, single instance, hotkey conflict, dirty exit,
  log privacy, and all 6 invocation paths).
- [ ] **Baseline memory and idle CPU on the deployed Release build.** Use isolated
  settings and no live clients. Record build, OS, hardware, displays/DPI and
  logging state. For each state, settle for 30 seconds and sample once per
  second for 60 seconds. Measure Clients visible, hidden to tray, then both
  states again after 20 hide/restore cycles. Repeat with an editor draft open
  to measure the incremental cost of preserving it. Report median and peak
  working set, private working set and private bytes separately, plus mean
  process CPU as a percentage of total machine capacity. Investigate sustained
  growth across repeated runs before changing tray behavior. The roughly 68 MB
  development reading in Task Manager is context only.
- [ ] Write release/setup/troubleshooting documentation matching the final build and
  verified hardware/OS matrix.
- [ ] **Verify saved layouts survive restarting the deployed application with Jeff.**
  Save a distinctive preset, size, client count and monitor order. Choose Exit
  from the tray and confirm the process ends. Relaunch the deployed executable
  with the same settings and displays. Confirm the saved layout and order return
  without arranging clients. Closing to the tray does not exercise this check.
- [ ] **Real-time Windows verification with Jeff:** Walk through the compiled package
  on Windows and, with Jeff's explicit authorization, run the final live EVE check.
  Wait for Jeff's explicit go-ahead before publishing any release.

### 5. GitHub release

- [ ] Near M3 closeout, write `avalonia/release-workflow.md` for maintainers.
  Cover prerequisites and permissions, Release and Debug commands, version
  selection and bumps, diff review, commit and push, dry run, `just release`,
  Actions artifacts, size review, GPLv3 obligations, compatibility review,
  source archive verification, checksums, Windows verification, release
  notes, draft review, tagging, publication approvals, and failed upload recovery.
  Rehearse the guide against the verified package and correct any gaps.
- [ ] After approval, have GitHub Actions create the draft for the verified
  commit using the tested artifacts without rebuilding. Attach binary and
  Corresponding Source archives with checksums together. Identify `GPL-3.0-only`
  in the notes and give equally prominent download instructions for both at
  no additional charge. Download the draft assets
  and compare hashes with the tested files. Verify the draft targets the tested
  commit and has `prerelease: true` for `v0.9.0`. Leave publication and tag
  creation for explicit approval.

## Validation Strategy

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
- **Open VM investigation requested by Jeff.** Different checkout roots
  exposed embedded local paths. With packaged debug symbols disabled, 224 of
  225 payload hashes matched. The desktop DLL still differs at offsets
  136–139 and 303144–303159. Keep the exact ZIP hash gate open pending the
  Grok Build investigation. No installer integration is involved.

Headless run `headless-64f189bcda264444bd5bc6b45185a874` passed 93
with zero failures or skips, including About version and notices checks. GNU GPLv3
SHA-256 matches the official 35,149-byte text
(`3972dc9744f6499f0f9b2dbf76696f2ae7ad8af9b23dde66d6af86c9dfb36986`).

Record the commit, version, package hash, suite results, and Windows coverage
together. Verify the checksum of the actual download separately from the
per-file payload manifest. Repeat affected checks if the package changes.

## Risks / Follow-ups

- `--data-root` bypasses single-instance enforcement. Define a separate isolated
  Windows check for second-launch restore in step 4.
- The self-contained ZIP exceeds the 30 MB threshold. Review the format with
  Jeff and repeat the size check after packaging or signing changes.

## Sub-Agent Delegation Notes

- **Phase-Dev Lead owns:** release trade-off recommendations, packaging/checksum
  verification, final gap reconciliation, and real-time Windows/EVE verification.
- **Good tasks for Muse Ember 1.1 Max 300K workers:** compiling third-party license
  notices, running isolated non-EVE smoke scripts, and drafting troubleshooting docs.
