# Implementation Plan for Avalonia monitor discovery

## Summary

Deliver the approved Lane A fixture implementation on revision 1. Native
observation collection and cross-lane acceptance remain follow-up work.

## Approach

Map supplied geometry and identity observations by source key. Maintain runtime
IDs and compare canonical snapshots to publish placement-affecting revisions.
Inspect saved monitor evidence and expose candidates for review. Verify behavior
using lane-owned equivalents of S03–S06 with explicit expected facts.

## Execution Constraints

- Edit Lane A source, tests, and SPAR records. Use existing projects and contracts.
- Run the pinned .NET SDK with isolated settings, results, and intermediates.
- Keep validation fixture-based. Live desktop changes require a coordinator slot.

## Tasks

- [x] Implement and test descriptor mapping and identity joins.
- [x] Implement and test snapshot revisions and subscription behavior.
- [x] Implement and test evidence inspection and fail-closed contract matching.
- [x] Run the Windows suite and record evidence and integration dependencies.

## Validation Strategy

Run `./avalonia/tools/Test.ps1 -Suite Windows` using SDK `10.0.405`. Check the
run summary and TRX for Lane A fixture results and the foundation native skip.
Review the diff against the lane ownership boundaries.

Run `windows-107c5e6248254b60839642a64e1a66ee` passed 17 tests (16 Lane A
fixture cases and the foundation availability check) with zero failures and
one existing native skip. Review `summary.json` and `results.trx` under
`.tools/avalonia/<run-id>/` in the Lane A checkout. The suite's evidence label
is inherited from Phase 1. This run used cached locked packages with NuGet
audit disabled and collected no live desktop evidence.

## Risks / Follow-ups

- The current contract cannot report a single candidate awaiting review. Lane A
  exposes it through `WindowsMonitorBindingResolver.InspectEvidence`. B and D
  need an agreed restoration policy before relying on automatic binding results.
- Native collection, change detection outside refresh calls, and hardware
  evidence are needed before composing this source with B and D. B can consume
  fixture revisions now through `IDisplaySource`; D can consume fixture
  descriptors and match evidence for its display and import workflows.
- Mirror topology requires a placement-surface decision and may require a
  shared capability representation. Coordinate any contract change and collect
  hardware evidence before Phase 2 acceptance.
