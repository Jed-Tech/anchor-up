# Windows placement and Snap geometry

## Coordinate systems and work areas

Windows places monitors in a shared virtual desktop coordinate space. A monitor
may have negative coordinates; enumeration order and `DISPLAY` device names must
not be interpreted as the numbers shown in Windows Display Settings.

The live setup reported:

| Device | Full bounds (left, top, right, bottom) | Work area |
| --- | --- | --- |
| `\\.\DISPLAY1` | `(0, 0, 1920, 1080)` | Same as full bounds |
| `\\.\DISPLAY2` | `(1920, 0, 3840, 1080)` | Same as full bounds |

The user assigned the left display as utility Monitor 1 and the right display as
utility Monitor 2. The identical full/work bounds do not establish how a reserved,
non-auto-hidden taskbar would behave. Unequal resolutions, reserved taskbar space,
and truly negative monitor origins were not exercised on live hardware.

## Outer rectangles differ from visible rectangles

At 96 DPI, manual Windows Snap produced these measurements on the first display:

| Placement | `GetWindowRect` outer bounds | DWM visible frame bounds |
| --- | --- | --- |
| Left | `(-7, 0, 1047, 1087)` | `(0, 0, 1040, 1080)` |
| Right | `(873, 0, 1927, 1087)` | `(880, 0, 1920, 1080)` |

The invisible frame margins were 7 pixels left, 0 top, 7 right, and 7 bottom.
A correctly aligned visible window can therefore have an outer rectangle extending
past the display. Clamping the outer rectangle to zero or to the work area would
introduce visible gaps or incorrect sizing.

With those margins, converting a desired visible rectangle to an outer rectangle
means subtracting the left/top margins from its origin and adding both horizontal
and vertical margins to its size. Margins should be measured, not hardcoded to 7.

The two 1040-pixel-wide visible windows on a 1920-pixel-wide display overlap by
160 pixels. The left window anchors at x=0; the right anchors at x=880. On the
second display, the corresponding observed visible origins were x=1920 and x=2800.

Minimized windows returned sentinel-like coordinates around -32000. Those bounds
are not a useful target or measurement of the normal visible game frame.

Microsoft documents that `GetWindowRect` can include invisible resize borders and
is DPI-virtualized, while DWM extended frame bounds are not DPI-adjusted:
[GetWindowRect](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-getwindowrect).

## DPI and minimum-size queries

Mixing DPI-virtualized coordinates with physical DWM frame coordinates can produce
incorrect placement. Per-monitor-aware measurements and consistent physical pixel
coordinates are necessary. Window frame margins and size limits can change when
moving to a differently scaled display, so measurements at the source display are
not sufficient evidence for the destination.

`WM_GETMINMAXINFO` is a window-manager sizing message. Its `MINMAXINFO` structure
provides the application's tracking size limits. Querying this system message is
window management; it does not require opening or reading the game's memory.
Use a timeout when asking another process to respond.

The [December minimum-size experiments](eve-minimum-size.md) measured live EVE
windows reporting 96 and 144 DPI, including a move from 150% to 100% scaling.
These were individual resize measurements, not a mixed-DPI arrangement test.
See Microsoft's
[MINMAXINFO reference](https://learn.microsoft.com/en-us/windows/win32/api/winuser/ns-winuser-minmaxinfo)
and [DPI guidance](https://learn.microsoft.com/en-us/windows/win32/hidpi/high-dpi-desktop-application-development-on-windows).

## Placement, focus, and stack order are different results

A successful `SetWindowPos` request or a correct rectangle does not independently
prove that a window is above another window. Asynchronous requests can be applied
at different times by different processes. A same-process fixture test can miss
problems that occur with separate EVE processes.

Separate-process fixtures initially failed the later-above-earlier assertion.
Changing asynchronous movement to synchronous movement alone did not fix it.
A subsequent test with an active controller window and a per-target
`AllowSetForegroundWindow` call passed, including deliberately delayed window
handlers. Because both the controller focus and permission call changed, that test
does not isolate the permission call as the sole cause.

Microsoft states that raising a window with `SetWindowPos` requires foreground
permission for its owning process:
[SetWindowPos](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-setwindowpos).
Permission grants can be rejected or revoked; their result matters. Activation,
always-on-top status, and ordinary Z-order must not be treated as interchangeable.

**At the original checkpoint, live stack order was unresolved.** The user had
confirmed the final layout, but later window-list snapshots did not independently
establish later-above-earlier order. Subsequent controlled seven-client batches
did establish that order with immediate native snapshots and user confirmation;
see the foreground-activation observations below. User input can change Z-order
between an action and a delayed inspection, so alternative invocation conditions
still need their own evidence.

## Follow-up: ordering and foreground permission

On resumption, immediate live snapshots still showed unexpected native stack order
even when every foreground permission grant returned success. An accepted grant,
correct geometry, and final Z-order are separate evidence points. Suppressing
`WM_WINDOWPOSCHANGING` in one live batch did not resolve the observed Z-order issue;
that experiment should not be presented as a successful remedy.

Windows revokes a process's foreground grant when a different process receives a
new grant. User input can also revoke it. Rapidly granting permission to multiple
processes while asynchronous moves are pending must not be treated as a lasting
grant to all clients. See
[AllowSetForegroundWindow](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-allowsetforegroundwindow).

Concurrent moves can finish in a different order from their reservation or dispatch
order. Native location-change events are useful for independently measuring when
placements actually take effect. Sequential processing establishes a clear slot
sequence, but is not alone proof that every Z-order request is honored.

An already correctly positioned window has no displacement to observe, so starting
and target rectangles are useful when interpreting a visually reported sequence.

The user later clarified that their expected first client came from the leftmost
taskbar thumbnail. Native window enumeration/discovery order is not a contract for
taskbar thumbnail order. Process creation time provides an independently queryable,
stable launch-order criterion, which the user selected. We have not investigated
Windows' exact thumbnail-ordering behavior and should not claim those orders are
always identical.

## Explicit insertion worked in a targeted live probe

A later real-desktop experiment changed only the newer client's Z-order, using
the current foreground window as an explicit `hWndInsertAfter` anchor. The newer
client went from below its older stack peer to above it. Keyboard foreground was
unchanged and the target remained non-topmost. Geometry was not modified.

This is stronger evidence for an explicit insertion point than for relying on
generic HWND_TOP for the observed EVE clients. It does not establish every case:
a topmost foreground window, a game client itself being foreground, and timing
around resize handlers still need their own checks. In particular, the one-window
probe is not evidence that a full arrangement batch has passed those variants.

## Foreground activation across a batch

A separate six-process desktop experiment intentionally activated each fixture
after placement. Granting foreground permission to each target worked for the
first activation, then the controller lost permission and subsequent activations
failed. Keeping the grant with the controller instead allowed all six native
foreground events in launch order; the last fixture retained focus, and later
occupants were above earlier occupants in their shared slots. These were synthetic
processes on the real desktop, not EVE clients.

This is consistent with the documented revocation of a grant when another process
receives it. See [SetForegroundWindow and its permission rules](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-setforegroundwindow).
User input can still affect permission. Successful geometry or a successful API
dispatch alone does not prove activation; sample the actual foreground HWND or
observe native foreground events independently.

The same permission approach was subsequently verified with seven live EVE
clients. Each became foreground after placement, and the final native EVE stack
was newest-arranged first (7 through 1), with client seven retaining focus. The
user confirmed the visible behavior. This validates the normal control-panel
batch on this setup; it does not establish behavior under intervening user input,
different privilege levels, or every alternative invocation path.

Shorter confirmation waits were subsequently tested with the same seven EVE
clients: two batches completed in 7,563 ms and 7,453 ms with correct activation
and stacking. In the second batch, every frame already matched its target before
movement was requested. A six-process synthetic test took about 3.7 seconds;
fixture speed should not be presented as measured EVE speed. The individual
sources of the remaining live latency have not been profiled.

A subsequent read-only profile sampled five calls per operation on each of the
seven live clients. Minimum-size requests averaged approximately 15–50 ms per
window (maximum observed about 51 ms). Visible frame queries averaged below
0.1 ms; process identity/matching/state queries and monitor enumeration were also
below 0.2 ms on average. The sizing query therefore has a measurable cross-process
cost that simple frame reads do not. This profile did not measure activation or
the complete scheduler/UI loop, so it does not allocate the full batch duration
among causes or establish a required EVE settling interval.

Removing the utility's repeated sizing queries and its post-activation wait
produced a subsequent seven-client live batch of 6,781 ms, with correct geometry,
foreground order, stacking, and final-client focus confirmed by logs and the user.
The previous batches took about 7.5 seconds. The different starting positions and
two simultaneous implementation changes prevent attributing the difference to
one operation. The modest improvement also does not account for all remaining
latency; full scheduler and activation profiling is still outstanding.

A further read-only profile sampled five full discovery scans of the same seven
clients: average 1.68 ms, maximum 3.58 ms. EVE window enumeration averaged 0.11 ms
and monitor resolution 0.09 ms. These measured queries are small relative to the
multi-second batch; this does not establish the cost of activation or GUI updates.

With shorter progress polling and position confirmation, a later seven-client
live batch completed in 4,359 ms. All clients began away from their targets and
ended with correct placement, foreground ordering, and stacking, confirmed by
logs and the user. Individual placement elapsed times were 563–625 ms. The native
activation calls measured 0 ms using A_TickCount, which only establishes that
they were below that timer's resolution in this run. It does not mean activation
has no cost, but it provides no evidence that activation was the dominant delay.

