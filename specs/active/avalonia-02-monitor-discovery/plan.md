# Implementation Plan for Avalonia monitor discovery

## Summary

Deliver Lane A's fixture and read-only Windows implementation on revision 1.
Cross-lane wiring and hardware scenarios that require reconfiguration remain
coordinator work.

## Approach

Map supplied geometry and identity observations by source key. Maintain runtime
IDs and compare canonical snapshots to publish placement-affecting revisions.
Inspect saved monitor evidence and expose candidates for review. Verify behavior
using lane-owned equivalents of S03–S06 with explicit expected facts.

Read active Windows Display Configuration paths and join them to desktop
monitor geometry by the GDI source name. A per-monitor-aware thread context
provides physical geometry, with UI scale read separately. Use a subscriber-
scoped poll to detect changes without a window or a desktop hook. Carry no
physical identity for cloned surfaces.

## Execution Constraints

- Edit Lane A source, tests, and SPAR records. Use existing projects and contracts.
- Run the pinned .NET SDK with isolated settings, results, and intermediates.
- Use fixtures and read-only native observations. Changes to windows or the
  hardware setup require a coordinator slot.

## Tasks

- [x] Implement and test descriptor mapping and identity joins.
- [x] Implement and test snapshot revisions and subscription behavior.
- [x] Implement and test evidence inspection and fail-closed contract matching.
- [x] Run the Windows suite and record evidence and integration dependencies.
- [x] Add native observations and validate topology, physical geometry, and evidence joins.
- [x] Publish topology revisions while subscribed and invalidate targets on a failed poll.
- [x] Run the Windows suite with read-only hardware evidence and record the results.

## Validation Strategy

Run `./avalonia/tools/Test.ps1 -Suite Windows` using SDK `10.0.405`. Check the
run summary and TRX for Lane A fixture results and the foundation native skip.
Review the diff against the lane ownership boundaries.

Set `EVE_MONITOR_NATIVE_EVIDENCE=1` to include read-only enumeration on a Windows
desktop. The opt-in test records descriptors and binding outcomes with device
paths redacted. Use fixtures for appearance or removal, scale/geometry changes,
clones and read failures. No test modifies the display configuration.

Run `windows-107c5e6248254b60839642a64e1a66ee` passed 17 tests (16 Lane A
fixture cases and the foundation availability check) with zero failures and
one existing native skip. Review `summary.json` and `results.trx` under
`.tools/avalonia/<run-id>/` in the Lane A checkout. The suite's evidence label
is inherited from Phase 1. This run used cached locked packages with NuGet
audit disabled and collected no live desktop evidence.

Final run `windows-5279c78ea4354c43a1890cfafcd894df` on SDK `10.0.405` passed
42 tests, failed none and skipped the existing foundation native placeholder.
The run used cached locked packages with NuGet audit disabled and included the
opt-in read-only hardware test. The TRX and `data/native-displays.json` record
the native evidence. See the [handoff](handoff.md) for the hardware observations.

## Risks / Follow-ups

- The current contract cannot report a single candidate awaiting review. Lane A
  exposes it through `WindowsMonitorBindingResolver.InspectEvidence`. B and D
  need an agreed restoration policy before relying on automatic binding results.
- B and D can compose `WindowsDisplaySource.CreateNative()` through the Phase 1
  interface once the coordinator approves shared wiring. B should stop and
  revalidate on revision events. D should handle an empty invalidation snapshot
  or failed direct read and marshal subscription callbacks to the UI thread.
- Mirror topology requires a placement-surface decision and may require a
  shared capability representation. Coordinate any contract change and collect
  hardware evidence before Phase 2 acceptance.
