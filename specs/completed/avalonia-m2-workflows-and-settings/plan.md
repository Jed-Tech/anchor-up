# Implementation Plan - avalonia-m2-workflows-and-settings

Completed 2026-12-18. The [specification](avalonia-m2-workflows-and-settings_spec.md)
and [design bundle](ember-designer/selected-design/README.md) record the final behavior.

## Approach

Wire Milestone 1's projection and placement engine into the existing `PrivateWindow`
shell. Keep committed settings, monitor draft state, and the live display snapshot
strictly separate. Route all six invocation paths (button, tray, hotkey × All/New)
through one workflow coordinator, with injected Windows platform adapters so Headless
tests can deterministically exercise every fault and rollback path.

## Tasks

### 1. Visual review & layout baseline (with Jeff)
- [x] Design and render Windows overview, monitor editor, and Settings views alongside
  the merged Clients view. Review with Jeff across 1, 2, and 4 monitors, mixed
  portrait/landscape, 32-outline density, and small work areas; record the chosen
  logical baseline dimensions and automatic sizing limits in §5.1q of the specification.
  All four views selected (see `ember-designer/selected-design/`); automatic
  sizing limits + small-work-area behaviour approved by Jeff 2026-12-18 as
  §5.1q (`sizing-limits.html`, README decision 19) — task closed.

### 2. Schema-2 storage, recovery & resets (`Core`)
- [x] Extend `JsonSettingsStore` for production at `%LOCALAPPDATA%\AnchorUp-EVE\settings.json`
  with backup rotation, atomic replacement, read-error protection, isolated invalid-entry
  repair (`Q56`), unsupported-version rejection (`Q57`), and independent monitor vs.
  application resets.
- [x] Add `Core.Tests` coverage for round trips, corruption, partial repair, version
  rejection, preservation failure, and absent vs. explicit empty monitor lists.
  Verified 2026-12-18 with Contracts (211 passed) and Headless (47 passed),
  both with zero failures or skips. Original files preserved during repair or
  confirmed reset go under `preserved/`, separate from the rotating backup.

### 3. Windows overview, unavailable review & Identify overlays (`Desktop` + `Windows`)
- [x] Build the physical monitor diagram, immediate Arrangement order transactions
  (preserving missing-monitor slots), collapsed `Unavailable monitors (N)` review/forget
  UI, and 180-day `Forget old monitors (N)` confirmation with controlled-clock tests.
- [x] Implement 3-second non-focusing, click-through `Identify monitors` overlays on
  Windows (shared numbers for mirrors, disabled monitors included).
  Verified 2026-12-18 with Headless (59 passed, 0 failed, 0 skipped) and Windows
  (141 passed, 0 failed, 2 opt-in tests skipped). Native checks used off-screen
  synthetic bounds for overlay styles and disposal. Task 6 records the VM
  recheck of visible overlays, focus and click-through.

### 4. Single-monitor draft editor & preview (`Desktop`)
- [x] Connect `EditMonitorRequested` to the full-window editor (rail hidden per §5.1c),
  illustrated preset dropdown, synchronized physical-pixel sliders/numeric fields,
  `Reset size`, tiled count stepper, unnumbered outline preview + fill-order text,
  and disconnect handling (`5.1p` / `Q47`). Verify disconnect preserves the draft,
  freezes the preview, and locks editing and both save actions while Cancel and
  Discard remain available. Verify a reused ordinal leaves controls locked and
  a unique exact return restores editing without auto-saving.
- [x] Publish placement changes to the engine only after durable commit so `4.8g`
  reset scopes trigger accurately.
  Verified 2026-12-18 with Contracts (211 passed, 0 failed, 0 skipped) and
  Headless (75 passed, 0 failed, 0 skipped). Reviewed rendered landscape,
  portrait, disconnected and compact views. The dirty-exit prompt uses the
  tested `CanSaveEditor`, `SaveEditorAsync` and `CancelEditor` paths.

### 5. Clients workflow, Windows shell, hotkeys & diagnostics (`Desktop` + `Windows`)
- [x] Wire Settings and About into the rail. Surface recovery notices at startup,
  use the pending load result for confirmed recovery resets, and prompt separately
  for monitor and application resets. Apply changes only after successful commit.
- [x] Wire Clients Arrange All/New/Cancel to Milestone 1's engine with clear status
  for no-enabled vs. missing, busy, manual release, partial failure, and per-client
  observations.
- [x] Implement Windows adapters behind small platform interfaces: single-instance
  activation, tray icon & menu, opt-in Start with Windows (quiet to tray), global
  hotkey registration + Settings live recorder with rollback on failure, dirty-draft
  Exit prompt, problem-only hidden notifications, and rotating privacy-filtered logs.

  Verified 2026-12-18 with Headless (88 passed, 0 failed, 0 skipped).
  Reviewed rendered Settings and reset/exit dialogs. Tests used isolated
  storage, a private named pipe and simulated shell registrations, tray,
  notifications and clients. Task 6 covers real Windows activation, startup,
  tray, hotkey conflicts, notifications, focus and placement on fixtures.

### 6. Automated verification & real-time Windows checkpoint with Jeff
- [x] Run `Test.ps1 -Suite Contracts`, `Headless`, and `Windows` (serialized). Check
  compiled accessibility, mixed DPI scaling, and high contrast.
  Verified 2026-12-18 in sequence. Contracts passed 211, Headless passed 89,
  Windows passed 141. Zero failures. The two opt-in Windows checks for active
  display capture and native fixture placement were skipped. Checked names
  and IDs through Avalonia automation peers for 29 controls. Reviewed rendered
  light and dark high-contrast palettes and fixed unreadable labels and fields.
  Simulated 100% → 150% → 200% → 100% scaling preserved draft and physical
  outlines. These simulated checks do not establish native UI Automation,
  physical mixed-DPI transitions or Windows contrast theme coverage.
  Follow-up to the VM review of `cde6ce6` on 2026-12-18, applied on top of
  `d49634e`. Reviewed rendered dropdowns, focus rings, recorder feedback,
  reset dialogs and editor spacing. Hid the empty Unavailable section and
  distinguished all-off from disconnected monitors. Checked native Identify
  colors and window styles on synthetic off-screen displays. Headless passed
  90 with no skips, Windows passed 141 with the same two opt-in skips, and
  neither suite had failures. The VM recheck on `f19c331` passed all nine
  items and the smoke check. The additional slider hover fix passed Headless.
  Jeff's sizing amendment to §5.1q replaces manual axis locks with one
  session preference and four view sizing rules. Headless passed 93 with
  no failures or skips, including tab changes after resizing, width-only
  edits and temporary work-area limits.
- [x] **Real-time Windows verification with Jeff:** Walk through first-run defaults,
  monitor editing & Identify overlays, disconnect/unavailable handling, settings
  recovery/resets, tray/hotkeys/startup/single-instance, and all 6 invocation paths
  on fixtures (and on live EVE only with Jeff's explicit authorization).
  Jeff reported completing his testing on 2026-12-18. The live saved-layout
  restart check was completed in the [M3 deployed application walkthrough](../../completed/avalonia-m3-windows-release/plan.md).
  Keep automated save/reload coverage in M2. No live EVE results are claimed here.
- [x] Update Clients tooltips and accessibility help after Jeff's walkthrough.
  Explain each action, show saved shortcuts and conflicts, and give the reason
  when arrangement is disabled. Headless passed 93 with 0 failures and 0 skips.

## Sub-Agent Delegation Notes

- **Phase-Dev Lead owns:** storage/recovery/rollback edge cases, draft-isolation &
  disconnect state machine, Windows shell/hotkey/overlay interop, and live Windows
  verification with Jeff.
- **Good tasks for Muse Ember 1.1 Max 300K workers:** Headless UI interaction/keyboard
  test matrices, fault-injection storage tests once the store contract is written,
  and XAML layout scaffolding once the visual pattern is approved in Task 1.

## Validation scope and release follow-ups

The final tooltip edits passed Headless. Contracts and Windows counts above
are from their respective milestone runs. Jeff's walkthrough is recorded as
reported, without inferring per-device results or live client placement.
The [M3 plan](../../completed/avalonia-m3-windows-release/plan.md) covers packaged
restart persistence, the deployed Release memory and idle CPU baseline with
and without an editor draft, and separately authorized live EVE verification.
Close continues to hide the running window and preserve the current view.

## Risks

- **Non-atomic file + OS registration:** Hotkey and startup edits touch both disk and
  Windows APIs; inject faults on both sides, roll back on failure, and surface any
  recovery error clearly.
- **Stale draft commit:** Revalidate exact monitor binding right before Save and
  `Save and exit` so a draft can never commit onto a reused monitor ordinal.
