# Windows run packet for Jeff's PC — Q53 Windows suite, fresh review, supervised retry

**Status: prepared, not executed.** This packet was written as documentation
only. No command in it has been run by the packet author, and no Windows
suite pass, Skilled Worker review pass, or supervised hardware pass is
claimed here unless a section below explicitly cites an already-recorded
run. Copying this file to Jeff's PC does not run anything and changes no
display settings.

**Run this packet only on Jeff's interactive Windows desktop, in this
order:**

1. **(a)** Locked build plus the deterministic Windows suite, including
   the new Q53 query-boundary fixture.
2. **(b)** A fresh, independent, read-only Skilled Worker review.
3. **(c)** The supervised Q53 retry: **Extend → Duplicate → Extend**, with
   Jeff switching display modes by hand.

Do not start (c) unless (a) passes with the new fixture passed and (b)
returns a pass with no blocker. Acceptance (P2-09), retention (P2-10),
and merge approval remain separate gates after this packet. A pass in
(c) is one supervised run on Jeff's two-monitor configuration, not proof
for every Windows driver or mixed clone/extend setup, and not Phase 2
acceptance.

## Target branch and recorded provenance

Commands in this packet target **`integration/2026-12-15`** once the Q53
fix has landed there. They must not be pointed at `main`, raw
`cursor/q53-virtual-clone-fix`, or the Phase 2 progress-docs branch as a
substitute. Jeff may read this packet from wherever it was handed to him,
but the checkout that executes the commands must be `integration/2026-12-15`
verified by the content checks in §2.

| Fact | Recorded source |
| --- | --- |
| Base `0c534ba`, merge of PR #11; P2-00–P2-07 merged to `main` | `dev-manager-handoff.md` and `plan.md` on `cursor/phase-2-progress-docs` (PR #12, open when this packet was written) |
| Q53 fix approved by Jeff Dec 15, 2026; implemented at `be58433`, docs-note update `89f4021`, on `cursor/q53-virtual-clone-fix` | `q53-virtual-clone-fix.md` (same PR #12 stack) |
| Today's fixes target `integration/2026-12-15`; that branch merges to `main` only on Jeff's explicit end-of-day approval | `dev-manager-handoff.md`, `plan.md`, `specs/AVALONIA-ROADMAP.md` (PR #12 stack) |
| Linux locked build 0 warnings / 0 errors; Contracts `contracts-69731222b1f14e7b9521d2e12fd61084` 120 passed / 0 failed / 1 skipped; Headless `headless-b6cdf03004624b4fa9ee16a296af122f` 46 / 0 / 1 (skip = Windows file-share replacement on both) | `plan.md` P2-08 |
| A read-only Grok 4.5 checker passed the fix with one Low finding, corrected in `89f4021` | `plan.md` P2-08; `dev-manager-handoff.md` — **this does not replace item (b)** |
| Pre-fix Windows: `windows-ad614f686ef54c699e1dfe54c6e7f0b9`, 128 passed / 0 failed / 2 opt-in skips | `plan.md` P2-08 — **before** the query-boundary fix |
| New query-boundary fixture: `VirtualAwareDatabaseQueryUsesVirtualFlagsForSizingAndQueryAndMatchesTheActiveTargets` — has **not run anywhere yet** | `dev-manager-handoff.md` items still needing Jeff's PC; `VirtualCloneDiagnosticTests.cs` at `be58433` |
| All supervised Duplicate attempts so far failed; Jeff restored Extend by hand and the reservation was released after the diagnostic run | `plan.md` P2-08 history; `q53-virtual-clone-fix.md` hardware evidence |

Supervised failures on record (none is a pass, and none may be retried
blindly): `windows-fe90bc9dbc36442094ddeec57a73b90f` (90-second Duplicate
deadline), `windows-5b728bf5fcc6419a9b5eec25474fe584` (one-minute stages;
Jeff confirmed Duplicate before the deadline, still no Duplicate stage),
`windows-4ac0f81300104efb849c595a356faa98` (98 Duplicate samples,
`UnmatchedView` 1237), `windows-3142ef5534c448a48c0a935c85d05c83` (135 Clone
samples, `UnmatchedView`), and `windows-76cb93f6af704eefab1fc6ddc71c4fb6`
(all 113 Clone samples failed only `TargetSetMismatch`; the later
virtual-aware comparison matched — it could not authorize a join). In
that last run the final stable pair still showed revision 1 because the
reader never published Duplicate. **A revision-1 stable pair, or the
final `duplicate.json` describing the last observed state, is not proof
of restoration in any run.** Physical confirmation in Windows Settings
is required (§7).

## 1. Hard rules for every step

- **Integration only.** Execute on `integration/2026-12-15` after the Q53
  content checks in §2 pass. Do not push to `main` or to
  `integration/2026-12-15` from Jeff's PC as part of this packet, and do
  not merge anything. Evidence returns to the lead for review (§8).
- **No edits during the run.** Do not patch product code, tests, or this
  packet on Jeff's PC to get a pass. Any change invalidates the recorded
  HEAD. If something looks wrong, stop (§7), preserve the run directory,
  and report it.
- **Process-scoped SDK safeguards only.** Before the first SDK call,
  including version probes, set
  `$env:DOTNET_ADD_GLOBAL_TOOLS_TO_PATH = 'false'` in the executing
  PowerShell process. The wrappers in `avalonia/tools/RunSupport.ps1`
  already propagate this to children and must be left as they are. Never
  use `setx`, never edit persistent User/Machine `PATH` or registry
  values, and never automatically restore a saved `PATH`. See
  `avalonia/README.md` toolchain safety and
  `specs/active/windows-toolchain-safety/report.md`. Stop and report any
  suspected persistent change.
- **Wrappers only.** Every build/test below goes through
  `./avalonia/tools/Dotnet.ps1` or `./avalonia/tools/Test.ps1` from the
  repository root in PowerShell, so the workspace SDK
  (`.tools/dotnet/dotnet.exe` on Windows) and locked restore are used.
  Do not call a system `dotnet` instead.
- **One interactive desktop, one reservation holder.** The shared
  reservation is the mutex `Local\EveWindowArranger.DesktopTests` in
  `avalonia/tools/RunSupport.ps1`. Rules, from `avalonia/tools/Test.ps1`:
  - Ordinary `./avalonia/tools/Test.ps1 -Suite Windows` (step (a)) does
    **not** take the reservation and does not need Jeff to switch modes.
  - The supervised run (step (c), with
    `$env:EVE_MONITOR_NATIVE_EVIDENCE = '1'`) **does** take the
    reservation, requires an interactive unlocked console session
    (not session 0 / a disconnected session), and blocks the desktop
    for other reserved checks until it exits.
  - Native fixture suites and UI checks contend for the same desktop.
    Run nothing else desktop-facing at the same time — including legacy
    UI scripts, which do not participate in the Avalonia mutex and must
    be stopped manually. Desktop checks are sequential, always.
  - `Desktop reservation timed out.` or `Monitor evidence requires an
    interactive desktop.` (summary outcome `Blocked`) means: stop, do
    not launch a second process to "help", do not retry in a loop.
    Find the holder / fix the session with the lead, then decide.
  - Do not run `TestDesktopReservation.ps1` as a probe for this packet;
    it is a separate mutex self-test that itself spawns a UI contender.
    `Test.ps1` acquiring/releasing in `finally` is the only reservation
    behaviour this packet relies on.
- **Jeff alone switches display modes.** No script, keyboard automation,
  or `Set-Display` call changes Extend/Duplicate. The operator reads
  prompts, Jeff acts and confirms, and **only a successful stage verdict
  permits the next manual switch** (§4).
- **No settings writes, no window movement.** These steps are read-only
  display discovery. The supervised test keeps one source instance and
  in-memory original bindings across stages; it writes no production
  settings and moves no EVE or other client windows.
- **Separate gates stay separate.** Nothing here accepts Phase 2,
  retains it, merges it, or starts Phase 4. Verify merged `main`
  before Phase 4, per the roadmap.

## 2. Preflight — no reservation, no display change

Run from the repository root in bundled pwsh. Fill in the evidence blanks
in §8 as you go. Use separate lines (or semicolons), never `&&`.

```powershell
$env:DOTNET_ADD_GLOBAL_TOOLS_TO_PATH = 'false'
git status --short
git fetch origin integration/2026-12-15
git checkout integration/2026-12-15
git pull --ff-only origin integration/2026-12-15
git rev-parse HEAD
git log --oneline -5
```

Expected: clean tree (ignored `.tools/` output does not count and must
not be `git add`ed), fast-forward to the integration HEAD Jeff intends
to test. Record that HEAD — every later result is bound to it.

**Stop if** the tree is dirty with changes that are not yours, the pull
is not fast-forward, or HEAD is not the intended integration commit.
Do not stash, clean, reset, or commit on Jeff's PC to force readiness.

### 2.1 Confirm the Q53 fix is actually on integration

The fix commits may arrive by merge or squash, so content, not just hash
ancestry, governs. Every pattern below must hit; if any misses,
`integration/2026-12-15` does not yet contain the Q53 fix — **stop**.
Run nothing from a fix branch instead, and ask the lead when integration
will contain it (open question OQ1, §9).

```powershell
Select-String -Path avalonia\src\EveWindowArranger.Windows\Displays\WindowsNativeDisplayReader.cs -Pattern 'ReadVirtualAwareDatabaseTopology','CompareStandardDatabase'
Select-String -Path avalonia\tests\EveWindowArranger.Windows.Tests\Displays\VirtualCloneDiagnosticTests.cs -Pattern 'VirtualAwareDatabaseQueryUsesVirtualFlagsForSizingAndQueryAndMatchesTheActiveTargets','StandardComparisonReportsOnlyCountsMembershipAndNativeErrors'
Select-String -Path avalonia\tests\EveWindowArranger.Windows.Tests\Displays\MonitorSequenceCapture.cs -Pattern 'StandardDatabase'
Select-String -Path avalonia\src\EveWindowArranger.Windows\Displays\WindowsNativeDisplayReader.cs -Pattern 'virtualAware: true'
```

What these prove about the checkout: the guarded cross-view join now
calls `ReadVirtualAwareDatabaseTopology`, i.e.
`QDC_DATABASE_CURRENT | QDC_VIRTUAL_MODE_AWARE` (0x14) for **both**
`GetDisplayConfigBufferSizes` and `QueryDisplayConfig`, between the two
active-route reads; the post-rejection diagnostic is the explicitly
labeled standard-mode `StandardDatabase` comparison, never a fallback;
and the query-boundary regression is present. A later journal sample
must never be promoted into a join — step (c) relies on the production
query, not the diagnostic.

### 2.2 SDK probe and locked build

```powershell
./avalonia/tools/Dotnet.ps1 --version
$artifacts = Join-Path $PWD ('.tools/avalonia/q53-' + [guid]::NewGuid().ToString('N'))
./avalonia/tools/Dotnet.ps1 build EveWindowArranger.sln --artifacts-path $artifacts '-p:RestoreLockedMode=true' --disable-build-servers
```

Expected: `--version` prints `10.0.405` (the pin in `avalonia/global.json`);
build completes with **0 warnings, 0 errors**, all projects including
Windows and Windows.Tests compiled — matching the recorded Linux result
for `be58433` — with no unintended dependency changes.

**Stop if** the version differs, restore is not locked, or the build
fails. On a fresh Windows workspace the pinned SDK must already exist
under `.tools/dotnet/` per `avalonia/README.md`; do not improvise a
parallel install or touch `PATH` (one installer per worktree, verify
before extraction, rename only into an absent destination). A missing
SDK is a provisioning task for the lead, not a test result.

### 2.3 Environment hygiene for step (a)

Step (a) must run **without** opt-in monitor evidence, or it will take
the desktop reservation and read the live desktop:

```powershell
Remove-Item Env:EVE_MONITOR_NATIVE_EVIDENCE -ErrorAction SilentlyContinue
Remove-Item Env:EVE_MONITOR_SEQUENCE -ErrorAction SilentlyContinue
$env:EVE_MONITOR_NATIVE_EVIDENCE
```

Expected: the last line prints nothing. Keep Jeff in **Extend** for
step (a); no mode switching happens in this step.

## 3. Step (a) — Windows suite including the new Q53 fixture

```powershell
./avalonia/tools/Test.ps1 -Suite Windows
```

This is the wrapper's default 120-second process budget. Each run
creates `.tools/avalonia/windows-<guid>/` containing `summary.json`,
`commands.log`, `results.trx`, a `build/` directory, and `data/`.
Record the run id exactly as printed; it is the evidence handle for
steps (b) and (c) (`windows-<guid>`).

### Expected output

- Console ends by printing `summary.json` (see `Write-RunSummary` in
  `RunSupport.ps1`) with `Outcome: Passed`, `Sdk: 10.0.405`,
  `Evidence: Windows availability and adapter checks`, and `Failed: 0`
  (failed + error + timeout + aborted). Exit code 0 alone is not the
  gate — review the summary and TRX (see
  `specs/completed/avalonia-contract-revision-2/plan.md` validation
  strategy: "Review wrapper summaries and TRX, not exit codes alone").
- **0 failed**, and skips limited to the two recorded opt-in skips.
  Pre-fix Windows recorded 128 passed / 0 failed / 2 skipped
  (`windows-ad614f686ef54c699e1dfe54c6e7f0b9`); opt-in skips were the
  native display evidence test (needs `EVE_MONITOR_NATIVE_EVIDENCE=1`)
  and the owned/native-fixture placement check (needs its fixture
  interpreter environment). On the Q53 commits above, arithmetic
  predicts **129 passed** (128 + the one new `[Fact]`) if the recorded
  HEAD is exactly the PR #12 content with no other test changes. Treat
  129 as a prediction to verify from the TRX at the recorded HEAD, not
  as a recorded pass: any failed test, any other skip, or a passed
  count that cannot be reconciled with the HEAD stops the packet for
  the lead (open question OQ8 if integration moved).
- In `results.trx`, search for the new fixture and confirm it **Passed**:

  `EveWindowArranger.Windows.Tests.Displays.VirtualCloneDiagnosticTests.VirtualAwareDatabaseQueryUsesVirtualFlagsForSizingAndQueryAndMatchesTheActiveTargets`

  It asserts, at the query boundary (not by injecting a preselected
  topology into the join): sizing and query flag lists are each
  `[4, 4 | VirtualModeAware]`; the standard-mode (0x04) Clone response
  has two targets but mismatches the exact active set, so the join
  rejects it as `UnmatchedView` / `TargetSetMismatch`; the
  virtual-aware (0x14) response matches both active targets and joins
  one available surface (`CrossViewClone`, single geometry, `Number`
  1, route count 2, distinct source count 2). Also confirm the renamed
  `StandardComparisonReportsOnlyCountsMembershipAndNativeErrors` and
  the retained `CrossViewCloneTests` negative cases passed.
- `SkipReasons` in `summary.json` must name only the opt-in gates
  above. An opt-in skip reported as a pass, or a required case skipped
  for any other reason, is a stop condition.

**Stop if** outcome is `Failed` or `Blocked`, `Failed > 0`, the TRX is
missing, the new fixture is absent or did not pass, or any skip is
unexplained. Preserve the whole run directory untouched and hand it to
the lead with the summary. Do not re-run with a larger timeout, a
filter, or edited code to chase a pass without a lead decision recorded
against a new run id.

## 4. Step (b) — Fresh independent Skilled Worker review handoff

Run **after** (a) passes and **before** any supervised retry. This is a
new review of the landed Q53 diff — not the earlier read-only Grok 4.5
cloud check, and not the parallel cloud static review. Neither of those
substitutes for this step (`dev-manager-handoff.md`).

### Who may review

Per Jeff's Phase 2 staffing policy in `plan.md` (Execution Constraints):
local T3 Windows only, normal speed, no cloud agents; **fresh, read-only
Skilled Workers for independent reviews; never review one's own
implementation**. The reviewer must not be the author of `be58433` /
`89f4021` (a Skilled Worker, Muse Ember 1.1 Max 300K, Grok Build cloud
Linux) and must make no edits. Skilled Worker / Fast Checker model is
Muse Ember 1.1 Max 300K; the only approved fallback, disclosed before
use, is GPT-6.1 Terra Medium (Skilled Worker). No unapproved
substitutions. Record actual role, model, environment, scope, rationale,
and findings (open question OQ2 names the person).

### Handoff bundle for the reviewer

Give the reviewer, read-only:

- Integration HEAD recorded in §2 and the Q53 diff it contains
  (`be58433` + `89f4021`, or their integration equivalents):
  `WindowsNativeDisplayReader.cs`, `MonitorSequenceCapture.cs`,
  `VirtualCloneDiagnosticTests.cs`.
- `q53-virtual-clone-fix.md` (approved-correction and verification
  sections), `plan.md` P2-08 entry, the Q53 investigation notes, and
  the validation strategy; the shipped Revision 2 contract where it
  governs snapshots/selection.
- Step (a) evidence: run id, `summary.json`, `results.trx` counters and
  the new-fixture result, `commands.log`.
- The recorded Linux results and pre-fix Windows run cited in the
  provenance table (labelled as such — pre-fix, not post-fix evidence).

Reviewer prompt (adapt the bracketed fields; send it verbatim otherwise):

> You are a fresh independent Skilled Worker reviewer on Jeff's Windows
> PC. Read-only: edit nothing, run no build/test/desktop command, change
> no display setting. Review the Q53 virtual-aware query fix at
> integration HEAD `<HEAD>` (`be58433`/`89f4021` as landed) against
> `q53-virtual-clone-fix.md` and `plan.md` P2-08, using step (a) run
> `<windows-run-id>` (`summary.json`/`results.trx`) as the Windows
> evidence. Answer explicitly: (1) Are `QDC_DATABASE_CURRENT |
> QDC_VIRTUAL_MODE_AWARE` (0x14) used for both buffer sizing and query,
> between the two active-route reads, with no later sample promoted?
> (2) Are exact distinct target membership, Clone topology, one
> matching primary monitor, coherent source ownership, available
> targets, and source modes matching that desktop all still required —
> no merge by position/size and negative cases retained? (3) Is the
> post-rejection comparison explicitly standard-mode (`StandardDatabase`)
> and never a fallback? (4) Does the new query-boundary fixture really
> exercise flag-dependent sizing/query (standard mismatches, virtual
> joins one surface), or is it tautological? (5) Any shared-contract
> change, settings write, automation, or diagnostic that leaks raw
> device paths/serials/panel IDs? (6) Does the step (a) TRX tie the
> passed fixture to this HEAD with only the two opt-in skips? Return
> PASS, PASS with Low findings, or FAIL (blocker), with file/line
> findings, and state explicitly whether the supervised retry in §5 may
> proceed. Record your role, model, environment, scope, and rationale.

### Gate

- **Proceed to §5 only on PASS** (Low findings may proceed only with the
  lead's recorded disposition). Any blocker — wrong flags, weakened
  guard, fallback diagnostic, tautological fixture, contract/settings
  change, leaked identifiers, or unbound evidence — stops the packet.
  The supervised retry does not run until the lead resolves findings
  and a fresh re-check passes; a re-check is a new reviewer record, not
  the implementer's self-approval.
- The reviewer does not run the Windows suite again, does not touch the
  reservation, and does not switch modes. If the reviewer believes a
  rerun is needed, that is a lead decision producing a new run id under
  §3 rules.

## 5. Step (c) — Supervised Q53 Extend → Duplicate → Extend retry

Preconditions — all must be true before the reservation is taken:

- [ ] Step (a) passed at the recorded HEAD with the new fixture passed;
      step (b) returned PASS with no blocker (recorded in §8).
- [ ] Jeff is physically at the PC, console unlocked and interactive,
      Windows is in **Extend**, and Jeff has confirmed two independent
      panels. Jeff (or the operator reading prompts to Jeff) has noted,
      per panel left/right: the Windows Settings **Identify** numbers
      Jeff observes. Record them next to the local confirmation times;
      Identify numbers are compared with the recorded GDI-suffix number
      without claiming general equivalence (`NumberSource` is
      "GDI view suffix" in the capture records).
- [ ] The Extend configuration is the recorded diagnostic setup or the
      deviation is recorded and the lead has agreed to proceed. Recorded
      diagnostic setup: two 1920×1080 surfaces at 100%, GDI 1 primary
      at (0,0), GDI 2 at (1920,0), full work areas. If resolution,
      scale, primary, taskbar/work-area, or panel count differs, stop
      and ask the lead — do not silently generalize the hardware claim.
- [ ] Work Jeff cares about is saved/closed as Jeff decides; no EVE
      client will be moved by this read-only test. No other desktop
      agent, UI script, or reserved check is running. One operator
      watches stage files; Jeff alone switches modes (OQ4).
- [ ] Fresh bundled pwsh window at the repository root on the recorded
      integration HEAD; `$env:DOTNET_ADD_GLOBAL_TOOLS_TO_PATH = 'false'`
      set in this process; `EVE_MONITOR_NATIVE_EVIDENCE` not yet set.

### Launch (exactly this)

```powershell
$env:EVE_MONITOR_NATIVE_EVIDENCE = '1'
./avalonia/tools/Test.ps1 -Suite Windows -MonitorSequence -TimeoutSeconds 240
```

Do **not** set `EVE_MONITOR_SEQUENCE` yourself: `Test.ps1` removes it
for the child and sets it to `1` only under `-MonitorSequence`, which
filters to the single `ReadsAndRecordsTheActiveWindowsDesktop` test.
Without `EVE_MONITOR_NATIVE_EVIDENCE=1` the wrapper throws
`MonitorSequence requires -Suite Windows and EVE_MONITOR_NATIVE_EVIDENCE=1.`;
with it, the
wrapper takes `Local\EveWindowArranger.DesktopTests`, prints
`Reserved desktop; monitor stage records: <run-data-path>`, and becomes
the sole desktop holder until it exits. The 240-second wrapper budget
covers reservation wait, startup, and build; **inside** the test, a
preliminary stable read and then each supervised stage (Extend,
Duplicate, ExtendRestored) has its own **one-minute** deadline
(`stageTimeout: TimeSpan.FromMinutes(1)`), polling paired stable reads
every 250 ms. The stage clock starts when that stage's wait begins —
not when you launched PowerShell — so prompts must be ready before
launch and nothing else should be interleaved. Do not count on the
§2.2 prebuild saving time inside the 240-second window: `Test.ps1`
always builds into its own fresh per-run artifacts path
(`<run>/build` in the run summary), so §2.2 is a compile gate only
and this run's build time comes out of the wrapper budget.

Timing honesty: in an earlier one-minute retry Jeff confirmed Duplicate
before the deadline and the stage still failed (pre-fix
`TargetSetMismatch`). Confirming on time is necessary, not sufficient;
only the stage verdict counts.

### Manual mode-switch prompts (read verbatim; Jeff acts, Jeff confirms)

The test prints no prompts. The operator's only cues are the stage
record files in the printed run-data directory
(`extend.json`, `duplicate.json`, `extend-restored.json`, with
`.jsonl` journals beside them) and Jeff's confirmations. A stage file
written on acceptance has `MatchesExpected: true` and `Failures: []`.
**Switch only on the prompt below, which follows file confirmation —
never on a timer alone, and never before the preceding stage file is
accepted.** Polling the files in a second read-only PowerShell window
is observation only; it must never send a display command.

**P0 — Ready check (before launching the command above).**
Operator: "Confirm you are in Extend, both panels independent, and tell
me the Identify number you see on the left panel and on the right
panel. Confirm you will switch only when I say so, and say 'Duplicate
confirmed' / 'Extend confirmed' with the time when you have switched.
If anything looks wrong at any point, say 'stop' and switch back to
Extend — a failed run is acceptable, a guessed run is not."
Jeff confirms Extend + Identify numbers. Operator records local time.

**P1 — Stay in Extend (immediately after launching).**
Operator: "Run started, reservation held. **Stay in Extend.** Do not
switch yet. The test is building/reading the preliminary Extend state."
Jeff stays. Operator notes the run id from the `Reserved desktop` line
and watches for `extend.json`. No switch during build or preliminary
read, even if that takes most of the wrapper budget.

**P2 — Switch to Duplicate (only after `extend.json` shows
`MatchesExpected: true`).**
Operator: "Extend stage passed. **Switch to Duplicate now** — Windows
Settings / Win+P → Duplicate. Confirm both panels show the same image,
then say 'Duplicate confirmed' and the time. You have one minute from
the test's Duplicate wait, which is already running."
Jeff switches by hand and confirms (record local time; journal rows
carry UTC — compare them). Operator watches for `duplicate.json`.
Do not prompt P3 on Jeff's word alone; wait for the file.

**P3 — Switch back to Extend (only after `duplicate.json` shows
`MatchesExpected: true`).**
Operator: "Duplicate stage passed. **Switch back to Extend now.**
Confirm both panels are independent again, then say 'Extend confirmed'
with the time."
Jeff switches by hand and confirms. Operator watches for
`extend-restored.json`.

**P4 — Stay in Extend, run complete (only after `extend-restored.json`
shows `MatchesExpected: true` and the wrapper summary is `Passed`).**
Operator: "All three stages passed and both original bindings resolved
in Extend. **Stay in Extend; do not switch again.** Confirm in Windows
Settings that Extend is still active." Jeff confirms. Then clear the
process variable so a later ordinary suite run cannot accidentally take
the reservation:

```powershell
Remove-Item Env:EVE_MONITOR_NATIVE_EVIDENCE -ErrorAction SilentlyContinue
```

### Expected stage outputs

One source instance and the preliminary in-memory bindings are kept
across all stages, so revisions are comparable and restoration means
"resolves again only on exact original bounds/units"
(`MonitorSequenceCapture.OriginalBindings` / `ValidateStage`):

| Stage file | Expected topology | Displays | Revision | Original bindings |
| --- | --- | --- | --- | --- |
| `extend.json` | `TwoIndependentViews` | 2 available, `RouteCount` 1 / `DistinctSourceCount` 1 each, unique known numbers, exactly one primary, Windows physical pixels, work area within bounds, raster = bounds, positive finite scale | stage revision (predecessor `null` at this stage) | Both exact bounds **Resolved** |
| `duplicate.json` | `OneSurfaceWithTwoRoutes` | 1 available surface, `RouteCount` 2, `DistinctSourceCount` 1–2, same availability/geometry invariants; on Jeff's recorded shape this is the cross-view clone surface (primary bounds) | **> Extend** revision | Primary-bound surface Resolved; the other original Extend bound **Missing** (expected — its surface no longer exists separate) |
| `extend-restored.json` | `TwoIndependentViews` | As Extend above | **> Duplicate** revision | Both exact original bounds **Resolved** again |

Every accepted stage also requires: proof alignment with the published
snapshot (no duplicate/missing geometry keys, no alignment failures),
exactly one primary, known unique numbers, and `Failures: []` with
`MatchesExpected: true`. Journals (`extend.jsonl`, `duplicate.jsonl`,
`extend-restored.jsonl`, plus preliminary `initial.jsonl`) append one
row per poll attempt with UTC time, outcome (`Stable`/`Unstable`/
`Failed`), reads, native operation/error code when known, and counts.
A passing Duplicate poll is judged by the live guarded join using the
0x14 query — not by the journal. If a Duplicate poll still rejects, the
final-attempt row carries `CloneRejection` reasons and the
standard-mode `StandardDatabase` comparison (topology id, target
count, matches-active flag, error code); preserve it verbatim
(redacted per §6). Note the older run folders may show the pre-fix
field name `VirtualDatabase`; post-fix rows use `StandardDatabase`.

Wrapper summary for a pass: `Outcome: Passed`, `Evidence: Supervised
Extend / Duplicate / Extend`, exactly one filtered test counted
(`Passed + Skipped == 1`, `Skipped == 0` — a skip here is `Blocked`,
not a pass), and `extend-restored.json` present. **File presence alone
is not a pass**: on a stage timeout the test writes that stage's record
with `MatchesExpected: false` (or `AcquisitionFailed`/`Unstable` with
no revision) before failing, and if Duplicate fails, no restored stage
is ever attempted. Read `MatchesExpected`, `Failures`, the summary, and
the TRX together.

Successful (c) proves only this configuration: Extend two independent
surfaces → Duplicate one available surface with two confirmed routes →
Extend two independent surfaces with original exact bindings resolved,
on Jeff's desktop, at the recorded HEAD/run id. It does not by itself
close P2-09 acceptance or P2-10 retention.

## 6. Stop / abort checklist

Stop issuing prompts and use the abort column immediately on **any** of:

**Clear the evidence gate on every path out.** After `Test.ps1` has
exited — pass, fail, `Blocked`, timeout, or interruption — and before
any further suite command in the same shell, run:

```powershell
Remove-Item Env:EVE_MONITOR_NATIVE_EVIDENCE -ErrorAction SilentlyContinue
```

This is the same cleanup as P4 in §5 and applies to every row below and
to every numbered abort step that follows. Without it, a later plain
`./avalonia/tools/Test.ps1 -Suite Windows` in the same shell would see
`EVE_MONITOR_NATIVE_EVIDENCE=1`, take the desktop reservation, and run
the live native test — exactly what step (a) must not do. For a stop
before the §5 launch set the variable, clearing it is likewise required
before any later suite command in that shell.

| Trigger | Abort action |
| --- | --- |
| Wrong branch/HEAD, Q53 content check misses, dirty tree, SDK ≠ 10.0.405, build fails | Do not start the step. Record what was observed; hand to lead. Nothing to restore on the display. |
| (a) `Failed`/`Blocked`, any failure, unexplained skip, new fixture absent/not passed, TRX missing | Preserve `.tools/avalonia/<run-id>/` untouched. No filter/timeout/code workaround rerun without lead decision + new run id. |
| (b) FAIL/blocker, reviewer edited files, reviewer is the implementer, unapproved model substitution | No supervised retry. Lead dispositions findings; fresh re-check required. |
| Reservation `Blocked` (timeout, non-interactive/session 0), another desktop holder appears, Jeff must leave, console locks | Jeff stays/returns to **Extend**. Let the wrapper exit/release; identify holder with lead. No second process, no killing blindly. |
| Jeff uncertain, wrong mode switched, Identify/panel observation contradicts expectation, stage file `MatchesExpected: false` or `Failures` non-empty, stage timeout, `AcquisitionFailed`, revision does not advance | **Jeff switches back to Extend by hand immediately**, regardless of the stage deadline. Say "run aborted/failed" with the time. A timeout/failed stage is the expected outcome then — record it, never report it as a pass. |
| Any prompt to automate the switch, move a window, or write settings | Refuse; that is outside this packet. Stop and report. |

After any abort/failure in (c):

1. Jeff manually restores **Extend** and confirms two independent panels
   in Windows Settings/Win+P (physical check — never infer restoration
   from a revision-1 stable pair, a final `duplicate.json`, or a journal
   `Stable` row). Record the confirmation time in §8.
2. Let `Test.ps1` finish or time out within its 240-second budget so its
   `finally` releases the mutex; observe the printed summary. If the
   console must be interrupted, record that fact and time; do not claim
   the reservation state — a later `Blocked` run is how a stuck holder
   would surface, via the lead.
3. Once `Test.ps1` has exited or been interrupted (or, for a stop before
   launch, immediately),
   clear the evidence gate in that shell — the same command as P4:

   ```powershell
   Remove-Item Env:EVE_MONITOR_NATIVE_EVIDENCE -ErrorAction SilentlyContinue
   ```

   Do this before any later plain Windows suite run in the same shell;
   with the variable still `1`, that run would take the reservation and
   execute the live native test.
4. Preserve the entire run directory as-is (summary, TRX, logs, `data/`
   stage files and journals). Do not edit, delete, rename, or "tidy" it
   on Jeff's PC; redacted copies are made per §7.
5. **No immediate rerun.** A failed/aborted Duplicate is diagnosed from
   its journal first (rejection reasons + `StandardDatabase` row) by the
   lead. Repeating the same capture without more specific evidence is
   prohibited (the standing rule after `windows-3142ef5534c448a48c0a935c85d05c83`);
   do not relax any guard check to make the stage pass.
6. Confirm no persistent change was made: process-scoped env vars only,
   no `PATH` edit. If a persistent change is suspected, stop and report
   it; never auto-restore it.

## 7. Redaction checklist for captured evidence

Run evidence already lives under ignored `.tools/avalonia/<run-id>/`
(`/.tools/` in `.gitignore`); journals/stage records are designed to
carry counts, bounds, topology labels, native error codes, and
membership booleans rather than raw device paths, serials, or panel IDs
(`DatabaseComparison`/`CloneRejection` fields in
`WindowsNativeDisplayReader.cs`; `RedactedDisplay`/
`RedactedBindingOutcome` in `MonitorSequenceCapture.cs`). That design
does not make raw folders safe to attach: summaries and logs embed
absolute paths, and screenshots/console text are uncontrolled. Before
sharing any file outside Jeff's PC:

- [ ] **Heads-up fields:** `summary.json` (`Data`/`Build`/`Trx`/`Log`)
      and the first line of `commands.log` contain the absolute repo path
      (Windows username/machine segment). Replace the prefix with
      `.tools/avalonia/<run-id>/…`; keep run id, suite, outcome, counts,
      and skip/failure reasons.
- [ ] **User/machine identifiers:** hostname, username, profile paths,
      session IDs, notification/unrelated window titles, EVE
      character/client text in any screenshot. Crop or do not attach
      screenshots; counts and test names usually suffice.
- [ ] **Hardware identifiers:** serials, EDID/panel IDs, adapter
      source/target keys (hex LUID-style strings), raw adapter device
      paths, photos of panel/rear labels. The GDI view suffix appears in
      records only as the derived display `Number` — if a raw
      `\\.\DISPLAYn` string appears in a log/message excerpt, reduce it
      to that number before sharing. Jeff's Identify observation is
      shareable as "left panel Identify N, right panel Identify M" only.
- [ ] **TRX/log messages:** read `FailureReasons`/`SkipReasons` and TRX
      messages before quoting; strip absolute paths and any private
      exception text, keep test names, counts, outcome, operation, and
      native error codes.
- [ ] **Journals (.jsonl):** spot-check every field actually emitted
      this run — `Utc`, `DatabaseTopology` label,
      `CloneRejection` (reasons, topology id, counts, desktop bounds,
      route checks), `StandardDatabase` (id/counts/matches/error) —
      and confirm no unexpected new field carries names/keys. Keep UTC
      times; they are needed to align with Jeff's confirmations.
- [ ] **Still intelligible after redaction:** HEAD, exact commands,
      run ids, build result, per-stage `MatchesExpected`/`Failures`/
      revision/topology/bounds, binding outcomes, and Jeff's timed
      confirmations + Identify numbers must all survive redaction.
      If a field cannot be redacted safely, withhold the file and
      report its counts/names instead.
- [ ] **Two-person check:** Jeff (or the lead on Jeff's behalf) reviews
      each redacted copy before it is attached to a PR/issue/message.
      Originals stay in the ignored run folder on Jeff's PC; copy-out
      must happen before any worktree switch or `.tools` cleanup,
      since ignored artifacts may not exist in a fresh checkout.
- [ ] **Nothing staged:** `git status --short` shows no run output,
      `.tools/`, TRX, logs, or screenshots staged or untracked for
      commit. Evidence is referenced by run id + redacted excerpt, not
      committed raw.

## 8. Evidence to return (fill-in record)

Return one block per step to the lead. Actual beats predicted anywhere
they differ; note the difference rather than rounding it away.

```text
(a) Windows suite
  Integration HEAD: <full hash>   Date/time (local): <>
  Build artifacts dir: <.tools/avalonia/q53-<guid> from §2.2>  Result: 0 warnings / 0 errors? <>
  Run id: windows-<guid>  Summary Outcome: <>  Passed/Failed/Skipped: <//>
  Skip reasons (verbatim, redacted paths): <>
  New query-boundary fixture in TRX: Passed / Failed / Absent <>
  StandardComparison + CrossViewCloneTests: <>

(b) Skilled Worker review
  Reviewer role/model/environment: <>  Implementer of be58433? No <>
  Scope/files + step (a) run id reviewed: <>
  Verdict: PASS / PASS-Low / FAIL <>  Retry permitted? <>
  Findings (severity, file:line): <>

(c) Supervised retry   Run id: windows-<guid>
  Extend:    MatchesExpected <> Revision <> topology <> Jeff confirm time <> Identify L/R </>
  Duplicate: MatchesExpected <> Revision <> topology <> Jeff confirm time <>
  Restored:  MatchesExpected <> Revision <> topology <> Jeff confirm time <>
  Final physical Extend check (Settings/Win+P, Jeff): <> at <>
  Deviations / abort reason if any: <>
  Redaction checklist (§7) completed by: <> on <>
  Full run dirs preserved at: .tools/avalonia/<run-ids> (ignored, not committed)
```

Also record, per the Phase 2 staffing record, the actual role/model/
environment/scope/rationale for any Fast Checker used to collect the
§3 summaries and for the (b) reviewer. A Fast Checker summary never
upgrades a skip, a timeout, or a stage-file presence into a pass.

## 9. Open questions for Jeff

These block or bound execution; the packet defaults above hold until
Jeff answers. They are also listed in the PR that introduces this packet.

- **OQ1 — Landing pin.** When exactly will the Q53 commits (PR #12 stack:
  `be58433`, `89f4021`, plus docs commits) land on `integration/2026-12-15`,
  and is that merge (not squash) the HEAD to pin? Until the §2.1 content
  checks pass on integration, the packet is not runnable there. If the
  merge shape changes the hashes, say so — the content checks govern.
- **OQ2 — Fresh reviewer.** Who is the fresh local Skilled Worker on
  Jeff's Windows PC (name/role), confirming they did not implement
  `be58433`? Is Muse Ember 1.1 Max 300K available locally, or is the
  disclosed fallback (GPT-6.1 Terra Medium) needed? No cloud substitute.
- **OQ3 — Supervised slot and setup.** Date/time Jeff will be at the PC
  for §5; Apps to save/close; confirmation that Extend is still the
  recorded two-panel 1920×1080 @ 100% primary-left setup, or the actual
  current bounds/scale/primary to record instead.
- **OQ4 — Operator vs switcher.** Who operates the console/watch stage
  files while Jeff switches — Jeff alone, or Jeff plus an operator
  reading P0–P4? Both must never switch modes; only Jeff's hand does.
- **OQ5 — Deadlines.** Confirm the one-minute-per-stage and 240-second
  wrapper budgets stand (Jeff requested one minute for an earlier retry;
  on-time confirmation alone did not pass it). Any change is a lead/code
  decision before the run, not a packet improvisation.
- **OQ6 — Evidence destination.** Where do redacted excerpts go after
  §7 (integration PR comments, a tracking issue, or lead-held copies
  first)? Who is the second reviewer for redaction sign-off?
- **OQ7 — Failure default.** Confirm the no-immediate-rerun default: if
  Duplicate fails again (possibly with a new rejection reason now that
  standard/virtual-aware modes are separated), the journal is preserved
  and diagnosed by the lead, no guard is relaxed, and no second capture
  runs the same day without that diagnosis.
- **OQ8 — Count accountability.** Confirm the §3 accounting rule: at the
  pinned HEAD, 0 failed + exactly two opt-in skips + new fixture Passed
  is the gate, with 129 passed predicted for PR #12 content; if
  integration gains other test changes before execution, the lead
  re-predicts the count from the TRX test list instead of reusing 129.

## References

- `plan.md` — Tasks P2-08/P2-09/P2-10, Q53 investigation, validation
  strategy (supervised procedure and reservation behaviour).
- `q53-virtual-clone-fix.md` — hardware evidence, approved correction,
  verification-before-acceptance list.
- `dev-manager-handoff.md` — resume point, recorded Linux/pre-fix
  results, the three Windows-PC items in order, cloud-doable next steps.
- `specs/AVALONIA-ROADMAP.md` — sequential delivery; today's fixes target
  `integration/2026-12-15`, merged to `main` only on Jeff's approval.
- `avalonia/tools/Dotnet.ps1`, `avalonia/tools/Test.ps1`,
  `avalonia/tools/RunSupport.ps1` — wrapper commands, reservation mutex,
  run-directory layout, summary/TRX production.
- `avalonia/README.md` toolchain safety; `AGENTS.md` host safety —
  process-scoped `DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false`, no persistent
  `PATH` changes.
- Code under test: `WindowsNativeDisplayReader.cs` (0x14 guarded-join
  query, `StandardDatabase` diagnostic), `MonitorSequenceCapture.cs`
  (stage validation, journals, redacted records),
  `VirtualCloneDiagnosticTests.cs` (new query-boundary fixture),
  `CrossViewCloneTests.cs` (retained negative cases).
