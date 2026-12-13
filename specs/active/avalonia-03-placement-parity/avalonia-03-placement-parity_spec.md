# avalonia-03-placement-parity - Intent and Specifications

## Summary

Phase 3 of the [sequential roadmap](../../AVALONIA-ROADMAP.md) follows the
merged Phase 2 discovery and Phase 4 geometry implementations. Reduce
placement time without sacrificing verified final geometry, stacking or focus.
Engine parity requires phase 2 integration; application parity follows in phase 5.

## Problem

The current engine contains hard-won findings about EVE readiness, visible frame
bounds, foreground permissions, stacking, and manual adjustment. A replacement
that only sends move requests could appear successful while placing or activating
clients incorrectly.

## Scope

- Use the same built-in EVE executable/class/style eligibility for counts and
  arrangement (5.6d); exclude launchers, hidden windows and tool windows.
- Preserve process creation identity and window lifecycle handling to avoid stale
  handles targeting unrelated windows.
- Reproduce the current two-monitor/four-position example through a model that
  does not require fixed four-slot arithmetic in the new engine.
- Preserve explicit Arrange all/new, oldest-process-first ordering, reserved
  assignments, retries, later-above-earlier stacking within each topmost band,
  final-client focus, and preservation of intentional topmost state.
- Preserve retry assignment after failure, no gap-filling on closure, session
  history semantics, cancellation/release, and manual move/resize/minimize/maximize
  protection. Explicit arrangement restores eligible minimized/maximized windows.
- Preserve visible-frame alignment and work-area limits, with bounded attempts and
  deadlines and verification of both geometry and foreground outcomes.
- Preserve event/timer lifecycle behavior: no automatic placement and no permanent
  fast idle polling merely to support the new UI.
- Independent cross-process fixtures measure actual rectangles, activation/event
  order, stacking, cancellation, and destruction behavior. Real EVE checks remain
  distinct from fixture results and use a deliberately requested live run.
- Own native window discovery/control, frame conversion, lifecycle handling, sizing
  evidence, and the shared arrangement/session state machine plus their tests.
  Consume display snapshots and resolved targets; do not implement phase 2 identity
  matching or phase 4 preset geometry inside this lane.
- Distinguish the visible-frame request floor from measured constraints. Consume
  phase 4 anchor and overlap rules and report observed fit failures to the UI.
- Use the coordinator-owned fixture protocol and common scenario definitions.
  Real movement/focus checks require the shared desktop reservation. Integrate
  real monitor discovery at the native parity checkpoint; substitute-only results
  cannot complete this phase.

## Out of Scope

- General-purpose presets, new overflow policies, character assignment, automatic
  arrangement, gameplay inputs, game-memory access, or EVE settings changes.
- Treating the measured 1040 x 739 minimum as verified for every display scale.
- Requiring the final Avalonia configuration interface to prove engine behavior.

## Constraints

- Consume Revision 2 snapshots and Phase 4 anchors. Keep private MoveOnly separate.
- Unit tests may exercise native decision logic through a scripted fixture adapter.
  Moving, activating, or stacking real windows requires a coordinator-reserved slot.

## Success Criteria

- Simulated batches stay idle until All/New is requested. Tests establish oldest-first
  assignment, repeated ordered targets, retries retaining assignments, no gap filling
  after closure, release protection, cancellation, and a single active batch.
- Reject targets inconsistent with the starting snapshot before dispatch. Reject
  reused window identities before each effect. Each explicit arrangement takes
  one fresh display snapshot, regardless of client count or corrections.
  Fixture units cover visible-to-outer frame conversion, eligibility, restore, work-area
  bounds, observed foreground and stacking, and topmost preservation.
- Valid resizable requests respect the independent physical floors at every DPI.
  Unknown game minima do not block placement. Preserve stable larger frames
  at the assigned anchor. Incorrect or invisible anchors fail; overlap and
  non-anchored overhang alone do not fail the resizable preset path.
- Verify saved-edit scope per Phase 4.8g: reset affected monitors for a size or
  same-capacity preset edit, all for capacity, priority or enabled-set changes,
  none for preference edits. No movement until an explicit command.
- Out-of-order completion does not change reservations or final focus. Success
  requires all final frames, stack bands, order and foreground to pass together.
  Partial failure remains visible even when some clients have already moved.
- Isolated Contracts and Windows suites run with SDK 10.0.405. Native parity also
  requires independent desktop measurements, real Lane A snapshots, and separate EVE evidence.
- Benchmark verified completion against the recorded 4,359 ms seven-client run:
  target at least 50% less elapsed time (2,179.5 ms or less) across comparable
  repeated runs starting off target. Sub-second completion is a stretch goal.
  Record time to visible placement separately; dispatch alone is not completion.
- Phase 5 records six separate application results (All/New by button, tray and
  global hotkey), including final focus and whether the app appeared unexpectedly.

## Decisions

- 3.1: Judge success by the observed final state, not intermediate focus events.
  All requested clients must be at their assigned visible bounds, later clients
  above earlier ones within each topmost band, and the last client in assignment
  order in the foreground. Neither sequential moves nor activating each client
  is required. Completion order must not determine the focus target.
- 3.1: Prefer all-at-once placement with concurrent geometry verification,
  direct stacking and explicit activation of only the final client. Keep the
  sequential implementation as a reference, not a required execution order.
- Retain the initial safeguards: six active seconds per client, at most four
  move attempts, two physical pixels per visible edge and 100 ms of stability.
- 3.2: Support EVE players across resolutions and Windows scaling settings.
  Preview shows intended relative placement, not exact final dimensions or
  overlap. It does not require minimum-size measurements or guarantee fit.
  Do not assume 1040 × 739 outside the measured setup or extrapolate by DPI.
- Reject invalid targets before applying the request floor. For valid sizes,
  enforce at least 640 px wide and 480 px high independently in visible-frame
  physical pixels, before outer-frame conversion. Do not scale the floor by DPI.
  The floor is fixed. Users edit per-monitor Window Size, not minima. The
  1040 x 739 natural-size preference (5.1l) is not a manual floor or a
  prediction of EVE's minimum. An unknown EVE minimum alone does not block a
  valid request. Keep explicit fixture constraints separate.
- 3.3: Separate engine acceptance from application acceptance. Phase 3 can use
  the fixture controller without the final UI; independent native measurements
  and separate live EVE evidence remain required. Phase 5 must verify Arrange all
  and Arrange new through actual buttons, tray actions and global hotkeys before
  claiming full parity. For each command, require equivalent placement, stacking
  and final focus across paths, without unnecessarily showing the app. Denied
  focus must not be reported as success.
- 3.4: Request the intended layout subject to the floor. Do not poll, predict,
  calibrate or cache EVE minima. Observe each client's settled visible frame.
  For a stable larger frame, preserve that size and correct position only
  to maintain the assigned anchor. Verify adjusted geometry and anchor visibility
  per Phase 4.7a. Report incompatible results even if discovered after dispatch.
  Q55: An unchanged larger size can pass without proof of clamping. Record
  actual dimensions without inferring a minimum. Require the correct visible
  anchor and no undershoot beyond tolerance on either axis. Preserve
  manual release, cancellation and final stack/focus checks.

- 3.5: Resolve and verify the batch against one fresh display snapshot taken at
  the start of each All/New command. Skip Missing before target validation per
  5.7c; keep remaining relative order. Failed acquisition, stale inputs, ambiguous
  or unavailable required surfaces or no eligible targets block all effects.
  Never substitute defaults for saved intent. Do not reread or
  watch displays for placement during the batch. A change alone does not abort,
  replan or roll back the batch. Retain live identity, manual release and
  cancellation guards and verify actual geometry, stacking and focus. Report
  failures and leave retry to the user; the next command takes a new snapshot.
- 3.5a (Phase 5.7g, Q46): Between commands, preserve assignment history across
  disconnect and exact return. Filter available slots for new clients without
  resetting existing assignments or moving previously arranged clients back.
  Keep saved-edit resets (4.8g) distinct from topology changes.

## Open Questions

- None remaining for decisions 3.1 through 3.5.

