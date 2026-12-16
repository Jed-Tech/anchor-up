# avalonia-m2-workflows-and-settings - Intent and Specifications

## Summary

Milestone 2 of the [Avalonia roadmap](../../AVALONIA-ROADMAP.md). Builds on Milestone 1's
layout projection and placement engine to deliver the complete Windows application
experience: Windows overview & monitor editor, schema-2 settings persistence &
recovery, Clients workflow wiring, tray/hotkeys/startup shell integration, and
privacy-filtered local diagnostics.

## Problem

One or two monitors should work out of the box with zero setup. Players with more
complex setups need to see where clients will go, experiment safely in a draft, and
trust that only explicit commands move windows—while saved settings survive temporary
disconnects, failed writes, and restarts without silently changing behavior.

## Scope

- Extend the warm-industrial `PrivateWindow` shell (Clients / Windows / Settings).
- **Windows tab:** Physical monitor diagram, immediate Arrangement order dropdown,
  collapsed `Unavailable monitors (N)` review/forget section (including 180-day
  cleanup), 3-second non-interactive `Identify monitors` overlays, and a dedicated
  single-monitor draft editor with illustrated presets, Window Size sliders/inputs,
  `# of clients` stepper, and live preview.
- **Clients tab:** Wire real Arrange All / Arrange New / Cancel commands, show
  actionable status (`No monitors enabled` vs. missing/busy/released/partial failure),
  and report per-client results without moving windows incidentally.
- **Settings tab & persistence:** Schema-2 JSON storage at
  `%LOCALAPPDATA%\AnchorUp-EVE\settings.json` with backup rotation, corruption/entry
  repair, unsupported-version handling, independent monitor vs. app resets, tray
  left-click preference, customizable global hotkeys with live recorder, Start with
  Windows (quiet to tray), and detailed logging toggle + logs folder link.
- **Windows shell:** Single-instance foreground restore, hide-to-tray on close, dirty
  draft Exit prompt, problem-only hidden notifications, and bounded privacy-filtered
  local logs behind small platform interfaces.

## Out of Scope

- Automatic placement, layout capture, freeform drawing, character assignments, named
  profiles, sharing/import/export, user-editable game filters, legacy AHK settings
  import/migration or coexistence, percentage inputs, macOS adapters (Milestone 4),
  and release packaging (Milestone 3).

## Constraints

- Never touch live EVE clients without Jeff's explicit permission.
- Use isolated settings, registrations, and log directories for all automated tests.
- Provide stable automation IDs, accessible names, keyboard equivalents, and readable
  non-visual descriptions; verify scaling and high contrast visually.
- Do not duplicate layout math or placement logic in the UI; consume Milestone 1's
  projection and engine directly.

## Success Criteria

- First-run adaptive defaults work for 1, 2, and 4 monitors (including mirrors and
  non-first primary) until the first committed monitor customization; save/reload
  preserves mixed presets, disabled entries, unavailable monitors, and disable-all.
- All 8 presets preview accurately without running clients (up to 32 split outlines);
  preset switching resets adjustable axes, Cancel restores entry state, failed Save
  keeps edits, and disconnect while editing enforces `5.1p`.
- Launch, detection, navigation, Identify, shortcut recording, settings edits, resets,
  disconnect, and reconnect issue zero arrangement commands.
- Fault tests confirm backup rotation, corruption restore, isolated invalid-entry
  repair (`Q56`), unsupported-version rejection (`Q57`), failed-write rollback, and
  independent resets.
- Second launch, quiet startup, hide/restore, dirty exit, overlay cleanup, hidden
  problem notifications, and log privacy (no character/account data) pass on Windows.
- All six invocation paths (button, tray, global hotkey × Arrange All / Arrange New)
  are independently verified for frames, stacking, final focus, and app visibility.

## Settled Product Decisions

### Windows tab, editor & overlays (5.1)
- **5.1a–b Overview diagram:** Warm-industrial Clients / Windows / Settings shell.
  Diagram shows physical monitor locations, monitor number, name, simplified preset
  lines, and an Arrangement order dropdown (`Disabled`, `1st`, `2nd`, ...). Physical
  location never implies fill priority (priority is set only by the dropdown). Monitor
  numbers are Anchor Up diagram numbers—not Windows Display Settings ordinals or saved
  identity. Disabling preserves preset/size/count and still allows editing. Changing
  order shifts ranks to stay unique/consecutive without opening the editor. Activating
  the monitor graphic opens its editor. Neither moves clients.
- **5.1c Single-monitor draft editor:** Replaces the overview inside Windows, showing
  monitor number, name, resolution, enlarged preview, preset, and applicable controls
  while keeping left navigation visible with Clients and Settings disabled until Save
  or Cancel returns to the overview. Failed Save keeps the draft open.
- **5.1d–e Window sizing:** Keep Clients compact; size default Windows overview for
  two side-by-side monitors (showing only actual monitors, preserving aspect ratios),
  growing up to fixed logical limits bounded by work area with per-axis scrollbars.
  Preserve manual user resizing/maximization. Exact logical dimensions are chosen in
  Task 1 visual review (`5.1q`).
- **5.1f–n Editor controls & preview:** Single preset dropdown with miniature
  illustrations (default `Halves (Left/Right)`). Paired physical-pixel slider + numeric
  input for each adjustable axis. One `Reset size` button restores natural dimensions;
  switching to a different preset applies its natural dimensions automatically while
  preserving hidden axes, count, and priority. Minus/count/plus stepper (1–16, default
  4) for tiled presets only (`# of clients` or `# of clients per column` with `2N`
  total). Unnumbered outlines for every intended position + concise accessible fill-order
  description below preview.
- **5.1o Identify monitors:** Single button on Windows overview shows large 3-second
  overlays with each connected surface's diagram number (mirrors share a number;
  disabled included), auto-dismissing without taking focus or mouse input.
- **5.1p Disconnect while editing (Q47):** Keep editor, draft, and last preview open
  with `Monitor disconnected. Reconnect to save your changes.` Disable Save and
  `Save and exit` until exact original bounds/coordinate space uniquely return
  (reused ordinal alone does not unlock). Cancel and `Discard and exit` stay active;
  reconnection never auto-saves.

### Storage, recovery & standalone product (5.2–5.4)
- **5.2a–b Schema-2 storage & recovery:** `%LOCALAPPDATA%\AnchorUp-EVE\settings.json`,
  schema 2 only (no schema-1 migration). Check version before entry parsing: for any
  unsupported version (`Q57`), explain the incompatibility and offer a confirmed reset
  after preserving the original (leaving the file untouched on Cancel). Omitted
  `monitors` means adaptive defaults; an explicit empty `[]` or all-disabled list is
  explicit configuration and never falls back to defaults. Never persist calculated
  frames, occupancy, session assignments, measured minima, runtime IDs/ranks/work
  areas, default/customized flags, or per-preset sizing history (`4.6d`). Duplicate
  saved keys/bounds are a collection conflict (never silently pick a winner or treat
  as Missing). First save writes identical `settings.json` and `settings.json.bak`;
  subsequent saves keep outgoing valid file as sole backup. Document-wide corruption
  auto-restores valid backup and informs user (or offers confirmed reset after
  preserving damaged file). Isolated invalid monitor entries (`Q56`): preserve original
  (if preservation fails, do not overwrite), remove only invalid entries without
  restoring the whole backup, keep valid entries (never removing a valid disconnected
  entry) and preferences (including explicit empty list), and inform user once. Never
  treat read errors, invalid entries, or unsupported schema as corruption or Missing.
- **5.2c Independent resets:** Confirmed `Reset monitor layouts` (clears all saved
  monitors and restores adaptive defaults) and `Reset application settings` (restores
  hotkeys/tray/startup/logging). Neither moves clients.
- **5.3–5.4a Standalone product & single instance:** No legacy AHK import, detection,
  or coexistence. Second launch restores/focuses the existing window preserving current
  screen and any unsaved draft without starting a second instance or arranging.

### Tray, hotkeys, startup & transactions (5.5–5.6)
- **5.5a Tray icon:** Configurable single left-click action: Arrange all (default),
  Arrange new, or Show Anchor Up. Right-click always opens full tray menu. The tray
  preference does not change the Clients primary action or Enter behavior.
- **5.5b–d Global shortcuts:** Defaults `Ctrl+Alt+A` (Arrange all) and `Ctrl+Alt+N`
  (Arrange new), customizable or clearable independently (cleared stays disabled across
  launches). Register independently; startup conflicts mark only that shortcut
  unavailable at runtime while preserving the saved chord and leaving the other
  shortcut/app unaffected. Live `Press shortcut...` recorder validates immediately with
  inline conflict feedback (Escape cancels; clear button beside each field; never
  triggers arrangement). Both shortcuts must be distinct chords (compared normalized
  for modifier order and key case). Valid keys: `F1–F24` alone, or any supported key
  with Ctrl/Alt/Shift (ordinary typing keys require Ctrl or Alt).
- **5.5e–f Startup & platform boundary:** Opt-in `Start Anchor Up with Windows` (off
  by default) launches quietly to tray at sign-in; manual launch shows normally.
  Keep Windows shell adapters behind small platform interfaces (no speculative macOS
  placeholders).
- **5.6a–f Immediate edits & draft lifecycle:** Overview order changes save
  immediately and count as explicit monitor customization. Disabling the last monitor
  is allowed without confirmation and persists (`No monitors enabled. Configure
  monitors in Windows.`, disabling All/New everywhere). Settings save immediately:
  if an edit fails (write or registration), roll back to the previous saved value and
  working behavior and show the error (distinct from startup conflicts in `5.5b`).
  Built-in EVE detection only (no custom filters). Tray/hotkey commands while a draft
  is open use committed settings (or adaptive defaults) and never touch the draft.
  Window close hides to tray; tray Exit prompts (`Save and exit` / `Discard and exit`
  / `Cancel`) only when the draft is dirty, exiting only after successful save or
  discard (Cancel or failed Save keeps the app running with the draft intact).

### Adaptive defaults, disconnects & diagnostics (5.7–5.8)
- **5.7a–b Adaptive defaults:** Clean first run enables primary + lowest-numbered
  eligible secondary (Halves Left/Right, natural sizes; mirrors counted once; sole
  secondary needs no number; multiple primaries or tied/missing competing secondary
  numbers yield `NeedsInformation` rather than guessing) and adapts to display changes
  until the first committed monitor customization. Launch, Arrange All/New, canceled
  edits, and unrelated preferences never persist a monitor configuration. Never use
  defaults to replace missing assignments, unreadable settings, or explicitly disabled
  monitors.
- **5.7c–f Missing & unavailable monitors:** Skip Missing on command snapshots without
  rewriting saved order; show only connected monitors in diagram and a collapsed
  `Unavailable monitors (N)` section underneath for review/forget. Show contiguous
  visible ranks (`1st`, `2nd`, ...) and reorder only connected slots so missing entries
  keep their saved positions (A, B, C with B missing → reorder A/C saves C, B, A).
- **5.7g–i Disconnect history, new surfaces & 180-day cleanup:** Disconnect/reconnect
  never resets session history. After customization, new unmatched monitors appear
  as Disabled without auto-creating a saved record. Track `missingSinceUtc` (UTC): set
  once on first valid Missing, clear on exact return (including disabled records),
  persist only on transitions, and never infer from read failure/ambiguity. Cleanup
  runs only on demand (never during arrangement): in `Unavailable monitors (N)`, offer
  `Forget old monitors (N)` when entries have been Missing ≥ 180 days, listing affected
  entries and dates for confirmation (recheck before deleting; refresh instead if
  eligibility changed). Keep individual `Forget` available regardless of age;
  forgetting the last record keeps an explicit-empty config (no adaptive fallback).
- **5.8a–b Notifications & logging:** One concise summary per command for actionable
  failures/blocks/errors only (on Clients when visible, Windows notification when
  hidden; never notify on success, stable larger frames, overlap, or recovered retries;
  must never open Anchor Up or steal focus). Always log errors/failures locally;
  Settings offers `Enable detailed logging` (off by default; logs monitor geometry,
  calculated positions, observed dimensions, and outcomes) and `Open logs folder`.
  Rotate logs automatically, strip character names/account info at all levels, and
  never upload telemetry or logs.
