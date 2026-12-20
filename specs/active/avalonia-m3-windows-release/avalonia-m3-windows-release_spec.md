# avalonia-m3-windows-release - Intent and Specifications

## Summary

Milestone 3 of the [Avalonia roadmap](../../AVALONIA-ROADMAP.md). Follows verified
Milestone 2. Makes local launch repeatable and prepares a versioned Windows x64
distribution, compiled-package checks, documentation, and a GitHub release workflow.
Publishing is a separate explicit action requiring Jeff's approval.

## Problem

A working development build on one machine does not guarantee that players can install,
launch, configure, recover settings, or arrange real EVE clients reliably on different
Windows hardware.

## Scope

- Reserve `%LOCALAPPDATA%\AnchorUp-EVE\` for installation. Store settings,
  backups, recovery files and logs in `%LOCALAPPDATA%\AnchorUp-EVE-Data\`.
  Start fresh there and preserve schema-2 behavior across subsequent launches.
- Prefer a per-user Velopack install with update notifications, pending the
  [independent prototype](../../../docs/learnings/velopack.md). Offer a manual
  check and optional startup check with disclosed GitHub access. Report
  failures separately from no update. Offer a release link for newer eligible
  versions and leave downloads, installation and restart under user control.

- Separate build and launch commands for Release and Debug from the repo root.
  Each launch uses fresh temporary settings.
- One application version shared by the build, About screen, distribution
  filenames, GitHub release title and tag.
- A repeatable GitHub Releases workflow with release notes, verified Windows
  downloads, and checksums. Prepare a draft for review before publication.
- Reproducible Windows x64 distribution with matching Corresponding Source,
  the standard unmodified GPLv3 text, and preserved third-party notices.
  Verify compatibility for all shipped dependencies, including runtime and native files.
- Compiled-package smoke and regression verification using isolated settings and
  fixtures: adaptive first run, backup recovery, resets, restart, tray, opt-in sign-in
  launch, single-instance restore, hotkey conflict, dirty exit, and all six invocation
  paths (button, tray, hotkey × Arrange All / Arrange New).
- Coverage report separating Windows 10 22H2 build 19045 hardware results from
  Windows 11 Grok Build VM results. Document monitor setups (single/multi-monitor, unequal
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
- Leave existing directories untouched. Confirm destructive cleanup with Jeff.

## Success Criteria

- Both configurations build from a clean checkout with prerequisites installed.
  Builds never launch the app or change its version.
- Each run uses only the requested configuration and leaves build outputs and
  normal settings untouched. If missing, it reports the matching build command
  and exits without compiling. Settings changes are absent on the next run.
- Changing one version value updates the app and release artifacts. A mismatched
  tag or existing release blocks accidental publication or replacement.
- A local rehearsal validates the complete release inputs without writing to
  GitHub. After approval, the workflow can create a draft for the verified commit
  with release notes identifying `GPL-3.0-only`, the binary download, equally
  accessible Corresponding Source at no additional charge, and checksums for both.
- The repository and release packages include the unmodified GNU GPLv3 text
  and preserve applicable notices. About shows copyright, attribution, and
  license information. Missing source, notices, or unresolved dependency
  compatibility blocks release.
- Final distribution format, signing, and Windows 11 coverage are settled with Jeff.
- Final Windows x64 package builds reproducibly via `./avalonia/tools/BuildWindowsPackage.ps1`
  with verified `SHA256SUMS.txt` and zero AutoHotkey/test/dev artifacts.
- All automated suites and compiled smoke/workflow checks pass, and real-time Windows
  verification with Jeff confirms startup, workflows, tray/hotkeys, log privacy, and
  (with explicit permission) real EVE placement.
- Release documentation matches the final package and states any hardware/OS coverage
  limits honestly.
- A maintainer can follow `avalonia/release-workflow.md` from local build and
  version update through release rehearsal, verification, and approved publication.

## Decisions

- Anchor Up is licensed under the [GNU General Public License version 3](https://www.gnu.org/licenses/gpl-3.0.html)
  only (SPDX `GPL-3.0-only`). Personal and commercial use, modification, and
  redistribution are permitted under its terms. Preserve copyright and license
  notices. Distributed modified versions must remain GPLv3-licensed, identify
  changes and dates, and provide Corresponding Source as required by GPLv3.
  Third-party components retain their own licenses and attribution.
- The About screen uses the GitHub username in the copyright notice,
  `Copyright © 2026 Jed-Tech`.
- `just build` and `just run` target Release. `just build debug` and
  `just run debug` target Debug.
- `avalonia/Version.props` is the sole source of the semantic version.
  `just version` displays it. `just patch`, `just minor`, and `just major`
  increment the selected component and reset lower components to zero.
  These edits stay local without automatic commits, tags, or publishing.
- The first public beta is `0.9.0` with planned GitHub tag `v0.9.0`.
  Mark GitHub releases before `1.0.0` as pre-releases.
- `just release` starts GitHub Actions for a pushed commit. Actions builds and
  packages on Windows, then creates a draft from the same artifacts after
  verification and approval. Tagging and publication remain separate decisions.
- Keep the self-contained Windows x64 ZIP as the reference build. Review the
  prototype and installer size against 30 MB with Jeff before adoption.
  Defer production integration, installer automation and final validation.

- Ship the 0.9.0 beta unsigned with SHA-256 checksums and Windows warning
  guidance. Revisit SignPath eligibility after a public release.
- Accept prior Grok Build Windows 11 VM testing for general functionality.
  Physical Windows 11 testing is optional for the first release. Report hardware
  gaps separately and claim specific OS builds only when documented.
