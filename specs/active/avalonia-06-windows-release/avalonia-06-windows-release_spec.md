# avalonia-06-windows-release - Intent and Specifications

## Summary

Phase 6 of the [sequential roadmap](../../AVALONIA-ROADMAP.md) follows the
verified Phase 5 merge. Status: Specify draft. Publishing is a separate explicit action.

See [Windows release preparation](preparation.md) for the local packaging
rehearsal, dependency inventory and remaining validation matrix.

## Problem

A working development build on one machine does not establish that recipients can
run the app, restore settings, identify displays, or arrange real EVE clients on
different hardware. Private rehearsals do not verify the final executable.

## Scope

- A reproducible Windows distribution with required runtime dependencies accounted for.
- Compiled-build smoke checks using isolated settings and independent synthetic
  clients, plus adaptive first run, backup recovery, resets, restart, tray,
  opt-in sign-in launch, second instance, hotkey conflict and dirty exit checks.
- Evidence for every supported capability across the declared Windows versions and
  representative hardware: one/multiple selected monitors, unequal resolutions,
  mixed scaling, portrait orientation, negative origins, taskbar reservations,
  identical monitor models, and display disconnect/reconnect where supported.
- Measured native geometry, stacking, and foreground outcomes separate from app
  logs. Explicit pass/fail/skip reporting and identified validation gaps.
- Controlled real-EVE checks for readiness, sizing limits, manual adjustment, and
  invocation paths. Normal automated tests continue to target fixtures only.
- Readable release/setup documentation covering supported environments, limitations,
  settings location and recovery, shortcuts, troubleshooting and logs.
- Diagnostics that help explain failures without transmitting data automatically;
  verify log rotation and exclude character names and account data at all levels.
- Release evidence includes final-build verification and an appropriate regression
  run. Performance statements identify the machine, client count, and conditions.
- Recheck the compatibility matrix, distribution feasibility, dependency/license
  inventory and documentation against the actual final build. Repeat all six
  invocation paths from [Phase 5](../avalonia-05-workflows-settings/plan.md).
- Native parity, adaptive placement, and end-to-end workflow checkpoints from the
  roadmap must pass before final release validation. Checks that open/focus/move
  windows, including compiled smoke tests, use the same single desktop reservation.

## Out of Scope

- macOS publication, an automatic updater, telemetry, mandatory accounts, automatic
  startup registration without opt-in, or undocumented broad claims of hardware compatibility.
- Buying a signing certificate, publishing a release, committing/pushing changes,
  or replacing the user's installed copy merely because preparation is complete.
- Requiring an installer or Microsoft Store distribution before a portable release
  can be considered; distribution format is an open product choice.

## Constraints

## Success Criteria

## Decisions

## Open Questions

- Is a portable self-contained x64 distribution sufficient initially, or is an
  installer required? Recommend portable first, subject to dependency validation.
- Which Windows versions and hardware cases have real coverage, and which gaps
  limit the claims that can accompany the release?
- What license applies to the application, and what dependency notices are needed
  before public distribution?
- Is code signing part of the first public release or a documented follow-up?
- Does release acceptance require Windows 11 hardware beyond the user's Windows 10
  setup, and who can provide the additional validation environment?

