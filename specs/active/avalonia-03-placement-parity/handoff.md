# Lane B implementation handoff

[Spec](avalonia-03-placement-parity_spec.md) | [Plan](plan.md) | [Wave coordination](../../AVALONIA-WAVE-1.md)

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
underway. Coordinate request policy,
anchor and adjusted fit with C, settings and outcomes with D, and backend
capabilities and wiring with the coordinator. Keep private builds move-only.
Use A's real snapshots for native parity. Reserve the desktop separately from
live EVE authorization; neither is implied by approval to implement.


## B1 shared change request (Contract Revision 2)

Jeff authorized Phase 3 to coordinate this request. Bundle it with the
[Phase 2 surface request](../avalonia-02-monitor-discovery/integration-request.md)
and Phase 4–5 requests at the [wave checkpoint](../../AVALONIA-WAVE-1.md).
No separate Phase 3 revision or settings migration. Consumer agreement pending.

The current resolver requires a minimum before discovery and `LayoutResolution`
rejects Ready targets with Unknown constraints. `IWindowBackend` cannot request
direct stack order or read it back. Request one coordinated revision as follows:

| Consumers | Proposed contract | Consumer check |
| --- | --- | --- |
| Discovery, layout, engine | Resolve available surfaces once against the fresh command snapshot. Saved desktop bounds are restoration intent, not the work area or a persistent runtime ID. Treat reliably mapped mirrors as one surface. | Contracts and Windows: reject unavailable, ambiguous, missing and stale targets at startup; exercise negative origins and mirror groups. Verify a single acquisition across all layers. |
| Settings, workflow, layout, engine | Carry an optional resizable request policy from settings to `LayoutRequest`. Default missing settings to 640 x 480 physical visible pixels on this path. Reject lower values per axis. Absence of the policy on legacy requests retains existing semantics. | Headless: old settings load, raised width and height round-trip independently, reset works, preview needs no probe. |
| Layout resolver, `LayoutResolution`, engine | Allow Ready with unknown minimum only for an explicit valid resizable policy and current display context. Keep unsupported, stale and conflicting evidence blocked. Return the anchor per axis with the target; use the same anchor math for floor expansion and measured enlargement. | Contracts: distinguish unknown with/without policy, known fixtures and MoveOnly. Check right/bottom anchoring, overflow, disallowed overlap between distinct slots and intentional RepeatAndStack. |
| Engine, fixture and EVE backends | Add an opt-in batch capability separate from `IMoveOnlyWindowBackend`. Support nonactivating resize/move without Z changes, position-only correction guarded by expected source frame, band-preserving restack by ordered identities and fresh observation of order, bands and foreground. Bind operations to current identity and display revision. | Windows: reject stale or released members before effects, detect accepted but ineffective operations, verify stack again after activation. Private move-only runs never call this capability. |
| Engine, progress and result UI | Keep `WindowResult.Intended` and `Observed` distinct; expose the adjusted verification target separately when changed. Preserve per-client status, attempts and reason, with no batch success on failed fit, stack or focus. | Contracts and Headless: show a corrected success and a mixed failure without losing reservations or hiding successful moves. |

Coordinator to confirm the shared revision and run affected consumer checks;
C to confirm anchor representation and fit handling; D to confirm settings
compatibility and outcome display. No change to overlap defaults is requested.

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
  pixel floor and anchor handling with C. D exposes independent increases only,
  reset to defaults and fit failures. B measures each
  result and corrects position without resizing after confirmed enlargement.
