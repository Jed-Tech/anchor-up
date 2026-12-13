# avalonia-contract-revision-2 - Intent and Specifications

## Summary

Contract Revision 2 is the shared checkpoint before Phase 2 resumes, not an
eighth phase. The [roadmap](../../AVALONIA-ROADMAP.md#sequential-delivery)
owns sequencing. This folder owns the checkpoint (Q50): this spec defines its
scope and acceptance, `contracts.md` will define shared semantics and examples,
and `plan.md` will govern implementation once the scope is settled.

## Problem

Revision 1 describes one layout-wide preset and identity evidence instead of
independent monitor choices restored by desktop bounds. Consumers can read
different display snapshots during one command. Separate phase proposals do not
provide a single testable agreement between settings, preview and placement.

## Scope

Reconcile the numbered decisions with these inputs, which are supporting
references rather than independent contract authorities:

- [Phase 2](../avalonia-02-monitor-discovery/integration-request.md): current
  surfaces, exact saved bounds and distinct match and availability outcomes.
- [Phase 4](../avalonia-04-adaptive-layouts/integration-request.md): ordered
  slots, sizing and anchor rules shared by preview and placement.
- [Phase 3](../avalonia-03-placement-parity/handoff.md#b1-shared-change-request-contract-revision-2):
  one snapshot per command, eligibility, session changes and observed outcomes.
- [Phase 5](../avalonia-05-workflows-settings/integration-request.md): versioned
  per-monitor intent, absent versus explicitly empty configuration, independent
  preferences and separation of drafts from committed requests.

Include executable shared validation, serialization, deterministic cross-phase
fixtures and consumer wiring. Remove obsolete configurable game-filter and
AHK-import contracts and dependencies from Avalonia, not built-in EVE eligibility.

## Out of Scope

Production feature delivery, native hardware acceptance, release packaging,
legacy support and changes to the [archived Phase 1 baseline](../../completed/avalonia-01-foundation/contracts.md).

## Constraints

Preserve fixture isolation and private MoveOnly safeguards. The command boundary
must carry one engine-owned snapshot through resolution and effects. A preview
is not a command snapshot and cannot cause placement.

## Success Criteria

- All projects build without obsolete filter or import dependencies. Affected
  Contracts, Windows and Headless checks report passes, failures and skips.
- Mixed monitor choices round-trip; absent and explicitly empty selections stay
  distinct. Invalid input yields structured failures.
- Counting fixtures verify one fresh acquisition per All/New command and no
  downstream reacquisition. Preview issues no placement calls.
- Fixtures distinguish a confirmed mirror pair plus an independent surface
  (two destinations) from coincident bounds without confirmation (no inferred
  grouping). An uncertain group has an unavailable reason; unrelated surfaces
  remain selectable in a valid snapshot.
- With an 800 px request, both 1500 to 1026 and unchanged 1026 px widths can
  pass at the correct anchor. The latter must not assert clamping. Verify that
  unresolved position errors still fail and multiple failures yield one summary.

## Decisions

- Q50: Keep one authoritative SPAR folder for this shared checkpoint. Preserve
  Phase 1 as historical evidence.
- Q51 (Option B): Deliver contracts and executable boundary checks, not just a
  compiling interface. Phase 2 implements discovery, Phase 4 geometry, Phase 3
  production placement and session behavior, and Phase 5 production UI and storage.
- Q52 (Option A): Require explicit Windows topology evidence of a shared desktop
  surface. Never infer mirroring from equal coordinates or dimensions. Expose
  one configuration per confirmed group. Keep uncertain mappings unavailable,
  not Missing. An unavailable required target still blocks the entire command;
  an unrelated unavailable group does not.
- Q53: Fixtures suffice for this checkpoint, not Phase 2 acceptance. Require
  the [supervised two-display check](../avalonia-02-monitor-discovery/plan.md#validation-strategy)
  on Jeff's computer. Jeff changes display modes; the application only observes.
- Q54 (Option A): For resizable presets, test the assigned anchor point against
  the selected work area, including all four boundaries. Preview, preflight,
  correction and observed verification use the same rule. No minimum visible
  area, title-bar or occlusion test. A point on the right or bottom boundary
  passes; one pixel beyond fails even if much of the frame remains visible.
- Q55 (Option B): Accept stable larger resizable frames at the correct visible
  anchor without proof of clamping. Keep actual dimensions and evidence separate
  from success. Preserve all other verification. Report only actionable failures,
  once per command, never successful accommodations or recovered retries.

## Open Questions

- What rounding and sizing rules apply when the size floor conflicts with a cap?
- How should invalid saved bounds and unsupported schema 1 be presented without
  treating either as a disconnected monitor or silently overwriting data?
