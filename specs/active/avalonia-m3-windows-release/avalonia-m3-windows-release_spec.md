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
  Start fresh without migration. Preserve schema-2 settings, saved layouts
  and recovery across upgrades, uninstall and reinstall.
- Target one self-contained, per-user Windows x64 Velopack Setup EXE.
  Interactive installation opens Clients and creates a Start menu shortcut
  and a Windows uninstall entry. No elevation, separate .NET install,
  Desktop shortcut or automatic sign-in registration is required.
- In About, offer **Check for updates** to the right of the version.
  In Settings → Tray & startup, place **Check for Updates on startup**
  directly below **Start Anchor Up with Windows**. Show only the checkbox
  and its label. Disclose access to the public GitHub Pages update feed in both
  controls' tooltips and accessibility help. Keep checks
  nonblocking and distinguish failures from a successful check that
  finds no update.
  Show the newer version and a user-initiated **View release** link.
  Leave downloads, installation and restart under user control.
- Separate build and launch commands for Release and Debug from the repo root.
  Each launch uses fresh temporary settings.
- One application version shared by the build, About screen, installer metadata,
  versioned artifacts, GitHub release title and tag.
- A repeatable GitHub Releases workflow with release notes, verified Windows
  downloads, and checksums. Prepare a draft for review before publication.
- Reproducible Windows x64 distribution with a matching versioned source archive,
  the standard unmodified MPL 2.0 text, and preserved third-party notices.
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
- Setup can replace the whole installation directory. Use disposable profiles
  for lifecycle tests. Confirm with Jeff before overwriting or cleaning up
  existing files on his computer or changing his startup registration.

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
  with release notes identifying `MPL-2.0`, Setup, the matching source archive with build
  instructions at no additional charge, and SHA-256 checksums for both.
- The repository and release packages include the unmodified MPL 2.0 text
  and preserve applicable notices. About shows copyright, attribution, and
  license information. Missing source, notices, or unresolved dependency
  compatibility blocks release.
- Reproduce the unsigned Setup and its self-contained payload from the same
  source with the pinned tools. Verify Setup SHA-256 and the payload's
  `SHA256SUMS.txt`. Exclude AutoHotkey, test and development artifacts.
- Verify standard-user installation, interrupted Setup recovery, upgrade,
  uninstall and reinstall. Opt-in sign-in uses the stable `Anchor Up.exe`
  launcher with `--startup`, stays tray-only across upgrades and leaves no
  app-owned Run value after uninstall. At 584 × 166, About shows Version,
  Copyright, License and Website. License opens the installed `LICENSE.txt`
  and Website opens the project README. Keep `THIRD-PARTY-NOTICES.txt`
  alongside the executable without an About link.
- The **View release** tooltip and release notes warn that Setup can force-close even a tray
  instance and discard unsaved edits. Save, finish arrangements and choose
  **Exit** from the tray before running Setup. Closing the window only hides it.
- Checks read one latest full-package entry from the shared Windows feed.
  Compare versions regardless of GitHub prerelease status. Never fetch
  packages or apply updates automatically.
- All automated suites and compiled smoke/workflow checks pass, and real-time Windows
  verification with Jeff confirms startup, workflows, tray/hotkeys, log privacy, and
  (with explicit permission) real EVE placement.
- Release documentation matches the final package and states any hardware/OS coverage
  limits honestly.
- A maintainer can follow `avalonia/release-workflow.md` from local build and
  version update through release rehearsal, verification, and approved publication.

## Decisions

- Adopt the [Mozilla Public License 2.0](https://www.mozilla.org/MPL/2.0/)
  (SPDX `MPL-2.0`) for all project-owned code and original artwork.
  Include the legacy AutoHotkey prototype in license scope and exclude it
  from M3 release artifacts. Respect prior GPL grants and preserve third-party
  licenses, copyright notices and attribution.
- Permit commercial redistribution and separate proprietary additions.
  Make covered files, including distributed modifications, available under
  MPL 2.0 and tell recipients where to obtain their source.
- Verification is proportionate: preserve upstream licenses and notices
  for official, unmodified packages and include identified missing
  attributions. Address concrete licensing conflicts as they arise
  instead of blocking the beta on exhaustive native-linker provenance.
- Ship official SkiaSharp 4.159.0 alongside Avalonia 12.2.1 using
  central transitive pinning, so no transitive 3.x SkiaSharp remains.
  The shipped Windows `libSkiaSharp.dll` must match the reviewed hash
  pinned in the release checks and contain no Adobe DNG SDK or piex
  code. Retain both upstream SkiaSharp/HarfBuzzSharp notice files
  verbatim and document excluded components in
  `avalonia/dependency-licenses.md`.
- Publish Setup, the full update package, matching source with build instructions, and checksums on
  GitHub Releases. Initial source builds may download pinned dependencies.
  Mirror dependency source only where independently required. End users
  receive a self-contained installer.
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
- The [live prototype](../../../docs/learnings/velopack-prototype-learnings.md)
  measured a 58.99 MB Setup and 167.46 MB installed including its package cache.
  Jeff accepted this size above the 30 MB review threshold for the unsigned
  0.9.0 beta. Adopt Velopack and remeasure the final build.
  Keep the self-contained ZIP as an internal reproducibility baseline.
  Velopack 1.2.161 handles installation and notification-only discovery.
  Complete [M3.1](../avalonia-m3-1-update-infrastructure/plan.md) before releasing 0.9.0.
- Ship the 0.9.0 beta unsigned with SHA-256 checksums and Windows warning
  guidance. Revisit SignPath eligibility after a public release.
- Accept prior Grok Build Windows 11 VM testing for general functionality.
  Physical Windows 11 testing is optional for the first release. Report hardware
  gaps separately and claim specific OS builds only when documented.
