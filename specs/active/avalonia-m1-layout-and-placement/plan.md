# Implementation Plan - avalonia-m1-layout-and-placement

## Approach

Build one clean production pipeline from Phase 2's merged monitor discovery straight
through layout projection and concurrent Win32 placement:

`WindowsDisplaySource` → `WindowsMonitorBindingResolver.ResolveSaved` → `MonitorSelection.Select`
→ `LayoutProjection` → `ArrangementEngine` → `WindowsWindowBackend` (and `FixtureWindowBackend` for automated desktop tests).

Retire the legacy Revision 1 and move-only seams so there is only one geometry engine
and one placement path to test and maintain. Keep layout projection pure in `Core`,
session/timing orchestration in `Core`, and guarded Win32 effects in `Windows`.

## Tasks

### 1. Pure layout projection (`Core`)
- [ ] Implement natural-size calculation and 8-preset frame projection from
  `MonitorSelection` / `EffectiveMonitor` → `ResolvedTarget[]`, validated via
  `LayoutResolution.ValidateProjection`. Synthesize an `Unknown` Resizable constraint
  per surface (no probing) and provide presentation-only outlines for blocked previews
  without dispatching them.
- [ ] Verify all 8 presets, counts 1/4/16, adjustable max (`max(F, E - 10)`), 10 px
  minimum spacing, overhang, anchor visibility, and odd/negative coordinates against
  `GeometryVectors.cs` in `Core.Tests`, plus downstream replay against Phase 2's
  `DownstreamDisplayFixtures` in `Windows.Tests`.

### 2. Retire legacy Rev1 & move-only seams
- [ ] Remove `AdaptiveLayoutResolver`, `MoveOnlyLayoutResolver`, `MoveOnlyPlacement`,
  `MoveOnlyTarget`, `EveMoveOnlyBackend`, `WindowsPrivateComposition`, and their
  obsolete tests once the production projection and engine tests cover all behaviors.
- [ ] Point `PrivateWindow` / desktop composition at the single production engine
  seam (keeping existing Clients shell compiling and passing Headless tests).

### 3. Concurrent batch placement engine (`Core` + `Windows`)
- [ ] Update `ArrangementEngine` and `Placement` to accept `MonitorIntent` + single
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
- [ ] Extend `FixtureWindowBackend` with non-activating geometry, position-only
  correction, band-preserving restack, and independent observation.
- [ ] Implement the production `WindowsWindowBackend` for EVE windows with live
  process-creation/window-identity, eligibility, cancellation, and manual-release
  checks before every Win32 effect.

### 4. Automated verification & real-time Windows checkpoint with Jeff
- [ ] Run `Test.ps1 -Suite Contracts`, `Headless`, `Windows`, `NativeFixtures`, and
  `NativeAdaptiveFixtures` (desktop suites serialized).
- [ ] **Real-time Windows verification with Jeff:** Review native fixture results
  together. With Jeff's explicit authorization, run supervised live EVE checks
  covering multi-monitor/preset placement, stable larger frames, manual release,
  cancellation, and the 5-trial 7-client benchmark (target median ≤ 2,179.5 ms).

## Sub-Agent Delegation Notes

- **Phase-Dev Lead owns:** projection math/rounding, `ArrangementEngine` batch state
  machine, Win32 concurrency/stacking/focus backend, and live Windows/EVE verification.
- **Good tasks for Muse Ember 1.1 Max 300K workers:** expanding preset/edge-case test
  matrices in `Core.Tests` and `Windows.Tests` from explicit expected values, and
  mechanical cleanup of the retired Rev1/move-only files and obsolete tests.

## Risks

- **Win32 focus & Z-order drift:** Activating the final client can trigger unexpected
  re-layout or focus denial; always re-observe final frames, stack, and foreground
  after activation and never report denied focus as success.
- **Handle reuse / concurrent user drag:** Recheck process creation identity, window
  eligibility, and manual-release state immediately before every Win32 call.
