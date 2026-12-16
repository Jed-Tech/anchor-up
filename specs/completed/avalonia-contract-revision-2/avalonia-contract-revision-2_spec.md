# avalonia-contract-revision-2 - Intent and Specifications

## Summary

Contract Revision 2 is the shared checkpoint before Phase 2 resumes, not an
eighth phase. The [roadmap](../../AVALONIA-ROADMAP.md#sequential-delivery)
owns sequencing. This folder owns the checkpoint (Q50): this spec defines its
scope and acceptance, the [contract reference](contracts.md) defines shared
semantics and examples, and the [implementation plan](plan.md) governs execution.

## Problem

Revision 1 describes one layout-wide preset and identity evidence instead of
independent monitor choices restored by desktop bounds. Consumers can read
different display snapshots during one command. Separate phase proposals do not
provide a single testable agreement between settings, preview and placement.

## Scope

Reconcile the numbered decisions with these inputs, which are supporting
references rather than independent contract authorities:

- [Phase 2](../../completed/avalonia-02-monitor-discovery/integration-request.md): current
  surfaces, exact saved bounds and distinct match and availability outcomes.
- [Phase 4](../../active/avalonia-04-adaptive-layouts/integration-request.md): ordered
  slots, sizing and anchor rules shared by preview and placement.
- [Phase 3](../../active/avalonia-03-placement-parity/handoff.md#b1-shared-change-request-contract-revision-2):
  one snapshot per command, eligibility, session changes and observed outcomes.
- [Phase 5](../../active/avalonia-05-workflows-settings/integration-request.md): versioned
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
- Shared sizing examples: natural adjustable widths for usable widths 630,
  640, 650 and 651 are 640, 640, 640 and 641 px respectively for Left/Right
  halves. A 2020 px split gives 1061 px (1060.5 rounded up). At 480 px usable
  height, Up/Down halves request 480 px. Reject nonpositive inputs before
  applying floors. Validate anchor visibility separately even on tiny surfaces.
- Cross-phase examples preserve saved A/B/C order when B is Missing, restore B
  on exact return and retain existing Arrange New reservations. Required
  ambiguous, unavailable or stale targets block effects. Include the Q56 and
  Q57 cases below as distinct validation outcomes.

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
  the [supervised two-display check](../../completed/avalonia-02-monitor-discovery/plan.md#validation-strategy)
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
- Q56 (Option C): For a supported, otherwise valid document, return valid
  monitor entries in relative order, unchanged preferences and a repair finding
  for each invalid entry (including absent bounds). Never classify these as
  Missing. Test mixed valid/invalid and last-entry removal: explicit empty stays
  explicit. Phase 5 owns preservation, repair and notification under 5.2b.
- Q57 (Option A): Schema 2 is the first supported production format. Check the
  version before validating monitor entries. Schema 1 and unknown versions return
  UnsupportedSchema, not corruption or missing settings. No migration, fallback
  reader, automatic overwrite or backup restoration. Phase 5 keeps development
  storage isolated and offers an explicit reset that preserves the original.
- Q58 (Option A): The physical request floor (640 width, 480 height) wins
  independently per axis. For valid adjustable dimensions use an effective
  maximum of `max(axis floor, usable extent - 10)`. The 1040 x 739 preference
  applies only to natural sizing. Do not relax tile spacing or Q54 visibility.
- Pixel convention: use exact ratios, round nonnegative sizes and local offsets
  to nearest pixel with half ties up, then translate to desktop coordinates.
  Round each tile's cumulative offset independently, not a repeated step.
  Derive far-edge origins by subtraction. Preview and placement share results.

## Open Questions

None remaining. Checkpoint implemented, verified, and archived.
