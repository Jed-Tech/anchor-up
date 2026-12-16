# avalonia-04-adaptive-layouts - Intent and Specifications

## Summary

Phase 4 of the [sequential roadmap](../../AVALONIA-ROADMAP.md) follows Phase 2
and precedes Phase 3. Completion requires integration with real discovery
and placement from phases 2 and 3. Phase 4 defines intended slots, their anchors
and fit rules, not predicted EVE sizes. Revision 1 simulations are complete;
product decisions are settled. [Revision 2 integration](integration-request.md)
is shipped; native acceptance remains open. Phase 4 has not started:
P2-00–P2-07 merged in PR #11 (`0c534ba`), but Phase 2 Q53, acceptance and
retention remain open. See the [reconciliation note](reconciliation.md)
against merged main, including the production projection seam
(`MonitorSelection` → `ResolvedTarget[]` → `LayoutResolution.ValidateProjection`)
that replaces the Revision 1 `ILayoutResolver`/`LayoutRequest` path for
production presets.

## Problem

The current fixed two-monitor/four-position cycle cannot express other people's
monitor selections or placement preferences. Merely dividing screens into equal
regions can also request sizes EVE cannot accept.

## Scope

- A layout describes selected displays and an ordered list of monitor-relative
  positions rather than a global fixed slot count.
- Different selected monitors may use different presets. Unselected monitors do
  not receive arranged clients. One-monitor arrangements are supported.
- Adapt preset anchors and Window Size to the current work area and resizable
  request floor. See 4.1 for the launch catalog and sizing example.
- Configurable monitor priority and built-in preset order reproduce the existing
  M1-left/M1-right/M2-left/M2-right sequence without special-case allocation.
- Assess what is knowable before movement. Preview relative intent, not guaranteed
  final sizes or overlap. Supply the same anchor and fit rules for Phase 3 to
  check each settled frame. Never silently change slot count, order or surface.
- Repeat the ordered sequence and stack additional clients when it is exhausted.
- Preserve manual-adjustment, cancellation, retry-assignment, foreground, and
  missing-monitor behavior assigned to phase 3; layout calculations must not take
  ownership of the engine's allocation/session state.
- Deterministic scenarios cover unequal sizes, odd pixel widths, reserved work
  areas, portrait layouts, negative origins, scale differences, undersized targets,
  and allocation beyond the available positions. Native checks cover representative
  cases without confusing simulated geometry with actual monitor validation.
- Own pure preset/position geometry and fit/overlap findings plus their tests. Use
  Revision 2 contracts for snapshot revisions, coordinate units, ordered positions,
  and sizing constraints. The production input is the effective selection after
  Missing entries are excluded; outputs are validated by
  `LayoutResolution.ValidateProjection`. Native operations belong to phase 3 and
  preview rendering belongs to phase 5.
- Provide deterministic scenarios to the UI through the coordinator-owned shared
  definitions. Implement no private competing models or DPI-conversion rules.
  Include explicit handling of unknown constraint information.
- Integrate real phase 2 snapshots and phase 3 sizing/control at the adaptive native
  placement checkpoint. Passing pure calculations alone does not complete this phase.

## Out of Scope

- Capture-my-arrangement, freeform region drawing, arbitrary cross-monitor regions,
  per-character rules, automatic placement, and changing desktop display settings.
- Sharing/importing layouts or managing multiple named activity profiles.
- Finished configuration screens, which belong to phase 5.

## Constraints

- Follow [Phase 2](../../completed/avalonia-02-monitor-discovery/integration-request.md):
  restore each referenced surface by exact saved desktop bounds and coordinate
  space (`WindowsMonitorBindingResolver.ResolveSaved`, validated by
  `MonitorMatchResult.ValidateFor`), then project slots into its current work
  area. Reliable mirrors count once — still subject to the open Q53 check.
  Consume the effective sequence after Missing entries are excluded per
  Phase 5.7c. Reject empty, stale, ambiguous or unavailable required targets.
- Follow [Phase 3 decisions 3.2, 3.4 and 3.5](../avalonia-03-placement-parity/avalonia-03-placement-parity_spec.md):
  use one fresh snapshot per Arrange all/new, reject stale inputs against it,
  and never refresh or replan mid-batch. Ready means valid requests for all
  positions, not verified placement. Keep shared changes at the
  [Revision 2 checkpoint](../../AVALONIA-ROADMAP.md#contract-revision-2).
- Keep the resolver pure. Allocation, session state, persistence, native effects
  and UI composition remain outside Phase 4.

## Success Criteria

- All eight presets resolve independently on selected work areas. Windows
  anchors use integral pixels, including odd dimensions and negative origins.
  UI scale leaves canonical geometry intact and Mac desktop points retain
  fractions. Five horizontal tiles of width 1200 on a 1600 px work area start
  at local X = 0, 100, 200, 300, 400. At width 1590 they start at 0, 10, 20,
  30, 40, with the last frame extending 30 px beyond the right edge.
- With seven horizontal positions on a 1920 px work area and 1200 px width,
  preview all seven origins at 120 px intervals even with no clients. Three
  clients use X = 0, 120, 240. Arrange new places the fourth at X = 360
  without moving the first three, even if one was manually adjusted.
  Saving a size edit causes no movement; the next Arrange new includes all
  clients on that monitor starting at slot one. Changing effective capacity
  instead restarts all assignments. Unrelated edits do neither.
- Reject invalid dimensions before applying the Windows visible-frame request
  floor independently per axis (fixed at 640 x 480 physical pixels, never
  DPI-scaled). Apply preset-specific size limits and
  verify the anchored portion remains on screen, not full-frame containment.
- With a valid explicit resizable policy and current surface, unknown EVE
  minima alone do not block Ready. Unsupported or conflicting evidence still
  blocks dispatch. Preserve separate fixture and MoveOnly behavior.
- For different observed sizes on the same surface, Phase 3 preserves each
  stable larger frame and corrects position only (Q55). Apply the same per-axis
  anchors at request and correction. Neither overlap nor a non-anchored edge
  extending off screen alone fails placement. Report violations per client, not as batch
  success or a promise that no windows moved.
- At 1920 x 1080 usable pixels, natural Corners requests 1040 x 739, Left/Right
  1040 x 1080 and diagonal 1536 x 864 at counts 1, 4 and 16. Manual sizes below
  the preferred target remain valid subject to the floor and limits.
- The Contracts suite (Core tests, including the Revision 2 geometry vectors
  and projection validation) passes under SDK 10.0.405. Full phase acceptance
  includes representative native observations after Phases 2 and 3 integrate;
  see the completion-boundary question in the [reconciliation note](reconciliation.md).

## Decisions

- 4.1: Full; Halves (up/down); Halves (left/right); Corners (four windows,
  each pinned to its corner); Tiled horizontally; Tiled vertically; Tiled
  diagonally; Halves (tiled left then right).
- 4.1a: Window Size is per monitor in physical pixels. Phase 4 supplies the
  natural dimensions for initialization, switching to a different preset and
  Reset size per [5.1h–l](../avalonia-05-workflows-settings/avalonia-05-workflows-settings_spec.md#decisions).
  Use 52.5% on partition axes, 80% on distributed tile axes and 100% on
  unsplit fixed axes. On adjustable axes independently prefer at least 1040 px
  width or 739 px height before rounding and applying limits. This preference
  is not a floor on manual input or a measured minimum. Full uses one whole
  work area. Left/right halves and horizontal tiles adjust width at full
  height; up/down halves and vertical tiles adjust height at full width.
  Corners, diagonal and split tiling adjust width and height independently.
  Q58: The adjustable maximum is the greater of the axis floor and usable
  extent minus 10 px. The floor wins, even if the frame overhangs. Preserve
  anchor visibility. Round exact nonnegative sizes and cumulative local offsets
  to nearest pixel, half ties up, before adding the desktop origin. Derive
  far-edge origins by subtraction; never accumulate rounded steps.
  At 1600 px usable width and 1200 px left/right width, the
  two local X origins are 0 and 400.
- 4.1b-c: Distribute horizontal tiles left to right and vertical tiles top to
  bottom. For multiple positions, divide remaining space on the axis by the
  number of intervals. Diagonal tiles go from top left to bottom right with
  independent horizontal and vertical calculations.
- 4.1d: Halves (tiled left then right) uses vertical tiling within each side,
  not a diagonal cascade. Fill the configured positions down the left, then
  down the right. Keep each column pinned to its outside horizontal edge.
- 4.1e-f: Tiling is fixed. Compute every position from the configured count,
  preset, size and work area, never from running clients. Preserve Window Size
  and enforce at least 10 px between adjacent distinct tile origins on each
  distributed axis, permitting partial off-screen placement rather than shrinkage.
- 4.2: Always allow overlap, including between distinct slots. No opt-in.
- 4.3: Partial off-screen placement is intentional when the anchored portion
  stays on screen. This revises Phase 3's full containment requirement; align
  preflight and observed verification at Revision 2. Surface guards still apply.
  The position limits in 4.8 apply before repeat-and-stack.
- 4.4: Repeat and stack in order. The tile limit does not reject extra clients.
- 4.5: Saving never moves windows. Both commands follow eligibility (5.6b, 5.7c). Mark clients
  in the scope defined by 4.8g new again. Arrange new uses the saved configuration
  in that scope, preserving order from slot one. Other assignments remain intact.
- 4.6a: Per-monitor Window Size is the only user-facing sizing control. It
  sets requested dimensions, not a minimum. This supersedes Phase 3.2's
  advanced minimum settings. Keep the internal 640 x 480 visible-frame floor;
  EVE may enforce larger dimensions independently for each client.
- 4.6b: Changing the configured count changes spacing, not Window Size.
  Arrivals and closures change neither. Substantial overlap is intentional.
  For 13 configured diagonal positions, retain the same width and height and
  distribute their anchors from top left to bottom right over 12 intervals.
  Bringing the first client forward manually after placement does not change
  assignment order or the engine's final activation policy.
- 4.6c: One pixel pair per monitor. Switching presets resets all adjustable
  axes of the destination in the draft, even when switching back. Preserve
  hidden axes, priority and count. Loading, opening or reselecting the same
  preset preserves custom sizes. Only successful Save commits the draft.
- 4.6d: Save and reload selected desktop bounds, preset, shared pixel dimensions,
  configured tile count and monitor priority. Derive slot order from the preset.
  Distinguish absent monitor configuration from explicit disable-all. Do not
  persist a per-size default/customized flag, sizing history by preset, live
  occupancy, calculated frames, observed EVE minima or session assignments.
- 4.7a: Preserve the calculated anchor when EVE enforces a larger frame, even
  with extra overlap or partial off-screen extension. Do not redistribute
  neighbors. Full anchors top left; halves use their assigned outer edge;
  Corners use their assigned corner. Horizontal tiles retain their left edge,
  vertical tiles their top edge, diagonal tiles their top-left point, and
  split tiles their column's outside edge and calculated top edge.
  Q54: In preview, preflight, correction and observed verification, the assigned
  anchor point alone determines visibility. Include the selected work area's
  left, top, right and bottom boundaries. Do not require a minimum visible area,
  an accessible title bar or an unobscured window.
- 4.7b: An arrival alone never repositions existing clients. Arrange new
  preserves manual adjustments unless a saved placement edit has marked those
  clients new again under 4.5. A manual adjustment during an active batch
  still releases that client immediately
  for the rest of that batch. Unaffected monitors stay untouched.
- 4.7c: Closing a client leaves a gap and moves nothing. Arrange new follows
  the existing sequence without seeking gaps. Arrange all or a new arrangement
  after a qualifying settings change restarts affected assignments from slot one.
- 4.8a: Each tiled monitor has a `# of clients` setting. Fill the configured
  positions before advancing to the next monitor. When the sequence
  returns, reuse those positions in order and stack rather than adding tiles.
  With four diagonal positions followed by two halves, clients 1-4 tile,
  5-6 occupy the halves and 7 stacks on the first diagonal position.
- 4.8b: Fill monitors sequentially in priority order, without a round-robin
  option. Only tiled presets expose `# of clients`. Full has one position,
  either Halves orientation two and Corners four.
- 4.8c: Store one integer per monitor (1-16, default 4). Retain it unchanged
  across all presets, including while hidden on non-tiled presets. Horizontal,
  vertical and diagonal use the count as their total number of positions.
- 4.8d: Halves (tiled left then right) labels the same value
  `# of clients per column`. Both columns have identical vertical spacing. Show the total
  capacity as twice the count (2-32). At 4, clients 1-4 fill the left column
  before client 5 starts the right. Switching to diagonal yields 4 positions;
  switching back restores 8 without converting the stored value.
- 4.8e: Users reorder monitors, not positions within a preset. Full has one
  slot. Halves fill top then bottom or left then right. Corners fill top left,
  top right, bottom left, bottom right. Horizontal tiles go left to right,
  vertical top to bottom, diagonal top left to bottom right. Split tiling
  fills the left column top to bottom, then the right column top to bottom.
- 4.8f: Preserve allocation history and gaps as specified in 4.7c.
- 4.8g: Window Size edits and preset changes with unchanged capacity reset
  only the edited monitor. Changing effective capacity (including via preset),
  monitor priority or which monitors are enabled resets all assignments. The
  next Arrange new then assigns all clients as Arrange all would. Unrelated
  edits such as hotkeys or tray preferences reset nothing.
- Return targets tied to the command revision and per-position findings;
  blocked candidates are for presentation only.
- Preview relative intent. Do not probe, predict, cache or aggregate EVE minima.
  [Native measurements](../../../docs/learnings/eve-minimum-size.md) show why
  a fixed minimum per surface cannot describe all clients.
- Revision 1 simulation baseline, not the new resizable path: the adaptive
  resolver requires one agreed sizing record per display. Missing, unknown or
  conflicting records yield NeedsInformation; unsupported or impossible sizes
  yield Invalid. It flags expansion outside a drawn slot as well as positive-area
  intersections. Keep these historical results distinct from Revision 2 policy.

## Open Questions

- None remaining for product decisions 4.1 through 4.8. Contract seams left
  open by merged Revision 2 (defaults natural size, Resizable constraint
  synthesis, blocked preview, Mac scope, completion boundary, replay-fixture
  location, staffing, Q53 gate) are listed in the
  [reconciliation note](reconciliation.md#open-questions-for-jeff) for Jeff.
