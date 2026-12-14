# Contract Revision 2 — shared reference

**Shipped checkpoint (December 14, 2026).** This is the cross-phase agreement for the
[approved scope](avalonia-contract-revision-2_spec.md). The [plan](plan.md)
defines what to build now. The phase requests linked from the spec explain
the decisions; they are not additional APIs. If a numbered decision conflicts
with this reference, stop and reconcile it before coding.

## Boundary map

Names below identify C# responsibilities in `EveWindowArranger.Core.Contracts`;
extend existing records and interfaces rather than maintaining two public APIs.
The JSON names and values below are the wire format. Use immutable, typed
collections and explicit result states. Keep Windows handles, display routes,
frame conversions and registration tokens out of Core.

| Producer → consumer | Contract after revision | Delivery |
| --- | --- | --- |
| Settings codec → workflow | `SettingsJson.Read/Write`, `AppSettingsV2`, `SettingsResult` | Shared codec now; Phase 5 owns disk recovery and publication |
| Discovery → resolver | `IDisplaySource.GetSnapshotAsync(token)`, `IMonitorBindingResolver.Resolve(ImmutableArray<EvidenceBinding>, snapshot)` and `MonitorMatchResult.ValidateFor` | Shapes, diagnostic evidence and supplied-match validation now; Phase 2 native saved-bounds mapping |
| Workflow → engine | `IArrangementEngine.StartAsync(ArrangeRequest, token)` takes mode and immutable `ArrangementIntent` (`MonitorIntent` or `ExplicitLayoutIntent`), not a preview `LayoutRequest` | Single acquisition and explicit adapters now; Phase 3 scheduling |
| Selection → layout | `MonitorSelection.Select` (`SelectionStatus`, `EffectiveMonitor`) and `LayoutResolution.ValidateProjection`; `LayoutRequest` retains the transient fixture/private `LayoutDefinition` shape | Validate boundary now; Phase 4 projects all presets |
| Engine → backend | `WindowOperationContext` carries captured snapshot and selected display; derive space and revision from it | Adapt existing operations now; Phase 3 implements optional batch effects |
| Engine → workflow | `BatchProgress`, `BatchOutcome`, `WindowResult`, `ArrangementState` | Scripted outcomes now; Phase 3 verification, Phase 5 presentation |

## Saved intent

Example supported document (A and C are stable app-owned keys, not monitor names):

```json
{
  "schemaVersion": 2,
  "monitors": [
    {
      "id": "A", "enabled": true, "preset": "HalvesLeftRight",
      "bounds": {"x":-1920,"y":0,"width":1920,"height":1080,"space":"WindowsPhysicalPixels"},
      "widthPx": 1040, "heightPx": 1040, "count": 4
    },
    {
      "id": "C", "enabled": true, "preset": "DiagonalTiles",
      "bounds": {"x":0,"y":0,"width":1600,"height":900,"space":"WindowsPhysicalPixels"},
      "widthPx": 1280, "heightPx": 739, "count": 4, "missingSinceUtc": "2026-01-01"
    }
  ],
  "preferences": {
    "arrangeAll": {"modifiers":["Control","Alt"],"key":"A"},
    "arrangeNew": null,
    "trayAction": "ArrangeAll", "startWithWindows": false, "detailedLogging": false
  }
}
```

- `AppSettingsV2` contains optional ordered monitor records and required
  preferences. Omit `monitors` for adaptive defaults; `[]` and all-disabled
  records are explicit, not defaults. Do not serialize absence as null or turn
  an invalid collection into absence. Array order defines priority among enabled
  records. Keep disabled and Missing records. Never persist runtime IDs, labels,
  ranks, work areas, computed slots, clients, session history or measured minima.
- `MonitorBinding` = stable nonblank unique key + selected desktop bounds and
  coordinate space. The key joins records to slots, never to hardware. Require
  finite positive extents, valid edges and integral Windows coordinates; signed
  origins are legal. Reject ambiguous duplicate keys or duplicate saved bounds
  as a collection conflict rather than choosing a winner. Identity evidence is
  diagnostic only. Do not quantize Mac desktop points.
- Each record requires enabled state, one of the eight preset names below,
  positive integer requested visible dimensions and integer count 1–16 (initial
  4). Retain unused axes and count. No per-preset history. `missingSinceUtc` is
  an optional UTC calendar date, not part of identity. Only a successful Missing
  transition starts it; clear on exact return, including disabled monitors.
  Phase 5 rechecks Missing after 180 days before confirmed batch Forget. Never
  infer absence from read failure or ambiguity, or delete automatically.
- Preferences default to Ctrl+Alt+A/N, `ArrangeAll`, false, false. Tray choices:
  `ArrangeAll`, `ArrangeNew`, `OpenPanel`. Both shortcut fields are required;
  null means deliberately cleared. Normalize modifier order and key case for
  equality. Validate distinct chords per [5.5b–d](../../active/avalonia-05-workflows-settings/avalonia-05-workflows-settings_spec.md#decisions).
  Registration availability is runtime-only. No configurable game matching.

### Read and write outcomes

Read the envelope before decoding version-specific fields. A missing file is
`Absent`; an I/O or access failure is `Unavailable`. A different integer version
is `UnsupportedSchema`, even if its monitor shape is unintelligible. Neither
failure permits automatic replacement. Offer a preserving, confirmed reset for
unsupported versions only; no schema 1 reader or migration.

For schema 2, validate the document structure and preferences, then decode each
entry independently with a field path and reason. Missing coordinates must not
deserialize as zero. `Valid` returns committed-quality intent. `RepairRequired`
returns a candidate with only bad entries removed, in original order, plus
findings. A bad last entry leaves `[]`. Never treat an invalid binding as Missing.
`Invalid` covers malformed JSON or a document-wide failure with no reliable
candidate. Never guess how to repair ambiguous data. Writes validate strictly;
never silently filter an invalid draft. The codec itself performs no I/O.

Phase 5 preserves the damaged original before selective repair, reports once,
and publishes only after success. Do not roll preferences back from a backup
for entry errors. For confirmed document corruption only, restore a validated
supported backup and inform the user, otherwise offer a preserving confirmed
reset. First save creates identical primary and backup; later saves rotate only
valid outgoing data. Failed preservation, registration or replacement must not
publish a candidate or reset assignments. No recovery operation arranges clients.

## Snapshot and selection

`DisplaySnapshot` has a positive revision and unique runtime surface IDs.
Each `DisplayDescriptor` carries `FriendlyName` (label), nullable `Number`,
`IsPrimary`, `Bounds`, `WorkArea`, `UiScale`, and `UnavailableReason`
(`IsAvailable` computed). Multiple outputs form one surface only with explicit
native confirmation. Coincidence alone is not proof.
Uncertain mapping stays unavailable in a readable snapshot; an acquisition
failure is not an empty successful inventory.

1. For each admitted All/New command, capture committed intent and acquire one
   fresh snapshot in the engine. Busy rejection is not an admitted command.
   Do not use a caller's preview, a startup snapshot or a cached target. Resolve
   and validate against that same object through restore, move, correction,
   stack, focus and observation. No placement subscription or mid-batch reread.
   A later topology change does not trigger abort, retry or rollback by itself.
   Continue live identity, eligibility, cancellation and release checks.
2. Match independently by exact `(x,y,width,height,space)` on desktop bounds,
   not work area, ordinal, scale, hardware or raster. Zero matches → Missing;
   multiple independent matches → Ambiguous; a unique unavailable match →
   Unavailable with reason; one usable match → Resolved in this revision.
   Preserve known uncertain mappings as Unavailable, never manufacture Missing.
3. Absent intent selects the eligible primary then the lowest-numbered eligible
   nonprimary, at most two, using natural `HalvesLeftRight`. Use an ephemeral
   key derived from the exact bounds tuple until customization. Explicit intent
   never falls back; unmatched newcomers are disabled. Preview uses the same
   selection rules with its own snapshot and optional draft, no client probes.
4. Ignore disabled entries for dispatch. Omit Missing before validating targets;
   keep reserved order. Block the whole command before effects on acquisition
   failure, stale context, required Ambiguous/Unavailable, invalid targets or no
   usable selection. Distinguish `NoEnabled` from `NoneConnected`. Retain valid
   unrelated surfaces for editing. Never dispatch partial preview candidates.

## Slots and geometry

`ResolvedTarget` carries `(binding key, zero-based slot index)`, runtime surface,
revision, visible frame, horizontal and vertical anchor sides and coordinates,
and sizing policy. Never use compressed rank or current display ID as slot key.
Use separate projected frames; do not weaken `NormalizedRect`. `Ready` requires
nonempty, unique, current targets. Unknown minimum is allowed only for valid
resizable requests; conflicting or stale information is `NeedsInformation`,
unsupported or impossible geometry `Invalid`. Findings identify binding, slot
when applicable and reason. Neither non-Ready state authorizes effects.

| Preset (wire name) | Width × height | Ordered anchor points |
| --- | --- | --- |
| `Full` | fixed × fixed | top left |
| `HalvesUpDown` | fixed × split | top left, bottom left |
| `HalvesLeftRight` | split × fixed | top left, top right |
| `Corners` | split × split | top left, top right, bottom left, bottom right |
| `HorizontalTiles` | tile × fixed | N top-left points left to right |
| `VerticalTiles` | fixed × tile | N top-left points top to bottom |
| `DiagonalTiles` | tile × tile | N top-left points increasing on both axes |
| `HalvesTiledLeftRight` | split × tile | N left-edge tops down, then N right-edge tops down |

Phase 4 owns one pure projection for preview, requested frames and re-anchoring.
For each Windows axis let E be usable extent, F the floor (640/480), P the
preferred target (1040/739). Reject invalid inputs before limits. Fixed uses E
subject to the request floor. For adjustable axes clamp the positive request
to `[F, max(F,E-10)]`. Natural request is `round(max(P,E*ratio))`, ratio 21/40
for split and 4/5 for tile. Apply only on initialization, different preset or
Reset size, not count changes, reload or Arrange. Limits on projection must not
rewrite saved values. Use physical pixels, never DPI-scaled.

For N=1 use offset zero. Otherwise slot i uses `round(i * max(E-size,10*(N-1)) / (N-1))`
on each distributed axis. Use checked wide arithmetic and round half up locally
before adding signed origins. Right/bottom origins subtract size from the far
boundary. Keep at least 10 px spacing, even with overhang. Test anchor coordinates
against **inclusive** work-area boundaries, not pixel containment. Preserve the
same point on correction; do not recompute the distribution from observed size.
Reject invisible anchors, not overlap, occlusion or non-anchored overhang.

## Effects, assignments and reporting

- Keep explicit fixture, private MoveOnly and production resizable policies
  separate. Require an opt-in `IBatchWindowBackend` distinct from
  `IMoveOnlyWindowBackend`. Define asynchronous operations for nonactivating
  resize/move without Z changes, position-only correction with expected source
  frame, ordered restack within existing bands and fresh observation of ordered
  identities, bands and foreground. Carry captured context, identities, token
  and typed `OperationResult` with evidence and failure reason. Unsupported
  capability blocks dispatch; never emulate it through private MoveOnly.
- Phase 3 assigns oldest first, monitor priority then slot order, cycling and
  stacking later clients above earlier ones within bands. Session reservations
  carry window identity, binding-relative slot, sequence and release state;
  revision is evidence, not identity. Closing leaves a gap. New does not refill
  gaps, move existing clients on reconnect or discard retry reservations. All
  restarts allocation. A manual adjustment releases that client for the batch.
- `SessionReset.AfterCommit(previous, committed)` classifies `ResetScope`:
  `None`, `Local` (with `Bindings`) or `Global`.
  Only successful commits count. Size or same-capacity preset changes restart
  affected monitors at slot one; capacity, enabled membership or priority changes
  reset all. Global wins. Preferences, metadata, drafts, failed writes and
  topology changes reset nothing. No saved edit itself moves windows.
- Preserve intended, optional adjusted and observed frames separately per
  identity, with attempts, terminal status, evidence and reason. Accept stable
  larger dimensions without claiming a clamp, never an undershoot beyond
  tolerance or wrong anchor. No minimum probing or cache. Phase 3 retains
  its [verification budgets](../../active/avalonia-03-placement-parity/plan.md#validation-strategy),
  final order and foreground checks. Publish counts in assignment order, keep
  partial movement visible and never turn failed verification into success.
- Phase 5 consumes one actionable summary per failed or blocked command, not
  per client. No success or recovered-retry alerts. Native services remain
  injected at the shell boundary; private disabled services stay disabled.

## Deterministic acceptance cases

Use these IDs in test names or evidence. At this checkpoint validate payloads,
guards and wiring with scripted collaborators. Expected phase outputs are test
vectors, not proof that native producers or the production algorithms work.

| ID | Input → required result |
| --- | --- |
| R2-01 | Round-trip the example; cleared New stays cleared, configured-but-unavailable All stays configured. Preference-only save omits absent monitors. Empty and all-disabled never infer defaults. |
| R2-02 | Remove A's bounds → repair candidate C with preferences unchanged; remove both → explicit empty. Schema 1 or 3 → unsupported before entry parsing. Malformed JSON → invalid; read denied → unavailable. |
| R2-03 | Primary #3 plus #2 and #1 → 3 then 1; one eligible primary → one. Confirmed duplicate outputs → one destination. Equal bounds without proof never imply a mirror. |
| R2-04 | A/B/C, B Missing → A/C. Visible reorder C/A saves C/B/A. Exact return restores B second; work-area-only change preserves match. Required ambiguity/unavailability blocks; disabled uncertainty does not. |
| R2-05 | Throw on second acquisition. Multiple jobs and scripted corrections use one snapshot; preview probes zero windows. Change source after dispatch: next command alone takes new facts. Stale input or acquisition exception → zero effects. |
| R2-06 | All eight preset orders; N=1,4,16 → split capacities 2,8,32. Width 1600, five horizontal slots, size 1590 → 0,10,20,30,40. Width 1920, seven at 1200 → 0 through 720 by 120. |
| R2-07 | Split widths 630/640/650/651/2020 → 640/640/640/641/1061. Work origin -1920, extent 1601, three tiles of 1200 → -1920,-1719,-1519. Zero size rejected. Boundary anchor passes, one pixel outside fails. |
| R2-08 | Unknown minimum with valid resizable intent → Ready; same unknown in strict fixture → blocked. Private MoveOnly requires explicit assignment and unchanged size; no opt-in batch calls. |
| R2-09 | Four clients on two halves monitors; disconnect second and add fifth → New moves only fifth on first. Exact return → New moves none; All redistributes all five. Size edit → local; diagonal 4 to split 4 → global; preference → none. |
| R2-10 | Right anchor 1600, request 800, settled width 1026 → corrected X=574, even if already 1026. No clamp claim from unchanged size. Wrong final anchor, band drift or denied focus fails; two failures out of twelve → one summary. |
