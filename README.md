<p align="center">
  <img src="assets/eve-window-arranger.png" width="96" alt="Anchor Up app icon — four panels">
</p>

# Anchor Up

**EVE Window Arranger — every client in position.**

Anchor Up is a small, friendly helper for pilots who fly several EVE Online
clients at once. Launch your fleet, then press a button or a shortcut and each
window glides into its place across your two monitors — no dragging, no
pixel-hunting, no rearranging your desktop every session.

> **Nothing moves unless you ask.** Starting Anchor Up, opening it, or logging
> in never moves a window. Anchor Up only arranges clients when you press
> **Arrange** (or click the tray icon, if that is what you set it to do).

New here? Start with [Get started](#get-started) — it takes about two minutes.
Technical readers and contributors: see the
[technical brief](TECHNICAL_BRIEF.md).

## What Anchor Up does

- **Finds your EVE game windows** automatically (windowed clients only — the
  launcher doesn't count).
- **Places them in a predictable cycle** across two monitors:
  Monitor 1 left → Monitor 1 right → Monitor 2 left → Monitor 2 right, then
  repeat. The client you launched first goes first, so your setup stays
  consistent session after session.
- **Brings each client forward in turn** as it is placed, leaving the last one
  active and ready to fly. It never pins windows to stay on top.
- **Leaves your manual tweaks alone.** Once a client is placed, moving,
  resizing, minimizing, or maximizing it is your business — *Arrange new
  clients* won't undo it.

And what it doesn't do:

- It doesn't launch EVE, log you in, or touch your accounts.
- It doesn't send keystrokes or clicks to your clients, read game memory, or
  change any EVE settings. It only moves windows.
- It doesn't send any data anywhere. Your settings and log stay on your PC.
- There is no automatic mode and no need for a pause switch — it is on-demand
  by design.

## Before you start

- **Windows 10** (version 1703 or later) or a newer version of Windows.
- **Two monitors** active.
- EVE running in **windowed mode** (fullscreen clients aren't arranged).
- About two minutes for the one-time monitor setup described below.

Anchor Up was tuned on a two-monitor, 1920×1080, 100%-scaling setup. Other
setups generally work, but mixed resolutions or different display scaling are
still being validated — see the [known limits](#good-to-know).

## Get started

### 1. Run Anchor Up

Pick whichever you have — both run the same app:

- **Portable build (easiest):** double-click `EveWindowArranger.exe`.
  Nothing needs to be installed, and AutoHotkey isn't required.
- **From the script:** install [AutoHotkey v2](https://www.autohotkey.com/),
  then double-click `EveWindowArranger.ahk`. Keep the `assets` folder next to
  the script so the icon comes along.

If you run both copies at once they will compete for the same shortcuts, so
exit one before starting the other. Both copies share the same settings.

### 2. Tell Anchor Up which monitors you mean

1. Open the **Windows** page and click **Monitors…**.
2. Click **Identify displays** — a label appears on each of your real screens.
3. Choose the screen you want to call **Monitor 1** and the one for
   **Monitor 2**, then click **Save**.

The order in the dropdown may not match the numbers in Windows Display
Settings, which is exactly why the labels are there. You only do this once —
Anchor Up remembers your choice.

### 3. Launch your clients

Open your EVE clients and log in as usual, in whatever order you like. Anchor
Up notices them, moves nothing, and shows a count such as
**7 EVE clients open.** on the **Clients** page. Clients you already had open
before starting Anchor Up count too.

### 4. Arrange

- **Arrange all clients** — a fresh, tidy layout for every eligible window.
  Use this at the start of a session or after experimenting by hand. It also
  restores clients you had minimized or maximized.
- **Arrange new clients** — put only the not-yet-placed windows in position
  and leave everything else exactly where it is. This is the one to use when
  an alt logs in mid-session.

Shortcuts: `Ctrl+Alt+F11` arranges new clients, `Ctrl+Alt+F12` arranges all.

A full fleet takes a few seconds to settle — windows are placed one at a time,
each briefly coming to the front as it lands. If you change your mind, click
**Cancel** while arranging is running; windows that already moved stay put.

That's it. Happy flying.

## Everyday workflows

- **Logging in another alt mid-session:** log the new client in, then
  *Arrange new clients*. Your existing windows don't budge.
- **You moved a window on purpose:** leave it there — *Arrange new clients*
  respects manual moves, resizes, and minimized/maximized windows.
  *Arrange all clients* is the "tidy everything" reset when you want the
  standard layout back.
- **A client crashed or you closed one:** close it and carry on. The others
  stay put and no gaps are filled in. Log a replacement in and use
  *Arrange new clients* to place it in the next slot in the cycle.
- **Working from the tray:** close the panel (or click **Hide to tray**) and
  Anchor Up keeps watch quietly in the system tray. A single left-click on
  the tray icon runs your chosen default action; right-click gives you
  **Arrange Clients**, **Control Panel**, and **Exit**.
- **A client is still loading:** wait until it is fully in game, then click
  *Arrange new clients* again.

## Controls, shortcuts, and settings

### The control panel

- **Clients** — how many EVE clients are open, the two arrange buttons, a
  short status message (such as “Arrangement complete.”), and **Hide to tray**.
  **Cancel** appears only while an arrangement is running.
- **Windows** — the **Monitors…** button described above.
- **Settings** — what a single tray-icon click does (below).

Pressing Enter or Space activates whichever button has focus, just like any
Windows dialog — browsing around the panel never arranges anything by
accident.

### Shortcuts

| Shortcut | What it does |
| --- | --- |
| `Ctrl+Alt+F11` | Arrange new clients |
| `Ctrl+Alt+F12` | Arrange all clients |

Prefer different keys? They can be changed (or disabled by leaving them
blank) in the settings file — see [Settings and files](#settings-and-files).

### Tray icon

- **Left-click** runs your saved default action. On a fresh install that is
  *Arrange all clients*; you can change it under **Settings → Tray default
  action**. The choice saves immediately. (This only affects the tray — the
  **Clients** page's main button always arranges all.)
- **Right-click** opens a short menu: **Arrange Clients**,
  **Control Panel**, **Exit**.
- Hovering shows the app name and which action a click will run.

### Settings and files

Anchor Up keeps everything in one folder, per Windows user:

```text
%LOCALAPPDATA%\Eve Window Arranger\
```

Paste that path into File Explorer's address bar to open it. You'll find
`settings.ini` (your monitors, shortcuts, and tray preference) and
`arranger.log` (a diary of what Anchor Up did, handy when something misbehaves).

Good to know:

- Settings are created for you on first run, and older settings files next to
  the app are picked up automatically — nothing to migrate by hand.
- To edit settings by hand, quit Anchor Up first, make your changes, then
  start it again. Every supported option is documented in
  [`EveWindowArranger.ini.example`](EveWindowArranger.ini.example), including
  restricting detection to a single EVE installation (Tranquility *or*
  Singularity) and an optional diagnostics display in the tray tooltip.
- Restarting Anchor Up forgets which clients it has already arranged, so
  *Arrange new clients* will place them afresh after a restart.

### Start Anchor Up with Windows (optional)

Only if you'd like it — Anchor Up never turns this on by itself, and starting
at sign-in still moves no windows until you ask.

1. Create a shortcut to `EveWindowArranger.exe` (or to the script, if you run
   it that way).
2. Optionally append ` --tray` to the shortcut target to start hidden in the
   tray: `"…\EveWindowArranger.exe" --tray`.
3. Open your Startup folder by typing `shell:startup` in File Explorer's
   address bar, and put the shortcut there.

Remove the shortcut any time to stop starting with Windows.

## When things look off

**A client didn't move, or finished in the wrong place.**
It may still have been loading. Wait until the client is fully in game and
click *Arrange new clients* again — its reserved slot is kept. If you grabbed
or resized a window mid-arrangement, Anchor Up deliberately leaves it alone;
*Arrange all clients* will tidy it back if you want.

**My monitors are swapped, or nothing lands on the right screen.**
Open **Windows → Monitors…**, click **Identify displays**, and re-pick
Monitor 1 and Monitor 2, then **Save**. Worth redoing after changing cables,
docks, or display settings — monitor names can change when hardware does.

**Neighbouring windows overlap a little at the edges.**
That's expected, and it matches what Windows itself does when you snap EVE
windows by hand: an EVE window is a bit wider than half a typical screen, so
the left and right stacks overlap slightly. Anchor Up reproduces the hand-made
Snap layout rather than forcing windows narrower than EVE allows.

**A client won't arrange at all (or the count looks wrong).**
Check that the client is in **windowed mode**, fully loaded, and a game client
rather than the launcher — only game windows are counted. If you restrict
detection to one EVE installation in settings, clients from the other
installation won't be found.

**Arranging stopped halfway.**
If a display disappears or changes mid-arrangement (unplugged, display
settings changed), Anchor Up stops rather than guessing. Reconnect or fix the
display, then arrange again.

**I started two copies and shortcuts are misbehaving.**
Exit one copy — they can't share the same hotkeys. Menu/exit from the tray
icon quits Anchor Up completely.

**Something failed and I don't know why.**
Open the folder above and peek at `arranger.log`. For a deeper look, the
read-only inspection tool described in the
[technical brief](TECHNICAL_BRIEF.md) reports display and window details
without moving anything — note that its reports can contain character names
and local paths, so check them before sharing.

## Good to know

- **Two monitors, windowed clients.** That's the supported setup today.
- **Overlap is by design**, matching manual Windows Snap (see above).
- **Scaling:** sized and proven at 100% display scaling on matching monitors.
  Mixed resolutions or mixed scaling factors may need the monitor re-pick
  described above, and full validation there is still in progress — see the
  [validation record](VALIDATION.md).
- **No always-on-top pinning:** if you keep a window pinned on top yourself,
  Anchor Up respects that and won't fight it.
- Anchor Up is a community project and is not affiliated with CCP Games.

## For developers and technical readers

Everything under the hood — how windows are found and placed, the build, the
tests, and the engineering notes — lives in the
[technical brief](TECHNICAL_BRIEF.md). The
[validation record](VALIDATION.md) lists what has actually been checked, and
the [field notes](docs/learnings/README.md) record what we learned about EVE
and Windows window behaviour along the way. A modern rebuild is under way;
see the [Avalonia roadmap](specs/AVALONIA-ROADMAP.md).

---

*Anchor Up — formerly Eve Window Arranger. Every client in position.*
