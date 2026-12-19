# Selected design — Windows overview, single-monitor editor & settings (handoff bundle)

**Bundle contents**

- `windows-overview.html` — the chosen design as a self-contained HTML mock
  (byte-identical copy of `../variation-8-topstrip-edit.html` as of
  2026-12-17). Open it in any browser; it is interactive but uses simulated
  displays only.
- `configurations.html` — the configuration review: the same tile design
  demonstrated across seven monitor arrangements (single, dual,
  landscape+portrait, ultrawide+landscape, uniform 2×2, mixed-aspect 2×2,
  capped 32:9).
  Byte-identical copy of `../configurations.html`. Sizing rules below.
- `sizing-limits.html` — Task 1 sizing decision (§5.1q, decision 19; approved
  by Jeff 2026-12-18): automatic window ceilings, per-view baselines, and
  small-work-area behaviour, demonstrated interactively across the
  configurations above plus editor and small-work-area stress cases.
- `editor.html` — the chosen single-monitor draft editor as a self-contained
  HTML mock (full-window takeover variant; byte-identical copy of
  `../editor/editor-takeover.html` as of 2026-12-18). Interactive; simulated
  monitor only. Editor description below.
- `settings.html` — the chosen Settings tab + About tab as a self-contained
  HTML mock (modal reset confirmations; byte-identical copy of
  `../settings/settings-modal.html` as of 2026-12-18). Interactive; the
  shortcut recorder takes real key presses. Settings description below.
- This file — description of the design for implementation.

**Provenance:** Ember Designer round 2, variation 5 (“Top strip”, revised)
plus learnings from `../../grok-4.6-high-designer/window-overview/05-edit-caption.html`,
then tuned by Jeff over several passes (see *Decisions log*). The editor
followed the same path, tuned over several passes with Jeff. The Settings
pass followed: tuned with Jeff over several passes — compact height,
About as its own tab, modal reset confirmations (decisions 15–17).
Spec context:
[avalonia-m2-workflows-and-settings_spec.md](../../avalonia-m2-workflows-and-settings_spec.md)
§5.1b (overview diagram), §5.1c (editor), §5.1d–e (sizing), §5.1f–n (editor
controls/preview), §5.1o (Identify), §5.1p (disconnect while editing),
§5.2c (resets), §5.5a–g (tray/shortcuts/startup/About), §5.8a–b (logging).

---

## One-paragraph summary

Each monitor is a tile whose **frame derives from aspect ratio** (219 × 123px
for the 16:9 reference; see *Configurations & tile sizing*) showing a clean
split-pane preview of its preset. At rest the glass carries almost nothing:
a circled monitor-number chip straddling the top-left corner and a ghosted,
compact anchor-order dropdown at the top-right. Everything else — the
“Order” label, a centred pencil **Edit** hint, and the name/resolution
caption along the bottom edge — fades in only on hover or keyboard focus.
The window grows/wraps around tiles up to defined maximums as monitor
counts/aspects grow; frames never shrink to fit (glass letterboxes only past
the caps). Two monitors are shown in the mock.

## Tile anatomy (top → bottom, outside → in)

```
        ┌─╮ 27px #392f28 circle, 1.5px #d4a15e ring, straddles corner at (−9,−9)
   ╭────┴──────────────────────────────────────────────╮
   │ ┌─title bar─┐ ┌─title────── Order [1st ▾] ───────┐ │  ← order cluster top-right,
   │ │           ▏ │                                │ │    ≈93px wide, entirely right
   │ │   pane L  ▏ │           pane R               │ │    of the centre split;
   │ │  (gradient) 2px dark gap (#1c1916) (gradient)│ │    label+pill wake on hover
   │ │           ▏ │      ✎ Edit  ← centred hint,   │ │
   │ │           ▏ │        hover/focus only        │ │
   │ └───────────┘ └────────────────────────────────┘ │
   │      Dell U2723QE                2560 × 1440     │  ← bottom scrim caption,
   ╰──────────────────────────────────────────────────╯    hover/focus only
     2px #af8963 bezel, 8px radius, 219 × 123 fixed
```

| Element | Spec |
|---|---|
| Tile | 219 × 123px fixed (border-box). 2px solid `#af8963` bezel, 8px radius, bg `#24201d`. Hover/focus-within: border `#d4a15e` + shadow `0 10px 24px rgba(0,0,0,.45)`. **No hover transform** (lift removed by Jeff). Container: flex-wrap, 14px gap, centred; 10px top padding so the corner chip has clearance. |
| Screen | Inner clip (radius 8) holding the clickable glass button. Panes: 2 columns, **2px gap on `#1c1916`** (dark split — deliberately *not* a brass rule). Left pane `linear-gradient(150deg,#6b5546,#46362c)`, right `linear-gradient(150deg,#5d4940,#3c2f28)`. Hover/focus: panes brighten (1.13 / 1.11). No client-window glyphs/squares inside panes. |
| Pane title bars | 9px band atop each pane, `#3d352e` with 1px `rgba(212,161,94,.18)` bottom border — makes each pane read as a little app window. (A flip of bar/body colours was tried and reverted; keep as documented here.) |
| Number chip | 27px circle at `top:-9px; left:-9px` (straddles the corner, over the frame — the Desk style Jeff preferred), z-index above glass/pill. Bg `#392f28`, 1.5px `#d4a15e` ring, 13px bold `#f2efeb`, shadow `0 3px 8px rgba(0,0,0,.4)`, `pointer-events:none`, `aria-hidden` (the glass button's label carries identity). |
| Order cluster | Top-right (`top:8px; right:8px`), flex row, 5px gap. **Label** “Order”: 11.5px/600 **mixed case** `#e8ddcb` with text shadow; opacity 0 → 1 on hover/focus-within. **Pill** (`<select>`): 58 × 25px, radius 999, 11.5px/600, bg `rgba(24,19,16,.55)`, border `rgba(212,161,94,.5)`, opacity .6 at rest → 1 on hover/focus-within (bg .88, solid brass border). Values are bare: `Off`, `1st`, `2nd`, … Accessible name: “\<monitor name\> anchor order”. The cluster fits to the right of the split on the reference tile. It may cross internal pane dividers on smaller tiles. |
| Edit hint | Centred (`left/top:50%`), pencil SVG (13px, stroke = currentColor) + “Edit”, 12px/600 brass `#d4a15e`, text-shadow for legibility. Opacity 0 + `scale(.96)` → opacity 1 + `scale(1)` on hover/focus-within. `pointer-events:none`. Teaches that clicking opens the editor. Hidden entirely when the monitor is Off. |
| Bottom caption | Scrim across the bottom: `linear-gradient(transparent, rgba(20,16,13,.85))`, padding 26/10/9. Name left (12.5px/600 `#f5f1ec`, ellipsis), resolution right (11px `#d8cbb8`). Opacity 0 + `translateY(4px)` → 1/0 on hover/focus-within. `pointer-events:none`. |
| Shell | Unchanged 584px warm-industrial shell: sidebar 100px (Clients / **Windows** / Settings / About — fourth rail item
added by the settings pass, see *Settings tab & About*), header 60px reading **“Click a screen to edit its layout.”** + Identify button. Status `output` reserves `min-height:1.2em` so messages never shift layout below. Unavailable/Forget block unchanged. |

## Behaviour & states

- **Hover / keyboard focus (either wakes the same chrome):** border + shadow,
  pane brightening, “Order” label in, pill solid, centred Edit hint in,
  bottom caption (name + resolution) in. At rest only chip + ghost pill show.
- **Click glass:** opens the monitor editor (mock just reports selection).
  The order pill is a sibling overlay, never nested inside the glass button.
- **Order change:** immediate (no editor), ranks stay unique/consecutive,
  values rebuild as `Off/1st/2nd…` (spec 5.1b/5.6a). Demo data: Dell = 1st,
  ASUS = 2nd. Setting a monitor to **Off**: panes greyscale at 50% opacity,
  chip/name/pill muted, Edit hint suppressed; the tile remains clickable to
  re-edit (disabling preserves preset/size — spec 5.1b). Disabling the last
  monitor reports “No monitors enabled.”
- **Identify:** section gets `.show` for 3s; each tile is covered by a solid
  `#211d19` overlay with a 64px number (z-above all tile chrome,
  `pointer-events:none`). In the real app this becomes the non-focusing,
  click-through overlay windows of spec 5.1o (mirrors share a number,
  disabled included) — the mock overlays inside the tile only.
- **Unavailable:** collapsed `Unavailable monitors (1)` with two-step
  Forget (mock hides the section on confirm; real 180-day flow per 5.7g–i).
- **Motion:** all transitions ~0.2–0.3s; `@media (prefers-reduced-motion:
  reduce)` disables them (the hint keeps its centring transform).

## Type & palette

Segoe UI throughout; warm industrial only (no cool/neon). Key colours:
brass `#d4a15e`, brass-dim `#a98a68`, bezel `#af8963`, chip bg `#392f28`,
split gap `#1c1916`, title bar `#3d352e`, scrim ink `rgba(20,16,13,.85)`,
text `#f2efeb`, focus ring 2px `#bda78b` offset 1px.

## Avalonia implementation notes

- Build the tile as a `Grid` with layered children (ZIndex): clipped screen
  `Button` (panes as two `Border`s with the gradient brushes + a 2px gap
  column) → bottom caption `Border` (gradient) → Edit hint `TextBlock` →
  order cluster (`StackPanel`: label `TextBlock` + `ComboBox` pill) →
  number chip `Border` (corner 50%, negative margins) → Identify overlay.
  The real preview panes/outlines come from the M1 projection, not literals.
- Wake behaviour = `:pointerover` **and** `:focus-within` styles mirroring
  the CSS above (opacity/brush changes only — **no `RenderTransform`
  translation** on hover; Jeff removed the lift). The `ComboBox` must be a
  sibling of the glass button, not a child (nested interactives).
- Keep stable AutomationIds and accessible names per spec constraints
  (glass: “Edit \<monitor name\>”; combo: “\<monitor name\> anchor order”;
  chip/hint `aria-hidden` equivalents are not focusable elements).
- Verify at 200% scaling and high contrast: first things to check are the
  ghost pill at 60% opacity and the mixed-case “Order” label contrast over
  the lightest pane gradient.
- Many monitors / other aspects: tile frames derive **continuously from
  aspect ratio with designed caps** (landscape: height 123, width clamped
  150–320px; portrait symmetric; glass letterboxed at true aspect when
  clamped) — see decision 8. The diagram container wraps/grows to fit tiles
  up to the window's defined maximum logical size with per-axis scrolling
  beyond it (5.1d–e); tiles never shrink to fit. Mixed-height rows are
  centre-aligned. Physical placement follows the display projection; the
  mock's wrapping row only demonstrates “fixed tile class, growing window”.

## Configurations & tile sizing (`configurations.html`)

How tiles adapt beyond the reference two-monitor layout. This is decision 8
below, demonstrated live in `configurations.html` (hover, order dropdowns
and Identify all work per window; tiles there are generated from monitor
data, as the real diagram will be fed by the projection).

**Sizing rule (continuous, with designed caps)**

- Landscape-class (aspect ≥ 1): frame height **123px**, frame width =
  `clamp(123 × aspect, 150, 320)` — 16:9 → 219, 16:10 → 197, 21:9 → 294,
  32:9 → capped at 320.
- Portrait-class (aspect < 1): frame width **123px**, frame height =
  `clamp(123 ÷ aspect, 150, 320)` — 9:16 → 219 tall, 3:4 → 164 tall.
- The **glass** (panes) is the largest aspect-true rectangle centred in the
  frame; when capping bites it letterboxes (32:9 → 320 × 90 glass inside
  the 320 × 123 frame) while frame/chrome anchors stay put. Aspect ratio
  only — true physical size is unknown, so no relative-size scaling.
- **Chrome tiers by frame width:** ≥180px = full tier (“Order” word + pill,
  single-line caption);
  116–179px = narrow tier (pill only — no “Order” word — and the bottom
  caption stacks name over resolution). The stacked name keeps its natural
  width and may paint past the frame's right edge on hover (see
  configuration 3, monitor 2); that measured extent is reserved in the
  tile's minimum layout area (added to spacing), so it can never overlap
  the monitor to the right. The caps above guarantee frames
  are never narrower than 123px. The 27px number chip, Edit hint, title
  bars and dark split gap are size-independent overlays.
- **Minimum layout area per monitor.** The dimensions above size the visible
  frame. Labels can extend beyond any edge. Before placing monitors, measure
  the combined bounds of each frame, number chip, labels and controls across
  resting, hover and keyboard focus states. Reserve that area even when labels
  are hidden. Include overhang on each side when spacing rows and columns and
  sizing the scrollable diagram. Keep the frame size and position stable as
  labels appear. Measured minimums for this design: **9px top/left** (number
  chip; the glass focus ring is inset inside the frame, so it adds 0 and
  cannot be clipped by the screen clip), **0px right/bottom** normally, plus
  the measured narrow-tier caption overflow on the right when present.
  Inter-tile spacing must cover the facing extents (≥9px from a neighbour's
  chip, more with caption reserve); the mocks' 14px gaps satisfy this.
- **Alignment:** centre-aligned (rows and grid cells) — without true
  physical sizes the diagram must not imply desk-line precision.
- **Window growth:** the shell widens/tallens to the diagram bounds
  (mock: 584 default → 659 ultrawide pair, 637 mixed 2×2); beyond the
  defined maximum logical size it scrolls per-axis (5.1d–e). Tiles never
  shrink to fit. The maximums and small-work-area clamp are settled in
  *Configurations & tile sizing* decision 19 / spec §5.1q.

**Scenarios demonstrated** (numbering = physical reading order; anchor
ranks always remain independent):

| # | Arrangement | Tiles | Window |
|---|---|---|---|
| 1 | Single landscape | 219 × 123, centred | 584 (default two-up width) |
| 2 | Dual landscape | 2 × (219 × 123) | 584 (reference design) |
| 3 | Landscape + portrait | 219 × 123 + 123 × 219 (narrow tier, vertical split) | 584 |
| 4 | Wide screen + landscape | 294 × 123 (21:9) + 219 × 123, height-matched | 659 |
| 5 | Four monitors, 2 × 2 | 4 × (219 × 123) grid | 584, taller |
| 6 | Four monitors, 2 × 2 mixed aspects | 21:9 294 × 123 + portrait 123 × 219 over 16:9 219 × 123 + 16:10 197 × 123; columns size to widest tile (diagram 505 × 356) | 637 |
| 7 | Oversize 32:9, capped | frame 320 × 123 (cap), glass 320 × 90 letterboxed at true aspect | 584 |

## Single-monitor editor (`editor.html`)

The draft editor that replaces the overview when a monitor tile is
activated: a **full-window takeover** at the unified 584px width (decision
14) — no sidebar, no breadcrumb. Simulated monitor (Dell U2723QE,
2560 × 1440 landscape / 1440 × 2560 portrait via demo switches *outside*
the window in the mock). Everything below describes the takeover design.

**Layout, top → bottom** (content width 552px at the 584px shell, 16px
side margins):

- Header: 27px number chip + monitor name (16px/600) + “Monitor 1 · W × H”
  meta; brass **Unsaved changes** pill at right, shown only when the draft
  differs from the entry snapshot.
- Disconnect banner (only while disconnected): left-brass-bar panel,
  “Monitor disconnected. Reconnect to save your changes.”
- **Preset** dropdown, above the preview: label + full-width button
  (56 × 34 glyph, preset name, chevron). Popup rows are glyph + name +
  fill sentence (table below) — **no counts anywhere**; the popup scrolls
  and overlays the preview, never shifting layout.
- Enlarged preview: 2px `#af8963` stage on `#1c1916`, natural-size preset
  outlines with title-bar bands, z-order = fill order (later slots on
  top), unnumbered. Landscape fills the content width at 16:9; portrait
  is a centred 9:16 stage. No divider line below the preview.
- Size rows (grid `86px 1fr 92px`, gap 10): axis label + kind sublabel
  (“split axis” / “tile axis”) | slider (step 10px) + range note (“640 –
  2550px”) | numeric pixel input (68px, step 1) + “px”. Adjustable range
  per axis: floor 640 × 480 up to extent − 10px. A fixed axis renders a
  muted readout instead (“Full height · 1440px (not adjustable)”).
- Bottom controls row (same grid template): **# of clients** stepper at
  the far left (label + column “per column” wording for Halves-tiled;
  tiled presets only) · **Reset size** ghost button in the numeric
  column, horizontally centred on the 68px pixel input above it and
  bottom-aligned with the row.
- Footer: 1px divider with **even 8px spacing on both sides** (Reset
  bottom → line → Save top are equidistant). Status text flexes across
  the left, right-aligned against the button group, and collapses when
  empty (no reserved blank line; idle bottom inset 14px equals the
  header's top inset). Buttons pinned right in Windows order: brass
  **Save** immediately left of **Cancel** (tab order Save → Cancel).
  Messages: saved/cancelled confirmations, failed-save error
  (`#e8a48a`), disconnect/reconnect notices — one line at 552px for all
  current messages; longer text wraps within the footer row.

**Presets** (dropdown order; glyphs are schematic partitions at default
count, the preview uses real natural geometry — M1 §4.1a: split axis
52.5%, tile axis 80%, preferred minimums 1040 × 739, fixed axis = full
extent; default preset is Halves (Left/Right)):

| Preset | Axes W × H | Fill sentence (dropdown row) |
|---|---|---|
| Full | fixed × fixed | Fills the whole monitor. |
| Halves (up/down) | fixed × split | Fills top, then bottom. |
| Halves (Left/Right) | split × fixed | Fills left, then right. |
| Corners | split × split | Fills top-left, top-right, bottom-left, then bottom-right. |
| Tiled horizontally | tile × fixed | Fills left to right. |
| Tiled vertically | fixed × tile | Fills top to bottom. |
| Tiled diagonally | tile × tile | Fills top-left to bottom-right. |
| Halves (tiled left then right) | split × tile | Fills the left column top to bottom, then the right column. |

**Draft behaviour**

- Edits (slider, numeric, preset, count) re-render the preview only —
  nothing commits and no clients move until Save. The dirty pill tracks
  draft ≠ entry snapshot.
- Preset switch applies natural sizes on the new preset's adjustable
  axes; hidden axes keep their draft values and count is preserved.
  Count changes spacing only, never window size. Reset size restores
  natural sizes on adjustable axes, silently.
- Cancel restores the entry snapshot exactly. Failed Save shows the
  error inline left of the buttons, keeps the draft, editor stays open.
- On disconnect (§5.1p), show the banner, preserve the draft, and freeze the
  last preview in greyscale. Lock the preset dropdown, sliders, numeric inputs,
  count stepper, Reset size, Save, and Save and exit. Keep Cancel and Discard
  and exit available. Restore editing and saving only on a unique match for
  the original bounds and coordinate space. Never auto-save on reconnect.
- More clients than positions: the engine repeats and stacks in fill
  order (M1 §4.2–4.4). Behaviour only — the UI shows no preset client
  counts (decision 10).

**Avalonia implementation notes (editor)**

- One persistent `Slider` per adjustable axis bound to the draft: dragging
  updates the preview and the numeric twin live. **Do not rebuild the
  controls on value change** (the HTML mock's early slider flicker was
  exactly that artifact). The numeric box commits on Enter/blur, clamped
  to the axis range, and is never overwritten while focused/typing.
  Slider step 10px, numeric step 1px, arrow keys = one step. No tick marks.
- Preset dropdown: custom popup rows (glyph grid + name + fill line);
  glyphs are static schema icons, preview outlines come from the M1
  projection with z-order = fill order.
- Status is a live region. Verify at 200% scaling: footer status wrap,
  Reset centering under the pixel input, dropdown row text, and the
  14px top/bottom inset symmetry.

## Settings tab & About (`settings.html`)

Layout top → bottom in the 584px selected shell (the rail gains a fourth
item, **About**, after Settings; the Settings view is ~433px tall in the
mock at a constant height in every state (decision 18) — comfortably
inside the 800px main window):

- **Global shortcuts:** Arrange all / Arrange new recorder fields (30px)
  with × clear buttons. Click to record (“Press shortcut…”, pulsing brass
  border); Escape or clicking away cancels with the previous chord intact;
  chords must be distinct and need Ctrl/Alt with a key (or a single F-key),
  errors inline while still listening; × clears to “Not set”, whereupon the button becomes a ↺ reset button
  restoring the default chord (Ctrl+Alt+A / Ctrl+Alt+N; inline error if the
  other shortcut currently uses that chord).
  No descriptions under the labels. Feedback (unavailable note or recorder
  error, texts kept to one line) occupies a reserved one-line slot under
  each field — error takes precedence over the note — so the view height
  never changes (decision 18). Spacing elsewhere was tightened to pay for
  the slots, keeping the view compact.
- **Tray & startup:** “Default tray action” dropdown (Arrange all /
  Arrange new / **Open Anchor Up App**) with “Left-click action” helper
  under the label and “Right-click opens the menu” helper under the
  dropdown; “Start Anchor Up with Windows” checkbox alone (no row label).
- **Logging:** bare “Enable Logging” checkbox — no explanation text, no
  logs path, no Open logs folder button (Jeff decision; spec §5.8 amended
  to match). Beside it on the same line (saving vertical space) sits a
  ghost **“Open Settings Folder”** button (opens the folder holding
  `settings.json`).
- **Resets:** both resets share one button-only line — “Reset monitor
  layouts…” / “Reset application settings…” (no label-plus-button
  duplication). Confirmations are **modal dialogs** over the window
  (decision 15): title + consequences body + Cancel / danger confirm;
  focus starts on Cancel, Escape or scrim click cancels, focus returns to
  the invoking button.
- **About tab:** Version first (starts at **0.1.0**) and the project URL as
  a straightforward link — displayed as `github.com/Jed-Tech/anchor-up`
  (no `https://` prefix shown; the href is the full URL) opening the GitHub
  project README in the external browser, with no helper text. No settings
  references of any kind on this tab.
- **Immediate save everywhere** (no Save button): a failed edit rolls back
  to its previous value/behaviour with the error shown (inline on the
  shortcut field, status line otherwise). Startup shortcut conflicts are
  distinct from failed saves: the saved chord is kept, the field is marked
  unavailable (dashed) with an explanatory note, the other shortcut is
  unaffected.
- **Helper text unified at 11.5px** muted: label helpers (“Left-click
  action”), the dropdown helper, and recorder error/note lines all match.
- Resetting application settings in the mock really restores
  chords/tray/startup/logging to defaults, so the dialog can be exercised
  end-to-end.

## Decisions log (Jeff, 2026-12-17–18)

1. Fixed-size monitor tiles; window grows to fit up to defined maximums.
   “Lens-style” hover wake is acceptable for non-critical chrome.
2. Chosen base: variation 5 Top Strip; name + resolution moved from the top
   to a **bottom** scrim; Poster's floating pill kept; Desk's corner-straddle
   circled number preferred over inset chips.
3. Grok `05-edit-caption` learnings folded in: centred pencil Edit hint,
   hover “Order” label, pane title bars, header copy, reserved status height.
   His text-line pane scribbles and square badge were not taken.
4. Split between EVE panes is Grok's **dark 2px gap**, not a brass line.
5. Use mixed case for “Order”. The reference layout places the controls
   right of centre. Labels may cross internal dividers and frame edges
   within the space reserved for that monitor.
6. Hover lift (`translateY(-2px)`) removed — border/shadow response only.
7. Title-bar/body colour flip tried and reverted — dark bar on gradient body.
8. Tile adaptation across aspect ratios (configuration review,
   `../configurations.html`): **continuous with designed caps** — no
   preset-ratio snapping in the overview (presets belong to editor
   illustrations later). Caps: landscape width 150–320px at 123px height,
   portrait symmetric; glass letterboxed at true aspect when clamped.
   Sizing uses aspect ratio only (true physical size unknown). Mixed-height
   rows are centre-aligned for the same reason. Portrait keeps the vertical
   Halves (Left/Right) split.
9. Editor navigation: **full-window takeover** selected (no sidebar, no
   breadcrumb; Save/Cancel in the bottom footer are the exits). Spec §5.1c
   amended to match.
10. Editor layout polish: preset dropdown moved above the preview (below
    the monitor header) to use space better; fill-order sentences moved
    into the dropdown rows (no line under the preview); **preset counts
    dropped entirely** — no “1 window / 2 windows / 1–16” labels anywhere
    in the editor, so fixed presets never imply a client limit. The
    “Extra clients…” note was later removed as well (decision 12).
11. Editor status placement: status text sits left of the Save/Cancel
    group and collapses when empty (no reserved blank line — idle bottom
    inset equals the 14px top inset). The group is pinned right in
    Windows order: **Save immediately left of Cancel**.
12. Reset size regrouped: stepper (# of clients) justified to the far
    left; Reset size sits in the pixel-input column, horizontally centred
    on the input box above it — ending its visual association with the
    client-count stepper. The “Extra clients…” label is gone.
13. Divider above the size controls removed (the preview's own border
    separates the sections). The footer divider is evenly spaced: 8px
    from Reset size above to 8px to Save below.
14. **Unified 584px default width for all M2 windows** (spec §5.1d–e):
    the tabbed main window shrinks from the M1 840px default to 584px,
    matching the overview, editor, and arrange dialog so switching views
    never changes width. Overview growth past 584px for wide layouts
    remains allowed under the §5.1d–e limits.
15. **Modal reset confirmations chosen.** Resets are
    button-only on one line (“Reset monitor layouts…” / “Reset
    application settings…”) — no separate labels; the confirmations spell
    out the consequences, and dialog focus starts on Cancel.
16. **Settings height compacting + About tab:** About moved out of Settings
    into its own rail tab (Clients / Windows / Settings / About); Version
    starts at 0.1.0 and the project URL shows as a plain link
    (`github.com/Jed-Tech/anchor-up`, no `https://` prefix, no helper
    text); About carries no settings references. Logging is a bare “Enable Logging”
    checkbox (no explanation, path, or Open logs folder button — spec §5.8
    amended); “Open Settings Folder” sits beside the checkbox in the
    Settings tab’s Logging section, saving a line. Tray helpers read “Left-click action” / “Right-click opens
    the menu”; the third tray option is “Open Anchor Up App”.
17. **Helper text unified at 11.5px** across label helpers, the dropdown
    helper, and recorder feedback lines. (The About project link carries no
    helper text — it shows the URL itself, without the `https://` prefix.)

18. **Fixed Settings height, kept compact:** shortcut feedback (unavailable-
    conflict note and recorder errors) lives in a reserved **one-line** slot
    under each field — recorder error takes precedence over the unavailable
    note, and all feedback texts are kept to one line (e.g. “Unavailable
    right now — saved shortcut kept.”, “Needs Ctrl/Alt or an F-key. Esc
    cancels.”). Spacing elsewhere was tightened to pay for the slots, so
   the view is one constant height (433px in the mock; Jeff's pre-fix
   measures were 425px default → 465px with conflict) in default,
   conflict, and error states — verified equal in all three. The healthy
   row's empty slot is the accepted cost of stability; the bottom status
   line still collapses when empty (transient messages only).

19. **Automatic sizing limits + small-work-area behaviour** (spec §5.1q; demo
    `sizing-limits.html`) — approved by Jeff, 2026-12-18. "Work area" = the
    monitor's usable rectangle excluding taskbar/app bars. Rule:
    Clients and About share 584 × 166. Settings uses 584 × 433. Windows
    adds 132 × 155 to diagram bounds with a 584 width floor. The editor
    inherits the Windows width and derives height from its preview and controls.
    Per axis, the minimum is `min(desired, automatic ceiling, work area)`
    with automatic ceilings of 1120 × 800. Use the larger of the view minimum
    and the user's preferred dimension, limited to the work area. Only manual
    resizing updates the shared session preference, and only on changed axes.
    Maximization takes precedence until restored. Tiles never shrink.
    Editor stage flexes (true aspect, portrait cap 452, floor 180) before the
    middle scrolls with header/footer pinned; uniform size-row height and
    always-reserved stepper row keep preset switches from resizing the
    window. On work areas under
    584 wide, Settings/Editor scroll horizontally instead of restacking.

## Original design acceptance checklist

These are the designer's review prompts. See the [M2 execution record](../../plan.md)
for the checks performed and the scope of the evidence.

- [ ] Tile frames derive from aspect per the sizing rule (219 × 123 for
      16:9); adding monitors/aspects grows/wraps/widens the diagram — frames
      never shrink to fit the window (glass letterboxes only past caps).
- [ ] At rest: chip straddles top-left corner; ghost pill top-right; glass
      otherwise bare (no name, no caption, no hint).
- [ ] Hover **and** Tab-focus each wake: Order label, solid pill, Edit hint,
      bottom name + resolution — with zero layout shift (no movement).
- [ ] Focus one monitor with the keyboard and hover over a neighbour.
      Both sets of labels may extend outside their frames without covering
      the other monitor, its labels or its controls. Check both horizontal
      and vertical neighbours, including narrow frames at 200% scaling.
- [ ] Changing order is immediate, ranks unique/consecutive; Off greys the
      glass, hides the hint, keeps the tile editable.
- [ ] Identify shows 3s solid number overlays, no focus theft (real impl).
- [ ] No arrangement commands issued by any hover/click/order interaction.
- [ ] All seven `configurations.html` scenarios render with the sizing rule
      above (caps letterbox the glass; narrow tier on portrait; mixed 2×2
      widens the window instead of squeezing tiles).
- [ ] Editor is a full-window takeover at 584px: header (chip, name,
      resolution, dirty pill), preset dropdown above the preview, no
      sidebar/breadcrumb/divider under the preview.
- [ ] Preset dropdown rows show glyph + name + fill sentence and **no
      counts**; tiled presets reveal the # of clients stepper (per-column
      wording for Halves-tiled), fixed presets show none.
- [ ] Draft isolation: slider/numeric/preset/count edits only re-render
      the preview; dirty pill tracks divergence from entry; Cancel
      restores entry exactly; failed Save keeps the draft with the error
      inline left of the buttons.
- [ ] Preset switch applies natural sizes on adjustable axes only
      (hidden axes and count preserved); count changes spacing only;
      Reset size restores natural adjustable sizes silently.
- [ ] Slider drags smoothly with live preview (controls are never rebuilt
      mid-drag); numeric commits clamped on Enter/blur and is never
      overwritten while typing; fixed axes show readouts, not controls.
- [ ] Footer: status left of the group, collapses when empty; Save
      immediately left of Cancel, both flush right; bottom inset equals
      the header's top inset; Reset size centred under the pixel input
      with even 8px spacing around the footer divider.
- [ ] Disconnect with unsaved edits. Verify the banner, frozen preview,
      locked editing and save actions, and active Cancel and discard actions.
      Reusing the monitor number alone must leave controls locked. An exact,
      unique return restores the unchanged draft without auto-saving.
- [ ] Settings at 584px: Shortcuts / Tray & startup / Logging / Resets with
      recorder fields, tray dropdown (helpers “Left-click action” /
      “Right-click opens the menu”; third option “Open Anchor Up App”),
      bare startup checkbox and Enable Logging checkbox with the Open
      Settings Folder ghost button beside it on the same line, single
      button-only resets line. No other
      descriptions or explanations.
- [ ] Recorder: click a field and press a chord to commit immediately;
      Escape/click-away cancels; invalid keys (typing key without Ctrl/Alt
      and not an F-key) and duplicate chords error inline and keep
      listening; × clears to “Not set” and becomes a ↺ reset button
      restoring the default chord (inline error if the other shortcut uses
      that chord).
- [ ] Immediate save: every Settings edit persists at once; a failed save
      rolls back to the previous value/behaviour with an error shown. A
      startup-conflicted shortcut keeps its saved chord with unavailable
      treatment + note; the other shortcut is unaffected. View height is
      identical in default, conflict, and error states (reserved one-line
      feedback slots).
- [ ] Resets confirm modally: focus starts on Cancel; Escape/scrim cancels
      and restores focus to the invoking button; confirming runs only that
      reset (layouts vs app settings independent; neither moves clients).
- [ ] About tab (4th rail item): Version first (0.1.0 at start) and the
      project URL displayed as `github.com/Jed-Tech/anchor-up` (no
      `https://` shown, no helper text) opens the GitHub README externally;
      no settings references anywhere on About.
- [ ] All helper texts render at unified 11.5px muted; verify at 200%
      scaling (tray helpers, recorder error/note lines).
- [ ] **§5.1q sizing limits:** automatic sizes clamp to
      `min(desired, 1120 × 800, work area)` with the 584 width floor; tiles
      never shrink (diagram scrolls per-axis). A manual resize on one view
      preserves other views' minimums. Returning restores the user's preferred
      size within work-area limits. Editor stage flexes to its 180px floor before
      its middle scrolls (header/footer pinned). Preset switches keep the same size.
