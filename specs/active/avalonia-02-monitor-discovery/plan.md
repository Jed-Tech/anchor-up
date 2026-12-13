# Implementation Plan for Avalonia monitor discovery

## Summary

Resume after the [shared checkpoint](../../AVALONIA-ROADMAP.md#contract-revision-2).
Checked tasks document Revision 1 only. Phase 2 supplies surfaces to Phase 4.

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
- [ ] Map native outputs to surfaces, grouping reliable mirrors and explaining
  unavailable mappings. Distinguish failed acquisition from a missing binding.
- [ ] Resolve exact desktop bounds and units independently. Test reordered,
  disconnected, returned, ambiguous and work-area-only changes.
- [ ] Run Windows and affected contract checks. Record native snapshot and
  mirror coverage; hand Phase 4 fixtures and track pending hardware evidence.

## Validation Strategy

Q53 requires a supervised hardware check before Phase 2 acceptance. Record
the two extended surfaces and their exact bounds and units on Jeff's computer.
Jeff switches Windows to Duplicate; verify one selectable surface with native
mirror confirmation. Jeff restores Extend; verify two independent surfaces and
resolve the original bindings again where bounds and units match exactly.
Record all three snapshots and outcomes. Do not automate mode changes or move
clients. If skipped, keep acceptance open. Use fixtures for conflicting and
incomplete mappings; Phase 5 verifies persisted configuration restoration.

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
  exposes it through `WindowsMonitorBindingResolver.InspectEvidence`. The approved
  layout-based restoration policy still needs implementation and coordination with
  B and D; the existing resolver does not yet perform automatic restoration.
- B and D can compose `WindowsDisplaySource.CreateNative()` through the Phase 1
  interface after integration. Phase 3.5 freezes the command snapshot. Phase 5
  should handle an empty invalidation
  snapshot or failed direct read and marshal callbacks to the UI thread.
- The selected mirrored-surface policy may require a shared capability
  representation for an unavailable surface. Coordinate any contract change and
  collect real mirrored-hardware evidence before Phase 2 acceptance.
