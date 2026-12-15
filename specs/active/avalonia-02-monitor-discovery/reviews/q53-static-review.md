# Q53 virtual-clone fix — read-only static review

**Plain statement: this static review does not replace the required fresh
Skilled Worker review or the Windows runs.** It does not replace the fresh,
independent, local Skilled Worker review required by the plan and the Q53 fix
note, the Windows suite run on Jeff's Windows PC, or the supervised Q53
three-stage hardware run in which Jeff switches display modes by hand. No
Windows test, Windows review, or hardware run is claimed as passed in this
review. Where this review cites a build or test count, it cites only a count
already recorded in the reviewed documents; this reviewer did not rerun those
suites and executed no native display APIs.

## Scope reviewed

- Base: `main` `0c534ba` ("Merge pull request #11"), which is also the tip of
  `integration/2026-12-15` from which this review branch starts.
- Reviewed commits on `cursor/q53-virtual-clone-fix`, in order:
  - `be58433` "fix(windows): use virtual-aware database query for Q53 clone join"
    (parent is directly `0c534ba`);
  - `89f4021` "docs(workflows): record Q53 fix approval and landed
    virtual-aware query" (parent is `be58433`; touches only
    `q53-virtual-clone-fix.md`).
- Diff reviewed: `git diff 0c534ba..89f4021` — 6 files, 134 insertions,
  32 deletions:
  - `avalonia/src/EveWindowArranger.Windows/Displays/WindowsNativeDisplayReader.cs`
  - `avalonia/tests/EveWindowArranger.Windows.Tests/Displays/MonitorSequenceCapture.cs`
  - `avalonia/tests/EveWindowArranger.Windows.Tests/Displays/VirtualCloneDiagnosticTests.cs`
  - `specs/active/avalonia-02-monitor-discovery/dev-manager-handoff.md`
  - `specs/active/avalonia-02-monitor-discovery/plan.md`
  - `specs/active/avalonia-02-monitor-discovery/q53-virtual-clone-fix.md`
- Phase 2 context also read on `cursor/phase-2-progress-docs` (open PR #12,
  commits after `89f4021` are **context only, not under review**):
  `plan.md`, `dev-manager-handoff.md`, `q53-virtual-clone-fix.md`, and
  `specs/AVALONIA-ROADMAP.md`. Where the progress branch already changes
  wording that the reviewed commits left inconsistent, this review says so
  explicitly; crediting the later branch does not change what the reviewed
  commits themselves say.
- Line numbers below refer to the reviewed tip `89f4021` unless a location is
  explicitly marked integration-main or progress-branch. Product files exist
  on this review branch only at their `0c534ba` versions, so paths without a
  branch marker must be read at `89f4021`.

### Trace sources

- Spec (`avalonia-02-monitor-discovery_spec.md`, unchanged by the reviewed
  commits): Scope including mirrored/duplicate-model displays; Constraints
  (integral physical pixels; discovery never mutates settings); Success
  Criteria L3 (exact saved-bounds matching), L4 (confirmed mirror = one
  number/one selectable surface; failed acquisition is not absence), and Q53
  (reserved supervised three-stage check); Decisions Q52 (group only on
  explicit Windows topology confirmation; equal bounds never establish
  mirroring); Open Questions (Q53 remains mandatory).
- Plan (`plan.md`): Execution Constraints (sequential delivery; staffing,
  fresh read-only Skilled Workers, never review one's own implementation;
  record role/model/environment; desktop checks sequential, never automate
  display changes); task P2-08 (Q53 history and the three remaining gates as
  completed in the progress branch); Native evidence / Q53 investigation and
  Mapping rules table; Validation Strategy (deterministic gates, Q53
  supervised procedure, journal-diagnostic-only rule).
- Q53 fix note (`q53-virtual-clone-fix.md`): Hardware evidence (run
  `windows-76cb93f6af704eefab1fc6ddc71c4fb6`, all 113 Clone samples failed
  only `TargetSetMismatch`); Proposed correction items 1–3; Verification
  before acceptance bullets.
- Progress-branch context (PR #12): `plan.md` P2-08 paragraph listing the
  three remaining gates; `dev-manager-handoff.md` "Cloud-doable next steps"
  table (static review is a read-only checker and "does not replace the
  required fresh Skilled Worker review"); `specs/AVALONIA-ROADMAP.md`
  "Next: Phase 2 … is in progress at P2-08 (Q53)".

## Verdict summary

No blocker or high-severity code defect was found by static inspection. The
production change faithfully implements Proposed correction items 1–3 of the
Q53 fix note: the guarded cross-view join now uses
`QDC_DATABASE_CURRENT | QDC_VIRTUAL_MODE_AWARE` (0x14) for both buffer
sizing and query, between the two active-route reads, with every live clone
guard unchanged, and the post-rejection diagnostic is now an explicitly
labelled standard-mode comparison that is never used as a fallback.

That is a statement about the diff text only. Phase 2 acceptance remains
blocked on the gates the documents themselves list: the Windows suite
(including the new fixture), a fresh independent Skilled Worker review, and
the supervised Q53 retry on Jeff's hardware.

| Severity | Count | Finding ids |
| --- | --- | --- |
| Blocker | 0 | — |
| High | 0 | — |
| Medium | 1 | F-01 |
| Low | 4 | F-02, F-03, F-04, F-05 |
| Info | 2 | F-06, F-07 |

Severity key: Blocker = would falsify the join or acceptance claim as
written; High = wrong mirror grouping, wrong saved-binding outcome, settings
mutation, or a guard silently dropped; Medium = a required verification gate
is not actually closed by the evidence as written; Low = documentation or
maintainability defect that can mislead a later reader or run; Info = scope
limit or expected-count note for the acceptance mapping, not a defect in the
reviewed code.

## Findings

### F-01 — Medium — Query-boundary fixture proves the helper, not the production call-site selection or the real delegate path

- **Severity:** Medium
- **Files and lines:**
  - `avalonia/src/EveWindowArranger.Windows/Displays/WindowsNativeDisplayReader.cs:72-75`
    — the only production selection of the virtual-aware query (inside
    `ReadCore`, between the first `ReadPaths` and the `SameRoutes` re-read).
  - `avalonia/src/EveWindowArranger.Windows/Displays/WindowsNativeDisplayReader.cs:83-85`
    — the diagnostic call site that must stay standard-mode.
  - `avalonia/src/EveWindowArranger.Windows/Displays/WindowsNativeDisplayReader.cs:267-277`
    — the new delegate types and the
    `ReadVirtualAwareDatabaseTopology` helper the test exercises.
  - `avalonia/tests/EveWindowArranger.Windows.Tests/Displays/VirtualCloneDiagnosticTests.cs:80-84`
    — the new test calls the helpers directly with fake delegates and asserts
    the sizing/query flag sequences `[4, 4|VirtualModeAware]`; lines 108–130
    are the fakes, so no real P/Invoke delegate is invoked.
- **Traces to:** `q53-virtual-clone-fix.md` Verification before acceptance,
  bullet 1 (lines 60–63: "Add a regression at the query boundary … Assert
  the sizing and query flags. Injecting a preselected topology into the join
  alone cannot catch this bug") and bullet 2 (lines 63–65: run the Windows
  suite, then obtain fresh independent local Skilled Worker review); plan
  P2-08 remaining gates (progress-branch `plan.md:248-252`).
- **Finding:** The new fixture is a genuine improvement over the older
  preselected-topology tests: it pins the flag computation
  (`4u` standard vs `4u | VirtualModeAware` virtual) on *both* the sizing
  and the query call, reproduces the hardware shape (standard Clone with
  target `…03` mismatches the live set; virtual-aware Clone with target
  `…02` matches), asserts the rejection carries exactly
  `["TargetSetMismatch"]`, and asserts the virtual-aware join yields one
  available surface, number 1, proof route/distinct-source counts 2/2
  (test lines 86–107). However, the two production lines that actually
  select the mode — line 74 (virtual-aware in the join) and lines 84–85
  (standard in the diagnostic) — are not exercised by any test: reverting
  either selection would leave this fixture green. Likewise, the
  delegate-mediated invocation of the real
  `GetDisplayConfigBufferSizes`/`QueryDatabaseTopology` externs
  (`WindowsDisplayApi.cs:140,147-148`) is new runtime surface; pre-fix
  recorded evidence exercised direct calls to those APIs, and the fixture
  exercises only managed fakes. Statically, lines 72–75 and 267–291 are
  correct (see V-01), so this is a verification-coverage gap, not a code
  defect.
- **Expected closure:** the fresh Skilled Worker's read of the two call
  sites, the Windows suite executing the new fixture, and the supervised
  Q53 run exercising the real delegate path on Jeff's desktop. This review
  does not close any of those.

### F-02 — Low — Diagnostic rename leaves two stale pointers: the historical journal field and the plan's "subsequent virtual-aware" methodology

- **Severity:** Low
- **Files and lines:**
  - `specs/active/avalonia-02-monitor-discovery/q53-virtual-clone-fix.md:30-32`
    — "Inspect `CloneRejection` and `StandardDatabase` on Clone rows" for the
    local evidence file from run `windows-76cb93f6af704eefab1fc6ddc71c4fb6`.
  - `specs/active/avalonia-02-monitor-discovery/plan.md:272-276` (reviewed
    branch; same bullet on the progress branch) — "Compare the exact in-join
    database target counts and membership with a subsequent virtual-aware
    database query after rejection."
  - `avalonia/tests/EveWindowArranger.Windows.Tests/Displays/MonitorSequenceCapture.cs:132`
    — post-fix journals write the renamed `StandardDatabase` property.
- **Traces to:** `q53-virtual-clone-fix.md` Proposed correction item 3
  (lines 50–52: label the diagnostic, never use it as a fallback) and
  Hardware evidence (lines 16–25); plan Validation Strategy Q53 paragraph
  ("The journal's separate `QDC_DATABASE_CURRENT` sample is diagnostic
  only").
- **Finding:** `89f4021` renamed `VirtualDatabase` to `StandardDatabase` in
  the fix note to match the new code, but the file it points at
  (`windows-76cb…/data/duplicate.jsonl`) was produced *before* `be58433` and
  therefore contains `VirtualDatabase` — a virtual-aware comparison with
  matching results — not `StandardDatabase`. Following the instruction
  literally on that historical file finds no such field, and on future
  journals the same-named slot has inverted semantics (standard-mode,
  expected `MatchesActive = false` in the observed shape, versus the old
  virtual-aware `true`): it is a meaning change, not a pure rename. The
  plan bullet has the same tense problem for future runs: after this fix
  there is no "subsequent virtual-aware database query after rejection";
  the in-join rejection itself now carries the virtual-aware facts in
  `CloneRejection`, and the subsequent sample is the standard comparison.
  The bullet remains accurate as a description of how the historical trace
  was diagnosed, but not as instructions for the next supervised run. A
  one-line clarification in each place (historical file: `VirtualDatabase`;
  post-fix journals: `StandardDatabase`, diagnostic only) would remove the
  trap. Neither document was corrected on the progress branch either
  (progress-branch `q53-virtual-clone-fix.md:31` and `plan.md:281` carry
  the same wording).

### F-03 — Low — On the reviewed commits, plan/note status lines omit the fresh Skilled Worker review gate (progress branch already repairs the plan paragraph)

- **Severity:** Low
- **Files and lines:**
  - `specs/active/avalonia-02-monitor-discovery/plan.md:11-13` (reviewed
    branch) — status says P2-08 is "pending the Windows suite and supervised
    retry" only.
  - `specs/active/avalonia-02-monitor-discovery/plan.md:244-245` (reviewed
    branch) — "The Windows suite … and the supervised Q53 retry still
    require Jeff's Windows PC" (sentence ends the P2-08 paragraph without
    the review gate).
  - `specs/active/avalonia-02-monitor-discovery/q53-virtual-clone-fix.md:3-5`
    — status lists the Windows suite and supervised retry as pending.
- **Traces to:** plan Execution Constraints (`plan.md:32-38` on the reviewed
  branch: use fresh read-only Skilled Workers; never review one's own
  implementation); `q53-virtual-clone-fix.md:63-65` Verification bullet 2;
  the same diff's `dev-manager-handoff.md:20-22`, which *does* list "a fresh
  independent Skilled Worker review".
- **Finding:** Within `be58433`/`89f4021` taken alone, a reader of just the
  plan status or the fix-note status could conclude only two gates remain,
  while the handoff in the same diff and the fix note's own verification
  bullet preserve all three. The progress branch (PR #12, not under review)
  already repairs the plan P2-08 paragraph to list all three gates
  (progress-branch `plan.md:248-252`: Windows suite, fresh independent
  Skilled Worker review, supervised Q53 retry) and its handoff repeats them
  (`dev-manager-handoff.md:23-28` progress branch). Recorded here so the
  acceptance mapping does not inherit the reviewed-branch wording if that
  branch is ever merged without the progress branch.

### F-04 — Low — Staffing constraint and the recorded cloud implementation are left unreconciled

- **Severity:** Low
- **Files and lines:**
  - `specs/active/avalonia-02-monitor-discovery/plan.md:32-33` (reviewed
    branch; progress branch `plan.md:35-36` unchanged) — "local T3 Windows
    only, normal speed, no cloud agents".
  - `specs/active/avalonia-02-monitor-discovery/plan.md:229-230` (reviewed
    branch; progress branch `plan.md:232-233`) — "Skilled Worker (Muse
    Ember 1.1 Max 300K), Grok Build cloud (Linux), implemented it on branch
    `cursor/q53-virtual-clone-fix`".
- **Traces to:** plan Execution Constraints staffing bullet, including
  "Record actual role, model, environment, scope, rationale and findings
  per step; stop on spec drift" (`plan.md:40-41` reviewed branch); progress
  branch `dev-manager-handoff.md` cloud-doable table, which authorises
  cloud *documentation/static-review* steps while expressly preserving the
  Skilled Worker and Windows gates.
- **Finding:** The diff transparently records the implementation
  environment (good, and required), and records Jeff's approval of the
  *query fix* on Dec 15, 2026 — but it neither amends the "no cloud agents"
  constraint nor records an exception/approval for departing from it for
  implementation. A static reader therefore sees an unexplained
  contradiction. This review makes no finding that the work was
  unauthorised: the staffing policy may have evolved for implementation
  with the Windows gates retained (as the progress handoff assumes for
  documentation steps), but the plan text as reviewed does not say so.
  This cloud static review itself is the read-only checker category the
  progress handoff describes; it is not the implementation and does not
  cure the wording. Flagged for Jeff to confirm or amend.

### F-05 — Low — `QDC_DATABASE_CURRENT` value `4u` is hard-coded in production and duplicated in the test, with no named constant

- **Severity:** Low
- **Files and lines:**
  - `avalonia/src/EveWindowArranger.Windows/Displays/WindowsNativeDisplayReader.cs:281`
    — `var databaseCurrent = 4u | (virtualAware ? VirtualModeAware : 0u);`
  - `avalonia/tests/EveWindowArranger.Windows.Tests/Displays/VirtualCloneDiagnosticTests.cs:83-84`
    — asserts literal `4u` and `4u | VirtualModeAware` sequences.
  - `avalonia/src/EveWindowArranger.Windows/Displays/WindowsDisplayApi.cs:7-8`
    — only `VirtualModeAware` (0x10) and `ActiveVirtualPaths` are named;
    there is no `DatabaseCurrent` constant alongside them.
- **Traces to:** `q53-virtual-clone-fix.md` Proposed correction item 1
  (lines 42–46: 0x04 alone vs 0x14 combined) and its QueryDisplayConfig
  flags reference; plan Q53 investigation QueryDisplayConfig bullet.
- **Finding:** The values are correct (`0x04 | 0x10 = 0x14`) and the test
  usefully pins them, but the reviewed diff adds a second hard-coded copy
  of the base flag instead of single-sourcing it next to `VirtualModeAware`
  in `WindowsDisplayApi`. Drift risk only; no behaviour defect today. (The
  production literal itself predates this diff; the duplication in the test
  is what the diff adds.)

### F-06 — Info — Expected post-fix Windows count is nowhere recorded; derived expectation is 129 passed / 2 opt-in skips

- **Severity:** Info
- **Files and lines:**
  - `avalonia/tests/EveWindowArranger.Windows.Tests/Displays/VirtualCloneDiagnosticTests.cs:52`
    (one test renamed, count-neutral) and `:70-71` (one new `[Fact]` added):
    net +1 test in the diff.
  - `specs/active/avalonia-02-monitor-discovery/plan.md:216-217` (reviewed
    branch) — last recorded pre-fix Windows run: 128 passed, 0 failed,
    2 expected opt-in skips (`windows-ad614f686ef54c699e1dfe54c6e7f0b9`).
- **Traces to:** plan Validation Strategy ("Record commit/diff, commands,
  run IDs, summary/TRX counts, skips and evidence type"), and
  `q53-virtual-clone-fix.md` Verification bullet 2 (run the Windows suite).
- **Finding:** Neither reviewed commit states the expected post-fix Windows
  total. Arithmetically, 128 + 1 added fixture = **129 passed, 0 failed,
  2 opt-in skips** is the expectation *if* the new fixture passes and
  nothing else changes. This is a derived expectation for the Windows run
  packet / P2-09 mapping, **not** a recorded pass; the progress branch
  likewise records that the new fixture "has not run anywhere yet"
  (progress-branch `plan.md:249-250`). Per F-01, even a green 129 run will
  prove the fixture/helper path with fakes, not the real delegate P/Invoke
  path, which only the supervised Q53 run exercises.

### F-07 — Info — Mixed clone+extend subgroups remain fail-closed and out of scope; the fix covers only the single-GDI-monitor cross-view shape

- **Severity:** Info (retained limitation, not a regression)
- **Files and lines:**
  - `avalonia/src/EveWindowArranger.Windows/Displays/WindowsNativeDisplayReader.cs:72`
    — the topology query is taken only when `monitors.Length == 1`.
  - `avalonia/src/EveWindowArranger.Windows/Displays/WindowsNativeDisplayReader.cs:104-158`
    — `CheckCrossViewClone` guard set is unchanged by the diff.
  - `avalonia/tests/EveWindowArranger.Windows.Tests/Displays/CrossViewCloneTests.cs:220-230`
    — pre-existing multiple-monitors-plus-unmatched-path rejection,
    unchanged by the diff.
- **Traces to:** spec Decisions Q52 (group only on explicit topology
  confirmation; keep unrelated surfaces selectable; leave mapping
  unavailable/unproven rather than guessing) and Scope mirrored-display
  bullet; plan Mapping rules ("Multiple active source names, only one
  matching primary GDI monitor" row; "Distinct enumerated desktops with
  equal rectangles" row) and Q53 investigation DisplayView bullet ("Global
  Clone alone is not evidence for subgroups of a mixed desktop");
  `q53-virtual-clone-fix.md:56-57` ("not every Windows driver or mixed
  clone/extend setup").
- **Finding:** With a cloned pair plus an independent third display there
  are two GDI monitors, so line 72 never queries a topology and the
  cross-view check rejects with `NoDatabaseEvidence` /
  `ExpectedSingleMonitor` — acquisition fails closed (bounded retry, then
  throw) instead of publishing a guessed surface. That behaviour is
  pre-existing, unchanged by `be58433`/`89f4021`, and consistent with the
  fail-closed rules above. The acceptance wording must therefore claim
  only Jeff's two-monitor Duplicate shape (one GDI monitor, two routes),
  once hardware evidence exists; it must not generalise to mixed
  clone/extend desktops or other drivers.

## Verified items (static inspection; no executed evidence added)

- **V-01 Flags and placement are correct.** `ReadPaths` still uses
  `ActiveVirtualPaths` = 0x12
  (`WindowsDisplayApi.cs:8`; reader lines 326–331). The guarded join now
  calls `ReadVirtualAwareDatabaseTopology` at reader line 74, between the
  active-route reads at lines 70 and 75, and `ReadCurrentTopology`
  (lines 279–291) computes one `databaseCurrent` value used for *both*
  `GetDisplayConfigBufferSizes` and the database query (0x14 virtual /
  0x04 standard), returning the topology id plus taken target keys.
  Traces to fix-note item 1 and plan Mapping rules. The 0x14 combination
  itself was already exercised on Jeff's hardware in the pre-fix
  post-rejection diagnostic (113/113 samples, fix-note Hardware evidence
  table); its use *inside* the join via delegates remains unexecuted
  pending the Windows/Q53 gates (F-01, F-06).
- **V-02 Every live clone guard is unchanged.** `CheckCrossViewClone`
  (reader lines 104–158) still requires, with no diff hunk in that method:
  database evidence present, topology Clone (id 2), exact target count,
  no duplicate database target, exact distinct target-set equality,
  single desktop monitor, primary, a matching view, every present source
  bound equal to the desktop, at least two routes, no duplicate active
  target, all targets available, no missing source mode, and coherent
  source ownership. `JoinWithProof` (lines 171–175) still throws
  `UnmatchedView` before publishing any geometry when the check rejects.
  Traces to fix-note item 2 and plan Mapping rules "Multiple active
  source names…" row. Non-atomicity of the separate Windows calls is
  pre-existing, unchanged in call count by this diff (same two calls,
  different flags), and is mitigated exactly as the plan already requires:
  `SameRoutes` re-read (lines 75, 294–306) in production and paired
  stable captures in the supervised diagnostic.
- **V-03 No merging by bounds, position, panel, or virtual flag.**
  Equal-bounds independent surfaces are still kept separate; the
  pre-existing `CrossViewCloneTests` (including
  `MatchedIndependentMonitorsNeverCollapseEvenWithStaleDatabaseClone`,
  lines 234–272) are untouched by the diff, and routes are still grouped
  by monitor/source name in `JoinWithProof` except in the guarded
  cross-view case. Traces to spec Q52 and plan "Distinct enumerated
  desktops…" row.
- **V-04 One surface, one number, no panel identity for a confirmed
  cross-view clone.** The new fixture asserts a single available geometry
  with `Number == 1` and proof `RouteCount`/`DistinctSourceCount` of 2/2
  (test lines 98–107); in `JoinWithProof` the panel-identity branch
  requires exactly one route (lines 220–223), so a two-route clone
  publishes no individual identity — as the retained cross-view test also
  asserts. Work area/number come from the single visible GDI monitor.
  Traces to spec L4 and plan Mapping rules.
- **V-05 The diagnostic can never authorise a join.** The standard-mode
  comparison is computed only in the catch at reader lines 82–88
  (diagnostics on, final attempt, rejection present), attached to the
  exception, and the original rejection is rethrown; `CompareStandardDatabase`
  (lines 251–264) reports only topology id, target count, set-equality,
  and native error code — no keys, names, or panel ids — and the journal
  consumer (`MonitorSequenceCapture.cs:132`) serialises only that record.
  `MonitorSequenceCapture.ReadDatabaseTopology` (lines 56–60) now passes
  `virtualAware: false` explicitly, preserving its pre-existing
  standard-database journal label. Traces to fix-note item 3 and plan
  Validation Strategy journal rule.
- **V-06 Read-only, no shared-contract change.** The 6-file diff contains
  no `QueryDisplayConfig` setter, no `SetDisplayConfig`, no settings or
  storage writes, no window movement, no UI, and no Core contract files;
  both database queries are reads of the current configuration. Traces to
  spec Constraints/Out of Scope and plan Execution Constraints
  ("Preserve … disabled shell and production settings", "Limit changes to
  discovery, necessary consumer safeguards, fixtures and SPAR").
- **V-07 Negative cases retained; renamed diagnostic test preserves its
  assertions.** `CrossViewCloneTests.cs` has no diff hunk, and
  `StandardComparisonReportsOnlyCountsMembershipAndNativeErrors`
  (test lines 52–65) keeps the same four assertions as its
  `VirtualComparison…` predecessor, including error-code-only reporting
  for a private exception message. Traces to fix-note Verification
  bullet 2 ("Retain negative cases…").
- **V-08 Acquisition failure is still distinguishable from an empty
  desktop.** Rejections still surface as `ChangedDuringRead`
  (retry code 1237; reader lines 435–441), retried fewer than 3 attempts
  in `ReadCore` (lines 65, 88–92) and then propagated; no failure path in
  the diff publishes an empty or partial snapshot, and a sizing/query
  failure on the 0x14 flags likewise fails closed (no standard-mode
  production fallback — see Open question Q5). Traces to spec L4 and plan
  Mapping rules "Torn reads…" row.
- **V-09 Recorded evidence in the reviewed docs is bounded honestly.**
  The fix note states "The supervised test has not passed" (line 5) and
  that a timeout/skipped stage/fixture pass is not hardware acceptance
  (lines 70–72); the reviewed plan paragraph records Linux figures only
  (locked build 0/0; Contracts `contracts-69731222b1f14e7b9521d2e12fd61084`
  120/1-skipped; Headless `headless-b6cdf03004624b4fa9ee16a296af122f`
  46/1-skipped) and states the Windows suite and supervised retry remain
  outstanding. This reviewer neither confirms those Linux counts by
  execution nor treats the pre-fix Windows 128-pass run as post-fix
  evidence (F-06). Traces to plan Validation Strategy evidence rule.
- **V-10 No stale production symbols remain on the reviewed branch.**
  All remaining `ReadCurrentTopology` call sites pass `virtualAware`
  explicitly (the parameter default was removed), and neither
  `CompareVirtualDatabase` nor a `VirtualDatabase` journal property
  remains in code on `89f4021` (verified by grep over the reviewed tip);
  the only `StandardDatabase` consumers are the diagnostic call site, the
  journal property, and the renamed test. Traces to fix-note item 3
  labelling requirement.

## Open questions for Jeff

1. **Staffing wording (F-04):** Was the Grok Build cloud (Linux)
   implementation of `be58433` an approved exception to the plan's
   "local T3 Windows only, no cloud agents" constraint, or should the
   constraint be amended to record that cloud implementation plus local
   Windows verification is acceptable for Phase 2?
2. **Call-site regression (F-01):** Should a future change attempt to
   cover the `ReadCore` mode selection (reader lines 74, 84–85) with an
   automated test if a seam becomes feasible, or is the intended closure
   the fresh Skilled Worker's manual call-site read plus the Windows
   suite and supervised Q53 real-path run?
3. **Journal wording (F-02):** Before the Windows/Q53 run packet is used,
   should the fix note and plan be amended to say the historical
   `windows-76cb…` journal carries `VirtualDatabase` while post-fix
   journals carry the standard-mode `StandardDatabase` diagnostic?
4. **Scope of acceptance (F-07):** Confirm Phase 2 acceptance will claim
   only the two-monitor, single-GDI-monitor Duplicate shape proven on
   Jeff's hardware, with mixed clone/extend subgroups remaining
   fail-closed and open.
5. **No production fallback (V-08):** Confirm it is intended that if the
   0x14 sizing/query fails on some driver/OS, the cross-view read retries
   and then fails acquisition closed rather than falling back to the
   standard database query for the join.
6. **Fresh Skilled Worker assignment:** Who is assigned, on which local
   Windows environment and approved model, for the required fresh
   independent review — noting this cloud static review does not satisfy
   that gate (see the plain statement at the top)?
