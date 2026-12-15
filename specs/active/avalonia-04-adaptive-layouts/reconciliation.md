# Phase 4 plan reconciliation against merged main (0c534ba)

**Baseline:** `integration/2026-12-15` at `0c534ba` (PR #11 merge, also
`main`). **Scope of this note:** documentation only — no Phase 4 code.
**Gate:** Phase 4 does not start until Phase 2 is accepted and merged.
Revision 2 is shipped and archived
([contracts](../../completed/avalonia-contract-revision-2/contracts.md)).
Phase 2 P2-00–P2-07 merged in PR #11; P2-08 (Q53), P2-09 (acceptance)
and P2-10 (retain / verify merged `main`) remain open. The Q53 fix on
`cursor/q53-virtual-clone-fix` (`be58433`, docs `89f4021`, carried in
PR #12 targeting `integration/2026-12-15`) is not on `main` and still
needs the Windows suite, a fresh review, and Jeff's supervised
Duplicate retry. Nothing here claims a Windows, review, or hardware
run passed.

## Where the Phase 4 documents no longer match main

| # | Phase 4 assumption today | What main (`0c534ba`) actually has | Edit made in this PR |
| --- | --- | --- | --- |
| 1 | Plan: "After Revision 2 and Phase 2 merge" implement. | Revision 2 merged/archived. Phase 2 only partly merged (P2-00–P2-07); Q53/acceptance/retain open (see gate above). | Gate corrected in `plan.md`, spec summary, and this note. |
| 2 | Handoff/plan centre on `ILayoutResolver.Resolve(LayoutRequest)` over `LayoutDefinition` + `NormalizedRect` positions. | `LayoutRequest` is retained only as the transient fixture/private shape ([Rev2 boundary map](../../completed/avalonia-contract-revision-2/contracts.md#boundary-map)). Production seam is `MonitorSelection.Select` → `EffectiveMonitor` (preset, count, capacity, anchors) → Phase 4 `ResolvedTarget[]` → `LayoutResolution.ValidateProjection`. | Production entry point corrected in all four docs; Rev1 resolver kept labelled fixture/private only. |
| 3 | `AdaptiveLayoutResolver` examples (known minimum required, expand-to-minimum, containment, Disallow-overlap = Invalid) read as the target behaviour. | That resolver still exists for fixture/private paths and contradicts Rev2 Resizable rules (decisions 4.2–4.4, 4.7a; Q54/Q55/Q58). No production frame-projection or natural-size function exists in `src/` yet (validation/fit guards do — see row 10) — only independent test vectors in `tests/EveWindowArranger.TestSupport/GeometryVectors.cs` (R2-06/R2-07). | Rev1 results marked historical/fixture-only; new work pointed at `GeometryVectors` + `ValidateProjection`. |
| 4 | "B requires Ready"/engine consumes the resolver result. | `ArrangementEngine` still requires `ExplicitLayoutIntent`, rejects `MonitorIntent`, and `LayoutRequest.Accepts` returns false for `SizingPolicy.Resizable`. `IBatchWindowBackend` exists in contracts with no production implementation. | Noted as Phase 3 wiring after Phase 4, not a Phase 4 deliverable. |
| 5 | Surface input described generically as Phase 2 `MonitorMatchResult`s; per-position Missing findings with partial candidates. | Saved restoration is exact-bounds only via Windows `WindowsMonitorBindingResolver.ResolveSaved` + `MonitorMatchResult.ValidateFor`. `MonitorSelection` skips Missing, then blocks whole-command on Ambiguous/Unavailable (`NoEnabled` ≠ `NoneConnected`). `ValidateProjection` returns empty targets on any blocker. | Input corrected to selection → projection; partial-candidate wording flagged (open question 3). |
| 6 | No named caller supplies saved matches to Core. | `ResolveSaved` has no Core interface and no `src/` caller yet (tests/scripted fake only); Core cannot reference the Windows resolver. The Phase 3/5 composition boundary must supply matches. | Recorded as a dependency for Phase 3/5 wiring. |
| 7 | Phase 2 replay inputs are Lane A/B run artifacts (`windows-5279c78…/native-displays.json`, `nativefixtures-e7c9f2e…/native-fixture.json`, branch `b46f191`, `.tools/avalonia/contracts-…` run dirs). | Those are ignored per-worktree artifacts, not repo inputs. Merged inputs: `DownstreamDisplayFixtures`/`DownstreamDisplayReplayTests` (`avalonia/tests/EveWindowArranger.Windows.Tests/Displays/`, revisions 1–4, no preset projection asserted) and `GeometryVectors` (TestSupport). | Artifact paths marked historical; merged fixture paths named instead. |
| 8 | "Run Contracts against Phase 2 observations" (implies Core tests can consume the Windows downstream fixtures). | `Core.Tests` references only Core + TestSupport; `Windows.Tests` does not reference TestSupport. Cross-project replay location is undecided (open question 6). | Caveat added; Windows-suite replay is Windows-only, not a Linux pass. |
| 9 | Natural size described without a defaults path. | `EffectiveMonitor` for absent intent (`Saved == null`) exposes preset/count but no `WidthPx`/`HeightPx`. Fixed axes have an *effective* size `max(extent, floor)` while saved hidden axes are retained [Rev2 slots](../../completed/avalonia-contract-revision-2/contracts.md#slots-and-geometry). | Defaults/natural-size ownership raised as open question 1. |
| 10 | Geometry/anchors/capacity described as Phase 4 to create from scratch. | `EffectiveMonitor.CapacityFor`/`AnchorFor`, `ResolvedTarget.Fits` (640×480 floor, inclusive anchors, unknown-minimum Resizable rule) and `ValidateProjection` (order, slot count, anchors, policy, per-surface constraint equality) already exist on main. Rev2 distribution formula: `round(i * max(E-size, 10*(N-1)) / (N-1))`, N=1 offset 0. | Plan tasks now say reuse/consume these; do not reinvent or extend Rev1 `AdaptiveLayoutResolver` for production presets. |
| 11 | Settings representation still to be versioned by the Phase 4/5 request; save-reset scope described narratively. | Merged: `MonitorPreset`, `MonitorSettings` (binding, enabled, preset, `WidthPx`/`HeightPx`, count 1–16, `MissingSinceUtc`), `AppSettingsV2`, `SettingsJson` codec, and `SessionReset.AfterCommit` (Local/Global/None). Disk backup/repair publication remains Phase 5. | Request updated to "consume merged contracts"; no second settings model. |
| 12 | Ownership by lanes A/B/C/D; evidence counts (Contracts 25/51) presented as current. | Roadmap sequential model: one lead owns solver/rounding and shared wiring; lane names are historical. Old counts/artifacts pre-date Rev2/main and must be re-run at Phase 4 start. | Lane/evidence wording marked historical; staffing to confirm at start (open question 7). |
| 13 | Mac/desktop-points behaviour implied by Rev1 fixture tests. | Rev2 vectors and floor are Windows-physical-pixels only; `DesktopRect` enforces integral Windows coordinates. Mac spacing/floor/rounding for the production projection is unspecified (Phase 7 deferred). | Scoped as open question 4; do not silently DPI-scale or reuse the 10 px rule for Mac. |
| 14 | Spec scope says pure calculations alone do not complete the phase and integration with Phase 3 is required, while the roadmap gate only requires presets against Phase 2 data (native checks later in Phase 3). | Both wordings exist on main; the merge-gate vs full-acceptance boundary is ambiguous. | Flagged as open question 5. |

## Open questions for Jeff

1. **Absent-intent natural size:** when `Saved == null`, does the
   projection derive natural size from the current work area on each
   command, or does Phase 5 materialize `MonitorSettings` on first
   customization/save? (Affects `WidthPx`/`HeightPx` for defaults.)
2. **Resizable constraints:** who synthesizes the per-surface
   `WindowConstraints` for `ResolvedTarget`s (projection, Phase 3
   engine adapter, or workflow), and with what state/source/reason?
   `ValidateProjection` requires current revision/space/display and
   one equal record per surface; Known/Unknown pass for Resizable,
   Unsupported/MoveOnly block.
3. **Blocked preview:** may preview show presentation-only candidate
   outlines from a projection attempt, or must it show no frames when
   `ValidateProjection` rejects (it returns empty targets)?
4. **Mac scope:** confirm Phase 4 production projection is
   Windows-physical-pixels only, with Mac fractional geometry deferred
   to Phase 7 (Rev1 fixture tests aside).
5. **Completion boundary:** confirm the Phase 4 merge gate is the pure
   projection plus downstream replay evidence, with native correction
   evidence counted at Phase 3 — or state what else Phase 4 must show.
6. **Replay test location:** Core.Tests with TestSupport surface
   tuples, or Windows.Tests downstream replay calling the Core
   projection? (Neither project references the other's fixtures today.)
7. **Staffing:** confirm the roadmap assignment (lead owns solver and
   rounding; worker expands fixtures) and record role/model/environment
   at Phase 4 start. Lane A/B/C/D ownership is superseded.
8. **Q53 gate:** confirm Phase 4 starts only after P2-08 passes on
   Jeff's Windows PC, P2-09 maps acceptance, and P2-10 verifies merged
   `main` — not merely after the Q53 code merges to `integration/2026-12-15`.

Product decisions 4.1–4.8 are unchanged; items 1–8 are seams the
merged contracts leave to Phase 4/3/5 wiring, not new product scope.
