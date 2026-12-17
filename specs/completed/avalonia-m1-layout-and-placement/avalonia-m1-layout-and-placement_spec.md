# avalonia-m1-layout-and-placement - Intent and Specifications

## Summary

Milestone 1 of the [Avalonia roadmap](../../AVALONIA-ROADMAP.md) is complete.
The Clients shell uses the same eight-preset projection and concurrent Windows
placement engine verified in the [execution record](plan.md). M1 builds on
Foundation, Contract Revision 2 and Monitor Discovery (`2a7eefa`). M2 owns the
monitor editor, settings workflows and verification across all invocation paths.

## Problem

1. The legacy fixed two-monitor/four-position layout cannot express other players'
   monitor selections or presets, and naively dividing screens can request sizes EVE
   cannot accept.
2. The legacy sequential placement loop takes ~4,359 ms across seven live EVE clients.
   A faster replacement must preserve hard-won Windows safeguards: visible-frame
   alignment, foreground/stacking guarantees, handle-reuse protection, and manual-release
   behavior.

## Scope

### Layout projection (all 8 presets)
- Resolve ordered monitor-relative positions from the effective monitor selection
  (`WindowsMonitorBindingResolver.ResolveSaved` → `MonitorSelection.Select` →
  `LayoutProjection` → `LayoutResolution.ValidateProjection`).
- Support different presets per monitor, one-monitor setups, unselected monitors, and
  configurable monitor priority (reproducing M1-left/M1-right/M2-left/M2-right with no
  special-case allocator).
- Compute pure natural sizes, per-axis anchors, visible-frame bounds, and preflight fit
  findings shared by preview, placement, and position-only correction.
- Deterministic unit coverage across unequal sizes, odd extents, reserved work areas,
  portrait monitors, negative origins, mixed DPI, undersized targets, and overflow.

### Native placement & session engine
- Built-in EVE Online eligibility (executable/class/style; exclude launchers, hidden,
  and tool windows) shared across counts and arrangement.
- Explicit Arrange All and Arrange New only; zero automatic placement and no permanent
  fast idle polling.
- Oldest-process-first assignment, repeat-and-stack overflow, retry retaining assigned
  slots, no gap filling on closure, saved-edit reset scopes (`4.8g`), cancellation,
  and immediate manual-adjustment release (move/resize/minimize/maximize).
- Concurrent batch dispatch: restore eligible minimized/maximized windows, apply the
  physical request floor before outer-frame conversion, move/resize ready clients
  together, observe concurrently, correct position only when a client settles larger,
  stack later-above-earlier within each topmost band, activate only the final assigned
  client, and independently verify final geometry, stack, and foreground.
- The production engine accepts `MonitorIntent`. M1 retired the legacy resolvers
  and move-only implementations
  (`AdaptiveLayoutResolver`, `MoveOnlyLayoutResolver`, `MoveOnlyPlacement`,
  `MoveOnlyTarget`, `EveMoveOnlyBackend`, `WindowsPrivateComposition`).
  The simulated Foundation sample still uses explicit layout requests.

## Out of Scope

- Capture-my-arrangement, freeform drawing, cross-monitor regions, per-character rules,
  named profiles, sharing/import/export, automatic placement, display-setting changes,
  gameplay inputs, game-memory access, or EVE settings changes.
- Finished Windows/Settings UI, settings persistence UI, tray, and global hotkeys
  (Milestone 2).
- macOS coordinate/backend support (Milestone 4).

## Constraints

- Never touch live EVE clients without Jeff's explicit permission.
- Keep desktop fixture tests serialized under `Local\EveWindowArranger.DesktopTests`
  and use the pinned SDK (`10.0.405`) wrappers.
- Keep layout projection pure (Windows physical pixels; UI scale never scales geometry;
  no allocation, session state, persistence, or native effects inside projection).

## Success Criteria

- All eight presets resolve accurately across negative origins, odd extents, portrait
  work areas, and counts 1/4/16, matching the independent `GeometryVectors.cs` vectors
  (e.g., 5 horizontal tiles of width 1200 on 1600 px → local X = 0, 100, 200, 300, 400;
  at width 1590 → 0, 10, 20, 30, 40 with 30 px right overhang; 1920 × 1080 natural
  Corners = 1040 × 739, Left/Right = 1040 × 1080, Diagonal = 1536 × 864).
- Invalid dimensions are rejected before applying the independent 640 × 480 visible
  physical pixel floor (never DPI-scaled). Unknown EVE minima do not block valid
  resizable requests; unsupported/conflicting/stale/invisible-anchor inputs block
  before any window effect.
- Each Arrange All/New command takes exactly one fresh display snapshot, ignores
  mid-batch display changes for that batch, and requires an explicit retry to pick up
  a new snapshot.
- Out-of-order completion never alters reservations or final focus. Stable larger
  frames are preserved at their assigned anchor via position-only correction without
  probing or caching minima.
- The five automated suites recorded 388 passes, zero failures and two opt-in
  skips in their final runs. Native fixtures verified geometry, order, focus,
  cancellation and cleanup. Supervised live checks confirmed manual release
  and preservation of larger frames at the assigned anchors.
- **Performance target met.** All five authorized trials started with seven live
  clients off target and ended with verified geometry, order and foreground.
  Median time from command receipt through final verification was **274.6 ms**,
  below the 2,179.5 ms limit and the one-second stretch goal. The historical
  baseline was 4,359 ms. Median sampled visible placement was 55.5 ms.
  These results apply to the tested desktop and workload. Any incorrect or
  incomplete trial invalidates a benchmark pass.

## Settled Product Decisions

### Presets, sizing & geometry (4.1–4.8)
- **4.1 Catalog & adjustable axes:**
  - `Full` — neither axis adjustable (1 whole work area).
  - `Halves (up/down)` — height adjustable; fills top then bottom.
  - `Halves (left/right)` — width adjustable; fills left then right.
  - `Corners` — both axes adjustable; fills top-left, top-right, bottom-left, bottom-right.
  - `Tiled horizontally` — width adjustable; fills left to right.
  - `Tiled vertically` — height adjustable; fills top to bottom.
  - `Tiled diagonally` — both axes adjustable; fills top-left to bottom-right.
  - `Halves (tiled left then right)` — both axes adjustable; fills left column top to
    bottom then right column top to bottom (identical vertical spacing in both columns,
    each pinned to its outside horizontal edge).
  - Non-adjustable axes always use the full work-area extent (`max(E, F)`).
- **4.1a Natural sizing, absent intent & rounding:** Per-monitor Window Size in physical
  pixels. Natural dimensions apply on initialization, switching to a different preset,
  or Reset size (never on reload, count edit, or arrangement): 52.5% on partition axes,
  80% on distributed tile axes, 100% on unsplit fixed axes (split tiling: 52.5% × 80%).
  Prefer at least 1040 px width / 739 px height independently on adjustable axes before
  rounding and clamping; this preference applies only to natural sizing, is never
  DPI-scaled or extrapolated, and does not constrain manual edits (manual sizes below
  it remain valid if within floor and limits). Adjustable max = `max(axis floor, usable extent - 10 px)` (Q58);
  floor wins even if overhanging. Round exact nonnegative sizes and cumulative local
  offsets to nearest pixel (half up) before adding desktop origin; derive far-edge
  origins by subtraction. With no saved monitor config (Q1), derive natural sizes
  ephemerally per command/preview and write nothing until explicit customization/Save
  (never persist the ephemeral key).
- **4.1b–f Tile distribution:** Fixed positions computed strictly from configured count,
  preset, size, and work area—never from running client count. Multiple tiles divide
  remaining extent over `N - 1` intervals with ≥ 10 px between adjacent origins,
  allowing overhang rather than shrinking.
- **4.2–4.4 Overlap, overhang & overflow:** Always allow overlap (no toggle). Partial
  off-screen placement is intentional whenever the assigned anchor point stays inside
  the selected work area (inclusive of edges; 1 px beyond fails; no minimum visible
  area, accessible title bar, or unobscured window required — Q54). Repeat and stack
  in order when client count exceeds configured positions.
- **4.5–4.6 Saved edits & sizing:** Saving never moves windows. Per-monitor Window Size
  is the only user-facing sizing control (one pixel pair per monitor; switching presets
  resets adjustable axes in the draft while preserving hidden axes, priority, and count).
  Changing count changes spacing, not Window Size.
- **4.7a–c Anchors, arrivals & closures:** Full anchors top-left; Halves use assigned
  outer edge; Corners use assigned corner; Horizontal tiles left edge; Vertical tiles
  top edge; Diagonal tiles top-left; Split tiles outside horizontal edge + calculated
  top edge. Arrivals never reposition existing clients. Closures leave gaps without
  reflowing. Manually bringing a client to the foreground after placement does not
  change assignment order or final activation policy (`4.6b`).
- **4.8a–g Counts, priority & reset scope:** Fill monitors sequentially in priority
  order (no round-robin). Store one count integer (1–16, default 4) retained across
  presets; split tiling labels it `# of clients per column` with total capacity `2N`
  (2–32). Reset scope (`4.8g`): only successful committed saves trigger resets (drafts,
  failed writes, metadata, and topology changes reset nothing). Window Size edits or
  same-capacity preset changes reset only the edited monitor (next Arrange New restarts
  clients on that monitor from slot 1 in preserved order); capacity, priority, or
  enabled-set changes reset all assignments (global wins; next Arrange New assigns all
  clients as Arrange All would); unrelated edits (hotkeys/tray) reset nothing.

### Placement engine & verification (3.1–3.5)
- **3.1 Final-state verification, batching & cancellation:** Judge success by observed
  final state—visible bounds, later-above-earlier stacking within each topmost band,
  and final assigned client in the foreground. Prefer concurrent dispatch, direct
  stacking, and activating only the final client. Only one batch may be active at a
  time; a busy rejection is not an admitted command (takes no snapshot and reserves
  nothing). After cancellation, issue no further effects (already-accepted async
  requests may finish). Initial safeguards: 6 active seconds per client (excluding
  queue time), max 4 move attempts (including corrections), 2 physical px tolerance
  per visible edge, and 100 ms stability.
- **Relative stacking.** Within each topmost band, work from the highest assigned
  client down. If a pair is reversed, place the lower client immediately behind
  its higher neighbor without activation. Observe the pair before continuing.
  Requests sent to separate GUI threads can complete out of order.
- **Manual release and foreground.** A user drag releases that client and can
  revoke Windows foreground permission. Verify the remaining stack even when
  activation fails. Report denied focus as a failure and leave control with the
  user. The second foreground grant used during verification was a test control.
- **3.2 & 3.4 Request floor & larger frames (Q55):** Reject invalid targets before
  applying the fixed 640 × 480 physical visible-frame floor (before outer-frame
  conversion). Never probe, predict, or cache EVE minima. If a client settles at a
  stable larger frame, preserve that size and correct position only to maintain the
  assigned anchor; pass without proof of clamping if anchor is visible and neither
  axis undershoots beyond tolerance. Record actual dimensions without inferring a
  minimum or redistributing neighbors.
- **3.3 Engine vs. app parity:** Milestone 1 proves the engine and native placement;
  Milestone 2 verifies all six UI/tray/hotkey invocation paths.
- **3.5 Single snapshot, exact matching & disconnect history (Q46, Q52):** Take one
  immutable display snapshot at command start. Match saved monitors by exact full
  desktop bounds `(x, y, width, height, coordinate space)`—never by work area, ordinal,
  scale, or hardware (work-area-only changes preserve the match; invalid saved bounds
  are not Missing). Exclude Missing before target validation. Block only on failed
  acquisition, stale input, empty selection, or *required* ambiguous/unavailable
  surfaces (unrelated disabled/uncertain surfaces do not block and remain editable;
  never infer a mirror from coincident bounds without explicit topology confirmation).
  Windows projection receiving a non-Windows (e.g., Mac) coordinate space returns a
  typed blocked finding with no dispatchable targets. Disconnect/reconnect never resets
  existing session assignments or moves previously arranged clients back on Arrange
  New; Arrange All redistributes everyone.
