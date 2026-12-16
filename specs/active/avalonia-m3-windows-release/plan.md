# Implementation Plan - avalonia-m3-windows-release

## Approach

Finalize the open release trade-offs with Jeff, produce a reproducible Windows x64
package from the Milestone 2 codebase, run isolated compiled-package smoke and
regression checks, verify real-time on Windows with Jeff, and prepare release docs.

## Packaging Notes (Already Verified Locally)

- `./avalonia/tools/BuildWindowsPackage.ps1` builds a locked, deterministic Release
  payload into `.tools/avalonia/windows-x64-package-*/app/` with `SHA256SUMS.txt`
  using the opt-in `packages.win-x64.lock.json` profile and deterministic path mapping.
- Local dependency inventory: 19 packages (18 MIT + `Avalonia.Angle.Windows.Natives`
  packaged LICENSE).

## Tasks

- [ ] Settle open release decisions with Jeff (portable vs. installer, self-contained
  vs. framework-dependent, application license, signing, Windows 11 claims).
- [ ] Update packaging script/lockfiles if self-contained or installer format is
  chosen, add LICENSE/third-party notices, and verify two clean builds produce
  matching `SHA256SUMS.txt`.
- [ ] Run full automated suites (`Contracts`, `Headless`, `Windows`, `NativeFixtures`,
  `NativeAdaptiveFixtures`) plus compiled-package smoke tests (first run, backup
  recovery, resets, tray, startup, single instance, hotkey conflict, dirty exit,
  log privacy, and all 6 invocation paths).
- [ ] Write release/setup/troubleshooting documentation matching the final build and
  verified hardware/OS matrix.
- [ ] **Real-time Windows verification with Jeff:** Walk through the compiled package
  on Windows and, with Jeff's explicit authorization, run the final live EVE check.
  Wait for Jeff's explicit go-ahead before publishing any release.

## Sub-Agent Delegation Notes

- **Phase-Dev Lead owns:** release trade-off recommendations, packaging/checksum
  verification, final gap reconciliation, and real-time Windows/EVE verification.
- **Good tasks for Muse Ember 1.1 Max 300K workers:** compiling third-party license
  notices, running isolated non-EVE smoke scripts, and drafting troubleshooting docs.
