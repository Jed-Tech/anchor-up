# Milestone 1 — Layout & Placement execution record

## Approach

The [M1 specification](avalonia-m1-layout-and-placement_spec.md) defines the
placement rules. Each admitted command uses one display snapshot through the
following pipeline.

`WindowsDisplaySource` → `WindowsMonitorBindingResolver.ResolveSaved` → `MonitorSelection.Select`
→ `LayoutProjection` → `ArrangementEngine` → `WindowsWindowBackend` (and `FixtureWindowBackend` for automated desktop tests).

`ClientsComposition` connects the private shell to the production engine.
`Core` owns pure projection, session reservations and timing. `Windows` owns
guarded native operations. The production engine rejects explicit layout
requests used by the simulated Foundation sample.

## Tasks

### 1. Pure layout projection (`Core`)
- [x] Implement natural-size calculation and 8-preset frame projection from
  `MonitorSelection` / `EffectiveMonitor` → `ResolvedTarget[]`, validated via
  `LayoutResolution.ValidateProjection`. Synthesize an `Unknown` Resizable constraint
  per surface (no probing) and provide presentation-only outlines for blocked previews
  without dispatching them.
- [x] Verify all 8 presets, counts 1/4/16, adjustable max (`max(F, E - 10)`), 10 px
  minimum spacing, overhang, anchor visibility, and odd/negative coordinates against
  `GeometryVectors.cs` in `Core.Tests`, plus downstream replay against Phase 2's
  `DownstreamDisplayFixtures` in `Windows.Tests`.

### 2. Retire legacy Rev1 & move-only seams
- [x] Remove `AdaptiveLayoutResolver`, `MoveOnlyLayoutResolver`, `MoveOnlyPlacement`,
  `MoveOnlyTarget`, `EveMoveOnlyBackend`, `WindowsPrivateComposition`, and their
  obsolete tests once the production projection and engine tests cover all behaviors.
- [x] Point `PrivateWindow` / desktop composition at the single production engine
  seam (keeping existing Clients shell compiling and passing Headless tests).

### 3. Concurrent batch placement engine (`Core` + `Windows`)
- [x] Update `ArrangementEngine` and `Placement` to accept `MonitorIntent` + single
  command snapshot and run in batch phases:
  1. Acquire one snapshot, resolve effective monitors, project & validate targets.
  2. Reserve oldest-first assignments (honoring `ArrangeAll` vs `ArrangeNew`, `4.8g`
     saved-edit reset scopes, and `Q46` disconnect/return history).
  3. Restore eligible minimized/maximized windows and apply the 640 × 480 physical
     floor before outer-frame conversion.
  4. Dispatch ready move/resize operations concurrently without activating or
     changing Z-order; observe within per-job budgets (6 s active, 4 attempts,
     2 px edge tolerance, 100 ms stability).
  5. Preserve stable larger frames via position-only correction at the assigned
     anchor; fail cleanly on invisible anchors, undershoot, or manual release.
  6. Order later-above-earlier within each topmost band, activate only the last
     assigned client, and re-observe final geometry, stack, and foreground before
     reporting per-client `Intended` / `Adjusted` / `Observed` results.
- [x] Extend `FixtureWindowBackend` with non-activating geometry, position-only
  correction, band-preserving restack, and independent observation.
- [x] Implement the production `WindowsWindowBackend` for EVE windows with live
  process-creation/window-identity, eligibility, cancellation, and manual-release
  checks before every Win32 effect.

### 4. Automated verification & real-time Windows checkpoint with Jeff
- [x] Run the unattended suites through `Test.ps1` with SDK 10.0.405. Contracts passed
  200, Headless passed 47, and Windows passed 139. No failures. Windows skipped two
  opt-in tests for active desktop evidence and native fixture placement.
- [x] Ran `NativeFixtures` and `NativeAdaptiveFixtures` serially with foreground grants.
  Each passed one test with zero failures, skips or cleanup errors. Both runs observed
  1200 × 1040 frames at (0, 0) and (720, 0), 480 px of overlap and the second fixture
  above the first and in the foreground. Cancellation stopped the second dispatch.
  The release check injected a manual adjustment event. Actual user interaction
  was subsequently tested live. Both suites passed after relative stacking
  was introduced. The adaptive retry passed after handling a transient Windows
  sharing violation while the fixture was publishing its window handle.
- [x] Jeff supervised native fixture checks and authorized the live EVE runs.
  The following results cover the production engine on Windows.
  - [x] Seven live clients across two displays passed default halves and Corners.
    With 850 × 600 requested, all seven settled at 1026 × 732 and retained their
    assigned anchors. Cancellation at reservation left all seven frames unchanged.
  - [x] Verified manual release. Three drags released the selected client with
    zero move attempts. Input to another process [revokes foreground permission](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-allowsetforegroundwindow).
    Windows denied final activation and the engine reported failure. With an
    explicit second foreground grant after the drag, client 1 remained released,
    the other six stacked correctly and client 7 received focus. The second grant
    was a supervised test control only.
  - [x] Replaced independent asynchronous raises after observing clients 5 and 6
    reversed and a subsequent raise timeout. Within each band, place the lower
    window directly behind its higher neighbour and observe the pair before
    continuing. Verified on the live drag control and all five timed trials.
  - [x] Seven-client Arrange All benchmark passed. A temporary runner used the
    production engine with default halves on two 1920 × 1040 work areas. Each
    trial began with seven verified 1150 × 900 frames at local (350, 50).
    Setup and the operator grant preceded command receipt. Visible time was
    sampled from visible frames about every 15 ms. Verified time included final
    geometry, stacking and foreground. All five trials completed 7/7 in order
    1 through 7 bottom to top with client 7 foreground. The verified median was
    274.6 ms against a 2,179.5 ms limit. The visible median was 55.5 ms.

    | Trial | Visible (ms) | Verified (ms) |
    | --- | ---: | ---: |
    | 1 | 62.5 | 423.3 |
    | 2 | 44.1 | 273.7 |
    | 3 | 72.4 | 274.6 |
    | 4 | 55.5 | 304.1 |
    | 5 | 30.8 | 274.2 |

## Risks and follow-ups

- M2 must verify all six UI, tray and hotkey invocation paths. Surface foreground
  denial separately from geometry failures. A successful placement request alone
  cannot establish final focus or order.
- Recheck both window identities, eligibility, topmost bands, release state and
  cancellation before relative placement. Keep geometry dispatch concurrent.
- Repeating the benchmark requires explicit live authorization and comparable
  starting frames. The runner and operator prompts were local test tools.
  The measurements exclude setup, operator confirmation and UI invocation time.
