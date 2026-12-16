# avalonia-m3-windows-release - Intent and Specifications

## Summary

Milestone 3 of the [Avalonia roadmap](../../AVALONIA-ROADMAP.md). Follows verified
Milestone 2. Prepares and validates the reproducible Windows x64 distribution, final
documentation, and compiled-package checks. Publishing is a separate explicit action
requiring Jeff's approval.

## Problem

A working development build on one machine does not guarantee that players can install,
launch, configure, recover settings, or arrange real EVE clients reliably on different
Windows hardware.

## Scope

- Reproducible Windows x64 distribution with runtime dependencies and third-party
  license notices accounted for (19 locked packages; 18 MIT + `Avalonia.Angle.Windows.Natives`
  packaged LICENSE).
- Compiled-package smoke and regression verification using isolated settings and
  fixtures: adaptive first run, backup recovery, resets, restart, tray, opt-in sign-in
  launch, single-instance restore, hotkey conflict, dirty exit, and all six invocation
  paths (button, tray, hotkey × Arrange All / Arrange New).
- Real hardware coverage report across declared Windows versions (Windows 10 22H2
  build 19045 tested baseline; Windows 11 24H2+ x64 release-validation target,
  unverified until tested) and monitor setups (single/multi-monitor, unequal
  resolutions, mixed scaling, portrait, negative origins, taskbar reservations,
  identical models, confirmed-mirror / Duplicate topology, disconnect/reconnect),
  explicitly recording untested gaps (such as mixed clone/extend subgroups or
  untested GPU drivers) so release notes never overclaim.
- Controlled real-EVE verification of readiness, sizing limits, manual release,
  invocation paths, and performance (separately authorized by Jeff). Report explicit
  pass/fail/skip per check, measure geometry/stack/focus independently of app logs,
  and ensure any performance claim states machine, client count, and conditions
  (fixture times never substitute for live-EVE times).
- User-facing release/setup/troubleshooting documentation covering supported
  environments, known limitations, settings location & recovery, shortcuts, and
  privacy-filtered local logs.

## Out of Scope

- macOS publication (Milestone 4), automatic updater, telemetry, mandatory accounts,
  unasked startup registration, or publishing/tagging without explicit approval.

## Constraints

- Never touch live EVE clients without Jeff's explicit permission.
- Keep compiled desktop smoke tests serialized and isolated from Jeff's real settings.
- Never publish or replace an installed copy automatically.

## Success Criteria

- Product/release decisions below are settled with Jeff (distribution format, runtime
  bundling, license, code signing, Windows 11 coverage).
- Final Windows x64 package builds reproducibly via `./avalonia/tools/BuildWindowsPackage.ps1`
  with verified `SHA256SUMS.txt` and zero AutoHotkey/test/dev artifacts.
- All automated suites and compiled smoke/workflow checks pass, and real-time Windows
  verification with Jeff confirms startup, workflows, tray/hotkeys, log privacy, and
  (with explicit permission) real EVE placement.
- Release documentation matches the final package and states any hardware/OS coverage
  limits honestly.

## Open Questions (for Jeff before Milestone 3 implementation)

- **Distribution format & runtime:** Portable self-contained x64 zip (recommended
  first), framework-dependent zip, or installer?
- **License:** Which license applies to Anchor Up, and what third-party notices ship
  alongside it?
- **Code signing:** Part of the first public release or a documented follow-up?
- **Windows 11 coverage:** Does the first release require Windows 11 hardware testing
  beyond Jeff's Windows 10 setup, or should Windows 11 be documented as unverified
  until tested?
