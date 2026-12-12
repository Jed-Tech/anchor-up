# Implementation Plan - avalonia-04-adaptive-layouts

## Summary

The checked tasks and approach below document the completed Revision 1
simulation slice only. See the [current spec](avalonia-04-adaptive-layouts_spec.md)
for settled product decisions and the [integration request](integration-request.md)
for cross-phase checks. Finalize the next plan after Phase 5 decisions and the
coordinator's contract checkpoint. This plan does not approve Revision 2 work.

## Approach

Resolve each ordered position through its supplied monitor match. Project both
edges from the same work-area origin. Round Windows offsets to nearest pixels,
with midpoint ties toward the far edge. Keep desktop points fractional.
Expand only deficient dimensions. Preserve the trailing edge for slots touching
only that outer edge, otherwise grow from the leading edge and shift just
enough to stay inside the work area. Report expansion beyond the drawn slot
and positive-area intersections on the same display under either overlap policy.

## Execution Constraints

- Edit Lane C resolver, Lane C Core tests and this lane's SPAR artifacts.
- Keep contracts, shared fixtures, project files and all other lane files intact.
- Validate in the isolated Git worktree. Defer native checks to the coordinator's
  reserved desktop slot after A and B integrate.

## Tasks

- [x] Implement ordered work-area projection and sizing evaluation.
- [x] Add isolated tests for ordered geometry, constraints, overlap and revision.
- [x] Run the Contracts suite and record simulated example outcomes for B and D.
- [x] Review Lane C's independent changes for a local commit.

## Adaptive checkpoint preparation

After advancing the Lane C branch to `b46f191`, compose the production resolver
and arrangement engine in the Lane C Core tests. Replay sanitized geometry from
Lane A's Windows snapshot and use B's observed programmatic fixture size as an
explicit conservative test requirement on the measured display. Keep the
window effects simulated and assert them against independently specified frames.

- [x] Cover a fitting target and permitted overlap through the injected resolver.
- [x] Verify that disallowed overlap, absent sizing, unresolved monitors and
  stale revisions block dispatch before any window discovery or effect.
- [x] Run the isolated Contracts suite and document the native runner handoff.

## Validation Strategy

Run `./avalonia/tools/Test.ps1 -Suite Contracts` with SDK 10.0.405, locked
packages and the runner's per-invocation directories. Assert rectangles and
findings from independent facts. Check the scoped diff before committing.

## Risks / Follow-ups

- Follow decisions 4.1-4.8 in the spec, not the historical containment and
  overlap tests above. Coordinate anchor visibility and session transitions
  with Phase 3 before implementing the new presets. Check fixed positions at
  zero, partial and overflow occupancy, 10 px spacing, partial off-screen frames
  and ordered reassignment after saved placement edits. Saving never moves a
  window. Arrivals preserve existing placements, manual adjustments and gaps.
- Verify preset order and saved-edit scope: switching between halves resets
  one monitor, switching from four diagonal slots to four per column resets
  all, and a tray edit resets none. Check both commands remain available.
- Check counts 1, 4 and 16 through diagonal, split, Full and back. Preserve
  the stored count, double capacity only for split tiling and verify left-first order.
- Use A's resolved placement surfaces and B's single command snapshot. B observes
  each client independently; C must share anchor and fit rules for both the
  request floor and observed enlargement. Do not aggregate game minima.
- D can present candidates and findings from the same result. Coordinate any
  contract change for per-monitor preset metadata with D and the coordinator.
- A+B+C native acceptance requires real discovery, resizable placement and
  independent observations in a reserved slot. Validate against the starting
  snapshot without rereading displays. Keep fixture and live EVE evidence distinct.
