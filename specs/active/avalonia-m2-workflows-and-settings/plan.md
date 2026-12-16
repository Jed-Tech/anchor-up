# Implementation Plan - avalonia-m2-workflows-and-settings

## Approach

Wire Milestone 1's projection and placement engine into the existing `PrivateWindow`
shell. Keep committed settings, monitor draft state, and the live display snapshot
strictly separate. Route all six invocation paths (button, tray, hotkey × All/New)
through one workflow coordinator, with injected Windows platform adapters so Headless
tests can deterministically exercise every fault and rollback path.

## Tasks

### 1. Visual review & layout baseline (with Jeff)
- [ ] Design and render Windows overview, monitor editor, and Settings views alongside
  the merged Clients view. Review with Jeff across 1, 2, and 4 monitors, mixed
  portrait/landscape, 32-outline density, and small work areas; record the chosen
  logical baseline dimensions and automatic sizing limits in `spec.md` (`5.1q`).

### 2. Schema-2 storage, recovery & resets (`Core`)
- [ ] Implement production `SettingsStore` at `%LOCALAPPDATA%\AnchorUp-EVE\settings.json`
  with backup rotation, atomic replacement, read-error protection, isolated invalid-entry
  repair (`Q56`), unsupported-version rejection (`Q57`), and independent monitor vs.
  application resets.
- [ ] Add `Core.Tests` coverage for round trips, corruption, partial repair, version
  rejection, preservation failure, and absent vs. explicit empty monitor lists.

### 3. Windows overview, unavailable review & Identify overlays (`Desktop` + `Windows`)
- [ ] Build the physical monitor diagram, immediate Arrangement order transactions
  (preserving missing-monitor slots), collapsed `Unavailable monitors (N)` review/forget
  UI, and 180-day `Forget old monitors (N)` confirmation with controlled-clock tests.
- [ ] Implement 3-second non-focusing, click-through `Identify monitors` overlays on
  Windows (shared numbers for mirrors, disabled monitors included).

### 4. Single-monitor draft editor & preview (`Desktop`)
- [ ] Build the monitor editor view (Clients/Settings nav disabled while open),
  illustrated preset dropdown, synchronized physical-pixel sliders/numeric fields,
  `Reset size`, tiled count stepper, unnumbered outline preview + fill-order text,
  and disconnect handling (`5.1p` / `Q47`: block Save on disconnect, ignore reused
  ordinal, re-enable only on exact return).
- [ ] Publish placement changes to the engine only after durable commit so `4.8g`
  reset scopes trigger accurately.

### 5. Clients workflow, Windows shell, hotkeys & diagnostics (`Desktop` + `Windows`)
- [ ] Wire Clients Arrange All/New/Cancel to Milestone 1's engine with clear status
  for no-enabled vs. missing, busy, manual release, partial failure, and per-client
  observations.
- [ ] Implement Windows adapters behind small platform interfaces: single-instance
  activation, tray icon & menu, opt-in Start with Windows (quiet to tray), global
  hotkey registration + Settings live recorder with rollback on failure, dirty-draft
  Exit prompt, problem-only hidden notifications, and rotating privacy-filtered logs.

### 6. Automated verification & real-time Windows checkpoint with Jeff
- [ ] Run `Test.ps1 -Suite Contracts`, `Headless`, and `Windows` (serialized). Check
  compiled accessibility, mixed DPI scaling, and high contrast.
- [ ] **Real-time Windows verification with Jeff:** Walk through first-run defaults,
  monitor editing & Identify overlays, disconnect/unavailable handling, settings
  recovery/resets, tray/hotkeys/startup/single-instance, and all 6 invocation paths
  on fixtures (and on live EVE only with Jeff's explicit authorization).

## Sub-Agent Delegation Notes

- **Phase-Dev Lead owns:** storage/recovery/rollback edge cases, draft-isolation &
  disconnect state machine, Windows shell/hotkey/overlay interop, and live Windows
  verification with Jeff.
- **Good tasks for Muse Ember 1.1 Max 300K workers:** Headless UI interaction/keyboard
  test matrices, fault-injection storage tests once the store contract is written,
  and XAML layout scaffolding once the visual pattern is approved in Task 1.

## Risks

- **Non-atomic file + OS registration:** Hotkey and startup edits touch both disk and
  Windows APIs; inject faults on both sides, roll back on failure, and surface any
  recovery error clearly.
- **Stale draft commit:** Revalidate exact monitor binding right before Save and
  `Save and exit` so a draft can never commit onto a reused monitor ordinal.
