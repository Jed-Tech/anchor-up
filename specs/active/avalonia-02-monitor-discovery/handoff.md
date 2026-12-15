# Lane A handoff for SPAR planning

**Looking for current work?** Read the [Phase 2 dev-manager handoff](dev-manager-handoff.md).

> **Historical Revision 1 evidence, not execution instructions.** The
> [roadmap](../../AVALONIA-ROADMAP.md#sequential-delivery) supersedes parallel lanes.
> Follow the [shipped contract](../../completed/avalonia-contract-revision-2/contracts.md#snapshot-and-selection)
> and [Phase 2 plan](plan.md). Restore by exact desktop bounds and space, not
> hardware evidence. A failed poll is not an empty inventory. A topology change
> alone never aborts a batch. The observations below do not satisfy Q53.

[Spec](avalonia-02-monitor-discovery_spec.md) · [Historical wave coordination](../../AVALONIA-WAVE-1.md)

## Ownership and inputs

Own `src/EveWindowArranger.Windows/Displays/` and
`tests/EveWindowArranger.Windows.Tests/Displays/` under `avalonia/`.
Implement revision 1 `IDisplaySource` and `IMonitorBindingResolver`.
B consumes physical geometry and revisions. D consumes descriptors for labels
and overlays, and supplies saved evidence for matching. Display selection is
stored by the consumer as binding intent.

## Independent work after approval

1. Build a lane-local mapping seam from supplied Windows observations to
   descriptors. Cover integral physical bounds, negative origins, portrait,
   unequal raster sizes, reserved work area, mixed scaling and display counts
   other than two. Join geometry and identity evidence explicitly. Keep runtime
   IDs session-scoped, with display identity evidence as a separate value.
2. Implement deterministic matching tests with corroborated evidence, duplicate
   models, changed ports, absent evidence and a legacy device name. Exercise
   S03–S06 or equivalent lane-local facts. Reorder input and verify the outcome
   and candidate set stay equivalent. Missing or ambiguous results leave the
   binding unresolved.
3. Read the active Windows topology and publish immutable snapshots. Test that
   equivalent reads or enumeration reorders retain the revision, placement-
   affecting changes advance it, and disposed subscribers receive no further
   notifications. Send B a revision change it can use to stop an active batch.
4. With lane-local read-only diagnostics, capture expected and observed topology,
   source of identity fields, revision and coordinate units. Preserve ambiguity
   and unavailable evidence. Schedule evidence collection that requires an
   operator to change the hardware setup in a reserved desktop slot.

## Acceptance and decisions

The concrete shared-contract proposal and consumer acceptance checks are in the
[integration request](integration-request.md) for Contract Revision 2.

- Run the Windows suite for deterministic and read-only native checks. Report
  attached monitors, OS, scale and geometry cases observed. Phase 1 recorded two
  1920 × 1080 displays. Mixed DPI, docks, identical panels and mirrors require
  separate evidence when available. Hand actual snapshots and binding results
  to B and D for integration.
- Saved assignments should restore independently when a display's desktop
  position and resolution exactly match the saved values, regardless of physical
  identity. Preserve Missing for exact return and skip it before validation.
  Ambiguous required matches block. Revision 1 does not restore automatically.
- Present mirrored outputs as one selectable placement surface, subject to
  reliable mapping. Verify on real mirrored hardware; an affected surface whose
  mapping cannot be established reliably is unavailable with an explanation.
- Phase 2 supplies revisions and failures. Phase 3 decision 3.5 uses one fresh command
  snapshot without mid-batch display reads or automatic replanning.
- Revision 1 has no explicit topology capability status on a snapshot. If
  mirror policy requires a surfaced unavailable reason for a readable snapshot
  or a grouped physical-target representation, bring A, B and D to the
  coordinator before changing that contract. D owns visible identify overlays.

## Read-only native implementation

`WindowsDisplaySource.CreateNative()` supplies `IDisplaySource` on Windows 10
1703 or later. Direct reads revalidate the snapshot. Subscriptions start a
500 ms background poll and the last disposal stops it. A failed poll advances
a populated snapshot to an empty revision and retires its old IDs. Recovery
publishes a new revision and IDs. An observed panel replacement on an existing
route also retires the previous ID. Direct read errors propagate to the caller.
Callbacks may run on the polling thread. Phase 5 should marshal UI updates to
its dispatcher independently of Phase 3's fixed command snapshot.

Display Configuration supplies active source/target routes, monitor paths,
friendly names, connector hints, and raw hexadecimal EDID model IDs when
Windows marks them valid. This API does not supply serials. Monitor bounds,
work areas and primary status come from `GetMonitorInfoW` in a temporary
per-monitor DPI-aware thread context. The active raster refers to the desktop
source in physical pixels. The shell reports each monitor's scale separately.
Repeated route reads and source-mode comparisons guard against mixed snapshots
during transitions. [Display Configuration query](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-querydisplayconfig) · [Target evidence](https://learn.microsoft.com/en-us/windows/win32/api/wingdi/ns-wingdi-displayconfig_target_device_name) · [Monitor geometry](https://learn.microsoft.com/en-us/windows/win32/api/winuser/ns-winuser-monitorinfo) · [Monitor scale](https://learn.microsoft.com/en-us/windows/win32/api/shellscalingapi/nf-shellscalingapi-getscalefactorformonitor)

Clone routing with a valid geometry join yields desktop surface descriptors with
physical identity omitted. Distinct source names on coincident surfaces also
suppress identity. Inconsistent geometry and route observations fail the read.
Automatic restoration was disabled in this Revision 1 observation.

On Windows 10 build 19045, the opt-in suite read two BenQ GL2480 panels at
1920 × 1080 and 100% scale. The primary was at `(0, 0)` and the secondary at
`(1920, 0)`. Both reported work areas equal to their bounds. Both had device
paths and matching EDID model IDs, with serials unavailable. The resolver
reported two candidates for each binding and left both unresolved. Repeated
reads retained revision 1. The run captured the values and candidate evidence
with device paths redacted in `windows-5279c78ea4354c43a1890cfafcd894df/data/native-displays.json`
under the worktree's `.tools/avalonia/` directory. Clone routing, mixed scale,
topology transitions, and read failure recovery were exercised with fixtures.
