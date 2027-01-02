<p align="center">
  <img src="assets/eve-window-arranger.png" width="96" alt="Anchor Up app icon">
</p>

# Anchor Up

EVE Window Arranger

Every client in position.

**Stop dragging windows every session**

Anchor Up is a Windows utility for pilots who fly more than one EVE
Online client. You already know the routine: log in, haul every window
onto the right monitor, size them, stack the extras. Anchor Up remembers
the screens you picked and puts each client there when you tell it to.

It moves EVE windows on the desktop. It does not log in, send keystrokes
or mouse input, or change EVE settings.

[Download for Windows](https://github.com/Jed-Tech/anchor-up/releases/tag/v0.9.0)
· [Source on GitHub](https://github.com/Jed-Tech/anchor-up)

## Example: two monitors (each with its own layout) with 6 clients

- Screen 1 uses the preset **Halves (left/right)**.
- Screen 2 uses the preset **Tiled Diagonally**.

<p align="center">
  <img src="website/assets/screenshots/arranged-windows.png" alt="Two screens side by side after Arrange all, with EVE clients in their slots on the left and stacked clients on the right.">
</p>

## How to use

Nothing moves until you tell it to. Then the windows jump to their slots.

There are 3 ways to **Anchor Up**.

- Use the hotkeys.
- Click the taskbar icon.
- Click an Arrange button in the app.

### Arrange all clients

`Ctrl+Alt+A`

Puts every client back in its slot and sizes it to the layout you saved.
Use it when you log in or when the desktop has drifted.

### Arrange new clients

`Ctrl+Alt+N`

Places only the clients that are not in position yet, such as an alt you
just logged in or a replacement after a crash. Windows you moved,
resized, or minimized stay where you put them.

## Get started

1. Each monitor starts on **Halves (Left/Right)**.
2. To customize a layout, edit that monitor on the **Windows** tab.
3. Start your EVE Online clients.
4. Click **Arrange all clients** in the app, click the **taskbar icon**,
   or press **Ctrl+Alt+A**.

<p align="center">
  <img src="website/assets/screenshots/app-clients.png" width="586" alt="Anchor Up window on the Clients page, with the title bar, 6 EVE clients open, Arrange all clients, Arrange new clients, and Arrangement complete.">
  <img src="website/assets/screenshots/tray-icon.png" width="238" alt="Anchor Up tray right-click menu listing Arrange all, Arrange new, Cancel arrangement, Open Anchor Up App, and Exit.">
</p>

Close the panel and Anchor Up waits in the tray, next to the clock.
Left-click runs the action you picked under Settings (Arrange all
clients by default). Right-click opens the menu.

## Q&A

### Is this compatible with the EVE Online EULA?

Yes. It repositions your windows. It does not modify clients or interact
with EVE Online clients.

### Does it work with fullscreen clients?

Windowed mode only. Fullscreen clients are skipped.

### Will it rearrange my setup on its own?

It will not arrange anything until you click or use a hotkey.

### Why does Windows warn when I open it?

`AnchorUp-EVE-win-Setup.exe` is unsigned, so Windows may caution you
before you run it. Use the
[official 0.9.0 prerelease](https://github.com/Jed-Tech/anchor-up/releases/tag/v0.9.0).
Do not use a file you found elsewhere.

### What about monitors at different resolutions or display scales?

Screens at different resolutions and display scales have been tested.
Not every setup can be checked. If you hit a problem,
[open a GitHub issue](https://github.com/Jed-Tech/anchor-up/issues).

### What Windows does it run on, and what does it cost?

Windows only, 64-bit. Free under the [Mozilla Public License 2.0](LICENSE)
(`MPL-2.0`).

## Download

Download `AnchorUp-EVE-win-Setup.exe` from
[GitHub Releases](https://github.com/Jed-Tech/anchor-up/releases/tag/v0.9.0).
Install it, pick your screens, then arrange.

For installation, updates, and troubleshooting, see
[installing and updating the Windows beta](avalonia/README.md#installing-and-updating-the-windows-beta).

[Download](https://github.com/Jed-Tech/anchor-up/releases/tag/v0.9.0)
· [Source on GitHub](https://github.com/Jed-Tech/anchor-up)

---

Anchor Up is a community project and is not affiliated with CCP Games.

Copyright © 2026–2027 Jed-Tech. Project-owned code, including the legacy
AutoHotkey prototype, and original app artwork are covered by the
[Mozilla Public License 2.0](LICENSE) (`MPL-2.0`). Third-party material
retains its own terms. Earlier GPL grants remain valid. The prototype is
excluded from Windows releases.

Free under [MPL-2.0](LICENSE). Windows only.

Developers: see the [technical brief](TECHNICAL_BRIEF.md).
