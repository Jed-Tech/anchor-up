# Implementation Plan for Avalonia monitor discovery

## Summary

Jeff approved implementation on December 14, 2026, starting at `898f51b`.
PR #11 merged P2-00 through P2-07 to main at `0c534ba`. The
[Q53 correction](q53-virtual-clone-fix.md) passed on `integration/2026-12-15`
at `3f90915`. Jeff accepted Phase 2 and approved retention on December 15.
See the [final mapping](p2-09-acceptance.md) and [closeout](p2-10-closeout.md).
Integration merge approval and verification on main remain pending.

## Approach

Keep per-monitor-aware enumeration, explicit route joins, immutable observations
and canonical comparison. Classify native evidence before emitting surfaces.
Separate coherent but uncertain mappings from torn or failed reads. Resolve saved
`MonitorBinding` values against that inventory, never against hardware candidates.
Exercise the resulting matches through `MonitorSelection.Select` without enabling
production arrangement in the private fixture engine.

## Execution Constraints

The local policy below governed the Windows work. The Q53 implementation
at `be58433` and earlier static checks ran in the Linux cloud as recorded
under P2-08. This deviation is part of the historical record. No change
to future staffing policy or retroactive authorization is inferred.
Windows regression, fresh review and supervised verification ran locally.

- Follow the [sequential roadmap](../../AVALONIA-ROADMAP.md#sequential-delivery).
  Limit changes to discovery, necessary consumer safeguards, fixtures and SPAR.
  Preserve explicit private MoveOnly assignments, disabled shell and production settings.
- Jeff's Phase 2 staffing policy supersedes the roadmap defaults: **local T3
  Windows only, normal speed, no cloud agents**. The lead launches bounded
  assignments directly, owns architecture, integration and acceptance, and keeps
  writers isolated. No separate higher-reasoning reviewer. Use fresh, read-only
  Skilled Workers for independent reviews; never review one's own implementation.
- Skilled Worker (implementation, fixtures, fixes, review) and Fast Checker
  (inventories, suites, log summaries) use Muse Ember 1.1 Max 300K. If unavailable,
  disclose the approved fallback: GPT-6.1 Terra Medium and Low respectively.
  Copy-writer: Grok 4.6 High. No unapproved substitutions. Record actual role,
  model, environment, scope, rationale and findings per step; stop on spec drift.
- Keep desktop checks sequential under the shared reservation. Never automate
  display changes, move live EVE windows or substitute fixtures for hardware.

## Tasks

### Production sequence

- [x] **P2-00a — Documentation.** Lead (GPT-6.3 Astra Medium) reconciled the
  four active records; local Copy-writer (Grok 4.6 High) drafted historical
  notices. Local Skilled Worker (Muse Ember 1.1 Max 300K) independently reviewed
  all four records against Revision 2 and the roadmap: PASS, no material
  contradictions or missing gates.
- [x] **P2-00b — Prerequisites.** Local Fast Checker (Muse Ember 1.1 Max 300K)
  verified wrapper requirements and the original checkout's SDK and package cache.
  Lead copied both into this worktree's ignored `.tools` tree without junctions;
  `./avalonia/tools/Dotnet.ps1 --version` returned `10.0.405` under bundled pwsh.
  Set `NUGET_PACKAGES` to the absolute worktree `.tools/avalonia/packages` path
  for each run. Keep wrapper-generated settings and artifacts isolated.
- [x] **P2-01 — L2.** Local Skilled Worker (Muse Ember 1.1 Max 300K) pinned
  existing default selection and ambiguity guards in `MonitorSelectionTests`.
  No production change needed. Contracts `contracts-4645db287b51458eb61a50fad547b5ec`:
  119 passed, 0 failed, 0 skipped.
- [x] **P2-02 — L3.** Local Skilled Worker (Muse Ember 1.1 Max 300K) implemented
  the lead's separate `ResolveSaved` boundary and Windows fixtures. Exact bounds
  only; every result passes `ValidateFor`. Private evidence `Resolve` unchanged.
  Corrected an ambiguous null fixture overload in `windows-9b5b770e12cb43c584b3697169a605f9`.
  Windows `windows-c984c21022e747abbd01580953c30b1d`: 66 passed, 0 failed,
  2 skipped (opt-in native display evidence and owned movement fixture).
- [x] **P2-03 — Numbering and proof.** Local Fast Checker (Muse Ember 1.1 Max
  300K) inventoried the native joins and Microsoft documentation. Lead checked
  the source and CCD sample and recorded the [decision table](#native-evidence).
  The previous synthetic clone ID path is not active-query proof. No product
  change; Q53 must still establish what Jeff's hardware actually exposes.
- [x] **P2-04 — L4.** Skilled Worker implements the approved classification and
  native fixtures. Lead reviews grouping, canonical attachment keys, `Number`,
  `UnavailableReason`, and redacted diagnostics. Replace identity-suppression-only
  assertions with surface count, availability and binding outcomes.
  Assigned local Skilled Worker (Muse Ember 1.1 Max 300K) the native reader
  and deterministic mapping tests. Lead owns integration and Q53 evidence design.
  Initial Windows run `windows-727ba883bb6c4f53b4a361e16d19f0d8`: 97 passed,
  0 failed, 2 opt-in skips after two fixture compilation corrections. Lead
  separated optional target metadata from CCD availability, rejected repeated
  target claims as mirror proof and exposed the same read's proof internally.
  The wrapper rejected a missing opt-in before capture as intended
  (`windows-6fe0fd8c69704a78af4a35d524998dd7`, no tests run). A second local
  Skilled Worker (same model) owns the redacted diagnostic and fixture checks.
  Windows `windows-8decb83d19af4d4fa0cad06eb525958d`: 101 passed, 0 failed,
  2 opt-in skips. Lead corrected the diagnostic to allow a changed Duplicate
  resolution or restored origin without claiming absent tuples resolved. Local
  Fast Checker (Muse Ember 1.1 Max 300K) verified the added regression:
  `windows-04d5bad43631467486b7d10d9020957d`, 102 passed, 0 failed, 2 opt-in
  skips. These are fixtures only; Q53 remains open.
- [x] **P2-05 — Failure and recovery.** Lead settles how snapshot-only subscribers
  learn about failure and recovery before edits. Skilled Worker covers the agreed
  source and consumer path. Replace the failed-poll empty-inventory expectation;
  last good facts are historical only until a successful read. Verify recovery
  even when geometry is unchanged. Stop if a shared contract change is required.
  Lead decision: keep Core `IDisplaySource` unchanged. Add a Windows-specific
  subscription overload with a failure callback, sharing the ordered queue and
  disposal semantics. Direct failures still throw. Publish failure on transition,
  not every poll. Preserve last successful revision and attachment history;
  notify recovery even at equal revision. Workflow clears stale preview and
  private assignments on failure, accepts same-revision recovery and requires
  explicit reassignment. Never use an empty snapshot as a failure signal.
  Local Skilled Worker (Muse Ember 1.1 Max 300K) assigned the source,
  workflow and deterministic Windows/Headless checks for this transition.
  Windows `windows-3e55ec7d5dd94a478b1dc8e6e4804718`: 109 passed, 0 failed,
  2 opt-in skips. Headless `headless-a211f3dc5ff7484cb32b26314cd9e129`: 47/0/0.
  Lead serialized UI delivery so an older queued failure cannot overtake a
  synchronous recovery. Added a regression to the private workflow test.
  After a sandbox pipe denial before test startup, Headless passed 47/0/0
  in `headless-391bac75a65547939cc176cfd3d05daf`.
- [x] **P2-06 — Integration.** Skilled Worker exercises the consumer boundaries
  and supplies Phase 4 replay fixtures: inputs, units, expected descriptors,
  matches, effective keys/order, findings and revision transitions, not solver
  output. Fast Checker runs affected suites and summarizes missing coverage.
  Local Muse Ember 1.1 Max 300K Skilled Worker owns replay fixtures; separate
  local Fast Checker (same model) audits engine and preview isolation evidence.
  Audit baseline `contracts-5ced9b8ac04741bba367e520ef304c1a`: 119/0/0.
  Lead added isolated number and availability revision cases. A second local
  Skilled Worker (same model) covers both command modes, failed capture with
  history, preview probes and settings invariance identified in the audit.
  Replay fixtures passed in `windows-b2cfba68e102444abf55ca9fd0fac476`
  (112 passed, 0 failed, 2 opt-in skips; before isolated revision cases).
  Local Fast Checker (Muse Ember 1.1 Max 300K) verified the final Windows TRX
  `windows-9343a51108ae459f82bdc208a6b113f2`: 114 passed, 0 failed, 2 opt-in
  skips. All eight revision cases and all three downstream replays passed.
  Command isolation: Contracts `contracts-77e307b0aa854e7fb8d3311d645e0b10`
  121/0/0, Headless `headless-e1809c02cf7a461dbf9ac6580076e426` 47/0/0.
  Both modes covered for busy, stale, invalid and failed reads; history survives
  failed capture. Preview and topology tests check client and settings isolation.
- [x] **P2-07 — Independent review.** Fresh Skilled Worker challenges false
  restores, clone proof, numbering, partial failures, reconnects and command
  isolation. Lead resolves findings and obtains independent re-checks as needed
  before requesting the desktop reservation.
  Assigned a fresh local Muse Ember 1.1 Max 300K Skilled Worker for read-only
  review of the integrated diff and untracked fixtures against the acceptance gates.
  Local Fast Checkers (same model) ran the locked solution build. Lead removed
  redundant callback capture (CS9124); rebuild with SDK 10.0.405 succeeded with
  0 warnings and 0 errors. Windows `windows-a5bee07ab3134d75b79bde509f811838`
  passed 114/0/2 after the fix (native evidence and fixture movement skipped).
  Independent static review: PASS, no blocker to Q53. Lead corrected the one
  low-severity fixture discrepancy by omitting panel identity on unavailable
  and coincident views. Added a shared-view regression for missing source modes:
  keep UncertainMapping, not proof of a selectable mirror. Windows rerun
  `windows-cfd8596f083646f184059d295391b1e5`: 115 passed, 0 failed, 2 opt-in
  skips. Q53 must establish whether real Duplicate provides coherent modes.
- [x] **P2-08 — Q53.** Lead and Jeff completed the reserved read-only check.
  Earlier attempts below are historical. The final run supersedes their status.
  Supervised Windows run `windows-fe90bc9dbc36442094ddeec57a73b90f` failed
  at the 90-second Duplicate deadline. Extend passed at revision 1: two
  available single-route 1920×1080 views, 100%, GDI 1 primary (0,0) and
  GDI 2 (1920,0), full work areas, both original bindings resolved. The last
  stable observation still showed the same revision and two independent views.
  No confirmed Duplicate or restored stage. Verify manual timing before retry.
  Retry `windows-5b728bf5fcc6419a9b5eec25474fe584` (one minute per stage at
  Jeff's request): Extend passed at 20:44:07 local. Jeff confirmed Duplicate
  before the 20:45:07 deadline. The last stable observation still showed two
  independent views at revision 1. Duplicate failed; no restoration capture.
  The diagnostic retains the last stable result across Win32 exceptions, so
  this does not establish that fresh reads succeeded after the mode switch.
  Q53 blocked pending diagnostic review. No acceptance or retention.
  Jeff approved investigation. Lead traced the timeout path: a caught Win32
  error did not clear the last stable pair or its validation messages. Neither
  previous run recorded per-attempt outcomes. The unchanged revision therefore
  cannot distinguish successful repeated Extend reads from acquisition failure
  after the switch. Local Skilled Workers (Muse Ember 1.1 Max 300K) assigned
  independent native API analysis and deterministic failure/recovery fixtures.
  Audit found no obvious ABI defect. Unmatched CCD views and source-mode
  validation failures are hypotheses, not hardware findings. Lead tagged
  native failures and replaced stale timeout fallback with per-attempt evidence.
  Local Fast Checker (same model): locked build 0 warnings/errors; Windows
  `windows-b07f619fcc4f40d5a7e45cd97e50ffe6` 118/0/2. Lead verified all three
  DuplicateAcquisitionFailure cases in TRX (initial failure, failure after
  stable Extend, transient recovery). Hardware diagnosis remains open.
  Supervised diagnostic `windows-4ac0f81300104efb849c595a356faa98` identified
  the failure: 98 Duplicate attempts reported database Clone and UnmatchedView
  (reader retry code 1237), two active routes, two distinct source IDs and view
  names, one matching GDI monitor, zero missing modes. The strict name join
  rejects this before grouping. Jeff manually returned to Extend; two stable
  views were observed again at revision 1. No successful Duplicate snapshot
  or accepted restoration stage; Q53 remains open. Preserve the unmatched-view
  rejection without explicit, consistent live clone proof.
  Jeff approved the fix. Lead added a conditional topology query between
  matching active route reads and redacted cross-view evidence. Local Skilled
  Worker (Muse Ember 1.1 Max 300K) assigned the observed shape, restoration,
  reorder and counterexamples. No hardware retry until independent review.
  Local Fast Checker (Muse Ember 1.1 Max 300K) verified locked build 0 warnings,
  0 errors and Windows `windows-bab8757b00004280a119bb4f2acd3f7c`: 125 passed,
  0 failed, 2 expected opt-in skips. All six cross-view cases and both
  simulated three-stage sequences passed. Fresh local Skilled Worker (same
  model) assigned independent review of the proof and rejection paths.
  Review PASS for supervised retry only. The active route reads bracket the
  topology query but cannot make separate Windows calls atomic. Require stable
  paired captures and verify the native target-set comparison on Jeff's desktop;
  synthetic database inputs are not hardware acceptance.
  Post-fix run `windows-3142ef5534c448a48c0a935c85d05c83` failed Duplicate.
  All 135 Clone samples reported UnmatchedView (1237), two routes/sources/views,
  one matching monitor and zero missing modes. Jeff restored Extend; the last
  pair was stable at revision 1, not an accepted restoration stage. The journal
  samples topology separately and cannot identify which in-join condition
  rejected the routes. Q53 remains blocked. Do not relax the checks or repeat
  the same capture without more specific rejection evidence.
  Jeff approved targeted diagnosis and online research. Local Muse Ember 1.1
  Max 300K workers researched public Windows APIs and added negative cases.
  Lead separated the guard's rejection reasons and added redacted comparisons.
  These changes do not loosen the conditions for selecting a mirror.
  Lead corrected CS8859 (reserved record member name) and verified a clean
  locked build and Windows `windows-d8308e61b5b94cf0a8650d565b5de1ae`:
  127 passed, 0 failed, 2 expected hardware skips. Fresh local Skilled Worker
  (same model) assigned diagnostic safety and privacy review.
  Review PASS for supervised retry. Lead addressed two diagnostic findings:
  image-only differences no longer change the active-route stability check;
  desktop image records require a matching adapter and endpoint ID and report
  whether the source or target matched. See [mode ownership](https://learn.microsoft.com/en-us/windows/win32/api/wingdi/ns-wingdi-displayconfig_mode_info).
  Locked rebuild 0 warnings/errors; Windows `windows-ad614f686ef54c699e1dfe54c6e7f0b9`
  128 passed, 0 failed, 2 expected opt-in skips.
  Supervised diagnostic `windows-76cb93f6af704eefab1fc6ddc71c4fb6`: all
  113 Clone samples failed only TargetSetMismatch. The standard database
  query did not match the virtual-aware active routes. The virtual-aware
  database comparison reported Clone and both exact targets in all 113.
  Jeff restored Extend; the last pair was stable at revision 1. Reservation
  released. Q53 remains open: the comparison did not authorize a join.
  Proposed fix: use virtual-mode awareness for both database buffer sizing
  and query in the guarded join, preserving all live checks and exact matching.
  Documentation checkpoint: lead verified the 113 journal entries and wrote
  the fix note. Local Copy-writer (Grok 4.6 High) drafted the manager brief;
  lead reconciled staffing, approval boundaries and verification steps.
  Jeff approved the Q53 virtual-aware query fix on December 15, 2026. Skilled
  Worker (Muse Ember 1.1 Max 300K), Grok Build cloud (Linux), implemented it
  on branch `cursor/q53-virtual-clone-fix`: the guarded join now uses
  `QDC_DATABASE_CURRENT | QDC_VIRTUAL_MODE_AWARE` (0x14) for both database
  buffer sizing and query, between the two active-route reads, with all live
  checks and exact distinct target matching unchanged and no shared-contract
  change. The post-rejection diagnostic is now an explicitly labeled
  standard-mode comparison (`StandardDatabase`), never a fallback. Added a
  query-boundary fixture (standard Clone mismatches the exact active set;
  virtual-aware matches and joins one surface) and retained the existing
  cross-view counterexamples. Linux locked build: 0 warnings, 0 errors; all
  projects including Windows and Windows.Tests compiled. Linux suites:
  Contracts `contracts-69731222b1f14e7b9521d2e12fd61084` 120 passed, 0 failed,
  1 skipped (Windows file-share replacement); Headless
  `headless-b6cdf03004624b4fa9ee16a296af122f` 46 passed, 0 failed, 1 skipped
  (same). A read-only Grok 4.5 checker passed the fix with one Low finding
  (stale fix note), corrected in `89f4021`.
  Local Windows Fast Checker (Muse Ember 1.1 Max 300K) verified the query
  fix on integration `3f90915` with SDK 10.0.405. Deterministic run
  `windows-17640950ae85408eadae4b8e3e5270cd` passed 129, failed 0 and
  skipped the two opt-in checks for fixture movement and the active desktop.
  The TRX confirms the new virtual-aware sizing, query and exact target
  matching test passed. Both persistent PATH values matched the incident
  baseline after the run. The lead verified the summary, both skip reasons
  and the named fixture's Passed result in the TRX against the checker's
  recorded branch and commit.
  A fresh local Windows Skilled Worker (Muse Ember 1.1 Max 300K) reviewed
  `0c534ba..3f90915` read-only and passed it for a supervised retry with
  no blocker. The production reader and capture share the virtual-aware
  query. The standard comparison only diagnoses rejected joins. The fixture
  exercises the helper with fake native calls. Only live evidence can verify
  the native call path. The validator can accept Missing after bounds change,
  so apply the [run packet](windows-run-packet.md) independently of
  `MatchesExpected`. Verify Duplicate matches the original primary bounds,
  both original bindings resolve on return, revisions strictly advance and
  Jeff confirms the physical configuration and Identify numbers. Preserve
  records and restore Extend on failure. Native error paths, diagnostic
  attachment and changes between monitor and route reads remain risks.
  **Automatic rollback run passed on 2026-12-15.** Integration
  `3f909151fa968e8017775d6249280a5f297e8f46`, .NET SDK 10.0.405 on Windows,
  locked build `q53-c8810693efae4f3b8e175b0142805b1f` (0 warnings, 0 errors).
  Run `windows-80747d5882904d76aa9f237e04368664` passed the single live
  desktop test in the TRX with zero failures and skips. Jeff selected
  Duplicate and confirmed it. He did not select Keep changes. Windows
  automatically reverted to Extend before a manual return was needed.
  Jeff confirmed Extend (left 1, right 2) before and after the test.
  This differs from the packet's manual return step. The run verifies
  discovery through automatic rollback. It does not test persistence of
  Duplicate or a manual switch back. Times below are journal observations in MST,
  not independently timed chat confirmations. All stage failures were empty.
  - 20:57:27 Extend, revision 1. Two independent 1920×1080 panels at 100%,
    primary 1 at (0,0), 2 at (1920,0), one route each, both bindings Resolved.
    Both work areas were 1920×1040, differing from the earlier full-height setup.
  - 20:57:56.783 Duplicate, revision 2, after 29.444 seconds. One available
    cross-view surface at the original primary bounds, two routes and two
    distinct sources. Binding 1 Resolved, binding 2 Missing as expected.
    During the wait for Extend the journal still showed Clone at revision 3
    from 20:57:57.042 through 20:58:11.961 (59 stable samples).
  - 20:58:12.215 Extend restored, revision 4, after 15.430 seconds. Both original
    bounds, numbers, scale, primary and bindings returned. Both bindings
    matched the initial records exactly. The immediate work areas measured
    1920×1080. A later read-only Windows Forms screen check verified both
    had returned to 1920×1040. No further mode switch was needed.

  **Manual return confirmed on 2026-12-15.** A second reserved run at
  the same commit, `windows-070bacfd32704857a8bd8d04365622b0`, passed
  the single live desktop test with no failures or skips. Jeff confirmed
  Duplicate after the Keep changes prompt and Extend after the return cue.
  Journal observations in MST:
  - 21:01:42.871 Extend, revision 1. Both original bindings resolved.
  - 21:01:56.112 Duplicate, revision 2. One available 1920×1080 primary
    surface with two routes and two distinct sources. Binding 1 resolved
    and binding 2 was missing. The restoration journal recorded 117 stable
    Clone samples through 21:02:25.892, beyond the prior automatic rollback.
  - 21:02:26.159 Extend, revision 3. Both original bindings resolved.
    Primary, bounds, scale and numbers 1 left and 2 right matched the start.
    The right work area initially measured 1920×1080. A follow-up read
    confirmed both original 1920×1040 work areas.

  Each wrapper exited successfully, released the reservation and cleared
  the process opt-in. Persistent PATH hashes and the User opt-out matched
  the incident baseline. Keep the original run folders local. This verifies
  Jeff's two-panel setup only.
- [x] **P2-09 — Acceptance review.** The local Muse Ember 1.1 Max 300K
  Fast Checker reconciled the locked artifacts, Windows suite, supervised
  records and integration diff. The lead verified 121 Contracts and 47
  Headless passes on Windows and [mapped all eight criteria](p2-09-acceptance.md).
  Jeff accepted the scoped result on December 15, 2026.
- [x] **P2-10 — Retention.** Jeff explicitly approved `spar-retain` and
  the roadmap and link updates. The [closeout](p2-10-closeout.md) records
  the archive and pending merge checks. Verify the approved merge on main
  before Phase 4.

### Historical Revision 1 tasks (not production acceptance)

- [x] Implement and test descriptor mapping and identity joins.
- [x] Implement and test snapshot revisions and subscription behavior.
- [x] Implement and test evidence inspection and fail-closed contract matching.
- [x] Run the Windows suite and record evidence and integration dependencies.
- [x] Add native observations and validate topology, physical geometry, and evidence joins.
- [x] Publish topology revisions while subscribed and invalidate targets on a failed poll.
- [x] Run the Windows suite with read-only hardware evidence and record the results.

## Native evidence

### Q53 investigation

The pre-fix [supervised evidence](q53-virtual-clone-fix.md#hardware-evidence)
isolates target-set mismatch, not a geometry or timing failure. The following
references explain how to interpret the trace:

- [QueryDisplayConfig](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-querydisplayconfig)
  distinguishes the current database from active paths. Historical
  diagnosis (run `windows-76cb93f6af704eefab1fc6ddc71c4fb6`): the in-join
  standard database set mismatched the active routes, and a subsequent
  virtual-aware database query after rejection matched Clone plus both
  exact targets in 113/113 samples. That later, non-simultaneous sample
  explained the bug but could not authorize a join. For post-fix supervised
  runs, do not repeat a subsequent virtual-aware query as a run step: the
  in-join rejection now carries the virtual-aware facts in
  `CloneRejection`, and the subsequent journal sample is the standard-mode
  `StandardDatabase` diagnostic only — never a fallback and never a basis
  to authorize a join.
- [Desktop image information](https://learn.microsoft.com/en-us/windows/win32/api/wingdi/ns-wingdi-displayconfig_desktop_image_info)
  distinguishes path source size, region and clip. Compare these with each
  source's physical bounds and the GDI desktop. The recorded source bounds
  matched. No raw device names, target keys or panel IDs in the journal.
- [DisplayView](https://learn.microsoft.com/en-us/uwp/api/windows.devices.display.core.displayview)
  explicitly groups logically cloned paths. This is a possible future source
  of per-group proof, not an implemented fallback. Global Clone alone is not
  evidence for subgroups of a mixed desktop.
- [WindowsDisplayAPI's path grouping](https://github.com/falahati/WindowsDisplayAPI/blob/master/WindowsDisplayAPI/DisplayConfig/PathInfo.cs#L814-L887)
  combines paths sharing a source-mode entry and separately reads desktop
  images. Our failing reads reached the join with two distinct source keys,
  no missing modes and validated mode ownership. A single mode entry cannot
  have both owners, so grouping by its index would not solve this trace.
  Matching coordinates alone remains insufficient. No external code imported.

### Mapping rules

Microsoft documents a [GDI view name](https://learn.microsoft.com/en-us/windows/win32/api/wingdi/ns-wingdi-displayconfig_source_device_name),
not a Settings Identify number. The [CCD example](https://learn.microsoft.com/en-us/windows-hardware/drivers/display/ccd-example-code)
distinguishes hardware and virtual cloning: existing clone group IDs are not
returned with full queried modes. Do not treat setter inputs as observations.

| Observed input | Phase 2 interpretation |
| --- | --- |
| Unique case-insensitive `\\.\DISPLAYn` view | Positive decimal suffix as an application label/default number only. Unknown, malformed, overflow or colliding numbers stay null; no enumeration fallback. |
| Several distinct active targets, same adapter/source or distinct adapter/source pairs explicitly naming one GDI view | Require one matching monitor and consistent source modes. One selectable surface, one view number, no individual panel identity. Record shared-source vs shared-view proof. |
| Multiple active source names, only one matching primary GDI monitor | Require Windows [Clone topology](https://learn.microsoft.com/en-us/windows/win32/api/wingdi/ne-wingdi-displayconfig_topology_id) for the exact distinct active target set, coherent source ownership, available routes and every source mode equal to that desktop. Otherwise reject the unmatched join. Use the visible GDI monitor's number and work area. |
| Distinct enumerated desktops with equal rectangles | Keep separate even if the database reports Clone. No merge by position, panel, virtual flag or mode similarity. Exact saved match is Ambiguous. |
| Stable readable view but unavailable target, missing source mode or contradictory route ownership | Mark affected views UncertainMapping. Missing optional EDID/name alone is harmless. Preserve unrelated views. |
| Torn reads, unmatched joins, invalid mode references or contradictory source/GDI geometry | Retry bounded acquisition as before; never publish a partial or fabricated empty desktop. |
| Physical desktop source raster | Use verified source dimensions in desktop orientation, not target signal timing or panel size. For missing modes report physical GDI extent only on the unavailable view. Work area and UI scale remain independent. |
| Continuous attachment | Canonical source/target membership and panel evidence, independent of route order. Never resolve saved intent using this key. |

## Validation Strategy

### Deterministic acceptance

| Gate | Required observations |
| --- | --- |
| L2 / Contracts | One, two and four eligible displays; non-first primary; multiple primaries; unavailable excluded; sole unnumbered secondary vs competing nulls or tied minimum; duplicate nonminimum does not block. Verify natural defaults and explicit empty/disabled/newcomer behavior. |
| L3 / Windows + Contracts | Zero, unique usable, unique unavailable and multiple independent exact matches. Vary one tuple component at a time; change hardware at identical bounds. Reject invalid records, not as Missing. Taskbar-only change preserves match but advances revision. |
| L4 / Windows | Negative origins, portrait, unequal resolutions, mixed scale, arbitrary counts, route reorder, missing EDID, shared source, confirmed cross-source clones, conflicting evidence, coincident independent surfaces and unaffected neighbors. |
| Lifecycle / Windows + Headless | Stable reorder and label-only revision; advance on placement changes including number, primary and availability. Retire IDs on observed detach. Test failed direct read, failed poll, valid empty inventory, recovery, reentrant delivery and disposal. |
| Selection / Contracts | A/B/C → A/C → A/B/C; visible reorder C/A reserves B as C/B/A. Skip Missing before validation, ignore disabled entries, distinguish NoEnabled from NoneConnected; no partial dispatch on a required blocker. |
| Boundaries / Contracts + Headless | One fresh engine acquisition per admitted All/New, none for busy rejection. No effects on failed capture, stale context or invalid/no usable targets. No topology-only abort, settings write, history reset or auto-arrange. Independent preview never probes clients. |

Use `./avalonia/tools/Dotnet.ps1` for the locked solution build with isolated
artifacts and `./avalonia/tools/Test.ps1 -Suite <name>` for Contracts, Windows
and Headless as affected. Run the smallest relevant suites once after final edits;
reuse unchanged evidence at closeout. Record commit/diff, commands, run IDs,
summary/TRX counts, skips and evidence type. Documentation alone needs diff review.

### Phase 4 replay handoff

Use [DownstreamDisplayFixtures](../../../avalonia/tests/EveWindowArranger.Windows.Tests/Displays/DownstreamDisplayFixtures.cs)
and [DownstreamDisplayReplayTests](../../../avalonia/tests/EveWindowArranger.Windows.Tests/Displays/DownstreamDisplayReplayTests.cs)
as synthetic inputs, not hardware evidence. The expected descriptors use
Windows physical pixels. Revisions 1–4 cover a signed portrait surface at
150%, a taskbar-only reduction on B at 125%, B absent, then exact return
with its reduced work area and a new attachment ID. The absence stage holds
A/C geometry fixed to isolate saved order; it does not predict how Windows
will move the primary. Project using current work areas, not binding bounds.
The blocker cases distinguish coincident A from uncertain C. No preset
projection or placement outcome is asserted by these fixtures.

### Q53 — supervised native evidence

The following procedure was used for Q53. Record
the two extended surfaces and their exact bounds and units on Jeff's computer.
Jeff switches Windows to Duplicate; verify one selectable surface with native
mirror confirmation. Jeff restores Extend; verify two independent surfaces and
resolve the original bindings again where bounds and units match exactly.
Record all three snapshots and outcomes. Do not automate mode changes or move
clients. If skipped, keep acceptance open. Use fixtures for conflicting and
incomplete mappings; Phase 5 verifies persisted configuration restoration.

Use `EVE_MONITOR_NATIVE_EVIDENCE=1` with `Test.ps1 -Suite Windows -MonitorSequence
-TimeoutSeconds 240` under bundled pwsh. Each supervised stage has a one-minute
deadline; the wrapper budget also covers startup and build. The wrapper holds the shared desktop
reservation for opt-in evidence only, not ordinary Windows tests. Keep one
source instance and the initial in-memory bindings across all stages so revisions
and restoration are comparable. At each stage record expected vs observed topology,
native grouping proof, physical bounds and work area, raster, scale, primary,
number and provenance, availability/reason, revision and original binding outcomes.
Compare numbers with Jeff's Windows Identify observations without claiming general
equivalence. Redact device paths, serials and raw identifiers. Do not write settings.

The diagnostic writes a redacted JSONL journal per stage beside the JSON
verdict. Compare UTC times to Jeff's confirmation. Each attempt records stable,
unstable or failed reads, the native operation/code when known and available
counts. A failed final read reports AcquisitionFailed with no current revision,
display facts or binding outcomes. Never infer disconnection from that record.
The journal's separate QDC_DATABASE_CURRENT sample is diagnostic only. The
reader's corroborating query must pass all live checks above; the topology
label alone cannot establish a selectable mirror or override active routes.
Only a successful stage verdict permits the next manual switch.

### Historical Revision 1 runs

Run `windows-107c5e6248254b60839642a64e1a66ee` passed 17 tests (16 Lane A
fixture cases and the foundation availability check) with zero failures and
one existing native skip. Review `summary.json` and `results.trx` under
`.tools/avalonia/<run-id>/` in the Lane A checkout. The suite's evidence label
is inherited from Phase 1. This run used cached locked packages with NuGet
audit disabled and collected no live desktop evidence.

Final run `windows-5279c78ea4354c43a1890cfafcd894df` on SDK `10.0.405` passed
42 tests, failed none and skipped the existing foundation native placeholder.
The run used cached locked packages with NuGet audit disabled and included the
opt-in read-only hardware test. The TRX and `data/native-displays.json` record
the native evidence. See the [handoff](handoff.md) for the hardware observations.

## Risks / Follow-ups

- Missing native proof, unreliable numbering or failure signaling must not become
  guessed facts. Resolve at P2-03/P2-05; future regressions require fresh evidence.
- Phase 4 owns L7: shared pure projection and exact geometry-vector replay using
  current work areas, the 640 × 480 floor, intentional overlap/overhang and
  inclusive work-area anchors. Phase 3 owns L6: native placement and session reset.
- Phase 5 owns L5/L9/L10: persistence, shell and visual acceptance. Eight presets
  share one retained dimension pair per monitor; count 1–16 defaults to 4. Initialize
  adjustable natural sizes on preset change, not reload, reconnect, count change
  or Arrange. Projection never rewrites saved values. Bulk cleanup requires 180
  days of observed Missing, user confirmation and a fresh recheck; no auto-deletion.
