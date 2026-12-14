# Contract Revision 2 — Dev Manager handoff, December 13, 2026

**First action:** use the latest `origin/t3/phase-5-workflows-settings`, not the
worker branch or the intermediate WIP. Read the active spec, `contracts.md` and
`plan.md` together. Verify the SDK, then run the validation matrix below on
Windows. Jeff explicitly deferred suite execution at this checkpoint. Sequential
development continues; no Phase 2 work or retention yet.

## Pushed checkpoints

- `08044a7` is the pre-revision baseline. R1–R6 are checked in the plan.
  `dca3ad4` is the R6 review point; `c498f0a` closes its findings. Its 212
  passes and two opt-in skips are **not** evidence for R7.
- `cb4832e` is the lead R7 WIP, including both desktop test adaptations. It
  requires the next commit for the V2 S09 fixture.
- `5aec43f` is the integrated code tip, cherry-picked from the T3 worker's
  `t3/r7-fixture-assertions` commit `9933a48a384e6fcd93493bd36aeb75c23886189c`.
  Do not apply it again. The commit containing this handoff is docs-only.

## R7 implementation and assumptions

- Removed V1, application INI import, configurable game matching, commands,
  controls and import tests. Updated both compositions, workflow views, shared
  model, shell interfaces, scripted providers, WorkflowTests and PrivateWindowTests.
  Fixed EVE eligibility, client counting and the independent native fixture
  controller remain. No native shell registration or production preset solver.
- `WorkflowRecipe` carries temporary layout/order and diagnostic evidence.
  Explicit selections live only in memory. A valid load clears selections and
  rebuilds preview, without changing the recipe, activating shell services or
  arranging clients. The private launch still requires explicit assignment and
  MoveOnly. The engine still receives explicit intent, not draft monitor settings.
- The panel is a temporary preference editor, not the Phase 5 settings design.
  Detailed logging replaces the old diagnostics selector, retaining its automation
  ID. First save writes preferences with monitors omitted. Existing valid files
  retain monitor intent, shortcuts, startup and unchanged panel values; edits are
  compared with initial/loaded/last successfully saved preferences. This avoids
  resetting the hidden private tray choice. Protected files stay blocked.
  No startup load, migration, backup or recovery rollout was added.
- Worker changed only S09 and the workflow UI script. S09 uses Control+F8 and a
  cleared New shortcut; the actual fixture composition uses default chords with
  OpenPanel. The script checks schema 2 and omitted monitors, not S09 chord values.
- Added headless cases for preference preservation, independent recipes, draft
  isolation, removed inputs and absence of extra effects on load. These compile
  but have not run. The worker reported a clean TestSupport build and script parse.

## Remaining verification and R8 order

1. Integrated locked solution build at `5aec43f` passed (SDK 10.0.405, zero
   warnings/errors); local artifacts `.tools/avalonia/r7-integrated-db3cb4bf3ef74521973db215fe1352b5`.
   `git diff --check c498f0a..HEAD` passed at that tip. For a fresh checkout or
   changed code, use the plan's fresh-artifact locked build. From repository root:

   ```powershell
   ./avalonia/tools/Dotnet.ps1 --version
   $artifacts = Join-Path $PWD ('.tools/avalonia/rev2-' + [guid]::NewGuid().ToString('N'))
   ./avalonia/tools/Dotnet.ps1 build EveWindowArranger.sln --artifacts-path $artifacts '-p:RestoreLockedMode=true' --disable-build-servers
   ./avalonia/tools/Test.ps1 -Suite Contracts
   ./avalonia/tools/Test.ps1 -Suite Headless
   ./avalonia/tools/Test.ps1 -Suite Windows
   git diff --check 08044a7..HEAD
   ```

2. Stop on first failure; inspect wrapper summaries, commands.log and results.trx
   under `.tools/avalonia/`. Record totals, reasons for every skip and artifact
   paths. No skipped required cases. Use `./avalonia/tools/CheckWorkflowUi.ps1`
   with the isolated simulated fixture, idle desktop and reservation. Check the
   changed settings surfaces visually when available, recording gaps explicitly.
   The Avalonia Preview wrapper targets Foundation, not these settings views.
   Do not operate real EVE or claim live Windows evidence from simulations.
   Resolve failures and update R7 evidence before checking it off.
3. R8: use final integrated evidence for unchanged code; rerun affected checks
   after fixes. Audit deleted identifiers and every `GetSnapshotAsync` in
   `avalonia/src`, `avalonia/tests`, `avalonia/tools`. Distinguish startup and
   independent UI reads from the sole command capture. Review the baseline diff.
4. Request a worker through Anchor-Up Coordinator to index R2-01–10 against
   tests, results and skips, then a Jeff-approved higher-reasoning reviewer to
   challenge the integrated diff and claims. Supply pushed SHA and evidence;
   local TRX files are not in Git. Use normal speed. Lead resolves findings,
   reconciles reference names and writes final checkpoint evidence and deferred
   gates. Scripted examples are not production implementation or hardware proof.
5. Get Jeff's explicit PR merge approval, verify reviewed changes on main and
   get approval before Phase 2. Ask separately before `spar-retain`.

## Environment

The lead worktree already has `.tools/dotnet`. New worktrees may lack it. The
worker used a directory junction from the new worktree's absent `.tools/dotnet`
to `C:\Users\jedde\GithubRepos\eve-window-distributor\.tools\dotnet`.
Verify the target and wrapper version first; never replace an existing SDK or
delete the target. Use the local wrapper, not the system SDK 8. Keep desktop
checks sequential. No PR was open at checkpoint; nothing merged to main.
