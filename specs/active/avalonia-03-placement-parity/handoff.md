# Lane B handoff for SPAR planning

[Draft spec](avalonia-03-placement-parity_spec.md) · [Wave coordination](../../AVALONIA-WAVE-1.md)

## Ownership and inputs

Own `src/EveWindowArranger.Windows/WindowControl/`,
`src/EveWindowArranger.Core/Arrangement/`,
`tests/EveWindowArranger.Windows.Tests/WindowControl/` and
`tests/EveWindowArranger.Core.Tests/Arrangement/` under `avalonia/`.
Implement `IWindowBackend` and `IArrangementEngine` using supplied display
snapshots, explicit targets and scripted results. B owns allocation and session
state. C supplies geometry and D sends explicit requests.

## Independent work after approval

1. Capture legacy parity expectations from `lib/Distributor.ahk`,
   `lib/Windows.ahk` and the legacy validation record. Use scripted
   providers and explicit S01/S06/S08 targets and outcomes to test the engine.
   Cover idle startup, oldest-first order, explicit All reset and New
   preservation, failure retries keeping their slots, no gap filling after
   closure, manual release, single active batch, cancellation and stale revision
   checks. Keep allocation independent of the four-position example.
2. Build the guarded native path for discovery, observation, eligible restore,
   frame conversion, movement, activation and lifecycle events. Revalidate
   opaque identity and current topology before effects. Verify eligibility
   filters, handle reuse, observed visible bounds, focus, later-above-earlier
   stacking, final-client focus and preservation of intentional topmost state.
   Test scheduling with controlled time and avoid permanent fast idle polling.
3. Design the separate-process fixture controller and observer against
   `FixtureProtocol.cs`. Require an allowlisted run ID, PID, process start and
   window token for every fixture effect. Measure rectangle, foreground, stack
   and sequence independently from the backend result. Prove cancellation,
   destruction and cleanup against only run-owned processes.
4. Use supplied snapshots for the first fixture pass. Then repeat with A's
   real snapshot provider and independently measured compatibility targets
   for native parity. Hand C sourced sizing evidence and D batch outcomes.
   Schedule actual EVE/manual adjustment and each foreground invocation path
   as separately authorized integration checks.

## Acceptance and decisions

- Run the Core test project via the Contracts suite and the Windows project
  via the Windows suite for their respective new tests. Desktop fixture checks
  run separately under the mutex. Preserve distinct fixture, hardware and live
  EVE results, with skipped prerequisites explicit.
- Proposed parity timing is six seconds active per job, four attempts, two
  physical pixels of tolerance and 100 ms of stable geometry. Carry the
  1040 × 739 observation as installation-specific evidence. Use explicit
  Unknown/Unsupported on unproven displays. Jeff should confirm timing and
  which button, tray and hotkey entry paths are mandatory for the parity claim.
- The fixture protocol currently consists of records. Windows.Tests also lacks a
  TestSupport reference. Coordinator approval and shared build-file edits are
  needed to use that reference and register a fixture executable if the
  controller design requires a new project. B can proceed with Core tests and
  lane-local native unit tests while that setup is resolved.
- Revision 1 constraints carry display, coordinate space and revision, with no
  client key. B and C need to agree how to assemble correct per-display inputs
  for the resolver when candidate clients differ. If safe aggregation or
  per-client requests cannot express the evidence, raise the consumer decision
  before adding a shared field. Keep unknown-size production policy separate
  from known-size fixture targets.
