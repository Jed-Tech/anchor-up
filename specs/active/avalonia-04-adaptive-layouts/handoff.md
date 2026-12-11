# Lane C handoff for SPAR planning

[Draft spec](avalonia-04-adaptive-layouts_spec.md) · [Wave coordination](../../AVALONIA-WAVE-1.md)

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
