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
  Windows (quiet to tray), and logging toggle + settings folder button.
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
  lines, and an Arrangement order dropdown (`Off`, `1st`, `2nd`, ...). Physical
  location never implies fill priority (priority is set only by the dropdown). Monitor
  numbers are Anchor Up diagram numbers—not Windows Display Settings ordinals or saved
  identity. Disabling preserves preset/size/count and still allows editing. Changing
  order shifts ranks to stay unique/consecutive without opening the editor. Labels
  may cross preset lines and extend beyond the visible monitor frame into a
  reserved minimum layout area. Each monitor has two boundaries: the visible
  frame, which preserves the monitor's aspect ratio, and the minimum layout
  area, which reserves enough space for the frame, number chip, labels and
  controls measured across resting, hover and keyboard-focus states (even
  when labels are hidden). Adjacent monitors and their labels/controls must
  never overlap, and hover/focus must never shift the layout — frame size
  and position stay stable as labels appear.
  Activating the monitor graphic opens its editor. Neither moves clients.
- **5.1c Single-monitor draft editor:** Replaces the overview inside Windows as a
  full-window editor showing monitor number, name, resolution, preset dropdown,
  enlarged preview, and applicable controls; the left navigation is replaced
  entirely while editing (no sidebar or breadcrumb; Clients and Settings absent)
  until Save or Cancel in the bottom footer returns to the overview. Failed Save
  keeps the draft open.
- **5.1d–e Window sizing:** Keep Clients compact; size default Windows overview for
  two side-by-side monitors (showing only actual monitors, preserving aspect ratios),
  growing up to fixed logical limits bounded by work area with per-axis scrollbars.
  Preserve manual user resizing/maximization. All M2 windows share one default
  width, 584px — the tabbed main window (shrunk from the M1 `WorkflowWindow`
  840px default), the Windows overview and its single-monitor editor, and the
  arrange dialog (already 584px) — so switching views or opening the dialog
  never changes the window width; the overview may still grow past 584px only
  under the limits above for wide monitor layouts. Other exact logical
  dimensions (heights, growth limits) are chosen in Task 1 visual review
  (`5.1q`, approved by Jeff 2026-12-18).
- **5.1f–n Editor controls & preview:** Single preset dropdown with miniature
  illustrations (default `Halves (Left/Right)`). Paired physical-pixel slider + numeric
  input for each adjustable axis. One `Reset size` button restores natural dimensions;
  switching to a different preset applies its natural dimensions automatically while
  preserving hidden axes, count, and priority. Minus/count/plus stepper (1–16, default
  4) for tiled presets only (`# of clients` or `# of clients per column` with `2N`
  total). Unnumbered outlines for every intended position + concise accessible fill-order
  description on each preset dropdown row.
- **5.1o Identify monitors:** Single button on Windows overview shows large 3-second
  overlays with each connected surface's diagram number (mirrors share a number;
  disabled included), auto-dismissing without taking focus or mouse input.
- **5.1p Disconnect while editing (Q47):** Keep the editor open, preserve the draft,
  freeze the last preview in greyscale, and show `Monitor disconnected. Reconnect to save your changes.`
  Disable the preset dropdown, size sliders and numeric inputs, count stepper,
  `Reset size`, Save, and `Save and exit`. Keep Cancel and `Discard and exit` active.
  Resume editing and allow saving only when the original bounds and coordinate
  space uniquely match again. A reused monitor number alone cannot unlock the
  editor. Reconnection never auto-saves.
- **5.1q Automatic sizing limits & small work areas (approved by Jeff 2026-12-18;
  visual: `ember-designer/selected-design/sizing-limits.html`):** "Work area" is
  the monitor's usable rectangle excluding the taskbar and other app bars (a
  maximized window fills it). All dimensions are logical client px (mock-measured,
  excl. OS title bar; implementer verifies the Avalonia Width/Height mapping at
  100% and 200% scaling). Windows-overview desired size = diagram bounds plus
  fixed chrome (132px wide: 100px rail + 2×16px main padding; 155px tall: 60px
  header + 10px diagram padding + reserved status line + collapsed Unavailable
  row). Automatic size per axis = `min(desired, fixed ceiling, work area)`, with
  fixed ceilings **1120 × 800** (1120px = 132 + three capped 320px tiles + gaps;
  four capped tiles across scroll) and a **584px width floor** (the settled
  two-up default) unless the work area itself is narrower. Per-view automatic
  baselines: Clients 584 × 166, Windows 584 × 278 for two 16:9 monitors growing
  with the diagram, Settings 584 × 433 constant (`5.5b–d`), About 584 × 166; the
  editor inherits the current window width (584 by default) and the arrange
  dialog keeps its 584 default under the same rules. On a small work area the
  automatic size clamps to that work area (monitor the window is on) and the
  window is positioned fully inside it; this is recomputed on display changes
  and moves between monitors, but a manual size is only ever clamped, never
  grown back automatically. Tiles/frames never shrink: past ceiling or work
  area the diagram scrolls per axis (`5.1d–e`), shrinking its viewport before
  any other overview chrome (expanding Unavailable grows an automatic axis up
  to the same bounds first). Manual resizing/maximization wins per axis for
  the window's lifetime — automatic growth (monitor-set changes, tab switches,
  wide layouts, disconnect banner, Unavailable expansion) never overrides a
  manual axis, panes scroll inside instead, and single-instance restore keeps
  the size (`5.3–5.4a`); automatic axes recompute per view, anchored top-left
  and nudged fully on-screen if growth would cross the work-area edge. Editor:
  the preview stage keeps the monitor's true aspect, fills the content width
  (landscape) or caps at 452px tall (portrait), flexes down to the height
  budget with a **180px floor** — below that the editor middle (stage +
  controls) scrolls while the header and Save/Cancel footer stay pinned; the
  disconnect banner is pinned under the header and grows an automatic height
  by ~50px when bounds allow; size rows reserve one uniform height for
  adjustable and fixed axes and the stepper row is always reserved, so preset
  switches never resize the window. Hard minimums **400 × 166** (166 = Clients
  baseline), yielding to a narrower work area so the window stays fully
  visible; below 584px wide the Settings/Editor panes scroll horizontally
  rather than restacking (no new layout variants in M2).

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
  hotkeys/tray/startup/logging). Neither moves clients. Reset confirmations are
  modal dialogs (focus starts on the safe action; Escape cancels), presented from
  a single button-only line with no separate labels.
- **5.3–5.4a Standalone product & single instance:** No legacy AHK import, detection,
  or coexistence. Second launch restores/focuses the existing window preserving current
  screen and any unsaved draft without starting a second instance or arranging.

### Tray, hotkeys, startup & transactions (5.5–5.6)
- **5.5a Tray icon:** Configurable single left-click action: Arrange all (default),
  Arrange new, or Open Anchor Up App. Right-click always opens full tray menu. The tray
  preference does not change the Clients primary action or Enter behavior.
- **5.5b–d Global shortcuts:** Defaults `Ctrl+Alt+A` (Arrange all) and `Ctrl+Alt+N`
  (Arrange new), customizable or clearable independently (cleared stays disabled across
  launches). Register independently; startup conflicts mark only that shortcut
  unavailable at runtime while preserving the saved chord and leaving the other
  shortcut/app unaffected. Live `Press shortcut...` recorder validates immediately with
  inline conflict feedback (Escape cancels; clear button beside each field —
  becoming a reset button when unset, restoring the default chord unless the
  other shortcut uses it; never
  triggers arrangement). Feedback occupies a reserved one-line slot under each
  field (feedback texts kept to one line; recorder errors take precedence over
  the unavailable-conflict note), so the Settings view height never changes
  across default, conflict, and error states. Both shortcuts must be distinct chords (compared normalized
  for modifier order and key case). Valid keys: `F1–F24` alone, or any supported key
  with Ctrl/Alt/Shift (ordinary typing keys require Ctrl or Alt).
- **5.5e–f Startup & platform boundary:** Opt-in `Start Anchor Up with Windows` (off
  by default) launches quietly to tray at sign-in; manual launch shows normally.
  Keep Windows shell adapters behind small platform interfaces (no speculative macOS
  placeholders).
- **5.5g About:** The rail gains an About tab after Settings. About shows the app
  version first (starts at `0.1.0`) and the project URL as a straightforward
  link displayed without the `https://` prefix (`github.com/Jed-Tech/anchor-up`)
  opening the project README on GitHub in the external browser, with no helper
  text. About carries no settings references.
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
  Settings offers a bare `Enable Logging` checkbox (off by default; logs monitor
  geometry, calculated positions, observed dimensions, and outcomes) with no
  explanation text, logs path, or open-logs-folder button in the UI, plus an
  `Open Settings Folder` button beside the checkbox in the Logging section
  of the Settings tab.
  Rotate logs automatically, strip character names/account info at all levels, and
  never upload telemetry or logs.
