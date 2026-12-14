# Contract Revision 2 — Dev Manager handoff, December 13, 2026

**First action:** use the latest `origin/t3/phase-5-workflows-settings`, not the
worker branch or the intermediate WIP. Read the active spec, `contracts.md` and
`plan.md` together. Verify the SDK, then read **R7 verification run
(December 13, 2026)** before repeating the Windows matrix. Sequential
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

1. R7 verification at HEAD `7e4f888` (SDK 10.0.405) is recorded in **R7
   verification run (December 13, 2026)**; R7 is FAIL. For a fresh checkout or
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

## R7 verification run (December 13, 2026)

R7 Checker (Grok 4.6) at HEAD `7e4f888`, SDK 10.0.405. **Verdict: R7 FAIL.**
Do not check off R7.

- `git diff --check 08044a7..HEAD` passed.
- Locked solution build passed with 0 warnings/0 errors (artifacts
  `.tools/avalonia/rev2-dd8c5aacd6d7415a9eb75eb6cdc93dab`). Debug build passed.
- Contracts: passed, 117/0/0 (119 at R6; the drop matches the removed
  import/command/control tests).
- Headless: FAILED, 43 passed / 2 failed / 0 skipped (artifacts
  `.tools/avalonia/headless-4b4ff983d1054185a6229054bb55803e`). Both are R7
  test-adaptation defects, not product or environment issues:
  1. `PrivateWindowTests.TabOrderAndPaneVisibilityFollowSelection`
     (`PrivateWindowTests.cs:103`): `Find<CheckBox>(window,"Diagnostics")` fails
     on the Windows tab. The Diagnostics ("Detailed logging") checkbox is on
     SettingsPane, which has `IsVisible=False` there, so it isn't a visual
     descendant. The test needs to match the pane cutover.
  2. `WorkflowTests.R2_01_SettingsAreIndependentOfExplicitExecutionAndShellActivation`
     (`WorkflowTests.cs:144`): `Assert.Empty(...OfType<TextBox>())` after
     OpenSettings finds the TextBox inside the DefaultTrayAction ComboBox
     template. The assertion is too broad.
- Windows: passed, 50/0/2. The opt-in skips are
  `WindowsNativeDisplayTests.ReadsAndRecordsTheActiveWindowsDesktop` (needs
  `EVE_MONITOR_NATIVE_EVIDENCE=1`) and
  `NativeFixturePlacementTests.ObservesOwnedFixtureMovementCancellationAndFocus`
  (run via `-Suite NativeFixtures`).
- NativeFixtures and NativeAdaptiveFixtures: BLOCKED (0/0/1 each). "Owned
  foreground controller did not grant activation (No operator confirmation
  before the timeout)." Environment: needs an attended desktop confirmation.
  Not native proof.
- `CheckWorkflowUi.ps1` (simulated): FAILED before the app started.
  `Add-Type -CompilerOptions` isn't supported on Windows PowerShell
  5.1.19041.7940. Environment/host mismatch: rerun under PowerShell 7 (pwsh).
  No schema-2 UI evidence yet.
- Settings surfaces were not visually inspected (the Preview wrapper targets
  Foundation).

**Next to close R7:** fix the two Headless assertions (test-only), rerun
Headless, rerun `CheckWorkflowUi.ps1` under pwsh 7, and run the native fixture
suites with an attended desktop.

## R7 test-fix verification (December 13, 2026)

R7 test-fix worker at assertion-fix commit `d96065f` (on `6e00a52`), SDK
10.0.405. Headless, simulated UI check, and attended native fixture suites
now pass. Remaining gaps are visual settings inspection and one missed UI
evidence snapshot.

- Headless: passed, 45/0/0 (artifacts
  `.tools/avalonia/headless-20f5a52974f040698a2a294e7c114992`). No skips.
  `PrivateWindowTests.TabOrderAndPaneVisibilityFollowSelection` now asserts
  Diagnostics is not a visual descendant on the Windows tab (`SettingsPane` is
  `IsVisible=False`) and, on Settings, ignores ComboBox template `TextBox`
  parts so only editable settings inputs are required to be absent.
  `WorkflowTests.R2_01_SettingsAreIndependentOfExplicitExecutionAndShellActivation`
  now excludes template parts (`TemplatedParent is null`) so the Default tray
  action ComboBox does not fail the removed-import-field check.
- Contracts: passed, 117/0/0 (artifacts
  `.tools/avalonia/contracts-ba3de0f927214ce199feab96178de312`).
- `CheckWorkflowUi.ps1` (simulated) under pwsh 7.7.0 `-TimeoutSeconds 90`:
  Passed. Run `.tools/avalonia/workflow-uia-63e96e0cbcf746efb3f7001df947e5e3`.
  Saved settings are schema 2 with monitors omitted
  (`data/workflow-settings/settings.json`). Evidence warning: one fixture
  evidence snapshot was missed ("Access to the path is denied.");
  `MissedEvidenceWrites` = 1. Outcome still Passed.
- Assertion-fix commit: `d96065f`.
- NativeFixtures (attended, Jeff at desktop): passed, 1/0/0. Artifacts
  `.tools/avalonia/nativefixtures-e281e7f804f24c12b33ecf9ffd8370d8`.
  Fixture evidence `data/native-fixture.json`. No skips. Foreground
  controller granted. A first attempt without AutoHotkey was BLOCKED
  (`nativefixtures-fba9bcf9689145ec8c34e2eb5a249349`: interactive desktop
  requires AutoHotkey v2). A junction path to the lead
  `.tools/AutoHotkey` then FAILED handshake
  (`nativefixtures-43d5b546b94e436badf1e7e1c920c56d`: "The handshake
  window did not match the expected synthetic fixture") because
  `QueryFullProcessImageName` returns the real executable, not the
  junction. The passing run used
  `-AutoHotkeyPath C:\Users\jedde\GithubRepos\eve-window-distributor\.tools\AutoHotkey\AutoHotkey64.exe`.
- NativeAdaptiveFixtures (attended, same AutoHotkey path): passed, 1/0/0.
  Artifacts
  `.tools/avalonia/nativeadaptivefixtures-52e7374a13c34f8c8cb5feedb9e8efdd`.
  Fixture evidence `data/native-fixture.json`. No skips.

Required R7 suite reruns after the test-fix commits are now green
(Contracts 117/0/0, Headless 45/0/0, simulated CheckWorkflowUi Passed,
NativeFixtures 1/0/0, NativeAdaptiveFixtures 1/0/0). Windows remains
50/0/2 from the `7e4f888` checker (opt-in skips only). Remaining
recorded gaps: CheckWorkflowUi missed one evidence snapshot (access
denied); settings surfaces were not visually inspected (Preview wrapper
targets Foundation). Do not treat those gaps as suite failures.

**Next to close R7:** lead judgment on the remaining visual/settings
inspection gap and the UI evidence warning; required attended native
suites are complete.

## Environment

The lead worktree already has `.tools/dotnet`. New worktrees may lack it. The
worker used a directory junction from the new worktree's absent `.tools/dotnet`
to `C:\Users\jedde\GithubRepos\eve-window-distributor\.tools\dotnet`.
Verify the target and wrapper version first; never replace an existing SDK or
delete the target. Use the local wrapper, not the system SDK 8. Keep desktop
checks sequential. No PR was open at checkpoint; nothing merged to main.
