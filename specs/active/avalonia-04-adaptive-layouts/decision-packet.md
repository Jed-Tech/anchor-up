# Phase 4 decision packet — answers needed from Jeff

**Status:** Decision packet only. No Phase 4 implementation has started.
Jeff walked through Q1–Q8 on 2026-12-15; decisions recorded below are
Q1 = A, Q2 = skipped (pending Dev manager discussion), Q3 = skipped,
Q4 = A, Q5 = A, Q6 = skipped, Q7 = A, Q8 = A. Q2, Q3, and Q6 remain
open. Recording these answers does not start Phase 4 and does not edit
`plan.md` or the spec (see checklist item 2).
**Baseline:** `integration/2026-12-15` at `eace110` (tip or later).
**Inputs read:** [reconciliation.md](reconciliation.md) (14-row mismatch
table, rows 1–14, and 8 open questions), [plan.md](plan.md),
[avalonia-04-adaptive-layouts_spec.md](avalonia-04-adaptive-layouts_spec.md),
[handoff.md](handoff.md), [integration-request.md](integration-request.md),
and the shipped Revision 2 contracts
([contracts.md](../../completed/avalonia-contract-revision-2/contracts.md)
plus the merged code it describes under `avalonia/src/EveWindowArranger.Core/`).

**Gate (unchanged):** Phase 4 *implementation* does not start until
Phase 2 is accepted and merged — see the start checklist at the end of
this packet. Phase 3 B2+ code stays after Phase 4. This packet, and a
future edit of `plan.md`/`spec.md` recording Jeff's answers, are
preparation only; they do not start Phase 4.

**Non-claims:** Nothing here claims any Windows suite, review, or
supervised hardware result has passed. The Phase 2 Windows run (Q53
suite, fresh review, and supervised Duplicate retry on Jeff's PC) is
still to run later today, per the Phase 2 records. Linux results
recorded in the Phase 2 plan are not Windows or hardware evidence.

## How Jeff answers

For each question Q1–Q8 below: confirm the recommendation, pick a
different option, or amend it in your own words. After the answers, the
lead updates `plan.md` and the spec in a follow-up docs change and only
then plans implementation. Until then, `plan.md` and the spec stay
exactly as reconciled — this packet does not edit them. Product
decisions 4.1–4.8 in the spec are settled and are not reopened here;
Q1–Q8 are seams the merged Revision 2 contracts leave to Phase 4/3/5
wiring (reconciliation.md, closing note).

**Recorded 2026-12-15 (walkthrough, one question at a time):**
Q1 = A, Q2 = skipped pending Dev manager discussion, Q3 = skipped,
Q4 = A, Q5 = A, Q6 = skipped, Q7 = A, Q8 = A. Each question section
below carries its recorded decision under its recommendation. Skipped
questions keep their recommendation as a proposal only — not a
decision — until Jeff answers.

## What the shipped Revision 2 contracts already decide

These facts constrain every option below. They are in merged code on
this branch, not proposals:

- **Production seam:** caller supplies exact-bounds
  `WindowsMonitorBindingResolver.ResolveSaved` matches →
  `MonitorSelection.Select` → `EffectiveMonitor` (preset, count,
  capacity, anchors) → Phase 4 `ResolvedTarget[]` →
  `LayoutResolution.ValidateProjection`. Rev1
  `ILayoutResolver`/`LayoutRequest`/`AdaptiveLayoutResolver` remains
  fixture/private only and must not be extended for production presets
  (reconciliation rows 2–3).
- **Already merged, to reuse not reinvent:**
  `EffectiveMonitor.CapacityFor`/`AnchorFor`,
  `ResolvedTarget.Fits` (640×480 floor on Windows, inclusive anchors,
  unknown-minimum Resizable rule), and `ValidateProjection` (exact
  slot count/order, anchor sides, `SizingPolicy.Resizable` only, one
  equal constraint record per surface, empty targets on any blocker)
  in `avalonia/src/EveWindowArranger.Core/Contracts/Layouts.cs` and
  `MonitorSelection.cs` (reconciliation row 10).
- **Not yet in `src/`:** no production frame-projection or
  natural-size function exists yet. Only independent test vectors in
  `avalonia/tests/EveWindowArranger.TestSupport/GeometryVectors.cs`
  (R2-06/R2-07) do. Phase 4 creates the one pure projection the plan
  describes, checked against those vectors.
- **Distribution formula (Rev2):**
  `round(i * max(E-size, 10*(N-1)) / (N-1))`, N=1 offset 0; natural
  size `round(max(P, E*ratio))` (split 21/40, tile 4/5; preferred
  P = 1040×739) clamped to `[F, max(F, E-10)]`; fixed axis effective
  size `max(E, F)`. See contracts.md § Slots and geometry.
- **Selection rules:** `MonitorSelection` skips `Missing`, blocks the
  whole command on `Ambiguous`/`Unavailable`, distinguishes `NoEnabled`
  from `NoneConnected`, and returns empty monitors on any blocker.
  Absent intent (`Saved == null`) yields at most the eligible primary
  plus the lowest-numbered eligible secondary, preset
  `HalvesLeftRight`, count 4, with an ephemeral bounds-derived key —
  and no `WidthPx`/`HeightPx` (reconciliation rows 5, 9).
- **Engine boundary today:** `ArrangementEngine` still accepts only
  explicit fixture/MoveOnly intent and `IBatchWindowBackend` has no
  production implementation. Wiring `MonitorIntent` belongs to Phase 3
  after Phase 4 (reconciliation row 4) — Phase 4 must not claim native
  placement.
- **Settings today:** `MonitorSettings` (binding, enabled, preset,
  `WidthPx`/`HeightPx`, count 1–16, `MissingSinceUtc`), `AppSettingsV2`,
  `SettingsJson`, and `SessionReset.AfterCommit` are merged. Phase 4
  consumes them; it must not design a second settings model
  (reconciliation row 11).

## Summary of recommendations and recorded decisions

| # | Question (short) | Recommendation in one line | Jeff decision (2026-12-15) | Gate effect |
| --- | --- | --- | --- | --- |
| Q1 | Absent-intent natural size | Derive ephemerally per command/preview; materialize only on explicit customization/save (Phase 5) | **A — decided** | Confirmed; still gated by checklist item 1 |
| Q2 | Resizable constraints | Phase 4 projection synthesizes one `Unknown` record per surface | **Skipped — pending Dev manager discussion** (recommendation not decided) | Open; needs Jeff answer before Phase 4 implementation |
| Q3 | Blocked preview | Separate presentation-only outlines; dispatch only on `Ready`; no frames for blocked surfaces | **Skipped** (recommendation not decided) | Open; needs Jeff answer; Phase 5 rendering follows later |
| Q4 | Mac scope | Phase 4 production projection is Windows-physical-pixels only; Mac deferred to Phase 7 | **A — decided** | Scope guard confirmed |
| Q5 | Completion boundary | Merge gate = pure projection + replay; native correction evidence counted at Phase 3; merge ≠ acceptance | **A — decided** | Wording fix in spec/plan after all answers complete |
| Q6 | Replay test location | Split: Core.Tests owns solver vs vectors; Windows.Tests owns downstream replay to projection | **Skipped** (recommendation not decided) | Open; needs Jeff answer; both suites reported separately if A later chosen |
| Q7 | Staffing | Roadmap default: lead owns solver/rounding/wiring; worker expands fixtures; record at start | **A — decided** | Recorded in plan at Phase 4 start |
| Q8 | Q53 gate | Start only after P2-08 passes on Jeff's PC, P2-09 accepted, P2-10 retain + merged-main verification | **A — decided** | Checklist item 1; blocks all implementation |

---

## Q1. Absent-intent natural size: where does the default window size come from when no monitor is saved yet?

**Plain words:** On a first run (or after Reset monitor layouts) there
is no saved record for a monitor, so there is no saved `WidthPx`/
`HeightPx`. When the user presses Arrange, what size frames do we
project — do we work the size out fresh from the current screen each
time, or do we write a saved record the first time the user customizes
something and only then have a size to use?

**Why it is open:** `EffectiveMonitor` for absent intent
(`Saved == null`) exposes preset (`HalvesLeftRight`) and count (4) but
no `WidthPx`/`HeightPx` (reconciliation row 9). The contracts say
defaults use "natural sizes" (Phase 5 decision 5.7a) and that natural
size applies "on initialization, different preset or Reset size"
(4.1a/4.6c, 5.1h–l), but they do not name who computes the
absent-intent size at arrange/preview time, or when (if ever) it
becomes a saved value. Fixed axes do not need it (effective size is
`max(extent, floor)`); the adjustable axis of the default preset
(width, for `HalvesLeftRight`) does.

### Options

- **A. Derive ephemerally each time; materialize only on explicit
  customization/save.** The Phase 4 projection computes the natural
  size from that command's (or preview's) snapshot work area using the
  4.1a formula, for that command only, and writes nothing. When the
  user later customizes/saves (Phase 5 editor draft → successful
  Save), Phase 5 stores `MonitorSettings` with the then-current
  natural or edited dimensions. Before any save, every command and
  preview re-derives from the then-current work area.
- **B. Materialize on first customization/save, and have no usable
  size before that.** Projection would block or fall back to something
  undefined while `Saved == null`. This contradicts 5.7a ("one or two
  eligible monitors need no manual setup… with natural sizes and wait
  for an explicit command") unless combined with A for the pre-save
  case — in which case B collapses into A.
- **C. Materialize immediately on first launch.** Phase 5 writes
  default `MonitorSettings` to disk at startup. This contradicts 5.7b
  (launch/Arrange/cancelled edits/unrelated preferences do not persist
  a monitor configuration; a second monitor connected before
  customization becomes eligible next arrangement without setup) and
  turns "absent" into "explicit" prematurely, including freezing a
  size computed from a possibly transient work area and persisting an
  ephemeral `default:…` key that must never be saved intent.

### Recommendation: A

**Jeff decision (2026-12-15): A — decided.** Derive the absent-intent
natural size ephemerally from the current work area on each
command/preview; materialize `MonitorSettings` only on explicit
customization/save (Phase 5).

Reasoning: A is the only option consistent with all three shipped
rules at once — 5.7b's "defaults are derived from the current snapshot
until customization and are not persisted by launch/arrange", 4.1a's
natural-size formula (which is a pure function of preset + work area),
and Rev2's absent-vs-explicit distinction (`null` monitors = defaults;
`[]`/all-disabled = explicit, never inferred). It keeps Phase 4 pure
(no I/O, no writes during projection), keeps the ephemeral default key
out of saved settings, and handles the 5.7b cases correctly: a
taskbar resize, reconnect, or second monitor appearing before
customization is picked up next command because the size is re-derived,
not frozen. Materialization stays where the contracts put it — Phase 5
owns draft/save (5.1h: preset change/Reset applies natural dimensions
to the *draft*; only successful Save commits).

### Impact if A is adopted

- **Scope:** Phase 4 gains one rule: "`Saved == null` → adjustable axes
  use natural size from the effective monitor's current work area;
  fixed axes use effective size as today." No settings-schema change,
  no Phase 5 code in Phase 4 beyond handing Phase 5 the natural-size
  function to call when a draft is initialized/saved.
- **Files (future implementation, not this packet):** the new pure
  projection under `avalonia/src/EveWindowArranger.Core/Layouts/`;
  no change to `MonitorSelection` is required if the projection reads
  `EffectiveMonitor.Saved` nullability directly (adding convenience
  accessors is a lead decision at implementation, not a contract
  change). Phase 5 files change later, in Phase 5.
- **Tests:** Core.Tests projection tests for the defaults path (e.g.
  `HalvesLeftRight` on 1920×1080 → 1040×1080 effective; tiny/odd work
  areas clamp per R2-07 vectors); a test that projecting defaults
  twice against different work areas yields different sizes and that
  no settings object is produced/mutated. Existing
  `MonitorSelectionTests` default-selection cases stay as they are.

### If Phase 2's Windows run forces a contract change, revisit…

If the Windows run changes default selection (primary/secondary
ordering, numbering, mirror counting under Q53, or the ephemeral-key
derivation), or if `EffectiveMonitor` gains/loses size accessors, then
Q1's "re-derive per command" inputs change: re-check which surfaces
get defaults, recompute the expected default frames, and re-confirm
that nothing ephemeral is persisted. If the contract change instead
makes absent intent carry a size, A must be re-decided explicitly —
do not let the new field silently become option C.

---

## Q2. Resizable constraints: who creates the sizing-evidence record attached to every projected frame?

**Plain words:** Every projected frame (`ResolvedTarget`) must carry a
small evidence record saying what we know about minimum window sizes
on that screen. For the production resizable path we deliberately do
not probe EVE for a minimum. So who fills in that record — the Phase 4
calculation, the Phase 3 placement engine, or the Phase 5 workflow/UI
layer — and what exactly should it say?

**Why it is open:** `ValidateProjection` requires, per surface: the
record's display/space/revision match the selection snapshot, and
*one equal record for every slot on that surface* (conflicting records
→ `NeedsInformation`/`UnknownConstraint`). For `SizingPolicy.Resizable`,
`Known` and `Unknown` pass; `Unsupported` and `MoveOnly` block
(`ResolvedTarget.HasUsableSize` in Layouts.cs). The worked example in
tests is `S07Unknown` (`ConstraintState.Unknown`, no minimum,
`ConstraintEvidenceSource.Unavailable`, revision 1). The contracts do
not name the synthesizer for the production path.

### Options

- **A. Phase 4 projection synthesizes it.** For each effective
  monitor, the projection creates one record — proposed fields:
  `State = Unknown`, `Minimum = null`,
  `Display`/`Space`/`Revision` from that monitor's snapshot display,
  `Source = Unavailable`, and a reason stating that the production
  resizable projection uses no per-surface minimum evidence and relies
  on the 640×480 request floor (exact wording for Jeff/lead to settle
  at implementation). The same equal record is attached to every slot
  on that surface. Nothing is probed, cached, or aggregated.
- **B. Phase 3 engine adapter synthesizes it at dispatch time** (e.g.
  from backend `GetConstraintsAsync` per window). Per-client evidence
  legitimately differs on one surface (spec Q55: different observed
  sizes on the same surface), so B forces an aggregation step the spec
  explicitly forbids ("Do not probe, predict, cache or aggregate EVE
  minima"), and `ValidateProjection` would reject the result as
  conflicting (`NeedsInformation`) unless Phase 3 invents a merge rule.
  It also couples the pure projection to window discovery, so preview
  could not use the same path.
- **C. Phase 5 workflow synthesizes it.** The workflow owns settings,
  presentation, and invocation — not snapshot revision authority.
  Rev2 requires the *command* snapshot (fresh in the engine) for
  dispatch and a separate preview snapshot for preview; a
  workflow-made record risks going stale between preview and command
  and duplicates synthesis in two places that can drift apart.

### Recommendation: A

**Jeff decision (2026-12-15): Skipped — pending discussion with the
Dev manager.** No decision recorded for Q2 yet; the recommendation
below remains a proposal only until Jeff answers.

Reasoning: A matches the shipped precedent exactly — the fixture
`MoveOnlyLayoutResolver` already synthesizes its per-display record
inside the resolver (`State = MoveOnly`, `Source = Unavailable`,
snapshot revision, explanatory reason). A is pure and deterministic
(testable in Contracts on Linux with no backend), satisfies
`ValidateProjection`'s per-surface equality by construction, and
encodes the settled product rule in data: "unknown EVE minima alone do
not block Ready" for a valid resizable request (spec Success Criteria;
Rev2 case R2-08), while `Unsupported` still blocks if a future genuine
record says so. Phase 3 (B2+ wiring, after Phase 4) consumes the
targets as-is; if Phase 3 ever wants `Known` evidence it must bring a
contract-change proposal first, not silently replace the record.

### Impact if A is adopted

- **Scope:** Phase 4 owns record synthesis; Phase 3 owns only consuming
  validated targets. No new contract types; `WindowConstraints` is
  used as shipped.
- **Files (future):** the new projection in Core/Layouts; Core.Tests
  projection tests asserting one equal `Unknown` record per surface,
  current revision/space/display, and `Ready` for unknown minima
  (mirroring existing `ProjectionTests`/`GeometryVectorTests`
  patterns). No workflow or engine files in Phase 4.
- **Tests:** Ready-with-unknown (R2-08 shape), conflicting-record
  rejection, stale-revision rejection, `Unsupported`/`MoveOnly`
  blocking — several already exist for `ValidateProjection` and must
  keep passing unchanged against the new synthesizer.

### If Phase 2's Windows run forces a contract change, revisit…

If revision/space/display identity on constraints changes (e.g.
snapshot revision semantics, surface identity under a changed mirror
model), the synthesized record's fields must be re-derived from the
new contract and the equality rule rechecked. If `ValidateProjection`'s
per-surface equality or the Known/Unknown-passes rule changes, Q2 must
be re-decided — in particular, do not assume option B becomes safe
without re-reading the no-aggregate rule.

---

## Q3. Blocked preview: when validation rejects the projection, may the preview still draw the attempted outlines?

**Plain words:** The preview shows where windows *would* go. If the
calculation is blocked (a screen is ambiguous, an anchor would land
off-screen, the snapshot went stale), should the preview still show
the outlines it attempted, clearly marked as not runnable — or should
it show nothing at all for that monitor?

**Why it is open:** `ValidateProjection` returns *empty* targets on
any blocker, and Rev2 says "Never dispatch partial preview candidates."
But the Phase 4 spec also says "blocked candidates are for
presentation only," Phase 5 must "draw every intended position, even
with no clients running" (5.1n), and must keep the last known preview
open when a monitor disconnects (5.1p). The contracts do not define a
presentation-only channel separate from dispatchable `ResolvedTarget[]`.

### Options

- **A. Two channels, strictly separated.** The projection attempt
  yields (1) a dispatchable bundle — the `ResolvedTarget[]` — only when
  `ValidateProjection` returns `Ready`, and (2) presentation-only
  outlines for preview, carrying their own snapshot revision and
  findings, which no engine path accepts. When blocked, preview may
  draw computable outlines for usable surfaces plus the findings
  (e.g. "anchor off-screen"); for an ambiguous/unavailable/empty
  selection it draws nothing for the affected monitor (retaining a
  last-known preview only as the explicitly labeled disconnected state
  under 5.1p, never as current). Presentation outlines must be a
  distinct shape or clearly flagged so Phase 3 cannot consume them by
  mistake.
- **B. Show nothing when blocked.** Empty means empty: preview renders
  no frames unless `Ready`. Safest against misuse, but throws away
  useful "what you asked for" feedback (e.g. one tiny monitor's
  invisible anchor blocks the whole bundle, hiding seven good slots),
  and fights 5.1n/5.1p expectations. It also makes "blocked candidates
  are for presentation only" meaningless.
- **C. Show the attempted frames as if they were targets** and rely on
  callers checking status. Reusing `ResolvedTarget[]` for blocked
  attempts invites exactly the partial-dispatch failure Rev2 forbids
  ("Never dispatch partial preview candidates"), especially across the
  Phase 3/5 boundary where different code consumes the result.

### Recommendation: A

**Jeff decision (2026-12-15): Skipped.** No decision recorded for Q3
yet; the recommendation below remains a proposal only until Jeff
answers.

Reasoning: A honors both shipped rules simultaneously — dispatch stays
all-or-nothing on `Ready` (Q54 anchor visibility, whole-command
blocking), while preview stays useful (relative intent, spec Scope:
"Preview relative intent, not guaranteed final sizes"). The
separation is the safety mechanism: engine entry points in Phase 3
accept only validated `Ready` bundles from the production seam, never
presentation data. Phase 4's job is to *produce* candidates + findings
purely; Phase 5's job (later) is to render/retain them. Jeff should
also confirm the disconnected-monitor sub-rule (retain-and-label vs.
blank) — 5.1p already settles it for the editor ("keep the editor,
draft and last known preview open… Disable Save"), and A proposes
extending the same posture to arrangement preview rather than
inventing a new one.

### Impact if A is adopted

- **Scope:** Phase 4 defines the presentation-only result alongside
  the dispatchable bundle; Phase 5 rendering is explicitly out of
  Phase 4. If the presentation shape must live in
  `EveWindowArranger.Core.Contracts` (shared wire), that is a shared
  contract change needing lead coordination — the cheaper default is a
  Phase 4-owned Core/Layouts result type. Jeff's answer should settle
  which.
- **Files (future):** new projection result type(s) in Core/Layouts;
  Core.Tests asserting (i) blocked ⇒ dispatch targets empty via
  `ValidateProjection`, (ii) presentation outlines + findings present
  with the attempt's revision, (iii) ambiguous/unavailable ⇒ no
  outlines for that surface. No Desktop/Headless files in Phase 4.
- **Tests:** the invisible-anchor vector
  (`R2-06-horizontal-tiles-n16-tiny-anchor-outside`) is the canonical
  blocked case: frames exist for presentation, bundle is `Invalid`.

### If Phase 2's Windows run forces a contract change, revisit…

If selection/validation semantics change (e.g. partial selections
become `Ready`, ambiguous candidates become presentable, finding kinds
change, or empty-on-blocker is relaxed), A's channel rules must be
rechecked case by case — especially "no outlines for ambiguous
surfaces," which depends on what candidate information the contract
exposes. A mirror-count change under Q53 also changes which surfaces
have outlines at all.

---

## Q4. Mac scope: is the Phase 4 production projection Windows-only?

**Plain words:** macOS measures screens in fractional "desktop
points," Windows in whole physical pixels. Do we build the fractional
Mac version of these layouts now, or ship Phase 4 for Windows pixels
only and leave Mac geometry to the later Mac phase?

**Why it is open:** The contracts are Mac-capable in type
(`CoordinateSpace.MacDesktopPoints`; `DesktopRect` allows fractions
there and forbids them on Windows; saved Mac bounds must not be
quantized). But every Rev2 number — 640×480 floor, 1040×739 preferred,
10px spacing, half-up rounding — is defined in Windows physical
pixels, and `ResolvedTarget.HasUsableSize` quietly exempts non-Windows
spaces from the floor instead of defining a Mac rule. The spec's
success-criteria paragraph still carries Rev1-era wording ("Mac
desktop points retain fractions"), which reconciliation row 13 flags
as unspecified for the production projection.

### Options

- **A. Windows-only production projection in Phase 4.** The projection
  accepts Windows-physical-pixel selections and returns a typed
  blocked finding (no dispatchable targets) for a Mac-space snapshot.
  Contract types stay Mac-capable; Rev1 fixture tests that keep Mac
  values representable stay labelled fixture/historical. No rounding,
  spacing, floor, or DPI rule is invented for Mac. Mac geometry is
  defined in Phase 7 with real hardware (roadmap: Phase 7 deferred
  until Windows release and real Mac/EVE access, with Windows
  regression checks).
- **B. Implement fractional Mac projection now** by generalizing the
  formula (drop rounding, keep ratios). This invents Mac floor/
  spacing/preferred semantics with zero Mac or EVE evidence, expands
  Phase 4 into Phase 7's scope, and cannot be validated against the
  R2-06/R2-07 vectors (all Windows).
- **C. Silently reuse the Windows math on Mac** (round/truncate points
  to pixels). Corrupts fractional geometry, violates Rev2's "Do not
  quantize Mac desktop points," and hides the decision inside the
  solver where nobody can approve it.

### Recommendation: A

**Jeff decision (2026-12-15): A — decided.** Phase 4 production
projection is Windows-physical-pixels only; Mac fractional geometry
deferred to Phase 7.

Reasoning: The roadmap's sequential order (Rev2 → 2 → 4 → 3 → 5 → 6,
Mac last) and Phase 7's explicit deferral already answer the scope
question; A just makes Phase 4 say so in code instead of by accident.
Jeff needs to confirm only the guard's exact shape: which finding kind
and status (`Invalid` vs `NeedsInformation`) a Mac-space selection
returns, so Phase 5 can phrase the user message later. A's guard also
protects the Windows numbers from being accidentally "generalized"
during implementation.

### Impact if A is adopted

- **Scope:** Phase 4 = Windows pixels only. Phase 7 inherits an
  explicit TODO (Mac floor/spacing/rounding/preferred) instead of
  folklore.
- **Files (future):** space guard in the new Core/Layouts projection;
  Core.Tests case feeding a Mac-space snapshot/selection and asserting
  the blocked result. `GeometryVectors` unchanged (labelled Windows).
  No Mac backend files.
- **Tests:** existing Mac `DesktopRect` contract tests (fractional
  values representable) keep passing — types stay capable; only the
  production projection declines Mac input.

### If Phase 2's Windows run forces a contract change, revisit…

Phase 2 is Windows discovery, so a forced change most likely touches
Windows bounds/work-area/revision semantics — recheck that the guard
still keys on the right property (space of the work area vs. bounds)
and that no new coordinate space appears. If the contract change
touches `CoordinateSpace` handling or the Resizable floor exemption,
Q4's guard must be re-aligned deliberately, not left to drift.

---

## Q5. Completion boundary: what exactly must Phase 4 show before it merges — and what counts later?

**Plain words:** Phase 4 produces the layout math. Real window
placement happens in Phase 3, and the real preview UI in Phase 5. Is
Phase 4 "done" when the pure math passes its tests against Phase 2's
recorded screen data — with real-placement proof counted in Phase 3 —
or must Phase 4 itself prove corrected placement on real windows
before it is allowed to merge?

**Why it is open:** Two shipped wordings collide. The spec Scope says
"Passing pure calculations alone does not complete this phase" and
requires integrating Phase 3 sizing/control at the adaptive native
checkpoint; the roadmap gate table requires only "Eight presets,
natural sizes, ordered slots and visible-anchor checks against
Phase 2 data" for Phase 4, with "3 measures corrections with native
windows; 5 verifies preview and save/reload" deferred (reconciliation
row 14). The engine today cannot consume production targets at all
(Phase 3 wiring comes after Phase 4), so a native-proof merge gate
would be circular.

### Options

- **A. Two-level boundary (merge gate ≠ final acceptance).** Phase 4
  *merge* gate: pure projection complete (all eight presets, natural
  sizes, anchors/fit), Contracts green against independent vectors,
  downstream replay evidence recorded (per Q6), and handoff scenarios
  handed to Phases 3/5. Phase 4 *acceptance/retention*
  (`spar-retain`) additionally requires the Phase 3 native-correction
  evidence that reuses Phase 4's anchors/fit rules (roadmap: "A merge
  does not close a phase: retain only after required evidence and
  approval"). The spec sentence is amended (after Jeff's answer) to
  say exactly this, so neither wording is silently dropped.
- **B. Native integrated evidence before Phase 4 merges** (literal
  reading of the spec Scope bullet). Deadlock: the production engine
  path is Phase 3 work *after* Phase 4 (roadmap order 2 → 4 → 3), so
  Phase 4 could never merge without pulling Phase 3 B2+ code forward —
  violating the sequential order this packet is required to preserve.
- **C. Pure calculations alone complete Phase 4 fully** (merge =
  acceptance = retain, no deferred evidence). Contradicts the spec
  Success Criteria ("Full phase acceptance includes representative
  native observations after Phases 2 and 3 integrate") and the roadmap
  evidence column; anchor-correction against real EVE-enlarged frames
  (Q54/Q55) would never be required of anyone.

### Recommendation: A

**Jeff decision (2026-12-15): A — decided.** Two-level boundary:
Phase 4 merge gate = pure projection + replay evidence; native
correction evidence counted at Phase 3; merge ≠ acceptance.

Reasoning: A is what the roadmap already prescribes for every phase —
verify and merge the step, retain only after required evidence — applied
to Phase 4's specific split. It avoids the circularity in B (Phase 3
cannot sit before Phase 4 in a 2 → 4 → 3 sequence), avoids the
amnesia in C, and converts the spec/roadmap collision into an explicit
two-level gate with named owners: Phase 4 owns geometry + replay,
Phase 3 B6/B7 owns native correction evidence, Phase 5 owns
preview/save-reload evidence. Jeff's answer should also confirm which
suites constitute the merge gate on the day (Contracts at minimum;
Windows replay suite results reported separately, never substituted).

### Impact if A is adopted

- **Scope:** Phase 4 merge does not require a reserved desktop slot,
  live EVE, or engine wiring. Deferred evidence is recorded as owed by
  Phase 3, not waived.
- **Files (future docs edits after Jeff answers):** spec Scope/Success
  Criteria wording; plan Validation Strategy; Phase 3 plan B1/B6/B7
  evidence list (read-only reference — Phase 3 itself starts only
  after Phase 4). No code impact beyond the gate definition.
- **Tests:** merge gate = Contracts suite (+ Headless only if Phase 4
  touches a headless-owned surface, which under Q3/Q6 it should not);
  Windows downstream replay = Windows suite, reported as its own line.

### If Phase 2's Windows run forces a contract change, revisit…

The replay half of the merge gate is only as good as Phase 2's
fixtures: if the Windows run changes snapshot/selection semantics,
downstream fixtures and expected frames must be re-derived and the
replay re-run before Phase 4 merges. If the contract change moves any
Phase 4-owned rule into/out of the contracts, the merge-vs-acceptance
split must be redrawn around the new boundary.

---

## Q6. Replay test location: where do Phase 2's recorded screens get replayed through the new projection?

**Plain words:** Phase 2 left recorded screen setups (a portrait
monitor at 150% scale, a taskbar shrinking the work area, a monitor
disappearing and returning). Phase 4's math should be proven against
those setups. Should that proof live with the pure-math tests, with
the Windows display tests, or split between them?

**Why it is open:** Today the two test projects cannot see each other's
fixtures: `EveWindowArranger.Core.Tests` references Core + TestSupport
(where `GeometryVectors` lives), while `EveWindowArranger.Windows.Tests`
references the Windows project only (which is where
`DownstreamDisplayFixtures` lives: revisions 1–4, all-`Full` saved
settings, no preset projection asserted). Reconciliation row 8 flags
that "Run Contracts against Phase 2 observations" cannot mean Core
tests consuming Windows fixtures as-is.

### Options

- **A. Split by responsibility (both homes, different jobs).**
  Core.Tests owns solver correctness against `GeometryVectors` plus
  synthetic snapshots built in TestSupport/Core.Tests (portrait,
  negative origin, taskbar-reduced work area) with independently
  derived expected frames. Windows.Tests owns end-to-end replay:
  downstream fixtures → real Windows source/resolver →
  `MonitorSelection` → Phase 4 projection → `ValidateProjection`,
  asserting hand-derived expected frames. No new project reference to
  TestSupport from Windows.Tests initially; Windows.Tests already
  reaches Core types transitively via the Windows project today (the
  lead may add a direct Core reference for clarity — a shared-file
  decision, not a fixture decision). Suite results are reported
  separately: Linux Contracts never counts as Windows replay evidence.
- **B. Core.Tests only**, by copying downstream surface tuples into
  TestSupport. Runs everywhere, but the copy drifts from the Windows
  fixtures, loses `ResolveSaved`/source-revision evidence, and invites
  the exact false claim reconciliation row 8 warns about ("Contracts
  passed against Phase 2 observations" when no Windows code ran).
- **C. Windows.Tests only.** Single fixture source, but solver tests
  become Windows-gated: no Linux Contracts coverage of the projection,
  breaking the established `GeometryVectors` pattern and coupling
  Phase 4's merge gate (Q5) to Jeff's-PC availability.

### Recommendation: A

**Jeff decision (2026-12-15): Skipped.** No decision recorded for Q6
yet; the recommendation below remains a proposal only until Jeff
answers.

Reasoning: The two suites answer different questions — "is the math
right?" (vectors, anywhere) vs. "does the real Phase 2 pipeline feed
the math the surfaces we think it does?" (replay, Windows only). A
keeps both honest and keeps each suite runnable where its evidence
belongs. Duplication risk (synthetic tuples vs. downstream fixtures)
is managed by deriving expected frames independently in each place
and by the lead owning both — not by merging the projects. If the
tuples ever become a maintenance burden, adding a TestSupport
reference to Windows.Tests is a later, separately approved change.

### Impact if A is adopted

- **Scope:** Phase 4 tests span two projects with two evidence labels.
  The plan's "Run Contracts against…" task wording gets corrected
  (after Jeff's answer) to name both halves.
- **Files (future):** `avalonia/tests/EveWindowArranger.Core.Tests/`
  (new Layouts/projection tests), possibly new tuples in
  `EveWindowArranger.TestSupport/`; Windows.Tests downstream replay
  extended (or a sibling test file) under
  `avalonia/tests/EveWindowArranger.Windows.Tests/Displays/`. A direct
  Core reference in the Windows.Tests `.csproj` only if the lead
  judges transitivity unclear — flagged, not assumed.
- **Tests:** Contracts (solver + vectors) runs on Linux/Windows;
  Windows suite (replay) runs on Jeff's PC only and is reported as
  Windows evidence. Neither substitutes for the other at the Q5 gate.

### If Phase 2's Windows run forces a contract change, revisit…

This is the most exposed answer: any change to `DisplayDescriptor`,
`ResolveSaved`, revision behavior, or the downstream fixture revisions
(reparenting of stages, a Duplicate stage, changed work areas) forces
re-derivation of both the Windows replay expectations and the Core
synthetic tuples. If the change adds a new fixture home or project
reference, Q6's "no new reference initially" premise must be
re-decided rather than patched around.

---

## Q7. Staffing: who does Phase 4, and what gets recorded at the start?

**Plain words:** The old plan named parallel "lanes" for this work.
The roadmap replaced lanes with one lead per step. For Phase 4
specifically it says: lead owns the solver and rounding, a worker
expands the test fixtures. Is that the staffing Jeff wants, and what
do we write down (who, which model, which machine) before starting?

**Why it is open:** Reconciliation row 12 marks lane ownership and old
evidence counts as historical; the sequential roadmap is the current
model (one lead owns the step including shared wiring; only the lead
delegates bounded work within the step; no concurrent phases). The
roadmap staffing table (Phase 4 row) and the model-availability note
("reconfirm before further assignments" around Dec 15, 2026) both
require a fresh recording at step start. Phase 2's separate staffing
policy (local T3 Windows only) was written for Phase 2 and does not
automatically carry over.

### Options

- **A. Roadmap default for Phase 4.** Lead owns solver, rounding,
  shared wiring, and acceptance. A bounded worker expands preset/
  edge-case fixtures from lead-approved independent expected values.
  A read-only reviewer (higher-reasoning) checks the rounding/vector
  work if Jeff wants it. At Phase 4 start, the plan records actual
  role/model/environment/scope/reason per person (or lead-only), and
  model availability is reconfirmed that day. Lane A/B/C/D names stay
  historical in evidence only.
- **B. Lead-only.** No worker. Simpler coordination; slower fixture
  expansion. Viable only if Jeff judges the remaining vector work
  small — but `GeometryVectors` already shows the fixture surface is
  large (8 presets × counts 1/4/16 × floors/anchors/invalid inputs),
  and projection testing adds defaults/blocked cases on top.
- **C. Revive lanes / parallel per-area workers.** Contradicts the
  sequential roadmap, splits ownership of the single rounding and
  distribution rule-set that must stay consistent, and recreates the
  merge surface the reconciliation just cleaned up.

### Recommendation: A

**Jeff decision (2026-12-15): A — decided.** Roadmap staffing:
lead owns solver/rounding/shared wiring; bounded worker expands
fixtures; actual role/model/environment recorded at Phase 4 start.

Reasoning: Rounding and distribution are the one place a subtle
divergence (step-accumulation vs. cumulative rounding, half-tie
direction) silently corrupts every preset — exactly what "lead owns
solver and rounding" protects. Fixture expansion, by contrast, is
bounded and parallel-safe *once expected values are independently
derived*, which is the roadmap worker's stated job. A also forces the
useful discipline the roadmap already requires: confirm/revise the
assignment in the active plan at task start, record actuals, summarize
findings to Jeff before advancing. Jeff should additionally confirm
environment per task type (portable cloud for pure Core work; T3/
Jeff's PC only where the Windows suite or desktop reservation is
required) rather than importing Phase 2's Windows-only rule wholesale.

### Impact if A is adopted

- **Scope:** No code impact. Staffing box added to `plan.md` at
  Phase 4 start (after Jeff's answer, in the follow-up docs edit —
  not by this packet).
- **Files:** `plan.md` staffing record only; handoff lane text stays
  labelled historical.
- **Tests:** None directly. Worker-expanded fixtures still require
  lead review of expected values before they count as evidence.

### If Phase 2's Windows run forces a contract change, revisit…

A forced contract change is lead work by definition: worker fixture
expansion pauses, the lead re-derives affected vectors and the
staffing record is reissued (new scope/reason, possibly new reviewer).
If Q53 hardware evidence changes the surface model, fixture priorities
change with it — re-plan the worker's bounded assignments against the
new fixtures instead of continuing the old list.

---

## Q8. Q53 gate: what exactly must happen on the Phase 2 side before Phase 4 implementation starts?

**Plain words:** Phase 4 builds on Phase 2's screen detection. The
open hardware question Q53 (does Duplicate display mode report one
mirrored screen correctly?) is still being run on Jeff's PC. Is it
enough for the Q53 *code fix* to be merged into today's integration
branch — or must the hardware check pass, the acceptance be written
and approved, and the result be merged to `main` and verified there
first?

**Why it is open:** Merging to `integration/2026-12-15` is not merging
to `main` (that needs Jeff's explicit end-of-day approval), and neither
merge is acceptance. The Phase 2 plan P2-08/P2-09/P2-10 sequence and
the P2-09 acceptance draft define three distinct gates (Windows suite
→ fresh independent review → supervised retry, then final mapping,
then separate retain/merge approvals with merged-`main` verification).
Reconciliation row 1 and open question 8 ask Jeff to confirm that
Phase 4 waits for all of it.

### Options

- **A. Full gate before implementation.** Phase 4 *implementation*
  (solver, fixtures, tests, code) starts only after: (1) P2-08 passes
  on Jeff's PC — post-fix Windows suite including the query-boundary
  fixture, fresh independent review, supervised Extend → Duplicate →
  restored-Extend retry; (2) P2-09 final acceptance mapping is
  accepted by Jeff, gaps reported honestly; (3) P2-10 `spar-retain`
  approved, merges approved and landed on `main`, and the lead
  verifies the merged `main` tip contains the accepted Phase 2 work
  (recording the SHA Phase 4 branches from). Docs/preparation (this
  packet, Jeff's answers, plan/spec updates) may happen before the
  gate; implementation may not.
- **B. Start after the Q53 code merge to integration**, treating
  Windows/hardware acceptance as a parallel follow-up. Fast, but
  builds Phase 4 on a mirror/surface model Q53 exists to validate;
  if Duplicate reporting changes surface counting, Phase 4 capacity,
  replay fixtures, and defaults work (Q1/Q6) all need rework. Also
  breaks the roadmap rule "Verify and merge the step into main before
  beginning the next."
- **C. Start after P2-08 hardware passes, before P2-09/P2-10
  paperwork.** The hardware risk is retired, but acceptance mapping
  and retention are where forced contract changes from the Windows run
  get reconciled and recorded; skipping them risks branching Phase 4
  from a `main` that does not yet contain the accepted work (or
  containing a fix revision Jeff has not accepted).

### Recommendation: A

**Jeff decision (2026-12-15): A — decided.** Phase 4 implementation
starts only after P2-08 passes on Jeff's PC, P2-09 is accepted, and
P2-10 retain + merged-`main` verification complete — not merely
after the Q53 code merges to `integration/2026-12-15`.

Reasoning: A is the roadmap's own rule restated for this boundary,
and the Phase 2 records already define its steps precisely (P2-09
draft: "Separate gates follow: Jeff's acceptance, then `spar-retain`
approval (P2-10), then merge approval; verify merged main before
Phase 4"). The cost of waiting is small — preparation continues now —
while the cost of B/C is building the layout math on unvalidated
surface semantics, the most expensive place to discover a contract
change. Note the deliberate distinction in A: *preparation* (this
packet, answers, plan updates) is allowed pre-gate; *implementation*
is not. Jeff's confirmation should also settle the branch base:
Phase 4 branches from the verified merged-`main` SHA, not from an
integration tip carrying unaccepted Phase 2 work.

### Impact if A is adopted

- **Scope:** Phase 4 start is gated; Phase 3 B2+ remains after Phase 4
  regardless. No Phase 4 files are created beyond docs until the gate
  clears.
- **Files:** none for implementation. The start checklist below
  becomes the gate record; the verified `main` SHA is recorded there
  (or in the plan at start) when it exists.
- **Tests:** P2-08's Windows-suite/review/hardware evidence is Phase 2
  evidence collected on Jeff's PC; Phase 4 must not re-claim it, and
  its own Q5/Q6 suites run fresh at Phase 4 start (stale counts from
  earlier runs are not cited as current).

### If Phase 2's Windows run forces a contract change, revisit…

The gate resets rather than bends: the fix cycle repeats on the new
code (Windows suite → fresh review → supervised retry), P2-09's
mapping is updated to the new contract, P2-10 verifies the new merged
`main`, and every answer above (Q1 defaults, Q2 records, Q3 findings,
Q4 guard, Q6 fixtures) is rechecked against the changed contract
before Phase 4 starts. Any fixture/projection work begun prematurely
under B/C would be discarded and re-derived — which is precisely what
A exists to avoid.

---

## Phase 4 start checklist

Phase 4 implementation does not start until every item below is
checked. Item 1 is the gate; the rest prevent starting on stale or
unrecorded assumptions.

- [ ] **1. Phase 2 gate cleared (P2-08, P2-09, P2-10 accepted and
  merged).** P2-08 Q53 passes on Jeff's Windows PC (post-fix Windows
  suite incl. query-boundary fixture, fresh independent review,
  supervised Duplicate retry) — no Windows/hardware result is claimed
  passed here; P2-09 final acceptance mapping accepted by Jeff;
  P2-10 `spar-retain` approved by Jeff, merges approved, and merged
  `main` verified by the lead to contain the accepted Phase 2 work.
  Record the verified `main` SHA. A merge to
  `integration/2026-12-15` alone does not satisfy this item.
- [ ] **2. Jeff's answers to Q1–Q8 recorded.** This packet annotated
  or superseded; `plan.md` and the spec updated in a follow-up docs
  change reflecting the answers (not before). Product decisions
  4.1–4.8 unchanged unless Jeff explicitly reopens one.
  *As of the 2026-12-15 walkthrough: Q1, Q4, Q5, Q7, Q8 decided (A);
  Q2 skipped pending Dev manager discussion, Q3 skipped, Q6 skipped —
  this item stays unchecked until Q2, Q3, and Q6 are answered and the
  plan/spec follow-up is made.*
- [ ] **3. Baseline re-verified on the branch point.** Lead reconciles
  the Phase 4 plan against the verified `main` SHA (not `eace110` by
  assumption), re-confirms the Revision 2 contract surface actually
  merged (production seam, `ValidateProjection`, `Fits`, capacity/
  anchors), and re-runs the smallest relevant suites once to refresh
  stale evidence counts — earlier run IDs/counts are historical.
- [ ] **4. Staffing recorded (Q7).** Actual role/model/environment/
  scope/reason for lead, any worker, and any reviewer written into
  the plan; model availability reconfirmed that day; lane A/B/C/D
  ownership not revived. Phase 3 B2+ and Phase 5 work not started
  concurrently.
- [ ] **5. Scope guards restated in the plan.** Production seam only
  (no Rev1 resolver extension); Windows pixels only (Q4); no second
  settings model; no engine wiring, preview rendering, disk
  recovery/publication, or native placement (Phases 3/5); one pure
  projection shared by preview/request/correction.
- [ ] **6. Fixture provenance settled (Q6).** Independent expected
  values named for every new test (GeometryVectors and/or hand-derived
  downstream expectations); Core.Tests vs. Windows.Tests evidence
  labels assigned; no `.tools/…` run-artifact paths used as inputs.
- [ ] **7. Phase 4 branch created** from the verified `main` SHA
  (item 1), named per repo convention, with this packet linked from
  the plan. Implementation tasks unchecked until items 1–6 hold.
- [ ] **8. Approval to start implementation obtained** (roadmap:
  reconcile SPAR plan with merged `main`, then approval, before the
  step begins). This packet and Jeff's answers alone are not that
  approval to write code.
