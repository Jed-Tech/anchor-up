# Avalonia wave 1 coordination

> Historical evidence only. The [sequential roadmap](AVALONIA-ROADMAP.md)
> supersedes the wave schedule, ownership, open decisions and proposed next steps.

[Roadmap](AVALONIA-ROADMAP.md) · [Phase 1 handoff](completed/avalonia-01-foundation/handoff.md) · [Contract revision 1](completed/avalonia-01-foundation/contracts.md)

## Lane readiness

The independent implementations from A–D are integrated. The locked solution
build succeeded with zero warnings and errors. Contracts passed 43, Headless
passed 17, and Windows passed 35 with the native desktop coverage check
skipped. At that checkpoint the app entry point used the Phase 1 sample composition;
PR #2 (`459143d`) later made `PrivateWindow` the no-argument Windows shell.

Each handoff defines a bounded independent start and the acceptance work
that depends on another lane. Follow the associated SPAR plans for the approved
independent scope and settle the remaining decisions before native acceptance.

| Lane | Independent start after approval | Completion dependency |
| --- | --- | --- |
| [A · Monitors](completed/avalonia-02-monitor-discovery/handoff.md) | Descriptor mapping, revision behavior and matching cases using supplied evidence. | Read-only Windows evidence, identity/mirror policy and actual snapshots for B and D. |
| [B · Placement](active/avalonia-03-placement-parity/handoff.md) | Simulated session policy and isolated native unit tests using known targets. | Runnable separate-process fixture and real A discovery, with independent foreground, geometry and stacking measurement. |
| [C · Layouts](active/avalonia-04-adaptive-layouts/handoff.md) | Pure geometry, ordered positions and typed fit cases from supplied snapshots and constraints. | Preset/overlap policy and real A+B adaptive placement. |
| [D · Workflows and settings](active/avalonia-05-workflows-settings/handoff.md) | Sandbox persistence/import and headless workflows with substitutes. | UI/storage and controller-ownership decisions, composition with A+B+C and live workflow checks. |

Integrate at three checkpoints: A+B for native compatibility placement, A+B+C
for adaptive placement, then A+B+C+D for the full workflow. The coordinator owns
shared contracts/scenarios, project and lock files, composition, shared tools and
integration evidence. If a lane needs a shared change, record the requested
semantics, impacted consumers and checks before changing the baseline. Use a
single coordinator edit for shared changes and rerun affected consumer checks.

The [Phase 2 display-surface integration request](completed/avalonia-02-monitor-discovery/integration-request.md)
records the approved layout-based restoration and mirrored-surface semantics,
the proposed contract changes, affected consumers and acceptance checks. The
coordinator will bundle it with requests from phases 3–5 into one Contract
Revision 2 checkpoint after Jeff finishes those phases. The existing seven
phases remain in place; no additional phase is planned.

## Checkout and validation isolation

- This workspace folder contains the Phase 1 source, pinned local SDK and
  historical run records. Phase 1 shipped in this folder before it had Git
  metadata. The local baseline is on `main`; create linked worktrees from its
  verified first commit. Confirm each native chat's checkout and baseline
  before granting write scope. The roadmap also allows disjoint directories
  in a shared checkout. Use the pinned toolchain and isolated settings and
  outputs in either setup.
- Keep lane fixtures and expected facts in the owned test directories. Shared
  scenario inputs are immutable. Use a distinct run ID, settings/data root,
  results path and build/intermediates per invocation under
  `.tools/avalonia/`. The existing `Test.ps1` produces this isolation and
  shares the workspace package cache. Serialize any restore/build using
  shared output directories. Keep fixture settings and explicit INI inputs
  separate from legacy files and production AppData.
- The runner currently maps Contracts to Core.Tests, Headless to Desktop.Tests
  and Windows to Windows.Tests. Its evidence labels describe the foundation.
  Record actual provenance in lane results. Coordinate any shared change for
  filters, new evidence labels or a fixture runner. Keep live fixture tests off
  the ordinary suite path until a desktop-aware entry point is available.
- The coordinator assigns live desktop slots. Hold
  `Local\EveWindowArranger.DesktopTests` from startup through cleanup for
  fixture movement, focus/stacking, live UIA, overlays, tray/hotkeys, previews
  and any authorized EVE check. Schedule legacy desktop tests in a different
  slot because they bypass this mutex. Treat an unavailable prerequisite as
  blocked or skipped and record the reason. Normal checks use only owned
  fixture processes. Each lane reports paths, revision, commands, outcomes
  and whether evidence is simulated, fixture-based, hardware or actual EVE.

## Phase 1 closeout

The Phase 1 plan tasks are checked and the archived handoff has the exact contract
and evidence record. Its cited summary files show Contracts 8 passed,
Headless 4 passed, and Windows boundary 1 passed with 1 native implementation
skip. The UIA, preview and reservation summaries each report Passed. The
Windows skip is expected for the foundation. Phase 1 has no additional
non-destructive closeout prerequisite for lane planning.

Phase 1 is archived at `specs/completed/avalonia-01-foundation/`, including
the handoff, contracts, plan, research and spec. Inbound links now point to
the completed folder.

## Integration checks

1. Compare the clean local `main`, its configured upstream and the current
   remote ref. The initial lane base is `eb5a7f8` from
   `https://github.com/Jed-Tech/anchor-up.git`. Check for newer changes before
   assembling a candidate or pushing. Preserve any remote changes and follow
   branch protections.
2. For each finished lane, record the commit SHA, ownership diff, test commands,
   results, skips and evidence type. Confirm the commit descends from the lane
   base and stays inside the agreed scope. Review any shared changes separately
   with their affected consumers. Use an isolated integration branch to verify
   the candidate before advancing `main`.
3. Bring in A before the A+B native compatibility checkpoint, then C for
   adaptive placement and D for end-to-end workflows. An independently verified
   lane can contribute code before its native checkpoint if its tests pass,
   the app remains on safe composition, and its integration gaps are recorded.
   At each checkpoint, use the pinned SDK and locked packages. Run the affected
   projects using `./avalonia/tools/Test.ps1 -Suite Contracts`, `-Suite Windows`
   and/or `-Suite Headless`. Run all three ahead of the full workflow candidate.
   Keep live fixture entry points separate from these ordinary suites.
4. Advance clean `main` to the verified integration commit and push normally.
   Verify the remote ref after the push. If protection requires review, use
   the repository's protected branch flow. Keep the candidate branch and its
   evidence available for review.

## Serial Windows validation

Reserve one interactive desktop slot at a time. Check that the reservation,
interactive session and tooling work before exercising a feature. Use isolated
data roots and a bounded wait. Record expected versus independently observed
results, the app commit, Windows version, display configuration, the fixture
run ID and any unmet prerequisites.

| Order | Check | Evidence required |
| --- | --- | --- |
| 0 | Fixture handshake | Run `./avalonia/tools/TestFixtureHandshake.ps1` with the workspace AutoHotkey v2 executable, or pass `-AutoHotkeyPath`. The controller launches the existing synthetic fixture, verifies its window owner and records the visible rectangle and foreground state independently. The run summary confirms cleanup. |
| 1 | Display baseline (A) | Read-only native snapshot, physical bounds and work areas, scale, revision, and available identity evidence. Record each hardware configuration actually observed. |
| 2 | Compatibility placement (A+B) | B's separate-process fixture verifies visible frame, focus transitions, stacking, final focus, and cancel/release behavior against explicit targets. Use fixture identities bound to the run. Exercise destruction and stale topology without acting on unrelated windows. |
| 3 | Adaptive placement (A+B+C) | Resolve against A's real snapshots and B's constraint evidence. Independently measure work-area fit, a permitted overlap case, and blocked movement for unknown constraints or missing displays. |
| 4 | Full workflow (A+B+C+D) | Use the compiled app with a fixture-only engine/backend and isolated settings. Check keyboard/UI Automation, display identification, preview and appearance, explicit arrange/cancel, migration, and tray/hotkey invocation and cleanup. |

For the foundation shell only, the existing `./avalonia/tools/CheckUi.ps1`
and `./avalonia/tools/Preview.ps1` run serially after a Debug solution build.
Their assertions apply to the sample controls. Phase 5 needs workflow-specific
assertions. Use the reservation contention check when its plumbing changes.
Keep actual EVE validation pending explicit consent and an authorized desktop
slot. Release packaging and compiled release validation remain Phase 6 work.

The fixture handshake uses the desktop mutex and isolated output convention.
Run the separate-process compatibility check through
`./avalonia/tools/Test.ps1 -Suite NativeFixtures`. Pass `-AutoHotkeyPath` if
the interpreter lives outside the checkout. When the **Anchor Up fixture
controller** opens, select it normally and choose **Run focus check**. The
controller verifies that it owns the foreground before granting the exact
test-host process permission to activate the fixtures. An unconfirmed or
denied grant reports Blocked. The runner keeps one desktop reservation
through process cleanup and records display geometry, fixture frames,
activation attempts, event order and cancellation in `data/native-fixture.json`.

The run composes native display discovery with two windows created by the
existing synthetic fixture. It selects an explicit observed surface with a
device path and sufficient space. Persisted bindings still require review and
clone or ambiguous bindings stay unresolved. The app continues using the
sample composition. See the
[placement plan](active/avalonia-03-placement-parity/plan.md) for the results
and remaining foreground gate.

### Live adaptive checkpoint

Run `./avalonia/tools/Test.ps1 -Suite NativeAdaptiveFixtures` using the same
fixture and foreground controller. For unattended validation, pass
`-RequireIdleSeconds 60`. This requires the normal input desktop in the
active local console at launch and before foreground placement.

Run `nativeadaptivefixtures-f247ba89a099496d80aad5a3732f09e1` passed with the
read-only Windows display source, the guarded fixture backend and
`AdaptiveLayoutResolver`. Windows 10 build 19045 reported two 1920 × 1080
displays at 100%. The test selected one observed work area for two owned
windows. The fixture-specific 1200 × 850 sizing input came from prior
achievable fixture evidence. It does not establish an EVE sizing minimum.

The observed frames were (0, 0, 1200, 1080) and (720, 0, 1200, 1080) in physical
pixels. Both fit the work area and intersected by 480 pixels horizontally.
Independent observation confirmed that the last fixture had focus and was
above the first. Disallowed overlap, unknown sizing and an unresolved binding
each rejected the batch before assignment. Both windows retained their
measured rectangles and produced no location or foreground events during
those cases. The run verified destruction and cleanup.

The locked build passed with zero warnings or errors. The ordinary Windows
suite passed 47 tests with 2 opt-in checks skipped. Hardware coverage for
this checkpoint is one work area at 100% scale. Keep mixed-scale and EVE
checks at their separate acceptance gates.

### Live fixture workflow checkpoint

Run `./avalonia/tools/CheckWorkflowUi.ps1` after a Debug solution build.
This opens an opt-in WorkflowWindow under the desktop reservation after an
idle-console check. The mode uses fixture display observations, the
conservative monitor resolver, the adaptive resolver and the arrangement
engine with an in-memory fixture backend. The fixture shell declines native
tray, hotkey and identify effects. The runner supplies a fresh data root
for schema-1 settings and UI evidence.

Run `workflow-uia-cc65a7415c6c4d51af081d14fcb0c8f8` passed. UI Automation
read the Display name and PreviewSummary, verified Arrange all was disabled
at startup, explicitly assigned the display, and dispatched one simulated
placement. Save and Load exercised the isolated settings file. Loading
cleared session confirmation and returned the preview to NeedsInformation
without a second arrange request. The locked build had zero warnings or
errors and Headless passed all 20 tests.

The supervised result below covers native placement through the workflow window.
Wider workflow accessibility and production shell, storage, import and game
filter ownership decisions remain open.

### Supervised native fixture workflow

The Debug-only native fixture mode uses the read-only display source and
the same adaptive resolver and arrangement engine as the simulated workflow.
It launches and owns two synthetic processes, registers their verified
identities with the guarded backend, and records independent fixture
measurements. Monitor choice is explicit, fixture sizing is tied to the
observed 100% surface and snapshot revision, and native shell effects are
disabled in this mode.

Run `./avalonia/tools/CheckWorkflowUi.ps1 -NativeFixtures` on an idle,
unlocked local console. Pass `-AutoHotkeyPath` when the interpreter is outside
the checkout. The reserved runner requires the owned workflow to be foreground
before invoking Arrange. It checks live accessibility, independent work-area
fit, overlap, final focus, stacking, settings save and reload, and fixture
cleanup. Settings and evidence live in the isolated run directory.

Run `native-workflow-uia-2224ca29245947609e5a850214219099` opened the native
workflow with two registered fixtures and zero assignments. The two detected
displays were 1920 × 1080 at 100%. The idle guard stopped before UI Automation
after recent console input, and both owned fixtures exited. The retry
`native-workflow-uia-0e3d2c80bc4f42ee85760eae4a7e69c9` was blocked before
startup for the same reason.

The later supervised check on `5e91dcf` passed with two owned synthetic
fixtures. The preview moved from NeedsInformation to Ready after explicit
assignment, with two overlap findings and zero window assignments. The
observer recorded 1,143 samples before Arrange. Both visible frames stayed at
(147, 160, 1102, 832) through assignment and preview. After the explicit
Arrange action, the engine reported two native completions and independent
measurements matched the expected rectangles.

| Fixture | Expected and observed X, Y, width, height in physical pixels | Final foreground |
| --- | --- | --- |
| Earlier fixture | (0, 0, 1200, 1080) | No |
| Later fixture | (720, 0, 1200, 1080) | Yes |

Both frames fit the 1920 × 1080 work area and overlapped by 480 physical
pixels horizontally. The app closed and both fixtures were confirmed exited.
The supervised run exercised assignment, preview, Arrange, final focus and
cleanup. The earlier simulated workflow check supplies save and reload
evidence. The automated native workflow, native save and reload, broader
accessibility, and native shell checks remain open. Mixed-DPI mapping passed
fixture tests. Mixed-DPI hardware coverage remains open.

The combined locked build succeeded with zero warnings and errors. The serial
ordinary suites passed 51 Contracts, 20 Headless and 47 Windows tests, with
two Windows desktop checks skipped. The previously intermittent cancellation
assertion passed all 20 isolated repeats. The combined locked x64 package
also built locally with 40 files. The package executable awaits its final
desktop smoke check.
