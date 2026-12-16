# Implementation Plan - avalonia-04-adaptive-layouts

## Summary

Revision 2 and Phase 2 are complete and archived. PR #22 merged the
[accepted monitor discovery work](../../completed/avalonia-02-monitor-discovery/p2-09-acceptance.md)
into `main` at `2a7eefa`. The Q53 fix, tests and archive were verified there.

**Next is planning.** Q2, Q3 and Q6 are pending Dev Manager discussion
and Jeff's decisions. Follow the [start checklist](decision-packet.md#phase-4-start-checklist)
and obtain Jeff's approval before implementing the
[preset decisions](avalonia-04-adaptive-layouts_spec.md) against the
[shared boundary](integration-request.md). Native verification follows
in Phase 3. Checked tasks below are historical, not production acceptance.

## Revision 2 tasks in order

- [ ] Consume the effective selection (`MonitorSelection.Select` over exact-bounds
  `ResolveSaved` matches): the caller supplies matches; Missing is already
  excluded, and Ambiguous/Unavailable/empty selections block before projection.
  Reject stale or invalid targets through `LayoutResolution.ValidateProjection`
  without assigning clients or silently substituting a monitor.
- [ ] Add one pure natural-size and projection path for the production seam
  (effective monitors → `ResolvedTarget` with `SizingPolicy.Resizable`), reusing
  merged `EffectiveMonitor` capacity/anchors and `ResolvedTarget.Fits` rules.
  The Revision 1 `ILayoutResolver`/`LayoutRequest` resolver remains fixture/private
  only — do not extend it for production presets. Test all adjustable axes,
  manual floors vs preferred targets, odd extents, reserved areas and DPI
  (physical pixels; UI scale never scales geometry).
- [ ] Generate all eight ordered layouts, stable binding-relative slots and
  correction anchors per the Revision 2 distribution formula. Verify counts
  1/4/16, split capacity, spacing, overhang and invisible anchors against the
  independent R2-06/R2-07 vectors in `GeometryVectors.cs`.
- [ ] Run Contracts against those independent frames and the merged downstream
  replay surfaces (`DownstreamDisplayFixtures` in Windows.Tests — see the
  cross-project caveat in the reconciliation note). Hand the same scenarios to
  Phase 3 for correction and Phase 5 for preview; note the engine on main still
  accepts only explicit fixture/MoveOnly intent, so Phase 3 must wire
  `MonitorIntent` before any native use. Keep allocation, storage, native
  effects and view logic outside this phase.

## Historical Revision 1 simulation

> Historical only: the edge-projection, minimum-expansion and overlap rules
> below describe the fixture resolver on main, not the Revision 2 production
> projection. The Lane A/B run-artifact paths under `.tools/avalonia/` are
> ignored per-worktree files, not repo inputs for new work.

### Approach

Resolve each ordered position through its supplied monitor match. Project both
edges from the same work-area origin. Round Windows offsets to nearest pixels,
with midpoint ties toward the far edge. Keep desktop points fractional.
Expand only deficient dimensions. Preserve the trailing edge for slots touching
only that outer edge, otherwise grow from the leading edge and shift just
enough to stay inside the work area. Report expansion beyond the drawn slot
and positive-area intersections on the same display under either overlap policy.

### Execution Constraints

- Edit Lane C resolver, Lane C Core tests and this lane's SPAR artifacts.
- Keep contracts, shared fixtures, project files and all other lane files intact.
- Validate in the isolated Git worktree. Defer native checks to the coordinator's
  reserved desktop slot after A and B integrate.

### Tasks

- [x] Implement ordered work-area projection and sizing evaluation.
- [x] Add isolated tests for ordered geometry, constraints, overlap and revision.
- [x] Run the Contracts suite and record simulated example outcomes for B and D.
- [x] Review Lane C's independent changes for a local commit.

### Adaptive checkpoint preparation

After advancing the Lane C branch to `b46f191`, compose the production resolver
and arrangement engine in the Lane C Core tests. Replay sanitized geometry from
Lane A's Windows snapshot and use B's observed programmatic fixture size as an
explicit conservative test requirement on the measured display. Keep the
window effects simulated and assert them against independently specified frames.
(Historical: that composition now lives in `AdaptiveCompositionTests.cs` on
main; the `.tools` run artifacts it replayed are not repo inputs — use the
merged downstream fixtures in the reconciliation note instead.)

- [x] Cover a fitting target and permitted overlap through the injected resolver.
- [x] Verify that disallowed overlap, absent sizing, unresolved monitors and
  stale revisions block dispatch before any window discovery or effect.
- [x] Run the isolated Contracts suite and document the native runner handoff.

### Validation Strategy

Run `./avalonia/tools/Test.ps1 -Suite Contracts` with SDK 10.0.405, locked
packages and the runner's per-invocation directories. Assert rectangles and
findings from independent facts (the R2-06/R2-07 vectors and
`ValidateProjection` outcomes). Downstream replay through the Windows
fixtures requires `-Suite Windows` on Windows; a Linux Contracts/Headless
run does not substitute for it. Check the scoped diff before committing.

## Risks / Follow-ups

- Follow decisions 4.1-4.8 in the spec, not the historical containment and
  overlap tests above. Coordinate anchor visibility and session transitions
  with Phase 3 before implementing the new presets. Check fixed positions at
  zero, partial and overflow occupancy, 10 px spacing, partial off-screen frames
  and ordered reassignment after saved placement edits. Saving never moves a
  window. Arrivals preserve existing placements, manual adjustments and gaps.
- Verify preset order and saved-edit scope: switching between halves resets
  one monitor, switching from four diagonal slots to four per column resets
  all, and a tray edit resets none. Check both commands when eligible.
- Check counts 1, 4 and 16 through diagonal, split, Full and back. Preserve
  the stored count, double capacity only for split tiling and verify left-first order.
- Use Phase 2's resolved placement surfaces and Phase 3's single command
  snapshot. Phase 3 observes each client independently; Phase 4 must share
  anchor and fit rules for both the request floor and observed enlargement.
  Do not aggregate game minima. Per-monitor preset metadata is already merged
  (`MonitorSettings`); coordinate any further contract change with the lead.
- Q1, Q4, Q5, Q7 and Q8 are decided. Resolve Q2 (Resizable constraints),
  Q3 (blocked preview) and Q6 (replay test location) with Jeff before
  implementation. See the [decision packet](decision-packet.md).
- Native acceptance requires real discovery, resizable placement and
  independent observations in a reserved slot. Validate against the starting
  snapshot without rereading displays. Keep fixture and live EVE evidence distinct.
