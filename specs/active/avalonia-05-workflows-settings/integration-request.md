# Phase 5: Contract Revision 2 request

Planning input to the [single shared checkpoint](../../AVALONIA-ROADMAP.md#contract-revision-2).
Not a new phase or a claim of implementation. Read with the [decisions](avalonia-05-workflows-settings_spec.md#decisions),
[surface request](../../completed/avalonia-02-monitor-discovery/integration-request.md),
[layout request](../avalonia-04-adaptive-layouts/integration-request.md) and
[placement request](../avalonia-03-placement-parity/handoff.md#b1-shared-change-request-contract-revision-2).

## State crossing the boundary

| State | Required meaning | Lifetime |
| --- | --- | --- |
| Monitor configuration | Absent means adaptive defaults. Present means explicit choices, even when no monitors are enabled. Store exact desktop X/Y/width/height and coordinate space per binding, enabled order, preset, one pixel width/height pair and count 1–16 (default 4). Preserve disabled and missing records. | Versioned settings; no layout-wide preset, per-preset history or per-axis customization flags. |
| Absence tracking (5.7i) | Optional first observed Missing date (UTC) per saved binding. Phase 5 sets it once on a valid Missing result and clears it on exact return, even for disabled records. | Persist only transitions. No timer, usage history, identity change or session reset for metadata updates. |
| Preferences | Independently configured or cleared shortcuts, tray action, startup and logging choices. Saving preferences must not materialize inferred monitor defaults. | Same document, independently resettable. |
| Editor | Keep the draft and last preview in memory across disconnection and hide/restore. Gate both save paths on an available exact match (5.1p). | Tray and shortcuts use committed intent or defaults; reconnect never commits or resets the draft. |
| Effective surfaces | Snapshot revision, runtime IDs, labels, bounds, work areas, primary, scale, mirror availability and individual match results. | Current snapshot only; never persist IDs, numbers or compressed ranks as identity. |
| Layout and results | Ordered binding-relative slots, per-axis anchors, requested frames and actionable findings; engine reports adjusted targets, actual observations, attempts, reasons and terminal state separately. | Preview or command only. No occupancy, game minima or session data on disk. |

## Resolution and execution order

1. Phase 5 loads validated settings. Missing configuration is not a read error.
   Protect unsupported schemas and read failures. Distinguish isolated monitor
   repairs (Q56) from whole-document corruption under 5.2b. Publish changes
   only after save succeeds. Keep storage paths,
   backup rotation and staged OS registration in Phase 5, not the layout engine.
2. For each explicit All/New, Phase 3 obtains one fresh snapshot for the whole
   command. Use the same selection policy for preview, never cached preview
   targets for execution. Phase 2 groups reliable mirrors and resolves bindings.
3. If absent, derive primary then lowest-numbered eligible other with Left/Right
   halves. Otherwise show unmatched new surfaces as Disabled without adding
   them to saved intent. Skip only Missing before validating enabled targets. Preserve
   reserved priority positions. Failed acquisition, ambiguous or unavailable
   required matches, stale inputs or no eligible targets mean zero effects.
   Distinguish deliberate disable-all from enabled but disconnected.
4. Phase 4 supplies natural sizes on initialization, different preset or Reset
   size only (5.1h–l). Share projection and anchor validation with correction.
   Unknown game minima do not block valid resizable intent. Intentional overlap
   and non-anchored overhang are not errors. Never probe clients for preview.
5. Phase 3 owns built-in eligibility and the session. Compare committed placement
   changes per 4.8g: local reset for size/same-capacity preset, global reset for
   capacity/order/enabled changes, none for preferences. Do not classify a
   temporary absence or exact return as a saved edit. Preserve reservations
   across both; Arrange new does not move previously arranged clients merely
   because availability changed (5.7g). No mid-batch topology refresh or auto-retry.
6. Phase 5 presents outcomes without inferring success from dispatch. Keep tray,
   shortcut, startup, notification, activation and directory services injectable
   at the shell boundary. Windows adapters come in Phase 5; no Mac stubs or
   native types in shared payloads.

## Checkpoint fixtures versus later proof

- At Revision 2, agree version/discriminator, validation and failure shapes and
  build all consumers. Exercise absent vs explicit empty, mixed presets, clear
  vs unavailable shortcut, A/B/C with B missing, mirror vs ambiguity, unknown
  sizing, anchored overhang and mixed outcomes using shared deterministic data.
- Before implementation depends on them, specify deterministic pixel tie handling
  and test Arrange new with existing reservations across disconnect and return.
  Use the [Phase 3 Q46 scenario](../avalonia-03-placement-parity/plan.md#remaining-work-in-order).
- Phase 5 checks cleanup on demand, not during arrangement. Require a fresh
  valid Missing result and a known absence of at least 180 days. Failed reads,
  ambiguous and unavailable results cannot establish absence or authorize removal.
  Commit confirmed removals together under 5.2b; preserve all records on failure.
- Phase 5 proves actual persistence, rollback, draft isolation and six native
  invocation paths per the [plan](plan.md#validation-strategy). Phase 6 repeats
  final-package checks. Passing shared fixtures is not desktop acceptance.
