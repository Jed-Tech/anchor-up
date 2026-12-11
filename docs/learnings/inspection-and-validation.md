# Inspection and validation lessons

## The inspection environment can hide the desktop

Sandboxed process inspection could see EVE processes but returned a zero main
window handle. A sandboxed window enumerator also found no live game windows.
The same read-only AutoHotkey inspection outside the sandbox found the real game
and launcher HWNDs, classes, styles, DPI, and frame bounds.

Therefore, “process is running but MainWindowHandle is zero” did not mean EVE had
no window. Desktop/session isolation must be considered before changing detection
rules or concluding that an application exposes no native window.

Windows reported version `10.0.19045`. The test interpreter was the official
portable AutoHotkey v2.0.30 64-bit executable, downloaded into this workspace. It
was not installed system-wide, and startup at sign-in was not enabled.

## Native metadata and user-operated checks were complementary

The user performed the live Snap, character-entry, manual-move, closure,
replacement, monitor-configuration, and arrange-button actions. Read-only native
inspection measured their results. No gameplay inputs were sent by the assistant,
no game memory was read, and no EVE files or settings were modified.

Computer-use enumeration and accessibility text could identify the utility and its
controls. Automated clicks/capture encountered `coordinate input geometry is
unavailable`, `FrameArrived timed out`, and `window capture timed out`. Restarting
the utility visibly did not resolve capture. The user successfully operated the
controls, so capture failures were not evidence that the utility itself was broken.
Do not claim screenshot-based visual verification from this session.

## Useful distinctions when interpreting tests

- Native fixture windows can test frame geometry, state preservation, destruction,
  and event handling without affecting EVE.
- Six windows in one process do not exercise cross-process scheduling or all
  foreground restrictions. A separate six-process test found an issue the first
  fixture suite missed.
- Synthetic negative coordinates and taskbar-shaped rectangles test arithmetic;
  they do not replace live hardware tests with those configurations.
- Correct rectangles, successful move requests, observed stacking, and keyboard
  foreground are separate checks. Foreground may be intentionally preserved or
  transferred; first establish which behavior the experiment is testing.
- Capturing the same HWND at character selection and in game does not establish
  that the very first startup window has the same identity.
- A successful manual arrange does not establish a reliable automatic-startup
  readiness signal.

## Evidence retained locally

The ignored `.tools` directory contains before/after live snapshots and interpreter
output from the session. The ignored application log records discovery, destruction,
slot reservations, and outcomes. Those raw files can contain character names and
machine-specific paths; the durable notes summarize the relevant facts instead.

See [the validation checkpoint](../../VALIDATION.md) for exact test scope and
[the technical brief](../../TECHNICAL_BRIEF.md) for the engineering handoff.

## Follow-up: foreground prerequisites must be explicit

On resumption, sandboxed fixtures reported foreground HWND 0 and foreground grants
failed with error 5 (Access Denied). A controller being created or shown was not
proof that it had actual foreground permission. Some earlier Z-order assertions
passed and others failed in that context; a single pass was not sufficient evidence.

Tests should distinguish context-independent geometry and native placement order
from foreground-dependent stacking/focus assertions. Skip the latter explicitly
when prerequisites are absent, then require an actual focused controller for an
interactive run. Such a skip does not verify the real desktop behavior.

Earlier live batches received accepted grants and recorded the same foreground
HWND at start/end, without establishing the desired stack order. Later controlled
batches intentionally activated each of seven clients and recorded immediate final
EVE Z-order 7 through 1, with client seven foreground. The user confirmed that
visible result. These are different experimental stages, not contradictory tests
of an unchanged foreground requirement.

Timing also needs scope: the final seven-client live batch took 4,359 ms, while
synthetic fixture timings differed. A 0 ms activation measurement with A_TickCount
means below that timer's resolution, not no execution time. Short idle CPU samples
likewise cannot prove that passive events or later user actions cost literally zero.

Native focus gain/loss in synthetic control panels was also exercised on the real
desktop. The user separately confirmed the Explorer tray menu and single-click
interaction. Programmatic menu contents and action-routing checks alone would
not have established that physical tray behavior.
