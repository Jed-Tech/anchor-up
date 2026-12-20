# Anchor Up website prototypes

Throwaway landing-page prototypes for Anchor Up, the EVE Online window
arranger. The winner gets rebuilt properly for GitHub Pages later. Nothing
here ships in the app, and no app code lives here.

## Approved write scope

Only the Marketing Coordinator approves writes outside a designer's own
folders. Designers write only inside their assigned folders:

| Designer | Folders | Prototypes |
| --- | --- | --- |
| Ember Designer | `ember-1/`, `ember-2/` | 2 |
| Grok Designer | `grok-1/`, `grok-2/` | 2 |

Do not edit anything else in the repository: no app code under `avalonia/`,
no root `README.md`, no assets, no specs. If a prototype needs the app icon,
copy `../assets/eve-window-arranger.png` into that prototype's own `assets/`
folder. Do not hotlink external images, fonts, or CDN scripts; every
prototype must open straight from disk (`file://`) and from GitHub Pages.

## Goal of the page

Get EVE pilots who run multiple clients to download Anchor Up, and make it
obvious in the first screenful why they need it and what it does.

## Facts to use (from the project README and branding notes)

- Anchor Up remembers the screens you picked, in the order you picked them,
  and puts each EVE client in its slot when you tell it to. Nothing moves
  until you click **Arrange all clients** (Ctrl+Alt+F12).
- **Arrange new clients** (Ctrl+Alt+F11) places only the clients that are
  not in position yet, such as an alt you just logged in. Windows you moved
  or minimized yourself stay where you put them.
- The client you launched first goes first, so the setup comes back the way
  you left it. Each screen can have its own layout. Extra clients stack in
  the same spots.
- Set clients to windowed mode in EVE first. Fullscreen clients are skipped.
- Closing the panel parks Anchor Up in the system tray next to the clock.
  Left-click runs your chosen action; right-click offers Arrange Clients,
  Control Panel, or Exit.
- Free and open source under GPL-3.0. Windows only. The download is a
  portable ZIP (`AnchorUp-0.9.0-win-x64.zip`): extract it, run the exe, no
  installer and no separate .NET download. It is unsigned, so Windows
  SmartScreen may warn about the publisher.
- Tagline in the branding notes: "Every client in position."
- Anchor Up is a community project and is not affiliated with CCP Games.
- Download call to action: link every download button to the releases page,
  `https://github.com/Jed-Tech/anchor-up/releases/latest`. Do not invent a
  direct file URL.

## Visual starting point

The app uses a warm industrial palette (see `../docs/design.md` and
`../docs/branding.md`): surfaces around `#2D2825`, text `#F2EFEB`, bronze
`#8D6746` / `#D4A15E`, deep red `#732119` / `#651A14` for the primary
action, olive `#A1913D` as an accent. Four-panel icon in `../assets/`.
One prototype may lean into that palette. The others may go darker, lighter,
or plainer, as long as the page still feels like a small Windows utility made
by someone who flies multiple clients, not a SaaS product.

## Copy rules (humanizer)

Read the humanizer skill before writing a word of copy:
https://github.com/blader/humanizer/tree/main/skills/humanizer
(raw: https://raw.githubusercontent.com/blader/humanizer/main/skills/humanizer/SKILL.md)

In short: write like a person telling another pilot about a tool they use.
Say the concrete thing (what happens, what you click, how long it takes).
Cut stock AI phrasing: no "not just X, but Y" pivots, no dramatic one-line
closers, no forced triads, no "let's dive in", no word salad such as
delve, robust, seamless, tapestry, or testament, no sales adjectives such
as groundbreaking or breathtaking, and no bold-label lists that repeat the
sentence that follows them. Keep the download pitch direct. A short,
specific sentence beats a grand claim.

## Each prototype must have

- an `index.html` entry point that works opened from disk, with its CSS and
  JS inline or in files inside the same prototype folder;
- a hero that names Anchor Up, says who it is for (more than one EVE
  client), and carries a visible Download button above the fold;
- a plain explanation of the daily routine it replaces (log in, drag every
  window into place, repeat next session) and of the two arrange actions;
- a short get-started sequence (windowed mode, pick screens once, log in,
  arrange; tray and hotkeys for day-to-day use);
- the limits stated honestly (windowed mode only, fullscreen clients
  skipped, unsigned download / SmartScreen, community project not
  affiliated with CCP Games);
- a second Download button near the bottom;
- responsive layout for phone and desktop widths, with no horizontal scroll.

Two prototypes from the same designer must look and read like different
pages, not reskins. Different hero, different structure, different voice
within the copy rules.

## Status

Four prototypes sit on this branch: `ember-1/`, `ember-2/`, `grok-1/`, and
`grok-2/`. Each page has screenshot slots in its own `assets/screenshots/`
folder, with the same filenames everywhere: `app-clients.png` (Anchor Up
window, at least 1200×420, title bar included), `tray-icon.png` (taskbar
corner crop, at least 640×160), and `arranged-windows.png` (clients in
slots, at least 1280×720). One set of real captures, shot to each page's
figcaption instructions at 100% Windows scaling, replaces the placeholder
in every folder. No chat text or personal details in the arranged shot.

Known blocker: every Download button links to
`https://github.com/Jed-Tech/anchor-up/releases/latest`, which returned 404
when checked on 2026-12-20 because no release is published yet. Publish a
release with the Windows ZIP before announcing the page or enabling Pages
for public traffic, or the buttons will dead-end.

## Preview

Open any prototype's `index.html` in a browser. To preview on GitHub Pages,
publish this branch (or the folder) with Pages enabled in the repository
settings; each prototype folder is a static site on its own.
