# Implementation Plan - avalonia-03-placement-parity

## Summary

Implement the approved independent placement work from contract revision 1. The
native parity checkpoint remains open for separate-process desktop evidence.

## Approach

Use explicit resolved targets and injected display/window providers for the session
engine. Keep allocation and timing independent of fixture geometry. Put eligibility,
identity, frame conversion, and effect verification at the Windows adapter boundary
and exercise it with explicitly allowed fixture observations and effects.

## Execution Constraints

- Edit only Lane B source, test, and SPAR paths.
- Use scripted observations and effects. Live desktop verification requires a
  coordinator-reserved slot and its desktop mutex.

## Tasks

- [x] Implement explicit session requests, ordered assignment, sequential execution,
  retry, release, cancellation, and topology checks using S01/S06/S08 facts.
- [x] Implement fixture-driven Windows eligibility, identity and topology guards,
  geometry conversion, restore, activation and stacking checks.
- [x] Run isolated pinned suites and review scope for the local commit.
- [x] Add the run-scoped Windows adapter for verified fixture handshakes, and
  independently record fixture geometry, foreground, stack and event order.
- [x] Verify the adapter and evidence with headless unit cases. Leave the live
  runner wiring and desktop reservation with the coordinator.

## Validation Strategy

Run the affected suites through `./avalonia/tools/Test.ps1` with .NET SDK
10.0.405. The Windows unit cases use scripted fixture evidence. Legacy suites
and live desktop verification require a separate desktop run.

| Suite | Result | Run under `.tools/avalonia/` |
| --- | --- | --- |
| Contracts, independent placement | 19 passed. Simulated session and contract evidence. | `contracts-425dd3588f504ab6b3ed3b09a69fc44e` |
| Windows, independent placement | 19 passed, 1 foundation live desktop skip. Scripted fixture adapter and availability evidence. | `windows-fea5772267c04b98bd48068816e42f86` |
| Windows, fixture adapter on `0c15a34` | 41 passed, 1 foundation live desktop skip. Six new cases use an in-memory desktop, including mismatched identity, revoked handles and evidence that differs from accepted effects. | `windows-06e0612864a24701a62d4a1e77edc4ca` |
| Headless, fixture adapter on `0c15a34` | 17 passed. Simulated workflow and application evidence. | `headless-b3173ab574674ee88e31f7710e65a1e8` |

### Coordinator fixture integration

The locked solution build reported zero warnings and errors. Contracts passed
43, Headless passed 17 and Windows passed 47 with the two opt-in desktop checks
skipped in the ordinary suite.

`Test.ps1 -Suite NativeFixtures` uses real Lane A discovery, the guarded native
adapter and independent observations under the desktop reservation. On Windows
10 build 19045, discovery recorded two 1920 × 1080 displays at 100%. The fixture
check placed both run-owned windows on one observed work area. Run
`nativefixtures-be37e87ec91e4fffb021f3da2722c77e` independently observed ordered
activation, final focus, and later-above-earlier stacking. Its cancellation check
stopped both jobs before dispatch.

The strengthened run `nativefixtures-e7c9f2e2586642df9bcf81a696d7bcbc` also
observed both moves, cancellation after the first dispatch, zero attempts and
unchanged geometry for the queued window, destruction, and cleanup. It recorded
foreground events but skipped the final focus and stack assertion because the
adapter could not confirm the second activation.

Run `nativefixtures-ab1e23abe764444e83340bceb8acf779` passed with the owned
controller verified in the foreground and its Run action invoked through UI
Automation. Windows granted permission to the test host. Independent evidence
confirmed both rectangles, one dispatched move and zero queued moves during
cancellation, ordered focus events, later-above-earlier stacking, final focus,
destruction, and cleanup. The fixture evidence covers one work area on this
host. Two-monitor compatibility, other DPI configurations, and EVE-specific
parity require separate checks.

## Risks / Follow-ups

- The coordinator owns the fixture runner and serial desktop slot. Keep
  `Local\EveWindowArranger.DesktopTests` from process launch through cleanup.
  Pass each launched `Process`, fixture number and verified handshake handle
  to `RunScopedFixtureApi.AttachWindowsFixtures`. Compose `FixtureWindowBackend`
  with the returned keys and the explicit AutoHotkey path and `AutoHotkeyGUI` class.
  Create a measurement observer before the batch. Capture baseline and terminal
  frames and retain WinEvent sequences and timestamps through cancellation and
  destruction. Activation and placement checks preserve intentional topmost
  bands. Cancellation can stop subsequent requests while a Windows request
  already accepted for asynchronous processing may still complete.
- Repeat fixture placement against Lane A snapshots. Coordinate heterogeneous sizing
  inputs with Lane C and batch outcomes and invocation-path checks with Lane D.
- Confirm timing and mandatory foreground entry paths before native parity sign-off.
