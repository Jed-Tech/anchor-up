<p align="center">
  <img src="assets/eve-window-arranger.png" width="96" alt="Anchor Up app icon — four panels">
</p>

# Anchor Up

**EVE Window Arranger — every client in position.**

Anchor Up is a small helper for pilots who fly several EVE Online clients at
once. Launch your fleet and it anchors your windows across your two
monitors — same spots every session, no dragging.

> **Nothing gets anchored until you click Arrange.**

## What it does

- Finds your EVE game windows and fills the spots in order: Monitor 1 left,
  Monitor 1 right, Monitor 2 left, Monitor 2 right, then back to the start.
  The client you launched first gets the first spot, so your fleet always
  lines up the same way.
- Places one window at a time. Each one comes forward as it lands, and the
  last one stays in front, ready to fly.
- Extra clients stack in the same order, later alts sitting on top of
  earlier ones in each shared spot.

Anchor Up only moves windows. It doesn't launch EVE, log you in, or touch
your accounts, and it never sends anything off this PC.

## Get started

1. Double-click `EveWindowArranger.exe`. You need Windows 10 (version 1703
   or later), two monitors, and EVE in windowed mode.
2. Open the **Windows** page, click **Monitors…**, then **Identify displays**
   so a label appears on each screen. Pick Monitor 1 and Monitor 2, then
   click **Save**. You only do this once.
3. Log into your EVE clients as usual.
4. On the **Clients** page, click **Arrange all clients** (`Ctrl+Alt+F12`)
   or **Arrange new clients** (`Ctrl+Alt+F11`). A full fleet takes a few
   seconds to settle.

## Day to day

- Another alt logging in mid-session? **Arrange new clients** anchors only
  the new window. Anything already in place — including windows you moved,
  resized, or minimized yourself — stays put.
- Want a clean slate? **Arrange all clients** anchors every window back into
  the standard layout.
- Closing a client doesn't shuffle the others. Log a replacement in, then
  **Arrange new clients** to anchor it in the next spot.
- Close the panel to hide Anchor Up in the tray. Left-click the icon to run
  your default action (set it under **Settings**); right-click for
  **Arrange Clients**, **Control Panel**, or **Exit**.

## If something looks off

**Windows land on the wrong screens.** Open **Windows → Monitors…**, click
**Identify displays**, pick Monitor 1 and Monitor 2 again, and **Save**.
Redo this if you change monitors or cables.

**A client didn't get anchored.** Wait until it's fully in space, then click
**Arrange new clients** again. Clients still loading are the usual reason.

**Windows overlap a little at the edges.** That's expected — the same as
snapping EVE by hand.

Anchor Up is a community project and is not affiliated with CCP Games.

---

Developers: see the [technical brief](TECHNICAL_BRIEF.md).
