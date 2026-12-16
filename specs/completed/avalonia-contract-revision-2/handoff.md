# Contract Revision 2 — Dev Manager Handoff

**Status:** Completed and archived December 14, 2026 (`R1`–`R8` verified on `t3/phase-5-workflows-settings`, code tip `affa1ee`, baseline `08044a7`). No PR opened or merged to `main` yet. (That merge state described the December 14 checkpoint; Revision 2 has since merged to `main` in PR #9, `495a5e3`.)

## What Completed

- **Shared contracts (`EveWindowArranger.Core.Contracts`):** Schema 2 settings codec (`SettingsJson`, `AppSettingsV2`, `AppPreferences`, `MonitorPreset`, `MonitorSettings`, envelope-first `SettingsStatus`), typed display surfaces & availability (`DisplayDescriptor`, `MonitorBinding`, `MonitorMatchResult.ValidateFor`), effective selection & projection validation (`MonitorSelection.Select`, `LayoutResolution.ValidateProjection`, `ResolvedTarget`, `SizingPolicy`), command/session/result contracts (`ArrangeRequest`, `ArrangementIntent`, `SessionReset.AfterCommit`, `WindowOperationContext`, `IBatchWindowBackend`).
- **Single acquisition & consumer cutover:** `ArrangementEngine.PrepareAsync` is the sole admitted-command `GetSnapshotAsync` capture; neither Windows backend receives an `IDisplaySource`. Both compositions (`WorkflowFixtureComposition`, `WindowsPrivateComposition`), views, view models, and `CheckWorkflowUi.ps1` are cut over to schema 2 with `WorkflowRecipe` / session-memory assignments isolated from settings drafts. Removed `AppSettingsV1`, `GameMatch`, `ILegacySettingsImporter`, `LegacyIniImporter`, and legacy UI controls (0 matches across `avalonia/`).
- **Verification & review closure:** Independent R8 Acceptance-Index Worker + R8 Higher-Reasoning Reviewer (`PASS WITH FINDINGS`) completed. Fixed `M1` (preserve explicit `Draft.Monitors` on Absent save + update merged baseline), `L1` (`R2-01`–`R2-10` index in `plan.md`), `L8` (`contracts.md` typo), and 2 `xUnit2029` warnings. Final matrix at `affa1ee` (SDK `10.0.405`, `git diff --check 08044a7..HEAD` clean): Locked build 0w/0e, Contracts 117/0/0, Headless 46/0/0, Windows 50/0/2 (opt-in skips only); carried R7 interactive/native passes at `d96065f` (simulated `CheckWorkflowUi.ps1` Passed with `MissedEvidenceWrites = 1` gap; attended `NativeFixtures` 1/0/0 and `NativeAdaptiveFixtures` 1/0/0; temporary settings views not visually inspected).

## Next Steps

1. **Merge Revision 2 to `main`:** Get Jeff's explicit approval to open and merge the PR for `t3/phase-5-workflows-settings` → `main`, then verify `main` contains the reviewed changes before starting Phase 2.
2. **Update `specs/AVALONIA-ROADMAP.md`** (with Jeff's approval) to point Revision 2 links from `active/` to `completed/avalonia-contract-revision-2/` and advance the roadmap's "Next" line to Phase 2.
3. **Begin Phase 2 (Monitor Discovery)** per [AVALONIA-ROADMAP.md](../../AVALONIA-ROADMAP.md#sequential-delivery) (`2 → 4 → 3 → 5 → 6`):
   - Reconcile `specs/completed/avalonia-02-monitor-discovery/plan.md` with merged `main` and get approval before coding.
   - Close the named Phase 2 deferred gates in [plan.md](plan.md#risks--follow-ups): `L2` (`MonitorSelection.Defaults` cardinality tests), `L3` (replace singleton-dropping `WindowsMonitorBindingResolver` with saved-bounds matching compatible with `MonitorMatchResult.ValidateFor`), and `L4` (emit `Number`/`UnavailableReason` and collapse confirmed cross-source clone groups in `WindowsNativeDisplayReader`).
   - Run Jeff's supervised Extend → Duplicate → Extend two-display hardware check (`Q53`) before Phase 2 acceptance.
4. **Carry forward named gates** for Phases 3 (`L6`, `SessionReset` application), 4 (`L7`, exact `GeometryVectors` replay against the real solver), and 5 (`L5`, `L9`, `L10`, transactional backup/repair, visual settings inspection).

## Working Rules Reminder

- Build/test only via `./avalonia/tools/Dotnet.ps1` and `./avalonia/tools/Test.ps1` (workspace SDK `10.0.405`), PowerShell syntax (no `&&`), `pwsh` 7 for `CheckWorkflowUi.ps1`.
- Desktop/native suites run sequentially under the single interactive-desktop reservation; attended native runs require Jeff at the desktop and `-AutoHotkeyPath` to the main checkout's `AutoHotkey64.exe` if absent in the worktree.
