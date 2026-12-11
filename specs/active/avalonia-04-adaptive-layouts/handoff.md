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
