# Lane A handoff for SPAR planning

[Draft spec](avalonia-02-monitor-discovery_spec.md) · [Wave coordination](../../AVALONIA-WAVE-1.md)

## Ownership and inputs

Own `src/EveWindowArranger.Windows/Displays/` and
`tests/EveWindowArranger.Windows.Tests/Displays/` under `avalonia/`.
Implement revision 1 `IDisplaySource` and `IMonitorBindingResolver`.
B consumes physical geometry and revisions. D consumes descriptors for labels
and overlays, and supplies saved evidence for matching. Display selection is
stored by the consumer as binding intent.

## Independent work after approval

1. Build a lane-local mapping seam from supplied Windows observations to
   descriptors. Cover integral physical bounds, negative origins, portrait,
   unequal raster sizes, reserved work area, mixed scaling and display counts
   other than two. Join geometry and identity evidence explicitly. Keep runtime
   IDs session-scoped, with display identity evidence as a separate value.
2. Implement deterministic matching tests with corroborated evidence, duplicate
   models, changed ports, absent evidence and a legacy device name. Exercise
   S03–S06 or equivalent lane-local facts. Reorder input and verify the outcome
   and candidate set stay equivalent. Missing or ambiguous results leave the
   binding unresolved.
3. Read the active Windows topology and publish immutable snapshots. Test that
   equivalent reads or enumeration reorders retain the revision, placement-
   affecting changes advance it, and disposed subscribers receive no further
   notifications. Send B a revision change it can use to stop an active batch.
4. With lane-local read-only diagnostics, capture expected and observed topology,
   source of identity fields, revision and coordinate units. Preserve ambiguity
   and unavailable evidence. Schedule evidence collection that requires an
   operator to change the hardware setup in a reserved desktop slot.

## Acceptance and decisions

- Run the Windows suite for deterministic and read-only native checks. Report
  attached monitors, OS, scale and geometry cases observed. Phase 1 recorded two
  1920 × 1080 displays. Mixed DPI, docks, identical panels and mirrors require
  separate evidence when available. Hand actual snapshots and binding results
  to B and D for integration.
- Jeff needs to approve which evidence authorizes automatic restoration and
  how mirrored configurations appear. Proposed policy is to require
  corroborated identity for saved bindings, treat legacy names as import
  evidence for explicit review, and defer arrangement on mirrored topologies
  until a reliable placement-surface mapping is demonstrated. Keep these paths
  behind fixture cases until the policy is settled.
- Revision 1 has no explicit topology capability status on a snapshot. If
  mirror policy requires a surfaced unavailable reason for a readable snapshot
  or a grouped physical-target representation, bring A, B and D to the
  coordinator before changing that contract. D owns visible identify overlays.
