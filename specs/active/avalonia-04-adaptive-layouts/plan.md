# Implementation Plan - avalonia-04-adaptive-layouts

## Summary

Deliver Lane C's independent layout resolver and simulated Core evidence.
Keep product defaults and the adaptive native checkpoint open.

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

- At integration, confirm preset defaults, overlap opt-in, failed batch
  preflight presentation and saved-layout session behavior. The resolver
  evaluates explicit intent and reports blocked states for either caller policy.
- B and the coordinator need to settle how to supply sizing evidence for
  heterogeneous clients and handle mirrored display identities with A.
- D can present candidates and findings from the same result. Coordinate any
  contract change for per-monitor preset metadata with D and the coordinator.
- A+B+C native acceptance requires real display snapshots, backend sizing,
  revision revalidation and independent observations in a reserved slot.
