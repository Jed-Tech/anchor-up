# P2-09 acceptance mapping (draft) — Phase 2 Monitor Discovery

**Historical draft superseded by the [P2-09 review](p2-09-acceptance.md).**
Open items below describe the state before local verification.
This note maps every Phase 2 success criterion to the evidence already
recorded in files, commits, and suite runs. It does not claim that any
Windows test, review, or hardware run has passed unless a recorded file
already says so. It is not acceptance, retention, or merge approval.

- Plan task: **P2-09 — Acceptance** in [plan.md](plan.md). A Fast Checker
  collects final build, suite, and diff evidence; the lead maps each
  criterion, distinguishes skipped checks from passes, and reports gaps.
- This draft is the mapping step only. Per the
  [dev-manager handoff](dev-manager-handoff.md) cloud table: drafting
  from existing evidence needs no Windows results; the final mapping does.
- P2-10 (closeout, separate `spar-retain` approval) has not started.
  A merge alone does not constitute acceptance or retention.

## Basis and limits

| Item | Value |
| --- | --- |
| Draft branch | `cursor/p2-09-acceptance-draft` (documentation only) |
| PR base | `integration/2026-12-15` at `0c534ba` (PR #11 merge) |
| Merged baseline | `898f51b` (Revision 2 + PR #10) → `8c1b524` (P2 implementation checkpoint) → `0c534ba` (PR #11 merge, P2-00–P2-07 to main) |
| Current-context branch read | `cursor/phase-2-progress-docs` (PR #12): `be58433`, `89f4021`, `9642a41`, `94652e7` on top of `0c534ba` |
| Q53 fix branch | `cursor/q53-virtual-clone-fix`: `be58433` (code + tests) and `89f4021` (fix-note correction) |
| Criteria source | [Spec — Success Criteria](avalonia-02-monitor-discovery_spec.md#success-criteria) and [plan — Validation Strategy](plan.md#validation-strategy) |
| Evidence sources | [plan.md](plan.md), [dev-manager-handoff.md](dev-manager-handoff.md), [q53-virtual-clone-fix.md](q53-virtual-clone-fix.md), [roadmap](../../AVALONIA-ROADMAP.md) |

Critical branch fact: the Q53 fix commits `be58433` and `89f4021` are
**not** ancestors of `integration/2026-12-15` (`0c534ba`). Today's fixes
target `integration/2026-12-15`, which merges to main only on Jeff's
explicit end-of-day approval. Fixed-code behavior therefore cannot be
verified from a base checkout alone:

- On the base, `WindowsNativeDisplayReader.ReadCore` still uses the
  standard database query (`QDC_DATABASE_CURRENT`, `0x04`) in the guarded
  join.
- On `cursor/q53-virtual-clone-fix`, the join uses
  `QDC_DATABASE_CURRENT | QDC_VIRTUAL_MODE_AWARE` (`0x14`) for both buffer
  sizing and query via `ReadVirtualAwareDatabaseTopology`, between the two
  active-route reads. The post-rejection diagnostic is the explicitly
  labeled standard-mode comparison (`StandardDatabase`), never a fallback.
- The new query-boundary fixture lives in
  `avalonia/tests/EveWindowArranger.Windows.Tests/Displays/VirtualCloneDiagnosticTests.cs`
  on the fix branch. On the base that file holds the pre-fix diagnostic
  tests only.

Historical Revision 1 runs (`windows-107c5e6248254b60839642a64e1a66ee`,
`windows-5279c78ea4354c43a1890cfafcd894df`) are background only. The plan
labels them “Historical Revision 1 tasks (not production acceptance)”
and the [handoff](handoff.md) states they do not satisfy Q53. They are
not counted toward any criterion below.

## Status legend

| Status | Meaning |
| --- | --- |
| **RECORDED** | Deterministic evidence is recorded and passed on the merged baseline (and, where noted, on the Linux fix branch). Criterion-level drafting is complete; Phase 2 acceptance still requires final P2-09 collection on integrated code. |
| **OPEN-W** | Needs Windows results: the post-fix Windows suite on Jeff's Windows PC, including the new query-boundary fixture, has not run anywhere yet. Pre-fix Windows passes remain baseline evidence, not acceptance of fixed code. |
| **OPEN-R** | Needs the fresh independent Skilled Worker review of the Q53 fix (`be58433` + `89f4021`). The P2-07 review covers the pre-fix integrated diff only. The read-only Grok 4.5 checker pass and any cloud static review do not substitute. |
| **OPEN-H** | Needs the supervised Q53 Duplicate retry (Jeff switches modes by hand): Extend → Duplicate (one selectable surface) → restored Extend, with Identify observations. No recorded run has passed Duplicate. |

Skips are never counted as passes. Windows “2 opt-in skips” means the
native-evidence and fixture-movement checks were skipped (wording varies
by run in the plan). Linux Contracts/Headless “1 skipped” after the fix
means the Windows file-share replacement check skipped on Linux.

Derived post-fix Windows expectation (**prediction, not a recorded
result** — static review F-06): the last recorded pre-fix Windows run was
128 passed, 0 failed, 2 opt-in skips
(`windows-ad614f686ef54c699e1dfe54c6e7f0b9`); the fix renames one test
(count-neutral) and adds one query-boundary fixture. *If* that fixture
passes and nothing else changes, the expected post-fix total is
**129 passed, 2 skipped** (129 passed, 0 failed, 2 opt-in skips). This is
an arithmetic prediction for the Windows run packet and final collection
to check against, not a pass. Per F-01, even a green predicted-count run
proves the fixture/helper path with fakes, not the real delegate P/Invoke
path, which only the supervised Q53 run exercises.

## Summary

| # | Criterion (short name) | Status |
| --- | --- | --- |
| C1 | Fixture descriptors: geometry, counts, work areas | **OPEN-W** (baseline recorded) |
| C2 | Revision lifecycle and subscription disposal | **OPEN-W + OPEN-H** (baseline recorded) |
| L2 | Absent-intent default selection | **RECORDED** (Contracts) |
| L3 | Exact-bounds binding match | **OPEN-W** (baseline recorded) |
| L4 | Numbers, availability, mirror surface, failures | **OPEN-W + OPEN-R + OPEN-H** |
| C6 | Disabled/Missing dispatch and blocker policy | **RECORDED** (Contracts/Headless) |
| C7 | One fresh snapshot per admitted command | **RECORDED** (Contracts/Headless) |
| Q53 | Supervised three-stage hardware check | **OPEN-H + OPEN-W + OPEN-R** |
| — | Phase 4 replay facts (deterministic sub-part of Q53 bullet) | **RECORDED** (fixtures) |
| — | **Phase 2 acceptance (P2-09 final / P2-10)** | **OPEN** |

“RECORDED” below means the plan already records a passing deterministic
run for that criterion. It does not close Phase 2. Every **OPEN-W**,
**OPEN-R**, and **OPEN-H** item must clear, in the handoff order
(Windows suite → fresh review → supervised retry), before the final
P2-09 mapping can be collected on integrated code.

## Criterion mapping

### C1 — Fixture observations yield immutable descriptors

Criterion: correct negative origins, portrait geometry, mixed scale,
reserved work areas, and arbitrary display counts
([spec](avalonia-02-monitor-discovery_spec.md#success-criteria);
plan gate “L4 / Windows” plus P2-04/P2-06 fixture work).

- Files: `avalonia/src/EveWindowArranger.Windows/Displays/WindowsNativeDisplayReader.cs`,
  `WindowsDisplayObservations.cs`, `WindowsDisplaySource.cs`;
  `avalonia/tests/EveWindowArranger.Windows.Tests/Displays/WindowsNativeDisplayTests.cs`,
  `DownstreamDisplayFixtures.cs`.
- Commits: `8c1b524`, merged by `0c534ba` (PR #11).
- Recorded baseline (P2-04, fixtures only): `windows-727ba883bb6c4f53b4a361e16d19f0d8`
  (97 passed, 0 failed, 2 opt-in skips) →
  `windows-8decb83d19af4d4fa0cad06eb525958d` (101/0/2) →
  `windows-04d5bad43631467486b7d10d9020957d` (102/0/2). The wrapper
  rejection `windows-6fe0fd8c69704a78af4a35d524998dd7` ran no tests
  (missing opt-in rejected before capture, as intended) and is not a pass.
- Recorded baseline (P2-06/P2-07): final Windows TRX
  `windows-9343a51108ae459f82bdc208a6b113f2` (114/0/2), then
  `windows-cfd8596f083646f184059d295391b1e5` (115/0/2).
- Gap: **OPEN-W.** The Q53 fix changes the native reader path. Linux
  compilation of Windows + Windows.Tests succeeded (0 warnings, 0 errors),
  but fixture execution on Windows for fixed code is unrecorded. Fixture
  passes also do not prove hardware geometry; see Q53.

### C2 — Revision preservation, advancement, and disposal

Criterion: equivalent reads/reorders preserve revision; placement-affecting
changes (displays, geometry, work area, raster, scale, primary, identity
evidence, number, availability) advance it; friendly-name-only refresh may
keep revision; disposed subscriptions receive nothing
(plan gate “Lifecycle / Windows + Headless”).

- Files: `WindowsDisplaySource.cs`, `WindowsNativeDisplayReader.cs`;
  `WindowsDisplaySourceTests.cs`, `DownstreamDisplayReplayTests.cs`.
- Commits: `8c1b524` / `0c534ba`.
- Recorded baseline (P2-05): Windows `windows-3e55ec7d5dd94a478b1dc8e6e4804718`
  (109/0/2); Headless `headless-a211f3dc5ff7484cb32b26314cd9e129` (47/0/0);
  Headless `headless-391bac75a65547939cc176cfd3d05daf` (47/0/0) after a
  recorded sandbox pipe denial before test startup (the denied attempt
  itself ran no tests and is not a pass).
- Recorded baseline (P2-06): all eight revision cases passed in
  `windows-9343a51108ae459f82bdc208a6b113f2` (114/0/2). P2-07 rerun:
  `windows-cfd8596f083646f184059d295391b1e5` (115/0/2).
- Gap: **OPEN-W** for fixed-code re-verification. Revision advancement
  *in Duplicate on hardware* is additionally blocked under Q53
  (**OPEN-H**): no recorded Duplicate snapshot ever advanced or published,
  so hardware revision behavior in Duplicate is unobserved.

### L2 — Absent-intent default selection

Criterion: eligible primary, then at most one lowest-numbered eligible
secondary; natural `HalvesLeftRight` with ephemeral bounds keys; others
disabled; competing primaries/secondaries → `NeedsInformation`; sole
secondary needs no number; never persist defaults; explicit empty/disabled
never falls back (plan gate “L2 / Contracts”).

- Files: `avalonia/src/EveWindowArranger.Core/Contracts/MonitorSelection.cs`;
  `avalonia/tests/EveWindowArranger.Core.Tests/Contracts/MonitorSelectionTests.cs`.
- Commits: no production change for P2-01; merged via `8c1b524` / `0c534ba`.
- Recorded evidence (P2-01): Contracts
  `contracts-4645db287b51458eb61a50fad547b5ec` — 119 passed, 0 failed,
  0 skipped. Corroborated by P2-06 Contracts runs (below) and reviewed in
  P2-07.
- Post-fix Linux evidence: Contracts
  `contracts-69731222b1f14e7b9521d2e12fd61084` — 120 passed, 0 failed,
  1 skipped (Windows file-share replacement on Linux). The fix declares
  no shared-contract change.
- Status: **RECORDED.** The Validation Strategy assigns L2 to Contracts
  only; it needs no Windows run and no Q53 hardware result. Final P2-09
  re-collection on integrated code is still required to close the phase.

### L3 — Exact-bounds saved-binding matching

Criterion: match by exact `(X, Y, width, height, space)`; zero →
`Missing`, one usable → `Resolved`, one unreliable → `Unavailable` with
reason, multiple independent → `Ambiguous`; all pass `ValidateFor`;
invalid saved bounds are not absence; taskbar/scale/raster/port/name/
number/hardware never replace the tuple (plan gate “L3 / Windows + Contracts”).

- Files: `avalonia/src/EveWindowArranger.Core/Contracts/Displays.cs`,
  `WindowsMonitorBindingResolver.cs`;
  `WindowsMonitorBindingResolverTests.cs`, `MonitorSelectionTests.cs`.
- Commits: `8c1b524` / `0c534ba` (separate `ResolveSaved` boundary;
  private `Resolve` unchanged).
- Recorded baseline (P2-02): Windows
  `windows-c984c21022e747abbd01580953c30b1d` — 66 passed, 0 failed,
  2 skipped (opt-in native display evidence, owned movement fixture).
  The plan also records the earlier
  `windows-9b5b770e12cb43c584b3697169a605f9` correction of an ambiguous
  null fixture overload; no pass counts are recorded for that run, so
  this draft claims none. Later Windows runs (P2-04–P2-07, up to 115/0/2)
  corroborate the baseline.
- Gap: **OPEN-W.** Deterministic exact-match behavior is recorded, but
  the post-fix Windows suite has not run. Hardware exact-return across
  Extend → Duplicate → Extend is part of Q53 (**OPEN-H**), not L3
  deterministic evidence.

### L4 — Numbers, availability reasons, mirror grouping, failure signaling

Criterion: explainable numbers and `UnavailableReason`s; confirmed mirror
= one number, one selectable surface; reliable neighbors stay editable
when one mapping is uncertain; direct/subscribed failures distinguishable
from successful empty reads; neither failure nor uncertainty proves
absence (plan gates “L4 / Windows”, “Lifecycle”).

- Files: `WindowsNativeDisplayReader.cs`, `WindowsDisplaySource.cs`,
  `WindowsDisplayObservations.cs`;
  `WindowsNativeDisplayTests.cs`, `CrossViewCloneTests.cs`,
  `VirtualCloneDiagnosticTests.cs`, `WindowsDisplaySourceTests.cs`.
- Commits: baseline `8c1b524` / `0c534ba`; fix `be58433` (not on base).
- Recorded deterministic baseline: P2-04 Windows runs to 102/0/2;
  P2-05 Windows 109/0/2 + Headless 47/0/0 (failure transitions, recovery
  at equal revision, stale-preview clearing); P2-08 deterministic runs
  `windows-b07f619fcc4f40d5a7e45cd97e50ffe6` (118/0/2, all three
  `DuplicateAcquisitionFailure` cases in TRX),
  `windows-bab8757b00004280a119bb4f2acd3f7c` (125/0/2, six cross-view
  cases + two simulated three-stage sequences),
  `windows-d8308e61b5b94cf0a8650d565b5de1ae` (127/0/2),
  `windows-ad614f686ef54c699e1dfe54c6e7f0b9` (128/0/2). Two earlier
  “PASS for supervised retry only” reviews apply to those pre-fix
  diagnostics; they are not the required review of `be58433`.
- Post-fix Linux evidence: locked build 0 warnings, 0 errors (all
  projects compiled, including Windows and Windows.Tests); Contracts
  `contracts-69731222b1f14e7b9521d2e12fd61084` (120/0/1); Headless
  `headless-b6cdf03004624b4fa9ee16a296af122f` (46/0/1). Compilation is
  not a Windows pass.
- Gaps: **OPEN-W + OPEN-R + OPEN-H.**
  - **OPEN-W:** Windows suite including the new query-boundary fixture
    (standard Clone mismatches the exact active set; virtual-aware
    matches and joins one surface) “has not run anywhere yet.”
  - **OPEN-R:** fresh independent Skilled Worker review of `be58433`
    still required. Recorded instead: read-only Grok 4.5 checker PASS
    with one Low finding (stale fix note), corrected in `89f4021`.
    The handoff states the cloud static review “does not replace the
    required fresh Skilled Worker review,” and plan staffing requires
    a fresh reviewer who never reviews their own implementation
    (Skilled Worker: Muse Ember 1.1 Max 300K; disclosed fallback only
    if unavailable). P2-07 PASS (“no blocker to Q53”) covers the
    pre-fix diff, not this fix.
  - **OPEN-H:** no hardware Duplicate snapshot has ever published one
    selectable mirror surface (see Q53 chronology). Fixture mirror
    joins are not hardware proof.

### C6 — Disabled/Missing handling and blocker policy

Criterion: ignore disabled entries for dispatch; omit enabled `Missing`
before target validation (A/B/C → A/C, B reserved for exact return);
distinguish `NoEnabled` from `NoneConnected`; required ambiguity/
unavailability, failed acquisition, stale input, invalid targets, or no
usable selection block all effects (plan gate “Selection / Contracts”).

- Files: `avalonia/src/EveWindowArranger.Core/Contracts/MonitorSelection.cs`;
  `MonitorSelectionTests.cs`, `BatchContractTests.cs`, `ConsumerTests.cs`.
- Commits: `8c1b524` / `0c534ba`.
- Recorded evidence (P2-06 command isolation): Contracts
  `contracts-77e307b0aa854e7fb8d3311d645e0b10` — 121 passed, 0 failed,
  0 skipped; Headless `headless-e1809c02cf7a461dbf9ac6580076e426` —
  47/0/0. Both modes covered for busy, stale, invalid, and failed reads;
  history survives failed capture.
- Status: **RECORDED** (deterministic Contracts/Headless per the
  Validation Strategy). Post-fix Linux Contracts/Headless runs above
  corroborate. Final P2-09 collection on integrated code still required.

### C7 — One fresh engine snapshot per admitted command

Criterion: each admitted All/New uses one fresh engine snapshot
throughout, never preview data or a mid-batch reread; topology alone
causes no abort, retry, or rollback (plan gate
“Boundaries / Contracts + Headless”).

- Files: Core contracts above; `WindowsDisplaySource.cs`;
  `WindowsMonitorBindingResolverTests.cs`, `DownstreamDisplayReplayTests.cs`.
- Commits: `8c1b524` / `0c534ba`.
- Recorded evidence (P2-06): audit baseline Contracts
  `contracts-5ced9b8ac04741bba367e520ef304c1a` (119/0/0); Windows replays
  `windows-b2cfba68e102444abf55ca9fd0fac476` (112/0/2, before isolated
  revision cases) and final `windows-9343a51108ae459f82bdc208a6b113f2`
  (114/0/2; all three downstream replays passed); Contracts
  `contracts-77e307b0aa854e7fb8d3311d645e0b10` (121/0/0); Headless
  `headless-e1809c02cf7a461dbf9ac6580076e426` (47/0/0). Preview probes
  and settings invariance were checked without client probes.
- Status: **RECORDED** (deterministic). The Windows replay corroboration
  is pre-fix baseline; if the final P2-09 collection re-confirms replay
  fixtures in the post-fix Windows run, that strengthens but does not
  change the gate assignment. No hardware result is required for C7.

### Q53 — Supervised three-stage hardware check (+ Phase 4 replay supply)

Criterion: pass the reserved three-stage check on Jeff's two monitors —
Extend (two surfaces) → Duplicate (one selectable surface with native
mirror confirmation) → restored Extend (two surfaces, original exact
bindings resolve again) — and supply replayable surface/selection facts
to Phase 4 ([spec](avalonia-02-monitor-discovery_spec.md#success-criteria);
[plan Q53 procedure](plan.md#validation-strategy)).

Deterministic sub-part (Phase 4 replay supply): **RECORDED.** Files
`DownstreamDisplayFixtures.cs` and `DownstreamDisplayReplayTests.cs`
define synthetic inputs (Windows physical pixels; revisions 1–4:
portrait surface at 150%, taskbar-only reduction, absence stage,
exact return). Recorded in `windows-9343a51108ae459f82bdc208a6b113f2`
(114/0/2) and later runs to 128/0/2 (pre-fix). These fixtures assert no
preset projection or placement outcome and are not hardware evidence.

Hardware sub-part: **OPEN-H + OPEN-W + OPEN-R.** Every recorded
supervised Duplicate attempt failed or was diagnostic-only:

| Run | Recorded outcome |
| --- | --- |
| `windows-fe90bc9dbc36442094ddeec57a73b90f` | Failed at the 90-second Duplicate deadline. Extend passed at revision 1 (two 1920×1080 views, 100%, GDI 1 primary `(0,0)`, GDI 2 `(1920,0)`). No confirmed Duplicate/restoration stage. |
| `windows-5b728bf5fcc6419a9b5eec25474fe584` | One minute per stage. Extend passed 20:44:07; Jeff confirmed Duplicate before the 20:45:07 deadline; last stable observation still two views at revision 1. Duplicate failed; no restoration capture. Does not prove fresh reads succeeded after the switch. |
| `windows-4ac0f81300104efb849c595a356faa98` | Diagnostic: 98 Duplicate attempts — database Clone + `UnmatchedView` (1237), two routes/sources/views, one matching GDI monitor, zero missing modes. Strict name join rejects before grouping. Jeff returned to Extend (revision 1). No selectable Duplicate snapshot; no accepted restoration. |
| `windows-3142ef5534c448a48c0a935c85d05c83` | Post-join-fix run failed Duplicate. All 135 Clone samples `UnmatchedView` (1237). Journal samples topology separately; cannot identify the in-join rejection. Q53 blocked; do not relax checks or repeat without specific evidence. |
| `windows-76cb93f6af704eefab1fc6ddc71c4fb6` | All 113 Clone samples failed only `TargetSetMismatch` (standard database set ≠ active set). Later virtual-aware comparison matched Clone + both exact targets in 113/113 but could not authorize a join. This diagnosis motivated `be58433`. Final stable pair at revision 1 is explicitly **not** restoration proof. Reservation released. |

Latest recorded Extend fact (retained across runs): two available
single-route 1920×1080 views at 100%, full work areas, both original
bindings resolved at revision 1. No run records: a published Duplicate
surface, an accepted restored-Extend stage after Duplicate, or Jeff's
Identify-number comparison for a successful Duplicate stage.

Fix under verification: `be58433` (virtual-aware database sizing + query
in the guarded join; live checks and exact distinct-target matching
unchanged; no shared-contract change) with `89f4021` (note correction).
Still required, in order: (1) Windows suite incl. query-boundary
fixture; (2) fresh independent Skilled Worker review; (3) supervised
Duplicate retry. Until then Q53 remains open; a timeout, skipped stage,
or fixture pass is not hardware acceptance.

#### Scope of any acceptance claim — pending Jeff's confirmation

Any acceptance claim arising from this mapping is scoped **only** to
Jeff's two-monitor, single-GDI-monitor Duplicate shape (one matching GDI
monitor, two active routes/targets), once hardware evidence for that
shape exists — **pending Jeff's confirmation** (static review F-07). It
must not be generalised to mixed clone/extend subgroups (a cloned pair
plus an independent third display: two GDI monitors, where the cross-view
topology query is not taken and acquisition fails closed with
`NoDatabaseEvidence` / `ExpectedSingleMonitor`) or to other drivers or
operating systems. Mixed clone/extend subgroups remain fail-closed and
out of scope, not accepted by the two-monitor shape. This scope limit is
a retained limitation, not a regression.

## P2-07 review boundary (do not over-claim)

Recorded P2-07 evidence covers the pre-fix integrated diff only:
locked build SDK 10.0.405 (0 warnings, 0 errors after the CS9124 fix);
Windows `windows-a5bee07ab3134d75b79bde509f811838` (114/0/2);
independent static review PASS, “no blocker to Q53”; Windows rerun
`windows-cfd8596f083646f184059d295391b1e5` (115/0/2). It does not review
`be58433`, does not run the query-boundary fixture, and does not observe
Duplicate hardware. Parallel cloud static review of the Q53 diff, when
complete, likewise does not replace **OPEN-R**.

## What blocks final P2-09 acceptance

1. **OPEN-W** — Run the Windows suite on Jeff's Windows PC at the
   integrated fix commit, including
   `VirtualCloneDiagnosticTests` query-boundary fixture plus retained
   cross-view counterexamples. Record run ID, TRX counts, and skips.
   Compare against the derived prediction (129 passed, 2 skipped) —
   a prediction to check, not a recorded pass (F-06).
2. **OPEN-R** — Fresh, read-only Skilled Worker review (never the
   implementer) of the proof and rejection paths. Record role, model,
   environment, scope, rationale, and findings. Resolve findings with
   independent re-checks as needed.
3. **OPEN-H** — Supervised Q53 retry: Jeff alone switches modes
   (one minute per stage; `EVE_MONITOR_NATIVE_EVIDENCE=1`,
   `-MonitorSequence -TimeoutSeconds 240` under bundled pwsh). Require
   advancing revisions, one Duplicate surface with two confirmed routes,
   restored Extend resolving only original exact tuples, redacted
   journal outcomes, and Jeff's Identify observations. Only a successful
   stage verdict permits the next manual switch.
4. **Final P2-09 collection** — Fast Checker collects final build,
   suite, and diff evidence on integrated code (integration branch plus
   merged fix), updates this draft to a final mapping, and reports any
   remaining gaps. Separate gates follow: Jeff's acceptance, then
   `spar-retain` approval (P2-10), then merge approval; verify merged
   main before Phase 4.

## Open questions for Jeff

1. Status taxonomy: is **RECORDED** for Contracts/Headless-gated
   criteria (L2, C6, C7) acceptable in the final mapping, with
   **OPEN-W/R/H** reserved for Windows/review/hardware-gated criteria —
   or should every criterion stay OPEN until the post-fix Windows suite
   and integration re-collection complete?
2. Reviewer assignment: confirm the fresh Skilled Worker for **OPEN-R**
   (local Windows, Muse Ember 1.1 Max 300K per staffing policy; Grok 4.5
   checker and cloud static review explicitly non-substituting) and the
   order Windows suite → review → Q53 retry.
3. Retry abort rule: if the retry shows the standard database set (not
   virtual-aware Clone) or any live check fails, stop and diagnose —
   do not relax checks or use the diagnostic comparison as a fallback?
4. Integration order: land `cursor/q53-virtual-clone-fix`
   (`be58433` + `89f4021`) into `integration/2026-12-15` before the
   Windows run, and re-verify merged main after the end-of-day merge
   before Phase 4 starts?
5. Identify evidence: will Jeff record Windows Display Settings
   Identify observations at each stage for comparison with GDI view
   numbers, without claiming general equivalence?
6. Final collection owner: confirm a Fast Checker (Muse Ember 1.1 Max
   300K) collects final P2-09 build/suite/TRX/diff evidence after
   items 1–3 above, superseding this draft?
7. Acceptance scope (F-07): confirm Phase 2 acceptance will claim only
   Jeff's two-monitor, single-GDI-monitor Duplicate shape proven on his
   hardware, with mixed clone/extend subgroups remaining fail-closed
   and open? The scope statement above is **pending Jeff's
   confirmation**.

## Explicit non-claims

- No Windows suite pass is claimed for fixed code; the query-boundary
  fixture has not run anywhere yet. The derived 129 passed, 2 skipped
  figure above is a prediction (F-06), not a recorded result.
- No acceptance is claimed for mixed clone/extend subgroups or other
  drivers/OS; any future claim is scoped to Jeff's two-monitor,
  single-GDI shape, pending Jeff's confirmation (F-07).
- No fresh Skilled Worker review pass is claimed for `be58433`.
- No Duplicate hardware pass, selectable mirror surface, or accepted
  restoration stage is claimed. Stable Extend at revision 1 after a
  failed Duplicate attempt is not restoration proof.
- Linux build/suite results, fixture passes, simulated three-stage
  sequences, and historical Revision 1 runs are not hardware acceptance.
- This draft suggests no code, test, staffing, or merge action beyond
  recording the gaps above.
