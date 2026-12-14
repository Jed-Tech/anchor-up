# Implementation Plan - avalonia-contract-revision-2

## Summary

**Implementation approved December 13, 2026; R1–R8 verified, ready for PR approval.** This is the sole execution
checklist for the shared checkpoint between the archived foundation and Phase 2.
The [spec](avalonia-contract-revision-2_spec.md) owns scope, the [contract
reference](contracts.md) owns data and behavior, and the [roadmap](../../AVALONIA-ROADMAP.md#sequential-delivery)
owns delivery order. The checkpoint is done when all consumers compile, the
shared validation and command boundary work under isolated tests, and remaining
production evidence has a named owner. It is not Windows release acceptance.

## Approach

Work from the shared types outward. Add schema 2 and captured-context contracts
before cutting over consumers. Migrate both compositions together, then remove
obsolete paths. Use the existing Core, Desktop, Windows and TestSupport projects;
paths below are relative to `avalonia/` with `EveWindowArranger.` omitted from
project names. Reuse existing suites, scenario builders and controlled clocks.

| Revision 1 seam | Required change | Intentionally later |
| --- | --- | --- |
| `Core/Contracts/Settings.cs`, `Configuration/JsonSettingsStore.cs` | Replace one `LayoutDefinition`, separate evidence bindings and `GameMatch` with ordered intent and independent preferences | Phase 5 file transactions, repair UI and OS rollback |
| `Core/Contracts/Displays.cs`, `Windows/Displays` | Separate saved geometry from observed identity; represent availability and missing matches | Phase 2 actual route joining and native restoration |
| `Core/Contracts/Layouts.cs`, `Core/Layouts` | Add preset intent, anchored targets, policy-aware Ready guards | Phase 4 actual geometry and natural sizes |
| `Core/Contracts/Arrangement.cs`, `Windows.cs`, `Core/Arrangement` | Engine-owned acquisition, captured operation context, typed results and optional effects | Phase 3 allocator, scheduler, native corrections, stack and focus |
| `Desktop/Composition`, `ViewModels`, `Views`, `Platform` | Cut over fixture/private consumers without activating new capabilities | Phase 5 final Windows/Settings UI and shell services |

## Execution Constraints

- One lead, one ordered checkpoint. Only bounded assistance within the current
  step. No parallel phase development. Stop for conflicting decisions, lost
  safeguards, broken prerequisites or a need to expand scope; do not silently
  weaken an assertion. No Phase 2 start until verified merge and next approval.
- No production discovery, preset solver, session allocator, EVE resize backend,
  new UI design, startup registration, packaging or Mac stubs. Implement the
  codec, structural validation, selection guards and snapshot wiring for real;
  script only missing producers/effects. Never bind a test double to native mode.
- Keep the no-argument `PrivateWindow` explicitly assigned, guarded MoveOnly.
  Keep fixtures run-scoped. Never point tests at production files, actual EVE
  clients or real registrations. No mode changes. Preserve cancellation, manual
  release, live identity checks, source-frame guards and evidence labels.
- Remove legacy application import, not the independent fixture controller or
  archived evidence. Do not add compatibility readers, configuration migration,
  dependencies or lockfile changes merely to keep old test data working.

## Staffing decisions

Apply the [roadmap staffing policy](../../AVALONIA-ROADMAP.md#engineering-ownership-and-staffing).
These are planned assists only. The lead implements the core changes and resolves
findings within each task before advancing. Record actual assignments and outcomes
under the corresponding checklist item during execution.

| Task | Planned assistance | Bounded assignment and reason |
| --- | --- | --- |
| R1 | Worker | Inventory display reads and obsolete references with file locations; summarize baseline logs. Lead classifies reads and owns spies. |
| R2 | Lead only | Surface types and their consumers change together; supplied match facts do not require a second matching design. |
| R3 | Higher-reasoning reviewer | Challenge the load/write matrix for silent loss, accidental enablement and writes to protected files. |
| R4 | Worker | Encode agreed geometry vectors as tests, including signed origins and floor conflicts. Lead owns validation; no duplicate solver. |
| R5 | Lead only | Keep request, reset and outcome semantics with one author. Review their use end to end in R6. |
| R6 | Higher-reasoning reviewer | Trace both launch paths through effects for hidden reads, stale assignments, draft leakage and weakened live guards. |
| R7 | Worker | Update assigned fixture data and selectors after lead fixes the consumer API. Lead owns deletions and native composition. |
| R8 | Worker, then higher-reasoning reviewer | Index suite results and skips against R2-01–10, then independently challenge the integrated diff and unsupported claims. Lead signs off the handoff. |

## Tasks

Complete in order. Add tests alongside each change. Keep any transitional
construction adapters internal and short-lived; do not merge an intermediate
schema or partial consumer cutover. Check off only with evidence.

- [x] **R1 — Establish the baseline.** Record reviewed commit, status, SDK,
  locked build and existing failures/skips. Trace both launch paths through
  `WorkflowViewModel`, shell host, store, engine and backends. Inventory old
  constructors, AXAML bindings, generated commands, test data and tool selectors.
  Classify display reads as startup, independent UI refresh or command. Add
  counting/throw-on-second-read providers and effect spies in TestSupport.
  Preserve existing baseline cases; distinguish opt-in skips from failures.
  - Lead baseline: clean `08044a7` matched remote main, local SDK 10.0.405,
    locked solution build clean. Contracts 57, Headless 35, Windows 47 passed;
    zero failures. TRX individual results confirm two opt-in Windows skips
    (native fixture movement and active desktop discovery).
  - Lead added a configurable display read limit and ordered effect records
    to TestSupport. Contracts: 58 passed, zero failures or skips after edits
    (`contracts-16b58c2fca0d41538b29dc744547452e`). This verifies the spies,
    not the R6 command acquisition guarantee.
  - Muse Ember 1.1 Max, Grok Build Cloud, read-only inventory at `08044a7`
    (agent `bc-475e8ac3-a507-5d7f-b57a-77fe15495f6a`), reconciled by lead.
    Fixture and private compositions read at startup. Refresh/Identify and
    polling are independent UI reads; preview consumes supplied data. R6 removes
    Arrange's VM refresh and rereads in both placement paths and both Windows
    backends. Keep PrepareAsync as sole admitted-command capture. Correction:
    WindowsDisplaySource reads observations BEFORE returning an unchanged
    cached object. Count source calls, not object changes or native retries.
  - R5/R7 must also adapt the `--data-root` Foundation sample. R7 cuts over
    both views, shell hosts, generated commands, S09, scripted store and
    CheckWorkflowUi saved-file assertion. Preserve fixture eligibility, fixed
    EVE guards, independent client count, diagnostics and fixture evidence.
    No startup load, shortcut migration or allocator changes. R2 separates
    diagnostic device names from saved bounds; Phase 2 owns native grouping.
- [x] **R2 — Define saved and observed surfaces.** In `Displays.cs` introduce
  the binding key/bounds and typed availability and reason. Keep evidence
  separate. Validate positive geometry, units, revision, unique IDs and match
  cardinality. Adapt `WindowsDisplaySource`, `WindowsMonitorBindingResolver`
  and scripted providers to carry the shapes; do not infer native confirmation
  or implement Phase 2 matching here. Test injected match facts, disabled versus
  required uncertainty and exact-return examples (R2-03/04).
  - Lead only, local Windows: keep the typed surface and binding changes together.
    Separated saved bounds from temporary evidence bindings, validated injected
    matches and propagated uncertainty. TRX: Contracts 61, Windows 48 (same
    two opt-in skips), Headless 35 passed, zero failures. Default dispatch,
    explicit disabled filtering and ordering remain R4. Phase 2 supplies native
    numbers and mapping; no topology confirmation inferred from coincidence.
- [x] **R3 — Implement schema 2.** Introduce the closed preset vocabulary and
  immutable settings records. Implement envelope-first parsing, strict writes,
  field-level entry errors and typed load results in `SettingsJson` and the
  store boundary. Separate missing files from inaccessible files. Test R2-01/02
  including omitted vs empty, disabled entries, missing X vs zero, invalid count,
  corrupt document, unsupported versions and explicit cleared shortcuts. Never
  auto-save a repair candidate. Keep existing isolated storage functional.
  - Lead implemented the schema 2 codec, guarded store and interim panel
    preference adapter. R7 still removes the in-memory old draft/import types
    and changes the UI evidence selector. No production recovery or migration.
  - `./avalonia/tools/Test.ps1 -Suite` results (individual TRX outcomes):
    Contracts 78 (`contracts-c083ee8fc1fb497589de1f7269fb5213`), Headless 35
    (`headless-48e6929f6f0a45e1a21f7dd4263edb1e`), Windows 48
    (`windows-060d9d815f8f4167a3dbc2beff0bf643`) passed, zero failures.
    Native fixture movement and active desktop discovery skipped (opt-in).
    Initial sandbox run stopped before tests; rerun with package access passed.
  - Gemini 4 Neon medium, Grok Build Cloud, read-only review of `1f8c683`
    against `08044a7` (agent `bc-ff20f5d3-9f58-5da0-9dde-425eea0cc927`):
    PASS WITH FINDINGS, static only (no SDK). Lead confirmed and fixed the
    medium finding: ScriptedSettings now models absence, protects non-valid
    payloads and reports invalid drafts without throwing or replacing data.
    Added workflow preservation/refusal, preset, shortcut, geometry, date,
    empty-file and UTF-8 regression cases. Made function-key parsing invariant.
    R7 owns shell cutover; Phase 5 owns concurrent publication and recovery.
  - Lead reran the same suites after fixes: Contracts 93
    (`contracts-c464b0439bf74426b1abb269a6901edf`), Headless 40
    (`headless-1f17d494a6cf4674b96d3385d9ca41a5`), Windows 48
    (`windows-95b0a6bd52be43a08aaea1f3b7242149`) passed. Zero failures;
    same two opt-in Windows skips verified in TRX. R4 cleared to proceed.
- [x] **R4 — Establish layout validation.** Separate effective selections from
  saved intent. Consume supplied match results; exclude Missing before target
  checks, reject required conflicts or empty selection. Add ordered slot keys,
  axis anchors, policy and revision to projected frames. Update `LayoutResolution`
  and engine target guards together. Validate scripted frames for membership,
  space, anchor visibility and policy-specific constraints. Keep normalized
  fixture containment and private MoveOnly checks. Encode R2-04/06/07/08 as
  explicit expected inputs/outputs, not a second preset solver.
  - Lead checkpoint: `MonitorSelection` validates supplied facts, distinguishes
    defaults, disabled and disconnected intent, and preserves reserved positions
    on visible reorder. Added stable slots, anchor coordinates, policy checks,
    `LayoutResolution.ValidateProjection` and strict fixture/MoveOnly dispatch
    checks. Resizable frames are validation-only, not a live placement path.
  - First build exposed a MoveOnly target copy missing slot metadata; corrected.
    TRX: Contracts 105 (`contracts-34cf4e5642d348f0b204b30016ec4b3b`),
    Headless 40 (`headless-e8fadecb4aaa475f8d65e69eee8680d4`), Windows 48
    (`windows-5024b17ec4314bb98901c8a00c512cd7`) passed; zero failures,
    same two opt-in skips.
  - Integrated Windows T3 worker `68da27d` from `t3/r4-geometry-vectors`
    (base `397c980`). Q58 confirms fixed axes use max(extent, floor).
    Lead verified preset anchor sides by slot, all 181 scripted slots,
    inclusive boundaries, size floors and invalid inputs. Natural requests
    are pre-clamp on adjustable axes; fixed axes retain saved preferences.
    Phase 4 still owns replay against the actual solver, including rounding.
  - Final TRX: Contracts 109 (`contracts-966687a6a36046a8b816aa4578b9a6c5`),
    Headless 40 (`headless-dce798f2a114429786b5a956e62fd34d`), Windows 48
    (`windows-8c42e5f6144c45c894162ffd8946efd0`) passed; zero failures.
    Active desktop discovery and native fixture movement skipped (opt-in).
- [x] **R5 — Define command, session and result contracts.** Replace caller-owned
  layout snapshots in `ArrangeRequest` with committed intent. Represent local,
  global and no-reset notifications, stable reservations and separate adjusted
  frames. Extend progress/outcomes without losing attempts, evidence, reasons,
  successful partial work or terminal counts. Define the opt-in batch interface
  and scripted backend only. Exercise R2-08/09/10 through contract consumers;
  no new native path or production allocation algorithm. Phase 3 replaces the
  single `_nextPosition` model, not this checkpoint.
  - Lead only. Commands carry immutable monitor intent or a revision-guarded
    explicit recipe without a snapshot. Existing engines reject unsupported
    monitor intent; the fixture/private engine rebuilds its layout on capture.
    Added binding-relative reservations, sequence and reset classification,
    distinct adjusted/observed evidence, an opt-in batch interface and scripted
    backend. Exercised disconnect/return with the fixture engine and a single
    partial-failure summary in Headless. Phase 3 owns actual resize verification,
    order/focus checks and reset application; Phase 5 publishes successful edits.
  - TRX: Contracts 115 (`contracts-7648332ac4c54418875fd8ceb0028e6f`),
    Headless 41 (`headless-2c8585bd2d0849ae9e77b311388a64d6`), Windows 48
    (`windows-beeac57fdca24c939bdb8cb7601f0d0f`) passed; zero failures.
    Active desktop discovery and native fixture movement skipped (opt-in).
- [x] **R6 — Enforce one acquisition end to end.** `WorkflowViewModel.ArrangeAsync`
  submits committed intent without a pre-command refresh. Capture once in
  `ArrangementEngine.PrepareAsync` after admission, before effects. Resolve
  existing explicit assignments against that capture or reject stale inputs.
  Pass it through `Placement`, `MoveOnlyPlacement`, `MoveOnlyTarget`, operation
  contexts, `FixtureWindowBackend` and `EveMoveOnlyBackend`. Replace topology
  rereads with validation against the capture, not removal of checks. Prevent
  preview subscriptions from mutating active work. Prove R2-05 at workflow and
  engine boundaries, including actual existing MoveOnly wiring with safe spies,
  initial failure, later source mutation and a second independent command.
  - Lead implementation verified at `dca3ad4`.
    Source audit: only the engine acquires for an admitted command. Both
    startup reads, Refresh/Identify and subscriber polling are independent.
    Neither Windows backend receives a display source. Tests cover busy and
    failed admissions, a preview update during capture, stale next command,
    MoveOnly source guards and scripted correction after topology changes.
  - TRX: Contracts 116 (`contracts-13f1d5cc32e94463b83016d3ce0d8f17`),
    Headless 42 (`headless-fbcd398cbd2744e69658a7157a57d397`), Windows 48
    (`windows-db938eb9db124525966e37b03793e6b8`) passed; zero failures.
    Active desktop discovery and native fixture movement skipped (opt-in).
  - Independent R5/R6 review (Gemini 4 Neon, T3): PASS WITH FINDINGS.
    Lead closed both medium findings: finalize unrecorded jobs on cancellation
    so New respects releases, and compare full enabled bindings and reset values
    structurally. Corrected unavailable findings, null guards and CS9124.
    Added regression coverage for R2-05/08/09/10 including fresh intent after
    a stale rejection and Windows preflight checks without native discovery.
  - Follow-up TRX: Contracts 119 (`contracts-8bcc3cb686874329b61436e5a7fcd435`),
    Headless 43 (`headless-9a9653ca72d047f298939377c5f2908d`), Windows 50
    (`windows-d680ae1ec43840a29d02a2807b55c06c`) passed; zero failures.
    Same two opt-in skips. Native polling and live EVE effects not exercised.
- [x] **R7 — Complete the consumer cutover.** Adapt `WorkflowFixtureComposition`,
  `WindowsPrivateComposition`, `WorkflowShellAdapter`, both workflow views and
  their view models. Separate private/fixture execution recipes from persisted
  presets; do not translate a private recipe into a production default. Preserve
  explicit assignment and disabled native shell services. Remove `AppSettingsV1`,
  `GameMatch`, `ILegacySettingsImporter`, `LegacyIniImporter`, related DTOs,
  controls, commands and obsolete tests together. Retain fixed EVE eligibility,
  client counts and unrelated regression tests. Update `Scenarios`,
  `ScriptedProviders`, AXAML compilation and automation selectors. Test no
  client calls from preview, no draft leakage, and no native effects on load.
  - Lead cutover (`cb4832e`): `WorkflowRecipe` carries transient layouts and
    evidence; assignments stay in session memory. The shell receives
    `AppPreferences`. Removed configurable filters and application import from
    both views and compositions. Desktop project build (SDK 10.0.405) passed
    with zero warnings/errors, including compiled bindings, in
    `.tools/avalonia/r7-desktop-19e3344271924974ae3315bb2e565ab4`.
  - Integrated worker `9933a48` as `5aec43f`, handed off at `7e4f888`, and
    fixed two Headless test assertions in `d96065f` (doc records `6e00a52`,
    `3918ba5`, `7ebfac1`; see [R7 handoff](r7-handoff.md)).
  - Verification evidence (SDK 10.0.405, `git diff --check 08044a7..HEAD` clean):
    - Locked solution build: passed, 0 warnings / 0 errors
      (`.tools/avalonia/rev2-dd8c5aacd6d7415a9eb75eb6cdc93dab` at `7e4f888`).
    - Contracts: passed, 117/0/0
      (`.tools/avalonia/contracts-ba3de0f927214ce199feab96178de312` at `d96065f`).
    - Headless: passed, 45/0/0
      (`.tools/avalonia/headless-20f5a52974f040698a2a294e7c114992` at `d96065f`).
    - Windows: passed, 50/0/2 at `7e4f888` (opt-in skips only:
      `WindowsNativeDisplayTests.ReadsAndRecordsTheActiveWindowsDesktop` and
      `NativeFixturePlacementTests.ObservesOwnedFixtureMovementCancellationAndFocus`).
    - `CheckWorkflowUi.ps1` (simulated, pwsh 7.7.0, `-TimeoutSeconds 90`):
      Passed (`.tools/avalonia/workflow-uia-63e96e0cbcf746efb3f7001df947e5e3`,
      saved settings schema 2 with monitors omitted in
      `data/workflow-settings/settings.json`).
    - `NativeFixtures` (attended, Jeff at desktop, `-AutoHotkeyPath` to main
      checkout `AutoHotkey64.exe`): passed, 1/0/0
      (`.tools/avalonia/nativefixtures-e281e7f804f24c12b33ecf9ffd8370d8`,
      `data/native-fixture.json`).
    - `NativeAdaptiveFixtures` (attended, same AutoHotkey path): passed, 1/0/0
      (`.tools/avalonia/nativeadaptivefixtures-52e7374a13c34f8c8cb5feedb9e8efdd`,
      `data/native-fixture.json`).
  - Recorded gaps (accepted for R7 closure, not suite failures):
    1. `CheckWorkflowUi` missed one fixture evidence snapshot
       (`Access to the path is denied.`, `MissedEvidenceWrites = 1`; outcome
       still Passed).
    2. Settings surfaces were not visually inspected (the Avalonia Preview
       wrapper targets Foundation, not these settings views).
- [x] **R8 — Verify and hand off.** Run the final matrix below. Audit remaining
  display reads and deleted symbols. Link R2-01 through R2-10 to tests and
  distinguish validated guards from scripted examples. Record commit, command,
  suite totals, skips with reasons, artifact locations and outstanding gates in
  a checkpoint handoff. Reconcile actual names with the reference and review
  the diff. Request approval before merge; verify main contains the reviewed
  change before opening Phase 2 work. Retention requires separate approval.
  - **Source & baseline diff audits (`08044a7..HEAD`):**
    - Deleted identifiers: 0 matches across `avalonia/src`, `avalonia/tests`,
      and `avalonia/tools` for `AppSettingsV1`, `GameMatch`,
      `ILegacySettingsImporter`, `LegacyIniImporter`, `LegacyIni`,
      `ImportLegacy`, `LegacySettings`, `DiagnosticPreference`, `ShortcutAction`,
      `ShortcutBinding`, `GameExecutable`, `GameClass`, `GamePath`,
      `ReviewImport`, `UseImport`, `ImportSummary`, and `game.executable`.
    - `GetSnapshotAsync` audit: sole admitted-command capture is
      `ArrangementEngine.cs:130` (`PrepareAsync`); remaining production sites
      are `Displays.cs:199` (interface), `WindowsDisplaySource.cs:41`
      (implementation), `WorkflowFixtureComposition.cs:31` and
      `WindowsPrivateComposition.cs:20` (startup reads), and
      `WorkflowViewModel.cs:398` (independent UI `RefreshAsync`/`IdentifyAsync`,
      never called by `ArrangeAsync`). Neither Windows backend receives an
      `IDisplaySource`; `avalonia/tools` has 0 occurrences.
    - No unintended project/lockfile/dependency changes outside `avalonia/` and
      `specs/`.
  - **Staffed R8 reviews & fixes:**
    - R8 Acceptance-Index Worker (read-only at `5ec3c28`): indexed R2-01–R2-10
      and caught 2 `xUnit2029` test warnings + `contracts.md` symbol-name
      mismatches; fixed and pushed in `2c0c7ef`.
    - R8 Higher-Reasoning Reviewer (read-only against `08044a7..2c0c7ef`):
      **PASS WITH FINDINGS** (0 High, 1 Medium `M1`, 10 Low `L1`–`L10`).
    - Lead closed `M1` (preserve `Draft.Monitors` on Absent save and update
      `_savedPreferences`/unchanged `Draft` from saved merged settings, with
      regression test `SaveAfterExternalDeletePreservesLoadedExplicitMonitorsAndMergedBaseline`)
      and `L8` (`contracts.md:108` typo) in `affa1ee`; closed `L1` via the
      R2-01–R2-10 index below; recorded `L2`–`L7`, `L9`, and `L10` under
      `Risks / Follow-ups` as named Phase 2/3/4/5 gates.
  - **Final checkpoint evidence at `affa1ee` (SDK 10.0.405, `git diff --check 08044a7..HEAD` clean):**
    - Locked solution build: passed, 0 warnings / 0 errors
      (`.tools/avalonia/rev2-740ad56bca55490ba0410177bbbb4adb`).
    - Contracts: passed, 117/0/0 — TRX `Passed=117`
      (`.tools/avalonia/contracts-c9e49faaa57840e7aefaf83768cf55eb/results.trx`).
    - Headless: passed, 46/0/0 — TRX `Passed=46`
      (`.tools/avalonia/headless-7ad146c4054345868e7561f9cd7f82c6/results.trx`).
    - Windows: passed, 50/0/2 — TRX `Passed=50, NotExecuted=2`
      (`.tools/avalonia/windows-9673cf7ddeab4ef0baabb4d85532bf0b/results.trx`;
      opt-in skips only: `WindowsNativeDisplayTests.ReadsAndRecordsTheActiveWindowsDesktop`
      and `NativeFixturePlacementTests.ObservesOwnedFixtureMovementCancellationAndFocus`).
    - Carried R7 interactive/native evidence (from `d96065f`; `affa1ee` does not
      alter the `Draft.Monitors == null` fixture path): simulated
      `CheckWorkflowUi.ps1` Passed
      (`.tools/avalonia/workflow-uia-63e96e0cbcf746efb3f7001df947e5e3`, recorded
      gap `MissedEvidenceWrites = 1`), attended `NativeFixtures` 1/0/0
      (`.tools/avalonia/nativefixtures-e281e7f804f24c12b33ecf9ffd8370d8`),
      attended `NativeAdaptiveFixtures` 1/0/0
      (`.tools/avalonia/nativeadaptivefixtures-52e7374a13c34f8c8cb5feedb9e8efdd`),
      recorded gap: settings surfaces not visually inspected (Preview targets
      Foundation).
  - **R2-01–R2-10 traceability index (closes L1; all cited tests verified Passed in TRX above):**
    - `R2-01` (**Guard**, Phase 5/6 replay): `SettingsTests.PreservesOrderedIntentAndExplicitlyClearedShortcuts`, `RoundTripsEveryPresetWithBothShortcutsCleared`, `ContractTests.SettingsRoundTripAndReportInvalidData` (Contracts); `WorkflowTests.LoggingOnlySaveDoesNotResetUnloadedTrayOrShortcutPreferences`, `PanelSavePreservesMonitorIntentAndUneditedPreferences`, `SaveAfterExternalDeletePreservesLoadedExplicitMonitorsAndMergedBaseline`, `R2_01_SettingsAreIndependentOfExplicitExecutionAndShellActivation` (Headless).
    - `R2-02` (**Guard**, Phase 5 recovery/backup replay): `SettingsTests.ReportsEntryPathWithoutDiscardingOtherData`, `DamagedLastEntryStaysExplicitAndCannotBeAutoSaved`, `ClassifiesVersionBeforeReadingPayload`, `ReportsInvalidFilesWithoutChangingThem`, `InaccessibleFileIsNotAnAbsentConfiguration` (Contracts); `WorkflowTests.ProtectedSettingsLeaveFileAndDraftUntouched` (Headless).
    - `R2-03` (**Guard** default ordering + **Vector** pre-collapsed mirror, Phase 2 native replay): `MonitorSelectionTests.DefaultsUsePrimaryThenLowestEligibleNumberAndBoundsBasedKeys`, `ConfirmedMirrorIsOneSuppliedSurfaceButCoincidenceCannotBeCollapsed`, `ContractTests.SuppliedFactsRequireExactBoundsButNotWorkAreaOrHardware` (Contracts).
    - `R2-04` (**Guard** selection/reorder/blocking on supplied matches, Phase 2 resolver replay): `MonitorSelectionTests.ReorderRewritesOnlyEnabledConnectedPositionsAndReturnPreservesSavedOrder`, `ExplicitIntentNeverFallsBackToDefaultsOrDispatchesPartialEvidence`, `ContractTests.UncertainSurfaceBlocksOnlyRequiredSelections` (Contracts); `WindowsDisplaySourceTests.AvailabilityChangesInvalidatePlacementWithoutDroppingOtherSurfaces` (Windows).
    - `R2-05` (**Guard** end-to-end single capture, Phase 3 native replay): `ArrangementTests.R2_05_TopologyChangeOnlyAffectsTheNextCommand`, `R2_05_FailedCaptureDoesNotDispatchOrReserve`, `MoveOnlyPlacesNewClientWithoutMovingThePreviouslyPlacedClient` (Contracts); `WorkflowTests.R2_05_MonitorPreferencesCannotReplaceAnExplicitCommandRecipe`, `R2_05_PreviewUpdateDuringCaptureDoesNotReplaceActiveIntent`, `ExplicitMonitorChoiceDrivesAdaptivePlacementWithoutRestoringRuntimeIds`, `DisplayReadFailureBlocksDispatchAndRequiresReviewOnRecovery` (Headless).
    - `R2-06` (**Vector** frames + **Guard** `ValidateProjection`/capacities/anchor sides, Phase 4 solver replay): `GeometryVectorTests.R2_06_PresetSlotsValidateInBindingOrder` over `GeometryVectors.SlotVectors` (Contracts).
    - `R2-07` (**Vector** sizing constants + **Guard** inclusive-anchor `Fits` & invalid-input rejection, Phase 4 solver replay): `GeometryVectorTests.R2_07_ScriptedSizesRespectThePhysicalFloor`, `R2_07_VisibilityIsIndependentOfContainment`, `R2_07_InvalidInputsNeverReachProjection`, `ProjectionTests.AnchorVisibilityUsesInclusiveBoundariesNotContainment` (Contracts).
    - `R2-08` (**Guard** policy/engine/backend separation, Phase 3 batch replay): `ProjectionTests.FarEdgesAreTheAnchorAndUnknownMinimaAreNotFixtureEvidence`, `BatchContractTests.R2_08_MonitorIntentCannotFallBackToPrivateOrFixtureEffects`, `MoveOnlyTargetTests.PreservesDimensionsAndRejectsOversizedOrMissingWindows`, `ArrangementTests.MoveOnlyPreservesSizeAndNeverRestoresOrActivates` (Contracts); `FixtureWindowBackendTests.R2_08_FixtureRejectsOtherPoliciesAndUnavailableSurfaces`, `R2_08_EveMoveOnlyRejectsUnsupportedEffectsAndInvalidContextsBeforeNativeAccess` (Windows); `PrivateWindowTests.PendingAssignmentsBlockEnter` (Headless).
    - `R2-09` (**Guard** fixture reservation preservation & `SessionReset.AfterCommit`, Phase 3/5 application replay): `ArrangementTests.R2_09_ReconnectPreservesExistingReservationsUntilAll`, `BatchContractTests.R2_09_OnlyCommittedLayoutChangesResetReservationsAndGlobalWins` (Contracts).
    - `R2-10` (**Vector** scripted correction/observation + **Guard** one-summary formatting & fixture stack/focus, Phase 3/5 replay): `BatchContractTests.R2_10_CorrectionRetainsTheRequestedAnchorAndSeparateEvidence`, `R2_10_FreshObservationCanContradictRestackAndFocus`, `ArrangementTests.GeometryToleranceIsAppliedToAllVisibleEdges` (Contracts); `WorkflowTests.R2_10_PartialFailureProducesOneSummaryAndRetainsIndividualEvidence` (Headless); `FixtureWindowBackendTests.ActivationVerifiesForegroundStackAndPreservesTopmostBand` (Windows).

## Validation Strategy

From repository root on Windows with the workspace-local SDK 10.0.405, use a
fresh artifacts directory for each build. Use the relevant suite at each
boundary, then run the full affected matrix sequentially after final integration.
The wrappers isolate test state. Stop at the first failed command and diagnose;
do not count a missing SDK, failed restore or unavailable runner as a pass.

```powershell
./avalonia/tools/Dotnet.ps1 --version
$artifacts = Join-Path $PWD ('.tools/avalonia/rev2-' + [guid]::NewGuid().ToString('N'))
./avalonia/tools/Dotnet.ps1 build EveWindowArranger.sln --artifacts-path $artifacts -p:RestoreLockedMode=true --disable-build-servers
./avalonia/tools/Test.ps1 -Suite Contracts
./avalonia/tools/Test.ps1 -Suite Headless
./avalonia/tools/Test.ps1 -Suite Windows
git diff --check
```

| Evidence | Required checkpoint result |
| --- | --- |
| Locked solution build | All projects and compiled bindings pass; no unintended dependency changes. |
| Contracts | R2-01–10 codec, structural guards, scripted payloads and engine call counts. Assert expected constants independently of implementation. No self-comparing fixture tests. |
| Headless | R2-01/02/04/05/08/10 through fixture/private consumers: load states, disabled commands, preview isolation, one acquisition, no obsolete controls, mixed outcomes preserved. |
| Windows | R2-03/05/08/10 scripted native observations, captured context, stale/reused identity, source-frame guard and unsupported capability. No unattended EVE operations. |
| Source audit | Search `avalonia/src`, `avalonia/tests` and `avalonia/tools` for old settings/import/filter identifiers and `GetSnapshotAsync`. Explain every remaining acquisition; none downstream of command capture. |

Review wrapper summaries and TRX, not exit codes alone. Require zero failures
and no skipped required cases. Report opt-in native skips separately. For views
changed by removal, follow repository accessibility and visual check guidance
with an isolated fixture, one desktop check at a time. Do not substitute native
or simulated evidence for each other. Record unavailable visual checks explicitly.

## Risks / Follow-ups

- **False confidence from scripts (R2/R4/R5):** Phase 2 replays R2-03/04 on
  actual discovery and requires Jeff's supervised Extend → Duplicate → Extend
  check for acceptance. Phase 4 replays R2-06/07 against the real solver.
- **Dropped guards or session drift (R5/R6):** Phase 3 replays R2-05/08/09/10
  with actual allocation, controlled timing, separate-process fixtures and
  approved live EVE verification. Never infer native safety from a DTO test.
- **Data loss or accidental enablement (R3/R7):** Phase 5 verifies transactional
  backup/repair, Q49 cleanup, disconnected drafts, preferences, rollback and all
  six invocation paths. Phase 6 repeats release gates against the final package.
- **Scope drift (R8):** Record unmet later evidence against the owning phase.
  A failing checkpoint guard cannot be reclassified as a later integration test.
- **Named R8 deferred phase gates (from R8 higher-reasoning review):**
  - **Phase 2 (`L2`, `L3`, `L4`):** Pin `MonitorSelection.Defaults` cardinality
    guards for two primaries and null/duplicate lowest nonprimary numbers (`L2`);
    replace `WindowsMonitorBindingResolver`'s singleton-dropping evidence path
    with saved-bounds matching compatible with `MonitorMatchResult.ValidateFor`
    (`L3`); emit `DisplayDescriptor.Number`/`UnavailableReason` and collapse
    confirmed cross-source clone groups in `WindowsNativeDisplayReader` (`L4`).
  - **Phase 3 (`L6`):** Replay R2-10's 1500→1026 correction, band-drift, and
    denied-focus failure paths through the real `IBatchWindowBackend` instead of
    `ScriptedBatchBackend`, and apply `SessionReset` classifications in the
    production allocator (`R2-09`).
  - **Phase 4 (`L7`):** Replay all `GeometryVectors` against the real pure
    projection solver and assert exact equality with `ExpectedEffectivePx` and
    rounded slot coordinates (not range-only checks).
  - **Phase 5 (`L5`, `L9`, `L10`):** Review whether `SettingsJson` should
    register keys/bounds only for accepted entries (`L5`); pass only
    `SettingsJson.Write`-validated documents to `SessionReset.AfterCommit` or
    classify invalid inputs explicitly (`L9`); add a shell-level test pinning
    that a failed activation leaves a configured chord configured (`L10`); plus
    transactional backup rotation, validated restore, preserving reset, and
    visual inspection of the final settings views.
