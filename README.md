<p align="center">
  <img src="assets/eve-window-arranger.png" width="96" alt="Anchor Up app icon">
</p>

# Anchor Up

Copyright © 2026–2027 Jed-Tech. Project-owned code, including the legacy AutoHotkey
prototype, and original app artwork are covered by the [Mozilla Public License
2.0](LICENSE) (`MPL-2.0`). Third-party material retains its own terms.
Earlier GPL grants remain valid. The prototype is excluded from Windows releases.

If you fly more than one EVE client, you know the routine. Log in, drag
every window into place, and do it again next session. Anchor Up anchors
your windows for you.

You pick the screens and the order to use them in, and it puts the windows
there. Nothing moves until you click **Arrange all clients**.

## How it works

Anchor Up finds your clients and lays them out across the screens you
picked, in that order. The client you launched first goes first, so your
setup comes back as you left it.

Each screen can have its own layout. If you have more clients than spots
on a screen, the extras stack in the same spots.

## Get started

For the Windows x64 beta, see [installation, updates and troubleshooting](avalonia/README.md#installing-and-updating-the-windows-beta). The installer and matching source will appear under [GitHub Releases](https://github.com/Jed-Tech/anchor-up/releases) when published.

1. Set each client you want anchored to windowed mode in EVE (fullscreen
   clients are skipped).
2. Open **Anchor Up** from the Start menu.
3. On the **Windows** page, use **Identify monitors**.
   Pick the screens to use and their order, then click
   **Save**.
4. Log in to your clients.
5. On the **Clients** page, click **Arrange all clients**.

## Day to day

- **Arrange all clients** (Ctrl+Alt+A by default) puts every client back where it
  belongs. Use it when you log in or when the desktop gets messy.
- **Arrange new clients** (Ctrl+Alt+N by default) anchors only the clients that
  are not there yet, like an alt you just logged in or a replacement
  after a crash. Windows you moved, resized, or minimized yourself stay
  where you put them.
- Close the panel and Anchor Up waits in the tray, next to the clock.
  Left-click runs the action you picked under **Settings**
  (**Arrange all clients** by default). Right-click for **Arrange
  Clients**, **Control Panel**, or **Exit**.

## If something looks off

- Screens in the wrong order? Repeat step 3.
- A client did not move? Wait until it is fully in space, then click
  **Arrange new clients** again.

Anchor Up is a community project and is not affiliated with CCP Games.

---

Developers: see the [technical brief](TECHNICAL_BRIEF.md).
