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

## Validation Strategy

Run `./avalonia/tools/Test.ps1 -Suite Contracts` and
`./avalonia/tools/Test.ps1 -Suite Windows` with .NET SDK 10.0.405. The Windows
unit cases use scripted fixture evidence. Legacy suites and live desktop
verification are outside the independent validation run.

| Suite | Result | Run under `.tools/avalonia/` |
| --- | --- | --- |
| Contracts | 19 passed. Simulated session and contract evidence. | `contracts-425dd3588f504ab6b3ed3b09a69fc44e` |
| Windows | 19 passed, 1 foundation live desktop skip. Scripted fixture adapter and availability evidence. | `windows-fea5772267c04b98bd48068816e42f86` |

## Risks / Follow-ups

- The coordinator owns actual fixture runner/protocol wiring and the slot for
  independent movement, focus, stack, destruction, and cancellation measurements.
  Connect the run-scoped controller to the fixture backend with complete identity
  checks at effect dispatch. The controller must provide independent geometry,
  foreground, and stack measurements. The unit checks compare stack order within
  each topmost band to preserve intentional always-on-top behavior.
- Repeat fixture placement against Lane A snapshots. Coordinate heterogeneous sizing
  inputs with Lane C and batch outcomes and invocation-path checks with Lane D.
- Confirm timing and mandatory foreground entry paths before native parity sign-off.
