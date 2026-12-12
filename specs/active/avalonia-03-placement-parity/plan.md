# Implementation Plan - avalonia-03-placement-parity

## Summary

Build on the sequential reference and run-owned fixture evidence. Dispatch ready
clients together and verify the finished arrangement. Target half the legacy
elapsed time on seven live clients. Native parity and performance remain unproven.

## Approach

Reserve assignments once, then separate geometry, stacking, activation and final
observation. Do not parallelize the existing per-client activation loop. A slow
client must not block ready moves or become the focus target by finishing last.
Keep timing and session decisions in Core and guarded effects in Windows.
Keep the private-build move-only path isolated from resize, restack and focus.

## Execution Constraints

- Edit only the Lane B paths in [handoff](handoff.md). The coordinator owns
  shared contracts, composition, build files, fixture runner, scenarios and legacy
  sources. Stop at unresolved dependencies rather than inventing evidence or
  silently substituting move-only or sequential behavior.
- Use scripted observations first. Reserve the desktop with the coordinator and
  hold `Local\EveWindowArranger.DesktopTests` from launch through cleanup.
  Live EVE movement and benchmarking need separate explicit authorization.

## Tasks

### Completed sequential reference (not final parity)

- [x] Implement explicit session requests, ordered assignment, sequential execution,
  retry, release, cancellation, and topology checks using S01/S06/S08 facts.
- [x] Implement fixture-driven Windows eligibility, identity and topology guards,
  geometry conversion, restore, activation and stacking checks.
- [x] Run isolated pinned suites and review scope for the local commit.
- [x] Add the run-scoped Windows adapter for verified fixture handshakes, and
  independently record fixture geometry, foreground, stack and event order.
- [x] Verify the adapter and evidence with headless unit cases. Leave the live
  runner wiring and desktop reservation with the coordinator.

### Remaining work in order

- [ ] B1. Agree interfaces with the coordinator, C and D before integration.
  `LayoutResolution.Ready` and `AdaptiveLayoutResolver` currently require sizing
  evidence or a supported mode. Represent request policy without labeling it a
  measured minimum or using MoveOnly. Specify anchor, per-axis floors, fit rules,
  adjusted bounds and partial outcomes. Agree guarded restack and independent
  stack observation capabilities missing from `IWindowBackend`.
  Baseline reviewed at `3fb76d8`; [shared change request](handoff.md#b1-shared-change-request-contract-revision-2)
  coordinated with Phase 2's surface proposal. Jeff authorized coordination.
  Decision 3.5 confirmed. Confirm C/D semantics before B2. Keep shared edits in the
  single Contract Revision 2 checkpoint rather than shipping a competing revision.
- [ ] B2. Capture the matrix below in controlled-time Arrangement tests and
  scripted WindowControl tests using explicit targets. Preserve sequential
  expectations for session behavior, not intermediate activation order.
  For 3.5, count one display acquisition across command, engine and backend,
  including multi-client corrections, and zero placement subscriptions. An
  initial exception, empty snapshot or inconsistent target must fail without
  effects. Change the provider after dispatch: continue against the original
  snapshot, test both matching and mismatched final observations, and verify
  only a fresh explicit retry consumes the changed snapshot.
- [ ] B3. Extend the run-scoped fixture adapter with nonactivating geometry
  that leaves Z order alone, position-only correction, direct ordering within
  bands and independent observations. Validate display context against the
  captured snapshot, not a live display read. Recheck eligibility, identity,
  cancellation and release before every effect, including restore and focus.
- [ ] B4. Split `ArrangementEngine` and `Placement` into batch phases. Validate
  targets, reserve oldest-first, restore eligible windows, apply floors before
  frame conversion and dispatch ready jobs without waiting for prior settling.
  Observe concurrently within per-job budgets. Accept enlargement only with
  evidence of a settled response to the resize (e.g. shrink from a larger
  baseline stopping above the request), no manual intervention and no undershoot
  outside tolerance. Retry ambiguous results within budget, then report failure.
  Preserve enforced size, re-anchor by position only if needed and recheck fit.
  Order later above earlier within bands, activate only the last assigned client
  and reobserve all final outcomes before publishing success in assignment order.
- [ ] B5. Add a guarded resizable EVE adapter using the tested operations and
  live process/window identity checks. Demonstrate that `EveMoveOnlyBackend`
  remains move-only. Do not enable the new path in an existing build by default.
- [ ] B6. Coordinate wiring with A's real snapshots, C's resolved anchors and
  overlap rules, D's increased minima/reset and failure reporting. Verify the
  coordinator-approved composition, including preview without minimum evidence.
- [ ] B7. Run reserved native fixtures, then separately authorized EVE parity,
  manual adjustment and benchmark checks. Record run IDs, failures and skips;
  leave unmet gates open. Hand Phase 5 the invocation matrix in decision 3.3.

## Validation Strategy

Use `./avalonia/tools/Test.ps1 -Suite <name>` with SDK 10.0.405, one suite per
call. Run affected suites once after edits. Keep desktop runs serial.

| Gate | Required checks |
| --- | --- |
| Contracts (B2/B4) | S01/S06/S08, explicit All reset/New preservation, retry reservations, closure without gap fill, one batch, idle without fast polling. Reverse completion, slow/unready job, partial failure, cancellation before and after dispatch, release during correction and denied focus. |
| Windows (B2/B3/B5) | Verify restore, frame conversion, stale topology, reused handles, ignored effects, mixed clamps, manual move/resize/minimize/maximize, topmost preservation and post-focus geometry/stack drift. Test six active seconds per client excluding queue time, four move attempts including corrections, two physical pixels per visible edge and 100 ms stability with controlled time in the owning suite. |
| Headless (B6) | At multiple DPIs reject nonpositive sizes first; 639 x 600 becomes 640 x 600, 800 x 479 becomes 800 x 480 and 640 x 480 stays unchanged. Raise either floor, reject lower settings and reset both. Distinguish intentional repeated slots from forbidden overlap and report work-area overflow before or after dispatch. |
| NativeFixtures / NativeAdaptiveFixtures (B7) | Independently measure run-owned windows with real Lane A snapshots, including two-monitor/four-position compatibility, mixed scaling where available, out-of-order settling, cancellation, destruction and cleanup. No effects after cancellation except already accepted requests completing. |
| Live EVE (B7) | Repeat compatibility and mixed-size cases, verify manual release and all terminal outcomes independently. Record hardware/scaling and unsupported or unavailable cases separately. |

### Performance protocol (B7)

Use seven comparable live clients off target, assigned 1,2,3,4,1,2,3. Reset
starting frames and foreground between trials; record topology, scaling, client
state and invocation path. Time from command receipt to verified final result,
including corrections, stack and focus. Record visible placement separately.
Report all five trials and compare the median against 2,179.5 ms (half of
4,359 ms); any incorrect or incomplete trial prevents a pass. Sub-second is
a stretch. Do not substitute fixture times or noncomparable starts.

### Historical evidence (before B1–B7)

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

### Fixture coordination (B3/B7)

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

### Sizing evidence for B2/B4

- Jeff's live observation (outer dimensions): starting at 1040 x 739, SetWindowPos
  accepted 520 x 370. The outer size remained 1040 x 739 immediately, at 250 ms
  and at 2 s; position was preserved. Cover accepted-but-unchanged moves in tests.
  Do not infer a minimum from an unchanged starting size alone.
- Jeff's follow-up (PID 31560): from 1635 x 936 outer, requests for 520 x 370
  and 300 x 200 both yielded 1040 x 739 outer. A valid 1400 x 900 request and
  restoration to 1635 x 936 were exact. Results matched immediately, at 250 ms
  and at 2 s. The clamp measured 1026 x 732 visible and 1024 x 700 client area.
  This establishes clamping for this setup, not a universal visible minimum.
- Jeff's experiment 3 (manual minimum, same running client): both displays
  were 1920 x 1080, left at 175%, right at 100%. Window DPI stayed 96 and
  WM_GETMINMAXINFO minTrack stayed 1040 x 739. Awareness was system-aware
  (1) at 175%. Physical sizes at 100% vs 175%: outer 1040 x 739 vs 1820 x 1293,
  visible 1026 x 732 vs 1794 x 1280, client 1024 x 700 vs 1792 x 1225.
  The visible frame alone exceeds display height by 200 px. Do not use raw
  minTrack as physical fit evidence. [Experiments 4-8](../../../docs/learnings/eve-minimum-size.md)
  confirmed forced clamping at 175% and two different visible minima on the
  same 150% display (1538 x 1098 and 1026 x 746).
## Risks / Follow-ups

- B1/B6: Missing shared contracts can block valid requests before discovery.
  Verify an unknown game minimum reaches the resizable path without calibration,
  polling, caching or installation-specific rules. Keep explicit fixture constraints.
- B3/B4: Dispatch success can mask ignored requests or late movement. Verify
  terminal observations and retain failed reservations rather than reassigning.
- B7: Missing hardware or desktop permission leaves that evidence outstanding.
  Ensure the linked experiment notes accompany integration of this plan.
- 3.3: Keep Phase 3 engine evidence separate from Phase 5 application sign-off.
  For each of All and New, compare button, tray and global-hotkey runs from
  equivalent starting states. Record final frames, stacking, focus, elapsed time
  and unintended UI visibility. Check that foreground denial prevents success.
  Controller-only evidence cannot pass any of these six application checks.
