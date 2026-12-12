# avalonia-03-placement-parity - Intent and Specifications

## Summary

Phase 3 of the [Avalonia migration](../../AVALONIA-ROADMAP.md). Runs as lane B after
phase 1, alongside monitor discovery, pure layout development, and the UI. Start
against supplied display snapshots and explicit fixture targets; complete native
parity only after integration with phase 2. The independent Lane B scope is approved.

## Problem

The current engine contains hard-won findings about EVE readiness, visible frame
bounds, foreground permissions, stacking, and manual adjustment. A replacement
that only sends move requests could appear successful while placing or activating
clients incorrectly.

## Scope

- Discover eligible EVE windows using executable/class/style checks and optional
  installation-path filtering; exclude launchers, hidden windows, and tool windows.
- Preserve process creation identity and window lifecycle handling to avoid stale
  handles targeting unrelated windows.
- Reproduce the current two-monitor/four-position example through a model that
  does not require fixed four-slot arithmetic in the new engine.
- Preserve explicit Arrange all/new, oldest-process-first ordering, reserved
  assignments, retries, sequential movement/activation, later-above-earlier stacking,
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
- Expose sizing constraints and their coordinate context, with unknown/unsupported
  results explicit, so phase 4 can test against supplied constraints before actual
  EVE sizing behavior is established. Do not force a guessed universal minimum
  merely to unblock other agents.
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

- Use supplied revision-1 snapshots and explicitly resolved targets. Keep shared
  contracts, composition, project files, scenarios, and legacy sources coordinator-owned.
- Unit tests may exercise native decision logic through a scripted fixture adapter.
  Moving, activating, or stacking real windows requires a coordinator-reserved slot.

## Success Criteria

- Simulated batches stay idle until All/New is requested. Tests establish oldest-first
  sequencing, repeated ordered targets, retries retaining assignments, no gap filling
  after closure, release protection, cancellation, and a single active batch.
- Stale targets and reused window identities are rejected before subsequent effects.
  Fixture units cover visible-to-outer frame conversion, eligibility, restore, work-area
  bounds, observed foreground and stacking, and topmost preservation.
- Isolated Contracts and Windows suites run with SDK 10.0.405. Native parity also
  requires independent desktop measurements, real Lane A snapshots, and separate EVE evidence.

## Decisions

- Apply the legacy six-second active deadline, four move attempts, two physical
  pixels of tolerance, and 100 ms of stable geometry as the provisional test baseline.
- Keep the observed 1040 × 739 minimum as installation-specific evidence.
  Supply explicit fixture constraints and return Unknown where no evidence is available.

## Open Questions

- Confirm the provisional timing baseline before claiming native parity.
- How should target minimum size be established beyond the observed 100% setup?
  Runtime-reported limits, observed behavior, and an explicit fallback need evidence;
  neither a fixed constant nor proportional DPI multiplication is universally proven.
- Which invocation paths need separate foreground testing before parity is claimed?
  Button, tray, and global-hotkey activation have different input contexts.
- Revisit the batch design, including whether windows must be placed one at a time
  and how to make placement faster while retaining the intended outcomes. Decide
  how topology changes or failed display reads affect an in-progress batch as part
  of that review. Sequential movement and stop-on-change are current baselines,
  not settled requirements for the revised design.

