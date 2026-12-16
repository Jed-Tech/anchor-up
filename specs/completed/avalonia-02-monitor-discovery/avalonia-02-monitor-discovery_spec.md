# avalonia-02-monitor-discovery - Intent and Specifications

## Summary

Phase 2 of the [Avalonia migration](../../AVALONIA-ROADMAP.md) supplies the same
Windows desktop facts to Phase 4 placement geometry and Phase 5 presentation.
Jeff accepted the [Revision 2](../avalonia-contract-revision-2/contracts.md#snapshot-and-selection)
implementation on `integration/2026-12-15` at `3f90915` on December 15, 2026.
The [acceptance review](p2-09-acceptance.md) maps all eight criteria to
tests and hardware observations. [Closeout](p2-10-closeout.md) records
the remaining integration checks.

## Problem

The private two-display workflow cannot establish production monitor intent.
Device names and numbers can change, several outputs may share one desktop,
and a failed read can look like disconnection. Confusing these cases can send
clients to the wrong surface or falsely mark a saved configuration absent.

## Scope

- Read-only discovery of active desktop displays, primary status, pixel bounds,
  work areas, scaling, and relative layout, including negative origins.
- Distinguish desktop pixel dimensions from UI logical dimensions. Physical size
  in inches is not required for placement.
- Use available route and hardware evidence to explain topology and attachment,
  never to substitute for saved bounds. Report per-surface uncertainty separately
  from inventory acquisition failure.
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
- Reserve the desktop for supervised validation. Distinguish fixtures from
  native observations in all evidence and downstream handoffs.

## Out of Scope

- Moving EVE windows, changing Windows display settings, or changing resolution,
  rotation, scaling, mirroring, or primary-display assignments.
- Assuming any identifier remains permanent across all hardware/driver changes.
- Finished monitor configuration UI or Mac monitor discovery.
- Preset projection, native placement or session reset, settings writes, cleanup,
  shell activation, legacy migration and changes to private MoveOnly safeguards.

## Constraints

- The [integration request](integration-request.md) and [Lane A handoff](handoff.md)
  are historical. Use the shipped contracts and sequential roadmap.
- Report Windows desktop rectangles in integral physical pixels. Keep active
  raster dimensions and UI scale as separate values.
- Discovery never mutates settings, assigns clients, starts arrangement or resets
  session history. Independent preview uses its own snapshot and no client probes.

## Success Criteria

All criteria below passed within the [verified scope](p2-09-acceptance.md).

- Fixture observations yield immutable descriptors with correct negative origins,
  portrait geometry, mixed scale, reserved work areas, and arbitrary display counts.
- Equivalent reads and enumeration reorder preserve the revision. Changes to the
  active displays, geometry, work area, raster, scale, primary status, identity
  evidence, number or availability advance it. Friendly name updates can refresh
  at the same revision. Disposed subscriptions receive no further notifications.
- **L2:** Absent intent selects the eligible primary then at most one eligible
  secondary (lowest number), with natural `HalvesLeftRight` and ephemeral
  bounds keys. Leave others disabled. Multiple eligible primaries or competing
  secondaries with a missing number or tied minimum yield `NeedsInformation`.
  A sole secondary needs no number. Never persist defaults implicitly. Explicit
  empty or disabled intent never falls back; unmatched newcomers stay disabled.
- **L3:** Match each valid binding by exact full desktop `(X, Y, width, height, space)`.
  Zero matches = `Missing`; one usable = `Resolved`; one unreliable = `Unavailable`
  with reason; multiple independent matches = `Ambiguous`. Results pass
  `MonitorMatchResult.ValidateFor`. Invalid saved bounds are not absence.
  Taskbar, scale, raster, port, name, number and hardware cannot replace that tuple.
- **L4:** Publish explainable numbers and availability reasons. A confirmed mirror
  has one number and one selectable surface. Keep other reliable surfaces editable
  when one mapping is uncertain. Direct and subscribed failures are distinguishable
  from successful empty reads; neither failure nor uncertainty proves absence.
- Ignore disabled entries for dispatch. Omit enabled `Missing` entries before
  target validation: A/B/C becomes A/C, with B reserved for exact return. Distinguish
  `NoEnabled` from `NoneConnected`. Required ambiguity or unavailability, failed
  acquisition, stale input, invalid targets or no usable selection block all effects.
- Each admitted All/New uses one fresh engine snapshot throughout, never preview
  data or a mid-batch reread. Topology alone causes no abort, retry or rollback.
- **Q53:** Pass the [reserved, supervised three-stage check](plan.md#validation-strategy)
  on Jeff's two monitors. Supply replayable surface and selection facts to Phase 4.

## Decisions

- Join supplied geometry and identity by an explicit source key. Use opaque
  runtime IDs scoped to each display source instance and each continuous attachment.
- A surface number is for presentation and defaults, not Windows Settings parity
  or saved identity. Full bounds drive restoration and the diagram; current work
  area drives placement. The stable saved binding key, user priority and zero-based
  preset slot index are distinct from each other and from the runtime ID and number.
- Restore saved assignments independently using an exact match on the display's
  saved desktop position and resolution, regardless of physical monitor identity.
  A changed origin may prevent a match. Retain Missing for exact return; skip
  it before target validation per Phase 5.7c. Ambiguous or unavailable required
  surfaces still block. Phase 3 decision 3.5 uses one fresh snapshot, not
  mid-batch reads.
- Q52: Group outputs as one selectable placement surface only when Windows
  topology explicitly confirms a shared desktop surface. Equal bounds alone
  never establish mirroring. Keep unrelated surfaces selectable. Windows
  displays windows placed there on each mirrored output. Verify reliable surface
  mapping on real mirrored hardware; leave an affected surface unavailable with
  an explanation when its mapping cannot be established reliably.

## Verified scope and limits

For two active targets exposed through different source views but one
primary GDI desktop, the reader uses virtual-aware database sizing and
query between active-route reads. It requires Clone topology, exact
distinct target membership, coherent sources and matching desktop modes.
The standard-mode comparison is diagnostic only. This path passed both
automatic rollback and manual return on Jeff's two-panel setup. Mixed
clone/extend subgroups and other drivers remain unverified.

Full bounds restore bindings even when taskbar work areas are still
settling. Consumers use the latest work area for placement. There are
no open Phase 2 product decisions.
