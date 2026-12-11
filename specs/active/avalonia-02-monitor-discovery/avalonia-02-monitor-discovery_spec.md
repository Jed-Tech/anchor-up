# avalonia-02-monitor-discovery - Intent and Specifications

## Summary

Phase 2 of the [Avalonia migration](../../AVALONIA-ROADMAP.md), dependent on phase 1.
Provide trustworthy Windows monitor geometry and identification. Runs as lane A
alongside phases 3-5 after the foundation contract handoff; native integration with
placement is a completion checkpoint. The independent fixture scope is approved.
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
  Expose results through phase 1 contracts so layout, placement, and legacy settings
  migration can use supplied snapshots or substitute resolvers while this lane runs.
- Resolve saved monitor evidence supplied by settings migration; parsing/storage
  remains with phase 5. Shared contract changes go through the coordinator.
- Schedule any desktop-visible validation through the shared reservation. Read-only
  data and simulated results must be labeled accurately in cross-lane handoffs.

## Out of Scope

- Moving EVE windows, changing Windows display settings, or changing resolution,
  rotation, scaling, mirroring, or primary-display assignments.
- Assuming any identifier remains permanent across all hardware/driver changes.
- Finished monitor configuration UI or Mac monitor discovery.

## Constraints

- Use the revision 1 contracts and the Lane A paths listed in the handoff.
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
- Evidence inspection yields deterministic candidates for corroborated identity,
  duplicate models, port changes, and legacy names. Missing and ambiguous evidence
  never restores a binding automatically.
- Phase acceptance includes native snapshot evidence and a handoff to B and D
  after discovery and restoration policy are ready for integration.

## Decisions

- Join supplied geometry and identity by an explicit source key. Use opaque
  runtime IDs scoped to each display source instance and each continuous attachment.
- Treat identity evidence changes as placement-affecting during fixture execution.
- Expose evidence for review while the automatic restoration policy is pending.

## Open Questions

- Which identity signals support automatic restoration, and which require explicit
  reassignment? Recommend refusing ambiguous matches rather than guessing.
- Should mirrored outputs be presented as one logical placement surface, or should
  arrangement be unavailable for that topology in the first release?
- Which topology changes can safely refresh metadata while idle, and which must
  invalidate a running batch? Preserve the current stop-on-change behavior as the
  initial baseline for placement-affecting changes.
- Which physical configurations can be checked locally, and which require testers?

