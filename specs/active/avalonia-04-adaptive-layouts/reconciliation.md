# Phase 4 reconciliation

PR #22 completed the Phase 2 prerequisite on `main` at `2a7eefa`.
The [decision packet](decision-packet.md) records Jeff's choices and
the remaining planning steps. Phase 4 implementation awaits approval.

## Historical comparison at `0c534ba`

This table explains the original planning changes. The decision packet
supersedes question statuses from that comparison.

| # | Original assumption | Evidence at the time | Planning response |
| --- | --- | --- | --- |
| 1 | Phase 4 follows Revision 2 and Phase 2. | Both are now archived. Q53 passed on Jeff’s two-panel setup. | Q8 is satisfied at `2a7eefa`. |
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

Q2, Q3 and Q6 are **pending Dev Manager discussion**. Review Resizable
constraints, blocked preview behavior and replay test ownership with Jeff.
Q1, Q4, Q5, Q7 and Q8 are decided. Use the [recorded decisions](decision-packet.md#summary-of-recommendations-and-recorded-decisions)
when reconciling the plan. Product decisions 4.1–4.8 remain unchanged.
