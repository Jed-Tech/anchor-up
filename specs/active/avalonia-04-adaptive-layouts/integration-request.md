# Phase 4 fixed preset layouts: Contract Revision 2 request

**Status:** Product decisions [4.1-4.8](avalonia-04-adaptive-layouts_spec.md) are
settled. The [shared checkpoint](../../AVALONIA-ROADMAP.md#contract-revision-2)
has shipped (see the [Revision 2 contracts](../../completed/avalonia-contract-revision-2/contracts.md)):
this request now records the remaining Phase 4 inputs against those merged
contracts, not an open contract negotiation or a native acceptance record.
Reconciled against merged main (`0c534ba`) in the
[reconciliation note](reconciliation.md). Reconcile any remaining seam with
the [Phase 2 surface request](../../completed/avalonia-02-monitor-discovery/integration-request.md)
and [Phase 3 placement request](../avalonia-03-placement-parity/handoff.md).

## Changes to earlier assumptions

- Use per-monitor Window Size as agreed in Phase 3.2 (merged as
  `MonitorSettings.WidthPx`/`HeightPx`). The internal request floor remains
  640 x 480 visible physical pixels, independent per axis and never DPI-scaled.
  Do not add a second pair of minimum controls.
- On the Windows resizable preset path, overlap is intentional. Check that the
  assigned anchor stays visible on its selected work area, not that every edge
  is contained. Apply this to both preflight and observed verification. No
  overlap toggle, warning or failure solely for an intersection or overhang.
- Tiling uses fixed positions. Neither preview nor layout resolution depends on
  discovering clients. Arrivals do not reflow existing windows.

## Shared data and ownership

**Phase 2 - surface resolution.** No new restoration rule. Bind each selection
by exact saved desktop bounds and coordinate space
(`WindowsMonitorBindingResolver.ResolveSaved`, guarded by
`MonitorMatchResult.ValidateFor`), then use its current work area for geometry.
Treat a reliably mapped mirror group as one surface — pending the open Q53
hardware check. Exclude Missing before target validation (via
`MonitorSelection.Select`), retaining saved order for exact return. Fail
before effects on failed acquisition, empty selection, ambiguous or unavailable
required surfaces or stale input.

**Phase 5 - settings and preview.** The versioned representation is merged:
ordered `MonitorSettings` records (binding, enabled, preset, shared pixel
width and height, one integer count 1-16 initial 4, optional missing date)
in `AppSettingsV2` via the `SettingsJson` codec; absent monitors (defaults)
stay distinct from explicit empty/all-disabled. Phase 4 consumes this shape —
do not design a second one. Retain unused values across preset switches and
reloads. Never persist calculated rectangles, occupancy, session assignments,
measured minima or per-preset sizing history. Only monitor priority is
editable; derive position order from the preset. Phase 5 still owns disk
recovery/publication and preview rendering.

| Preset | Editable size | Positions in assignment order |
| --- | --- | --- |
| Full | Neither | One whole work area |
| Halves up/down | Height | Top, bottom |
| Halves left/right | Width | Left, right |
| Corners | Both | Top left, top right, bottom left, bottom right |
| Horizontal tiles | Width | N left to right |
| Vertical tiles | Height | N top to bottom |
| Diagonal tiles | Both | N top left to bottom right |
| Halves tiled left then right | Both | N down the left, then N down the right |

Use the whole work-area extent for noneditable axes. Show `# of clients` only
for tiling; for split tiling show `# of clients per column` and total capacity
2N. Preview every intended position, even when empty. Do not promise final
dimensions. Keep intended, adjusted and observed outcomes distinguishable.

**Phase 4 - geometry.** Supply ordered slots with stable binding-relative IDs
(`SlotKey(bindingId, index)`), the resolved surface and snapshot revision,
visible-frame bounds and per-axis anchors (4.7a). Production input is the
effective selection: emit exactly one `ResolvedTarget` per selected slot, in
selection order, reusing merged `EffectiveMonitor` capacity/anchors, and let
`LayoutResolution.ValidateProjection` accept or reject the bundle (empty
targets when blocked). Revision 1 `NormalizedRect` rejects overhang; represent
preset intent separately from projected frames rather than clipping or
weakening Revision 1 validation. Share one calculation between preview,
placement and position-only correction. Keep allocation out of the resolver.

Expose a pure natural-size calculation per 4.1a and 4.6c. Apply it to adjustable
axes on initialization, different preset or Reset size, never merely on reload,
count edits or arrangement. Use 52.5% for split width/height and 80% for tiled
axes (split tiling 52.5% x 80%), preferring 1040 x 739 before limits.

Reject invalid dimensions before applying the floor. Cap adjustable dimensions
at `max(axis floor, usable extent - 10 px)` per Q58. Use 4.1a rounding. For multiple
tiles distribute the remaining extent over N-1 intervals, independently per
distributed axis, with at least 10 px between origins. A single tile starts at
its assigned anchor without division. Preserve size when spacing causes an
overhang. Return actionable findings for invalid or invisible anchors.

**Phase 3 - engine and native placement.** Use one fresh snapshot per explicit
command, without mid-batch rereads. A valid resizable request needs no known
EVE minimum. Keep unsupported or conflicting evidence blocked and preserve
separate fixture and MoveOnly semantics. Preserve stable larger frames per
client; correct position only against the original anchor. Retain identity,
cancellation, manual release, retry, stack-band and final focus checks. Report
observed failures even after partial movement. (On `main` the engine still
accepts only explicit fixture/MoveOnly intent and `IBatchWindowBackend` has
no production implementation; wiring `MonitorIntent` is Phase 3 work after
Phase 4, per the reconciliation note.)

Allocate oldest first through all slots in monitor priority order, then repeat
and stack. Preserve reservations and gaps on Arrange new. Compare old and new
saved intent to determine which clients are new again. Saving never moves
windows. Both commands remain subject to eligibility, including disable-all.

| Saved change | Next Arrange new |
| --- | --- |
| Window Size or same-capacity preset | Restart only affected monitors from their first slots in preserved order |
| Effective capacity, priority or enabled surfaces | Restart all assignments as Arrange all |
| Unrelated preferences | Retain the session |

## Acceptance checks by phase

- **Contracts:** Cover all eight orders and anchors, counts 1, 4 and 16,
  negative origins, odd extents, mixed scales and reserved areas. Verify the
  spec's 1600 px overhang and seven-slot examples, unknown sizing with and
  without resizable policy, stale inputs and blocked surfaces before effects.
  Reuse the merged R2-06/R2-07 `GeometryVectors`, `ValidateProjection` cases,
  and downstream replay surfaces (Windows.Tests; see reconciliation note for
  the cross-project location caveat) as independent expected values.
- **Headless:** Round-trip mixed selections and hidden dimensions. Switch from
  four diagonal positions to eight split positions and back through Full with
  the same stored count. Verify empty preview, each reset scope, no movement
  on save and equivalent command behavior through Phase 5 entry points.
- **Windows:** Check distinct enforced sizes, anchor correction, allowed
  overhang, rejected invisible anchors, repeated slots, manual adjustments and
  closure gaps. Verify actual frames, stacking and focus independently in a
  reserved desktop slot. Keep simulated, native fixture and live EVE results
  separate. The active lead owns integration; Phase 3 verifies native placement
  and Phase 5 verifies workflow behavior after the Phase 4 calculations merge.
