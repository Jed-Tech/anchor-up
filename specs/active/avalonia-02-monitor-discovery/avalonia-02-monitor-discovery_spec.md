# avalonia-02-monitor-discovery - Intent and Specifications

## Summary

Phase 2 of the [Avalonia migration](../../AVALONIA-ROADMAP.md), dependent on phase 1.
Resume Windows monitor geometry and identification after Contract Revision 2,
before Phase 4. Native integration with placement follows in Phase 3.
Native evidence and integration acceptance remain open.

## Problem

The current app selects exactly two display device names. Display numbering and
device names can change, while other users may have one or many monitors, mixed
resolutions/scales, portrait displays, or docks. Incorrect geometry or ambiguous
identity can place EVE windows on the wrong screen.

## Scope

- Read-only discovery of active desktop displays, primary status, pixel bounds,
  work areas, scaling, and relative layout, including negative origins.
- Distinguish desktop pixel dimensions from UI logical dimensions. Physical size
  in inches is not required for placement.
- Collect available device paths, friendly names, and hardware identity evidence
  beyond a display ordinal. Define how missing or ambiguous matches are reported.
- Represent an arbitrary number of active displays and explicit selected subsets.
- Report topology, work-area, resolution, and scale changes so subsequent batches
  can revalidate targets. A stale or unresolved assignment must not silently map
  to a different monitor.
- Supply identify-display metadata without moving EVE windows. Phase 5 owns overlay
  rendering and its lifecycle; labels must not pretend application ordinals are
  Windows Display Settings numbers.
- Describe duplicate-model displays, port/dock changes, unavailable EDID data, and
  mirrored displays in the matching/topology scope.
- Deterministic identity/geometry scenarios and read-only native snapshots that
  allow a person or agent to compare expected topology with observed hardware.
- Own display discovery, identity matching, and topology reporting plus their tests.
  Expose placement surfaces and individual match results through Revision 2.
- Resolve saved monitor bindings supplied by Phase 5, which owns parsing/storage.
- Schedule any desktop-visible validation through the shared reservation. Read-only
  data and simulated results must be labeled accurately in cross-lane handoffs.

## Out of Scope

- Moving EVE windows, changing Windows display settings, or changing resolution,
  rotation, scaling, mirroring, or primary-display assignments.
- Assuming any identifier remains permanent across all hardware/driver changes.
- Finished monitor configuration UI or Mac monitor discovery.

## Constraints

- Use the [Revision 2 surface contract](integration-request.md) after its merge.
- Report Windows desktop rectangles in integral physical pixels. Keep active
  raster dimensions and UI scale as separate values.
- Treat fixture observations as deterministic evidence. Use a coordinator slot
  for desktop-visible validation and preserve production settings.

## Success Criteria

- Fixture observations yield immutable descriptors with correct negative origins,
  portrait geometry, mixed scale, reserved work areas, and arbitrary display counts.
- Equivalent reads and enumeration reorder preserve the revision. Changes to the
  active displays, geometry, work area, raster, scale, primary status, or identity
  evidence advance it. Friendly name updates can refresh the snapshot at the same
  revision. Disposed subscriptions receive no subsequent revision events.
- Exact desktop X, Y, width, height and coordinate space yield Missing (zero),
  Resolved (one) or Ambiguous (multiple), independent of model, port and ordinal.
  A work-area change alone does not break restoration. Unreliable mirror mapping
  reports unavailability rather than an ordinary disconnection.
- Verify read-only native snapshots and real mirrors. Supply fixtures to Phases
  4, 3 and 5 and track their integration evidence separately.

## Decisions

- Join supplied geometry and identity by an explicit source key. Use opaque
  runtime IDs scoped to each display source instance and each continuous attachment.
- Treat identity evidence changes as placement-affecting during fixture execution.
- Restore saved assignments independently using an exact match on the display's
  saved desktop position and resolution, regardless of physical monitor identity.
  A changed origin may prevent a match. Retain Missing for exact return; skip
  it before target validation per Phase 5.7c. Ambiguous or unavailable required
  surfaces still block. Phase 3.5 uses one fresh snapshot, not mid-batch reads.
- Q52: Group outputs as one selectable placement surface only when Windows
  topology explicitly confirms a shared desktop surface. Equal bounds alone
  never establish mirroring. Keep unrelated surfaces selectable. Windows
  displays windows placed there on each mirrored output. Verify reliable surface
  mapping on real mirrored hardware; leave an affected surface unavailable with
  an explanation when its mapping cannot be established reliably.

## Open Questions

- Which physical configurations can be checked locally, and which require testers?

