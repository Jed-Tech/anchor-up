# avalonia-05-workflows-settings - Intent and Specifications

## Summary

Phase 5 delivers the Windows workflows for Anchor Up after the shared
[Revision 2 checkpoint and Phases 2, 4 and 3](../../AVALONIA-ROADMAP.md).
The merged Clients shell is the starting point, not proof of production wiring.

## Problem

One or two monitors should work without setup. Users with more complex desktops
need to see where clients will go, experiment safely and trust that only their
explicit commands move windows. Saved choices must survive temporary disconnects,
failed writes and restarts without silently changing the arrangement.

## Scope

- Extend the warm-industrial `PrivateWindow` navigation from PR #2. Keep Clients
  compact and add the Windows overview, monitor editor and Settings workflows.
- Own accessible interaction, preview and identification, versioned storage,
  recovery, shell lifecycle, diagnostics and Windows adapters. Integrate real
  providers using the [shared boundaries](integration-request.md).
- Support explicit Arrange all/new, cancellation and evidence-based feedback.

## Out of Scope

- Automatic placement, layout capture, freeform editing, character assignments,
  named profiles, sharing/import/export, editable game detection or cloud services.
- Alternative list layout, percentage inputs, macOS adapters and release packaging.

## Constraints

- Use the pinned SDK and isolated settings, registrations and logs for checks.
  Serialize desktop checks; real EVE movement requires separate authorization.
- Phase 2 resolves surfaces, Phase 4 computes sizes and slots, Phase 3 owns
  eligibility, session state and effects. The UI never infers successful placement.
- Provide stable automation IDs, accessible names, keyboard equivalents and
  readable non-visual descriptions. Verify scaling and high contrast visually.

## Success Criteria

- With one, two and four surfaces, including mirrors and a non-first primary,
  5.7 selects the expected defaults until customization. Save/reload preserves
  mixed presets, disabled entries, absent monitors and the all-disabled state.
  A/B/C disconnect, reorder and return yields C/B/A as in 5.7f.
- All eight presets preview without running clients. Verify 5.1l pixel examples,
  count limits, 32 split outlines and accessible order. Switching away and back
  resets adjustable axes; Cancel restores the original and failed Save keeps edits.
- Disconnect the edited monitor and verify 5.1p through hide/restore and Exit.
  A reused number alone cannot unlock saving. Exact return restores the ability
  to save without resetting the draft or automatically committing it.
- Launch, detection, navigation, Identify, recording, settings edits, resets,
  disconnect and reconnect issue zero arrangement commands. Hidden commands
  during editing use committed intent only. Missing alone is not ambiguity.
- Inject write, registration, corruption, version and read failures. Verify both
  files and effective behavior against 5.2, 5.5 and 5.6, including independent
  resets, startup conflicts, rollback and preservation of cleared shortcuts.
- Verify second launch, quiet startup, hide/restore, dirty exit and overlay
  cleanup on Windows. Confirm hidden notifications only for problems and bounded
  local logs without character or account data in either logging mode.
- Exercise All/New via buttons, tray and global shortcuts separately. Verify
  busy, cancellation, release and partial outcomes as well as success. Independently
  observe actual frames, stack, final focus and app visibility per Phase 3.3.

## Decisions

- 5.0 (Q1, Option D): Keep the seven phases and develop sequentially by
  dependency. Finish Phase 5 product planning, reconcile plans and implement
  Contract Revision 2, then implement Phases 2, 4, 3, 5 and 6 in that order.
  Phase 7 remains deferred. One lead owns the active implementation phase and
  may use subagents within it; no concurrent development of separate phases.
  Merge verified work into main before starting the next implementation phase.
  Track acceptance checks requiring later integration until verified; merging
  alone does not close a phase.
- 5.1a (Q2, Option B): Keep the warm-industrial Clients, Windows and Settings
  shell. The Windows diagram shows physical monitor locations and intended
  positions and is the primary monitor selector for the first release.
  Selecting a monitor highlights it and shows its configuration in one shared
  editor without changing priority or moving clients. Provide equivalent
  keyboard and non-visual selection. Physical location is not fill priority.
- 5.1b (Q3, Option B): Each monitor in the diagram shows its number, name,
  lines depicting the chosen preset and an Arrangement order dropdown.
  Disabled removes the monitor from the fill sequence but leaves it selectable.
  As clarified in Q24 (Option C), disabling preserves the preset, dimensions
  and tile count. Users can edit and save these while disabled without
  enabling the monitor. Re-enabling uses the latest saved configuration.
  Choosing 1st, 2nd, etc. inserts or moves it at that priority, shifting other
  entries to keep priorities unique and consecutive. Using the dropdown does
  not open the editor. Activating the monitor graphic opens configuration mode
  for that monitor alone. Neither action moves clients.
- 5.1c (Q4, Option A): Replace the overview inside the Windows tab with a
  dedicated view for the selected monitor. Keep the left navigation and show
  the monitor number, name, resolution, enlarged preview, preset and applicable
  size and count controls. Only Save or Cancel ends configuration mode and
  returns to the overview. Edit a monitor-local draft. Save commits it on
  success; a failed save keeps the draft open. Cancel discards all experiments
  and restores the configuration from entry. Neither action moves clients.
  During configuration, keep Clients and Settings visible but disabled
  (Q25, Option A). Restore navigation only after a successful Save or Cancel
  returns the user to the Windows overview. No navigation prompt is needed.
- 5.1d (Q5, Option D): Keep Clients compact and expand Windows and Settings.
  Size the default Windows overview for two side-by-side monitors even when
  only one is connected. Show only actual monitors. Preserve each monitor's
  desktop aspect ratio where practical. Grow the window in width or height
  according to diagram content, not monitor count.
- 5.1e (Q6, Option A): Use fixed logical width and height limits for automatic
  sizing only, bounded by the available work area. Scroll the diagram on each
  overflowing axis. Users can drag the window larger or maximize it; automatic
  sizing must not undo those choices.
- 5.1f (Q7, Option C): Use a single preset dropdown in the monitor editor.
  Pair each preset name with a miniature layout illustration so additional
  presets can be added without expanding the editor. Default each monitor
  without an existing preset to Halves (Left/Right). Preserve saved choices.
  Selecting a preset updates the enlarged preview without moving clients.
- 5.1g (Q8, Option C): For each dimension the selected preset allows users
  to adjust, pair a Window Size slider with an editable numeric field in
  physical pixels. Keep both controls synchronized and update the enlarged
  preview immediately on valid changes without moving clients. Preserve
  unused dimensions across preset changes.
- 5.1h (Q9, Option A): One Reset size action restores all adjustable axes
  to the current preset's natural dimensions. Changing to a different preset
  applies its natural dimensions to the draft automatically, even on switching
  back. Keep the count and priority. Opening the editor, loading saved settings
  or reselecting the same preset does not reset custom sizes. Count-only edits
  change spacing, not size. Full has no adjustable axes. Preview changes only;
  never update saved sizes or session assignments while experimenting.
  Use Phase 4 decisions 4.1a and 4.6c; do not duplicate layout math in the editor.
- 5.1i (Q10, Option C1): On initialization, preset change or Reset size,
  calculate proportional dimensions targeting modest overlap for partitions
  and substantial overlap for tiles. Apply a practical preferred minimum per
  adjustable axis, subject to Phase 4 sizing limits. The preferred minimum
  may increase overlap; it is not a manual input restriction, a measured EVE
  minimum or a replacement for the 640 x 480 engine floor. Full uses the
  whole work area. Display and save requested dimensions in physical pixels,
  not percentages. Do not continuously recalculate customized sizes.
- 5.1j (Q11, Option B): Target 5% overlap along each split axis for Halves
  and Corners. Start each adjustable dimension at 52.5% of the corresponding
  usable work-area extent before preferred minimums, pixel rounding and sizing
  limits. Unsplit axes use the full work area. This is a default, not a
  separate overlap control or a guarantee of observed geometry.
- 5.1k (Q12, Option B): Natural tile sizes as percentages of usable width
  and height are horizontal 80% x 100%, vertical 100% x 80%, diagonal
  80% x 80% and Halves (tiled left then right) 52.5% x 80%. These are
  window dimensions, not overlap percentages. Apply the same preferred
  minimums and sizing limits as above. Count affects spacing, not size,
  including during initialization, preset changes and Reset size.
- 5.1l (Q13, Option B): Use the historical 1040 x 739 physical pixel target
  as the preferred natural-size minimum. On adjustable axes independently,
  take the larger of the proportional size and 1040 px width or 739 px height,
  then apply Phase 4 sizing limits. Do not DPI-scale these values or constrain
  manual edits to them. For example, Corners on a 1920 x 1080 work area
  defaults to 1040 x 739; Left/Right halves default to 1040 x 1080.
- 5.1m (Q14, Option D): Show a minus button, current count and plus button
  only for tiled presets. Adjust by one per activation, disabling minus at 1
  and plus at 16. Provide accessible button names and a readable count. Start
  at 4 and retain the count across presets. Label it `# of clients` or, for
  split tiling, `# of clients per column` and show twice the count as total
  positions. Update the draft preview immediately without resizing windows
  or moving clients.
- 5.1n (Q15, Option C2): Keep simplified preset lines in the overview. In
  the monitor editor, draw every intended position as an unnumbered outline,
  even with no clients running. Show a concise, accessible description of the
  preset's fill order directly below the preview at every density. For split
  tiling describe top to bottom down the left column, then the right. Keep
  monitor numbers and arrangement priority distinct from position labels.
- 5.1o (Q41, Option A): Provide one `Identify monitors` button on the Windows
  overview. On activation, show each connected surface's diagram number in a
  large overlay for three seconds, including monitors disabled for arrangement.
  Mirrored outputs share a number. Overlays dismiss automatically, do not take
  focus or intercept mouse input, and never move clients. No hover activation.
- 5.1p (Q47, Option B): If the edited monitor disconnects, keep the editor,
  draft and last known preview open. Show `Monitor disconnected. Reconnect to
  save your changes.` Disable Save and `Save and exit` until Phase 2 uniquely
  resolves the original desktop bounds and coordinate space to an available
  surface. Keep editor Cancel available. In the Exit prompt, `Discard and exit`
  and `Cancel` retain their 5.6f behavior. Reconnection alone never saves.
- 5.1q (Q48, Option C): Choose exact logical baseline dimensions and automatic
  sizing limits during [Phase 5A visual review](plan.md#tasks) using rendered
  Windows and Settings designs. Keep 5.1d–e as behavioral requirements. No
  provisional dimensions or sizing decisions are needed for Contract Revision 2.
- 5.2a (Q26, Option A; Q26.1, Option C): Store production Windows settings
  per user and per machine at `%LOCALAPPDATA%\AnchorUp-EVE\settings.json`.
  The folder identifies both product and purpose to reduce name collisions.
  Keep private builds and verification paths separate from production.
  Q57 (Option A): Production reads and writes schema 2 only. Do not migrate
  Avalonia development schema 1. For any unsupported version, explain the
  incompatibility and offer a confirmed reset to defaults. Leave the file
  untouched on cancellation; preserve it separately before replacing it.
  Do not apply corruption recovery or individual entry repair to such files.
- 5.2b (Q38, Option C; Q38.1, Option B): On the first successful save, write
  identical validated settings to `settings.json` and `settings.json.bak`.
  On subsequent saves, keep the outgoing valid version as the sole backup.
  Never rotate corrupt data into the backup. On confirmed document-wide
  corruption (such as malformed JSON),
  automatically restore a valid, supported backup and inform the user. If no
  usable backup exists, offer Reset to defaults only with confirmation and
  preserve the damaged file separately before resetting. Never treat an
  unsupported schema or a read error as corruption or overwrite it automatically.
  Q56 (Option C): If only individual monitor entries are invalid in an otherwise
  valid supported document, preserve the original separately before repair.
  Remove only invalid entries; do not restore the whole backup. Retain preferences,
  valid entries and relative priority. Keep an explicit empty list if none survive;
  unmatched connected monitors remain Disabled. Never remove a valid disconnected
  entry. If preservation fails, do not overwrite the original. Inform the user
  once to review Windows settings. Recovery never initiates arrangement.
- 5.2c (Q40, Option C): Offer two independent reset actions, each requiring
  confirmation. `Reset monitor layouts` clears all saved monitor configurations,
  including disabled and unavailable monitors, and restores adaptive defaults
  (Q16-Q17) without changing application preferences. `Reset application
  settings` restores default hotkeys, tray action, startup and diagnostic
  preferences without changing monitor layouts. Neither reset moves clients.
- 5.3 (Q27, Option A): No legacy AHK settings import or migration. Do not
  detect, read, convert or modify legacy settings, offer an import workflow,
  or plan a later migration. This supersedes earlier deferral proposals.
- 5.4 (Q28, Option A): Treat Anchor Up as a standalone product in all future
  decisions. Legacy software is not a design, implementation, testing or
  release consideration. No legacy detection, warnings, coordination,
  compatibility or coexistence requirements. Handle unavailable hotkeys as
  ordinary registration conflicts. Prevent duplicate Anchor Up instances
  independently of any other software.
- 5.4a (Q29, Option A): A second launch brings the existing Anchor Up window
  to the foreground, restoring it if minimized or hidden in the tray. Preserve
  the current screen and any unfinished monitor draft. Do not start another
  instance or issue an arrangement command.
- 5.5a (Q30, Option C): In Settings, let users choose the Windows tray icon's
  single left-click action: Arrange all clients (default), Arrange new clients,
  or Show Anchor Up. Show restores the existing window as in Q29. Right-click
  always opens the full tray menu. The tray preference does not change the
  Clients screen's primary action or Enter behavior.
- 5.5b (Q31/Q31.1, Option B1): Default the global shortcuts to `Ctrl+Alt+A`
  for Arrange all clients and `Ctrl+Alt+N` for Arrange new clients. Let users
  customize or clear each independently in Settings. A cleared shortcut stays
  disabled across launches. Register each configured shortcut independently.
  If registration fails, mark that shortcut unavailable in Settings, preserve
  the chosen combination and never silently substitute another. Keep the other
  shortcut and all other application functionality available.
- 5.5c (Q32, Option A): Activate a shortcut field in Settings to show a
  `Press shortcut...` prompt and record the next key combination. Validate
  immediately and show conflicts inline. Escape cancels recording without
  changing the binding. Provide an accessible clear button beside each field.
  Recording a shortcut must not trigger an arrangement.
- 5.5d (Q33, Option B with refinement): Allow F1 through F24 without
  modifiers. All other supported keys require at least one of Ctrl, Alt or
  Shift. Ordinary typing keys (including letters, digits and punctuation)
  require Ctrl or Alt; Shift may accompany either but cannot qualify alone.
  For example, accept F13 and Ctrl+Shift+A but reject A and Shift+A.
- 5.5e (Q35, Option B): Provide a `Start Anchor Up with Windows` checkbox
  in Settings, off by default. When enabled, launch quietly in the tray at
  Windows sign-in. A manual launch shows the application normally or restores
  the running window as in Q29. Neither launch path arranges clients.
- 5.5f (Q44, Option B): Share workflow behavior, settings logic and Avalonia
  UI logic. Use small, explicit platform interfaces for tray/menu integration,
  global hotkey registration, startup registration, desktop notifications,
  single-instance activation and settings/log directory resolution. Implement
  only Windows adapters for the first release. Defer macOS implementation and
  validation to Phase 7; do not build speculative macOS placeholders.
- 5.6a (Q22, Option A): Immediately save each change to the Windows overview's
  Arrangement order dropdown, including enabling, disabling, reordering and
  any resulting priority shifts, as one configuration change. A successful
  change counts as explicit monitor customization under Q17. No overview
  Save or Cancel is needed. The monitor editor retains its separate draft
  and Save/Cancel behavior. Neither workflow moves clients.
- 5.6b (Q23, Option B): Allow disabling the last enabled monitor without
  confirmation. Persist this explicit choice across launches; it is not an
  absent configuration and must not reactivate intelligent defaults. Show
  `No monitors enabled. Configure monitors in Windows.` on Clients. Disable
  Arrange All and Arrange New across all entry points until an eligible
  monitor is enabled. Distinguish this state from enabled but missing monitors.
- 5.6c (Q34, Option A): Apply and save Settings changes immediately without
  page-level Save or Cancel buttons. Commit a replacement shortcut only after
  validation and successful registration. Clearing a shortcut disables it
  immediately. If an edit fails, including a failed write, retain the previous
  saved value and working behavior and show the error. This differs from a
  startup conflict under Q31, where the saved shortcut remains configured
  but unavailable. Monitor configuration still uses a separate draft.
- 5.6d (Q36, Option A): Use built-in EVE Online detection only. Apply the
  same eligibility rules to client counts, discovery, sizing and arrangement.
  Do not expose or persist user-defined game filters, executable overrides,
  window matching rules or game profiles. Ship detection changes in app updates.
- 5.6e (Q42, Option B): While a monitor draft is open, tray and global hotkey
  arrangement commands remain available under the usual eligibility rules.
  Use the last committed configuration, or current adaptive defaults if none
  has been saved. Never use, commit or discard the draft when arranging.
- 5.6f (Q43, Option B): Closing the window hides it to the tray and preserves
  the draft. Explicit tray Exit prompts only if the monitor draft has unsaved
  changes. Offer `Save and exit`, `Discard and exit` and `Cancel`. Exit after
  a successful save or explicit discard. Cancel or a failed save keeps the
  app running with the draft intact. Otherwise exit without a draft prompt.
- 5.7a (Q16): On a clean first run with a valid display snapshot, enable the
  primary surface first and the lowest-numbered eligible non-primary surface
  second, if present. Leave all others disabled. Count reliably mapped mirrors
  as one surface. One or two eligible monitors need no manual setup: use
  Halves (Left/Right) with natural sizes and wait for an explicit command.
  Numbering is for initial selection only. Restore saved choices by exact
  desktop bounds and coordinate space; never use first-run defaults to replace
  missing assignments, unreadable settings or an explicitly disabled monitor.
- 5.7b (Q17, Option C): Until the user commits a monitor customization,
  derive 5.7a defaults from the current valid display snapshot on launch and
  when the display layout changes. Launch, Arrange All, Arrange New, canceled
  edits and unrelated preferences do not persist a monitor configuration.
  A second monitor connected before customization therefore becomes eligible
  for the next arrangement without setup. Once customized, restore saved
  choices instead. Display changes alone never move clients.
- 5.7c (Q18, Option B): For Arrange All and Arrange New, skip saved monitors
  classified as Missing by Phase 2 on the fresh command snapshot. Use the
  remaining enabled, resolved surfaces in their relative priority order.
  Preserve missing monitors' settings and priorities; include them again on
  the next command when their exact match returns. If none remain, move
  nothing and require user action or reconnection. Never substitute defaults.
  Reconcile Phases 3 and 4 so missing assignments are excluded before target
  validation. Failed discovery, stale input, ambiguous matches and unavailable
  required surfaces still block movement.
- 5.7d (Q19, Option C): Show only currently connected monitors in the Windows
  diagram. Beneath it, show a collapsed `Unavailable monitors (N)` section
  for saved configurations with no current match. Hide the section when empty.
  Expand it to review individual saved configurations and explicitly forget
  obsolete ones. Disconnection alone never removes a configuration.
- 5.7e (Q20, Option B): Show contiguous Arrangement order ranks for connected,
  enabled monitors in their effective fill order. Skip missing monitors without
  rewriting saved priorities or changing monitor numbers. With saved order
  A, B, C and B missing, show A as 1st and C as 2nd. If B returns without
  intervening edits, show A, B, C as 1st, 2nd, 3rd again.
- 5.7f (Q21, Option A): When reordering connected, enabled monitors, keep
  missing monitors in their saved positions. Write the new visible order
  into only the positions occupied by connected monitors. With saved order
  A, B, C and B missing, changing A, C to C, A saves C, B, A. When B returns,
  it resumes 2nd place between C and A.
- 5.7g (Q46, Option A): Disconnecting or reconnecting a monitor does not
  reset session assignments or make previously arranged clients new, even if
  Windows relocated them. Arrange new places new clients on eligible surfaces
  and leaves existing clients untouched. Exact return preserves history; it
  does not move clients back. Use Arrange all to redistribute everyone.
  Saved placement edits still follow Phase 4.8g.
- 5.7h (Q49): After customization, a newly connected surface with no saved
  match appears as Disabled. It is editable but receives no clients until
  explicitly enabled. Do not create a saved record just because it appeared.
  Exact matches restore their saved state; adaptive defaults still apply before
  customization and after Reset monitor layouts.
- 5.7i (Q49 cleanup plan): Define unused as observed Missing for at least 180
  days, not time since the last arrangement. In `Unavailable monitors (N)`,
  offer `Forget old monitors (N)` only when eligible records exist. List the
  affected entries and dates for confirmation. Never delete automatically.
  Keep individual Forget available regardless of age. Recheck before saving;
  if eligibility changed, refresh the list instead of deleting. Preserve other
  entries in relative order and keep explicit configuration even if empty.
  A forgotten surface returning later follows 5.7h. Cleanup never moves clients.
- 5.8a (Q37, Q55): Keep results available on demand. Report only actionable
  failures, blocks or errors in one concise summary per command, on Clients
  when visible or via a Windows notification when hidden. Never notify for
  success, stable larger frames at the correct anchor, intentional overlap,
  successful corrections or recovered retries. Keep per-client observations
  out of notifications; detailed logging follows 5.8b. Reporting
  results must not open Anchor Up or take focus from the user.
- 5.8b (Q39, Option B): Always log errors, partial failures and blocked
  arrangements locally. In Settings, offer `Enable detailed logging` (off by
  default) and `Open logs folder`. Detailed logs include monitor geometry,
  calculated positions, observed window dimensions and placement outcomes.
  Rotate logs automatically to bound disk usage. Exclude character names and
  account information from all logs. No telemetry or automatic uploads.

## Open Questions

- None blocking planning. Phase 5A owns visual sizing per 5.1q.

