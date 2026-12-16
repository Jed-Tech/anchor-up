# Lane B implementation handoff

[Spec](avalonia-03-placement-parity_spec.md) | [Plan](plan.md) | [Sequential roadmap](../../AVALONIA-ROADMAP.md)

> **Historical input, not execution instructions.** Contract Revision 2 is
> shipped and archived; the B1 request below fed that checkpoint. Follow the
> [sequential roadmap](../../AVALONIA-ROADMAP.md#sequential-delivery) and
> [Phase 3 plan](plan.md). Lane names describe earlier work only.

## Ownership and inputs

Own `src/EveWindowArranger.Windows/WindowControl/`,
`src/EveWindowArranger.Core/Arrangement/`,
`tests/EveWindowArranger.Windows.Tests/WindowControl/` and
`tests/EveWindowArranger.Core.Tests/Arrangement/` under `avalonia/`.
Implement `IWindowBackend` and `IArrangementEngine` using supplied display
snapshots, explicit targets and scripted results. B owns allocation and session
state. C supplies geometry and D sends explicit requests.

## Next checkpoint

The sequential reference and controller runs are historical evidence. B1 is
input to Revision 2. Resume engine work after Phase 4 merges. Keep private builds move-only.
Use A's real snapshots for native parity. Reserve the desktop separately from
live EVE authorization; neither is implied by approval to implement.


## B1 shared change request (Contract Revision 2)

Jeff authorized Phase 3 to coordinate this request. Bundle it with the
[Phase 2 surface request](../../completed/avalonia-02-monitor-discovery/integration-request.md)
and [Phase 4](../avalonia-04-adaptive-layouts/integration-request.md) and
[Phase 5](../avalonia-05-workflows-settings/integration-request.md) at the
[single checkpoint](../../AVALONIA-ROADMAP.md#contract-revision-2).

The current resolver requires a minimum before discovery and `LayoutResolution`
rejects Ready targets with Unknown constraints. `IWindowBackend` cannot request
direct stack order or read it back. Request one coordinated revision as follows:

| Consumers | Proposed contract | Consumer check |
| --- | --- | --- |
| Discovery, layout, engine | One fresh snapshot. Resolve exact desktop bounds and units, group reliable mirrors, omit Missing before validation. | Verify reserved order, negative origins and single acquisition. Block empty, unavailable required, ambiguous or stale targets. |
| Settings, workflow, layout, engine | Carry per-monitor requested pixel sizes and an explicit resizable policy. The 640 x 480 physical floor is fixed, not a preference. | Check natural vs manual sizes, no preview probe and committed changes per 4.8g. |
| Layout resolver, `LayoutResolution`, engine | Allow Ready with unknown minimum only for valid resizable intent and current context. Block unsupported, stale and conflicting evidence. Share anchors for requests and correction. | Test fixture and MoveOnly separation, right/bottom anchors, intentional overlap, permitted overhang and rejected invisible anchors. |
| Engine, fixture and EVE backends | Add an opt-in batch capability separate from `IMoveOnlyWindowBackend`. Support nonactivating resize/move without Z changes, position-only correction guarded by expected source frame, band-preserving restack by ordered identities and fresh observation of order, bands and foreground. Bind operations to current identity and display revision. | Windows: reject stale or released members before effects, detect accepted but ineffective operations, verify stack again after activation. Private move-only runs never call this capability. |
| Engine, progress and result UI | Keep `WindowResult.Intended` and `Observed` distinct; expose the adjusted verification target separately when changed. Preserve per-client status, attempts and reason, with no batch success on failed fit, stack or focus. | Contracts and Headless: show a corrected success and a mixed failure without losing reservations or hiding successful moves. |

Verify shared shapes at Revision 2, actual native behavior in Phase 3 and
application outcomes in Phase 5.

## Acceptance and decisions

- 3.5: Pass the same immutable snapshot from command start through resolution,
  dispatch and verification. Display revision means that snapshot's revision;
  window identity remains live. No mid-batch display reads, subscriptions or
  automatic recovery. Report startup and verification failures for explicit
  retry. Independent Phase 2 display monitoring for other consumers is unchanged.

- 3.1: Verify final geometry, stacking within topmost bands and foreground on
  the last assigned client together. Intermediate activation events are diagnostic,
  not mandatory. The sequential implementation remains the comparison baseline.
- Run the Core test project via the Contracts suite and the Windows project
  via the Windows suite for their respective new tests. Desktop fixture checks
  run separately under the mutex. Preserve distinct fixture, hardware and live
  EVE results, with skipped prerequisites explicit.
- Prefer moving ready clients together, checking geometry concurrently, setting
  stacking directly and activating only the last client. Benchmark verified
  completion against the approved 50% reduction target in the spec.
- Confirmed initial timing is six seconds active per job, four move attempts, two
  physical pixels of tolerance per edge and 100 ms of stable geometry. Carry the
  1040 × 739 legacy visible target separately from Jeff's measured clamp
  (1040 × 739 outer, 1026 × 732 visible, 1024 × 700 client). Use explicit
  Unknown/Unsupported where appropriate.
- 3.2: C and D can preview intended relative positions without measured minima.
  Preview is not proof of fit. Keep actual placement verification independent.
- 3.3: The controller covers the engine checkpoint, not application parity.
  Coordinate with D to verify both All and New separately through real buttons,
  tray actions and global hotkeys in Phase 5. Record results per path.
- Keep fixture effects restricted to the allowlisted run ID, PID, process start
  and window token. Measure final state independently of backend returns.
- 3.4: No minimum detection or caching. Coordinate the 640 x 480 visible physical
  pixel floor and anchor handling with C. D exposes Window Size and results.
  B measures each
  result and corrects position without resizing a stable larger frame (Q55).
