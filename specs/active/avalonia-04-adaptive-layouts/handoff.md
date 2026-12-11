# Lane C handoff for SPAR planning

[Spec](avalonia-04-adaptive-layouts_spec.md) · [Plan](plan.md) · [Wave coordination](../../AVALONIA-WAVE-1.md)

## Ownership and inputs

Own `src/EveWindowArranger.Core/Layouts/` and
`tests/EveWindowArranger.Core.Tests/Layouts/` under `avalonia/`.
Implement `ILayoutResolver` as a pure calculation over `LayoutRequest`.
A supplies geometry, B supplies sizing evidence and owns allocation, and D
presents scenario results and edits intent.

## Independent work after approval

1. Resolve ordered normalized positions against each selected display's usable
   work area. Test one monitor, mixed shapes encoded as positions on separate
   bindings, the four-position compatibility example, stable order, exclusion
   of unselected displays, integral Windows rounding without gaps from odd
   splits, negative origins, portrait and mixed scale. Keep Mac desktop-points
   values representable in contract tests.
2. Use explicit known constraint evidence to evaluate targets. Test a position
   that can fit as drawn, an edge-anchored expansion that requires overlap
   within a work area, and a minimum larger than the whole work area. Exercise
   both values of `OverlapPolicy`. Preserve the requested count/order and report
   typed findings, with blocked layouts unsuitable for native effects.
3. Check MissingMonitor, AmbiguousMonitor and UnknownConstraint findings.
   Revision 1 requires known constraints for Ready. Cover stale inputs at the
   request boundary and carry the revision on returned targets. Supply example
   outputs to D via the coordinator, including blocked and allowed overlap.
4. Run the Core test project through the Contracts suite with independent
   rectangle and findings assertions. After A+B integrate, verify
   representative adaptive targets against actual native observations in a
   serialized desktop slot. Include unresolved or unknown-size behavior.

## Acceptance and decisions

- Proposed first presets are full work area and side-by-side halves. Use the
  ordered positions as geometry, keep repeat-and-stack as the compatibility
  overflow policy, require explicit Allow for overlap, and reject a batch
  preflight when a requested position cannot fit. Unknown size maps to
  NeedsInformation. For a changed saved layout, propose making Arrange all
  the explicit session reset and withholding Arrange new until that reset
  when the old assignments cannot be mapped safely. Jeff needs to confirm
  these defaults. B owns the session transition and D presents its effect.
- Revision 1 stores one layout-level preset ID and ordered per-binding
  normalized positions. This supports mixed geometry. If exact per-monitor
  preset IDs or parameters must survive a round-trip for editing, coordinate
  that decision with D and the coordinator before changing the settings model.
  Agree with B how heterogeneous client sizes are supplied before claiming
  native fit across a mixed batch.

## Independent implementation handoff

Use `EveWindowArranger.Core.Layouts.AdaptiveLayoutResolver` through
`ILayoutResolver`. B should require Ready before using any candidate and
revalidate the target against the current snapshot before native work.
D can show candidates in their original position order and associate each
finding by position ID. A position with no usable monitor, sizing evidence
or fitting rectangle has a finding and no candidate. Any remaining targets
in NeedsInformation or Invalid are available for presentation.

The simulated S01 fixture places the first work area at (0, 0) with size
1920 × 1040 and supplies an installation-specific minimum of 1040 × 739.
These examples are backed by Lane C tests.

| Input | Status and output |
| --- | --- |
| Bottom-right quarter with Allow | Ready, target (880, 301, 1040, 739), Overlap. |
| Same quarter with Disallow | Invalid, same candidate for presentation, Overlap. |
| Minimum 1040 × 1050 with either overlap policy | Invalid, CannotFit, no candidate for that position. |
| No sizing record or an Unknown record | NeedsInformation, UnknownConstraint, no candidate for that position. |

The immutable foundation S02 canned target uses the minimum height as an
example result. The adaptive resolver preserves the drawn height when only
width needs expansion. Lane C's compatibility assertions therefore expect
1040 pixels of height for a full-height half in the S01 work area.

`./avalonia/tools/Test.ps1 -Suite Contracts` with SDK 10.0.405 passed 25,
failed 0 and skipped 0, including 17 Lane C cases. The isolated run is
`.tools/avalonia/contracts-f8435ed420984c3cbb410b29fca10847/` and contains the
summary, log and TRX. Evidence is simulated. The adaptive desktop checkpoint
requires A's real snapshots, B's sizing and placement integration and the
coordinator's reserved slot.

## Adaptive checkpoint preparation on `b46f191`

The Lane C Core tests compose `ArrangementEngine` with
`AdaptiveLayoutResolver`. The test data replays geometry from A's
`windows-5279c78ea4354c43a1890cfafcd894df/data/native-displays.json` and B's
`nativefixtures-e7c9f2e2586642df9bcf81a696d7bcbc/data/native-fixture.json`.
Both reported two 1920 × 1080 work areas at 100% scale on Windows 10
build 19045. The primary was at (0, 0) and the secondary at (1920, 0).
The replay uses local aliases and an explicit fixture-selected primary.
The recorded same-model monitor bindings still require review.

B's independent observer recorded visible frames (10, 10, 1200, 850)
and (30, 20, 1200, 850) after requested moves on the primary. The replay
uses 1200 × 850 as a conservative fixture requirement. It represents a known
achievable size from that run. The true minimum and the sizing behavior of
other displays or clients remain open. B's fixture backend still returns
Unknown when asked for a minimum.

| Request on the replayed topology | Expected contract result |
| --- | --- |
| Inset slot reproducing the first measured move | Ready. One dispatch to (10, 10, 1200, 850), with no overlap finding. |
| Top-left and bottom-right quarters with Allow | Ready. Ordered dispatches to (0, 0, 1200, 850) and (720, 230, 1200, 850), with an Overlap finding for each position. The destination observations are scripted independently of the dispatched bounds. |
| Same quarters with Disallow | Invalid. Both preview candidates and their findings are available. Window discovery and effects stay at zero. |
| Primary position plus a secondary position with absent or Unknown sizing | NeedsInformation. The primary preview candidate remains available and the whole batch stops before discovery. |
| Selected display missing, ambiguous, or request revision stale | No dispatch. Missing and ambiguous have typed resolver findings. The engine rejects the stale request before resolution. |

Contracts passed 51, failed 0 and skipped 0 with SDK 10.0.405, including
eight adaptive composition cases. The worktree run
`.tools/avalonia/contracts-0d1675a5715e41a8b72bd0ec7e54e0a0/` contains
the summary, log and TRX. Dispatch, focus, and observations in that run
are simulated. The earlier native fixture run supplied the input geometry.

For the reserved native checkpoint, the coordinator can supply a freshly read
snapshot, explicitly select the fixture surface, and pass a fixture-specific
sizing record for that surface and revision through `LayoutRequest`. Compose
the engine with `AdaptiveLayoutResolver` and the guarded backend. Use the
observer to compare visible frames to independent expected bounds and to
record foreground and stacking. Include the blocked cases and verify each
owned fixture retains its baseline rectangle. The exploratory sizing bound
belongs to the fixture configuration. Application composition, runner
selection, foreground parity, and adaptive native acceptance remain with
the coordinator and B.
