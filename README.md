<p align="center">
  <img src="assets/eve-window-arranger.png" width="96" alt="Anchor Up app icon — four panels">
</p>

# Anchor Up

**EVE Window Arranger — every client in position.**

Anchor Up is a small helper for pilots who fly several EVE Online clients at
once. Anyone who multiboxes knows the drill: launch the fleet, then drag every
window into place by hand — again next session, and again the session after
that. Anchor Up does that part for you. Launch your clients, press one button,
and every window takes its place across your two monitors, in the same
predictable spots every time — ready to fly as a fleet instead of a pile of
overlapping windows.

> **Nothing moves until you click Arrange.**

## What it does

- Finds your EVE game windows and fills the spots in order: Monitor 1 left,
  Monitor 1 right, Monitor 2 left, Monitor 2 right, then back to the start.
  The client you launched first gets the first spot, so your fleet always ends
  up the same way.
- Places one window at a time. Each window briefly comes to the front as it
  lands, and the last one placed stays in front, ready to fly — so you land
  on it without hunting through the fleet for it. It doesn't pin any window
  on top.
- More clients than spots? They stack in the same order, with later clients
  sitting above earlier ones in each shared spot, so you always know which
  alt is on top.

Anchor Up only moves windows. It doesn't launch EVE or log you in, doesn't
touch your accounts or EVE settings, and doesn't send anything anywhere.
Your choices are saved on this PC for next time, and nothing is uploaded or
shared.

## Get started

1. Double-click `EveWindowArranger.exe`. (You need Windows 10 version 1703
   or later, two monitors, and EVE running in windowed mode.)
2. Open the **Windows** page, click **Monitors…**, then **Identify displays**
   — a label appears on each of your real screens. Pick which screen is
   Monitor 1 and which is Monitor 2, then click **Save**. You only do this
   once.
3. Log into your EVE clients as usual, in whatever order you like.
4. On the **Clients** page, click **Arrange all clients** (`Ctrl+Alt+F12`) or
   **Arrange new clients** (`Ctrl+Alt+F11`).

A full fleet takes a few seconds to settle into place — windows move one
after another, so give it a moment before jumping in. Any window already
where it belongs barely moves at all.

## Day to day

- Logging in another alt mid-session? **Arrange new clients** puts just the
  new window in its spot. Windows already arranged — including ones you
  moved, resized, minimized, or maximized yourself — stay exactly where you
  left them, so bring a new alt in whenever you like without disturbing the
  fleet that's already flying.
- Desktop looking messy generally? **Arrange all clients** re-tidies every
  window into the standard layout, wherever they ended up.
- Closing a client never reshuffles the rest to fill the gap — survivors
  keep their spots. Log a replacement in, and **Arrange new clients** places
  it when it's ready.
- Keep Anchor Up out of the way in the tray: closing the panel hides it
  there, and a single left-click on the tray icon runs your default action
  (choose it under **Settings**). Right-click the tray icon for
  **Arrange Clients**, **Control Panel**, or **Exit**. You can fly all
  session without opening the panel again.

## If something looks off

**Your windows land on the wrong screens.** Open **Windows → Monitors…**,
click **Identify displays**, choose Monitor 1 and Monitor 2 again, and click
**Save**. Worth redoing if you've changed monitors or cables — the next
arrangement will use the corrected screens.

**A client didn't move.** It was probably still loading: EVE clients take a
while to finish loading, so this is the usual hiccup. Wait until it's fully
in space, then click **Arrange new clients** again.

**Neighboring windows overlap a little.** That's expected, and it matches
what you get when you snap EVE windows by hand. The overlap is only at the
shared edge between the two stacks.

Anchor Up is a community project and is not affiliated with CCP Games.

---

Developers: see the [technical brief](TECHNICAL_BRIEF.md).
