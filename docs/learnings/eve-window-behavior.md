# EVE window behavior

## Process and window identification

The live Tranquility game executable was:

```text
C:\EVE\SharedCache\tq\bin64\exefile.exe
```

Its main game window class was `trinityWindow`. Each of the six live clients had
its own game process and main window. The game window was visible and resizable.
An observed normal game window had style `0x94CF0000` and extended style `0x100`;
the latter did not contain the always-on-top bit.

The live launcher was a separate executable:

```text
C:\Users\jedde\AppData\Local\eve-online\app-1.17.2\eve-online.exe
```

Its visible main window class was `Chrome_WidgetWin_1`. Several launcher processes
were present, so counting processes containing “eve” would not count game clients.
An `eve_crashmon.exe` process and hidden IME/support windows were also present.
Even a game process can own windows other than its main game window.

A Singularity executable also exists at
`C:\EVE\SharedCache\sisi\bin64\exefile.exe`, but no live Singularity client was
inspected. A legacy launcher under `C:\EVE` also exists. An installation folder's
top-level executable should not be assumed to be the game executable.

## Identity during character entry

One client was observed at character selection and again after entering the game.
Its HWND, PID, executable path, and window class stayed the same. Its title changed
from `EVE` to `EVE - <character name>`.

This supports tracking the window independently of its title. It does **not** prove
that the earliest splash/startup window always survives until character selection;
that earlier transition was not captured. Reconnects, graphics resets, and changes
between windowed/fullscreen modes were not tested.

Windows handles and process IDs are lifetime identifiers, not permanent identities.
They can be reused after destruction or exit. Process creation time and window
destruction events are useful additional identity information.

## Initial placement

After the user snapped the first client to the primary display's right side, five
additional clients opened in that same position. The user expected this behavior,
and native measurements confirmed the shared rectangle.

This suggests that newly opened clients can inherit the last-used placement in
this setup. We did not determine where that preference is stored, whether it is
per account/profile, or whether it persists identically across restarts. No EVE
settings were read or modified to investigate it.

## Minimum size matters more than an exact half

Both displays were 1920 x 1080. The observed game window reported 96 DPI.
`WM_GETMINMAXINFO` reported minimum tracking dimensions of **1040 x 739**.

The user confirmed that the manually snapped left window was already the desired
size. Its visible width was **1040**, not the mathematically exact half-width of
960. After snapping right, its visible width remained 1040.

Thus, matching the user's Windows Snap result means allowing an overlap between
left and right stacks. Forcing a 960-pixel visible width would not reproduce the
observed arrangement. The minimum tracking width and snapped visible width were
numerically equal in this EVE setup; this is an empirical finding, not a universal
rule for other applications or DPI settings. The original Snap test did not
measure the smallest visible frame. In the [December resize experiments](eve-minimum-size.md),
the 96-DPI client at 100% reached **1040 x 739 outer** but **1026 x 732 visible**.
The snapped visible width was therefore 14 pixels wider than the measured minimum.

## Observed interaction behavior

- A client already minimized when the utility started stayed minimized until the
  user explicitly requested arrangement. That action successfully restored it.
- After arrangement, the user manually moved a client. A subsequent Arrange new
  action preserved the changed bounds.
- Closing another client and opening a replacement did not move the five surviving
  clients. The replacement used the next cycle position, Monitor 2 left.
- The user also exercised Arrange all and confirmed that the layout looked right.

The evidence establishes useful on-demand behavior. It does not yet establish the
best readiness signal or retry duration for fully automatic startup placement.

