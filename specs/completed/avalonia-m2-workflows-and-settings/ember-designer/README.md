# Windows overview — Ember Designer variations

Three alternative monitor-card designs for the Windows overview, created in
`specs/completed/avalonia-m2-workflows-and-settings/ember-designer/` from
[windows-overview.html](../windows-overview.html). Open
[archive/index.html](archive/index.html) to compare the archived
variations side by side, or open any file standalone. All are self-contained, simulated-data only, and preserve the
current behaviour: arrangement-order dropdowns (Disabled / 1st / 2nd…),
3-second Identify overlays, clicking a monitor selects it, disabling the last
monitor reports `No monitors enabled.`, and Unavailable → Forget still asks
for confirmation. No live EVE clients are involved.

## Round 2 — fixed tiles, kept DNA (variations 4–7, archived under `archive/`)

Jeff's round-1 picks, folded into every round-2 tile:

- **Fixed tile:** 219px wide, 16:9 glass (≈215 × 121–123px). Many-monitor
  support comes from the window growing/wrapping around fixed tiles up to
  defined maximums (spec 5.1d–e), never from shrinking tiles. Two-up shown.
- **Circled number, top-left** (from Desk) — the one constant anchor.
- **Floating order pill** (from Poster), now compact with bare values:
  `Off / 1st / 2nd` — no long label on the glass; the accessible name is
  still "… anchor order".
- **Lens wake** (from Lens): hover *and* keyboard focus sharpen/fade-in
  non-critical chrome; panes brighten and the split line glows brass.
- **No client-window glyphs:** clean split panes only (the round-1 files
  have been cleaned to match).

|  | 4 · Chin | 5 · Top strip | 6 · Stage | 7 · Lozenge |
|---|---|---|---|---|
| Chrome sits on | bottom bezel band, below glass | top corners at rest; bottom scrim on hover | almost nowhere: mat + under-stand caption | one pill cluster, bottom-left of glass |
| Glass touched by | nothing | top ~35px, hover only | chip + pill corners | chip corner + lozenge |
| Name at rest | in chin, 70% opacity | **absent until hover/focus** | absent until hover/focus | in lozenge, 80% opacity |
| Order pill at rest | in chin, ghosted | top-right, ghosted | bottom-right, ghosted | inside lozenge, solid but quiet |
| Tile footprint | 219 × 162 | 219 × 123 | 219 × 157 on a stage | 219 × 123 |
| Resolution shown | dropped (editor fact) | on hover scrim | on hover caption | dropped (editor fact) |
| Best for | many-monitor scaling | maximum glass, minimal idle | making the diagram feel like a place | one-thumb reach, compact windows |

**Update:** Jeff picked the Top-strip direction. Variation 5 has been
revised accordingly — name + resolution moved from the top scrim down to a
bottom hover scrim, and the number chip now uses Desk's corner-straddling
style (27px circle at −9px/−9px over the frame). The other three round-2
tiles remain as alternatives.

**Variation 8** ([variation-8-topstrip-edit.html](variation-8-topstrip-edit.html))
is variation 5 with learnings from Grok's
[`05-edit-caption.html`](../grok-4.6-high-designer/window-overview/05-edit-caption.html)
folded in — kept from Grok: the centred pencil “Edit” hint fading in on
hover/focus (teaches the click target without permanent chrome), the
“Order” micro-label appearing beside the pill, window title-bar bands at
the top of each pane separated by a dark 2px gap (not a brass rule), the
header copy “Click a screen to edit its layout.”,
and a reserved `min-height` on the status output so messages never shift
the layout. Deliberately not copied: Grok's faint text-line scribbles
inside the panes (same placeholder-glyph territory Jeff rejected in round
1) and his inset square number badge (Desk's straddling circle stays).
Jeff approved this design on 2026-12-17 (with the dark split gap, mixed-case
“Order” cluster fitted right of centre, and no hover lift); the handoff
bundle — HTML plus engineer description — is in
[selected-design/](selected-design/README.md).

**Round-2 recommendation:** if one tile must carry forward, take
**Lozenge (7)** — it is Lens + Poster's pill in a single gesture, everything
is findable at rest, and the empty centre keeps the preview dominant. Take
**Chin (4)** instead if 4-monitor density becomes the priority: it is the
only arrangement whose chrome cost is zero on the glass at *every* tile
count. Top strip (5) is the boldest and Stage (6) the most atmospheric;
both are one hover-pattern away from Lozenge if names-at-rest matter more
than the mock suggests. Full rationale and round-1 history below.

## Monitor configurations review

[configurations.html](configurations.html) demonstrates the selected design
across single landscape, dual landscape, landscape + portrait, wide-screen
(21:9) + landscape, a uniform 2 × 2 grid, a mixed-aspect 2 × 2 grid
(21:9 + portrait over 16:9 + 16:10, tiles centred in their cells), and a
capped 32:9 tile (frame vs letterboxed glass). The adaptation rule it
shows: landscape tiles are height-normalized (123px tall, width = 123 ×
aspect), portrait tiles rotate the canonical tile, chrome drops tiers by
tile width (pill-only + stacked caption when narrow), and the window
grows/wraps around fixed tiles. Settled by Jeff (2026-12-17): portrait keeps
the vertical Halves (Left/Right) split, oversize capping is approved, and
sizing is aspect-ratio only. Also settled: continuous adaptation with
designed caps (not preset-ratio snapping) and centre-aligned mixed-height
rows, since true physical sizes are unknown. Handoff copy bundled in
[selected-design/configurations.html](selected-design/configurations.html)
with the sizing rules documented in
[selected-design/README.md](selected-design/README.md).

## Editor pass — bundled

[editor/editor-takeover.html](editor/editor-takeover.html) is the chosen
full-window draft editor (no rail or breadcrumb; preset above preview;
fill sentences in dropdown rows with no preset counts; Reset size centred
under the pixel input; status left of the Save/Cancel group pinned right,
Save left of Cancel), bundled for handoff as
[selected-design/editor.html](selected-design/editor.html) with the full
editor description in [selected-design/README.md](selected-design/README.md)
(decisions 9–14).

## Settings pass — bundled (modal)

[settings/settings-modal.html](settings/settings-modal.html) is the chosen
Settings design: modal reset confirmations from a single button-only line,
constant-height ~433px Settings view (reserved one-line shortcut feedback
slots;
bare “Enable Logging” checkbox with Open
Settings Folder beside it, tray helpers “Left-click action” / “Right-click
opens the menu”, third tray option “Open Anchor Up App”), and About as its
own rail tab starting at Version 0.1.0 and the project URL as a plain link
(displayed without `https://`; no settings references there). Bundled for handoff as
[selected-design/settings.html](selected-design/settings.html) with the full
Settings description in [selected-design/README.md](selected-design/README.md)
(decisions 15–17).

## Why the current card starves the preview

The current 194 × 109px card stacks, inside the preview area itself:

1. a 32 × 26px number badge,
2. a 7px gap,
3. a full-width 24px name bar,
4. a 32px `Arrangement order` footer row below the preview.

The usable preview ends up ≈ 188 × 71px, of which the number + name occupy
≈ 57px — leaving roughly a **188 × 14px strip** where the split-preset
gradient is actually visible. The fix in all three variations is the same
idea, applied three ways: **nothing structural sits on top of the preview** —
identity and ordering become overlays, captions, or a shared lane. Cards also
widen from 194px to 219px, filling the 452px main column (the current layout
centres 194 + 14 + 194 = 402px and leaves ~25px unused on each side).

|  | Current | 1 · Poster | 2 · Desk | 3 · Lens |
|---|---|---|---|---|
| Card size | 194 × 109 | 219 × 132 | 219 × 123 screen (+ stand/caption) | 219 × 123 (true 16:9) |
| Clear preview | ≈ 188 × 14 visible strip | ≈ 215 × 128 full-bleed | ≈ 215 × 119, 100% unobscured | ≈ 215 × 119 at rest |
| Number | badge **on** preview | ghost numeral in preview sky + “Monitor 1” kicker | brass chip straddling bezel corner (overlaps frame, not panes) | small brass chip, top-left, quiet at rest |
| Name | bar **on** preview | translucent scrim on bottom edge (preview shows through) | caption under the stand, outside the screen | top-left, ≈55% opacity until hover/focus |
| Order control | 32px footer **per card** | floating pill, top-right of preview | **one shared “Fill order” lane** below the diagram | ghost pill bottom-right; “Order” label slides in on hover/focus |
| Disabled state | greyscale + dim | greyscale + rotated “Disabled” stamp | greyscale screen, dimmed lane slot, `—` rank badge | greyscale, dimmed identity |
| Window grows by | — | ≈ +23px tall | ≈ +160px tall (stand + caption + lane) | ≈ +19px tall |
| Main risk | preview buried | pill overlaps sky area on very short (portrait) previews | tallest; lane duplicates names already in captions | discoverability for first-run users |

## The three concepts

### 1 · Poster — “the card is the monitor” ([variation-1-poster.html](archive/variation-1-poster.html))

The preview fills the whole card, edge to edge inside a 2px brass bezel.
The monitor number is a large ghost numeral floating in the preview sky;
the name sits on a gradient scrim along the bottom edge (the preview shows
through it); resolution rides along at the scrim's right end. The order
dropdown becomes a pill floating top-right over empty sky. Hovering lifts
the card and brightens each pane. Disabled monitors get a rubber-stamp
“Disabled”.

This is the safest delight: every control is always visible (no hover-only
affordances), the card reads instantly as “a picture of a monitor”, and the
only thing given up is the per-card footer row.

### 2 · Desk — “controls leave the card; monitors sit on a desk” ([variation-2-desk.html](archive/variation-2-desk.html))

Each monitor is a physical object: screen, little stand, desk shadow, and a
museum-label caption underneath (`1 Dell U2723QE · 2560 × 1440`). The number
chip straddles the bezel corner — over the frame, never over the panes — so
the screen is 100% unobscured. Arrangement order leaves the cards entirely
and becomes a single **Fill order** lane under the diagram: rank badge →
name → dropdown, per monitor, joined by an arrow, with the caption
“Clients fill in this order — independent of left/right position”.

That last move is the conceptual win: spec 5.1b insists physical position
must never *imply* fill priority, and today the dropdown lives on the card,
right under the picture, quietly implying the opposite. The lane makes the
distinction structural. Costs: the window grows ≈160px taller, the selected
monitor's name appears twice (caption + lane), and with 4 monitors the lane
needs to wrap or scroll — worth prototyping at 4-up before committing.

### 3 · Lens — “chrome that appears when you reach for it” ([variation-3-lens.html](archive/variation-3-lens.html))

At rest the card is almost pure preview: clean split panes, a small brass
number chip, the name at ≈55% opacity. Hover **or** keyboard-focus
(`:focus-within`) and the card wakes up — panes brighten, the centre split
line glows brass, the name sharpens, and an “Order” label slides in beside
the pill. The pill itself
is a ghost at rest and solid on hover/focus.

This gives the most preview and the nicest interaction feel, and it maps
cleanly to Avalonia (`:pointerover` / `:focus-within` styles). The risk is
purely discoverability: a first-run user may not notice the dimmed pill is
a dropdown. The `aria-label`s and focus behaviour are correct in the mock,
but “correct” and “obvious” are different things.

## Recommendation

**Ship Poster (1) as the default, and borrow Lens's wake-up for its order
pill** — pill at ≈70% opacity at rest, full brass on `:pointerover` and
`:focus-within`, with the “Order” micro-label. That keeps every control
discoverable, keeps the window within ≈25px of today's height, and still
delights. Desk's Fill-order lane is the best *idea* of the three if the
window can afford the height — consider it seriously for the 4-monitor
layout, where per-card footers cost the most.

## Avalonia mapping notes (for Task 1 / Task 3)

- **Poster:** `Grid` per card — preview `Button` fills the cell; scrim is a
  `Border` with a translucent bottom gradient (Avalonia has no backdrop
  blur; use a solid `ARGB` colour ≈ `#D914100D`); ghost numeral is a
  `TextBlock` at low opacity; order pill is a `ComboBox` in the top-right
  cell. Keep the existing automation IDs / accessible names on the ComboBox.
- **Desk:** screen `Button` + caption `TextBlock`s in a `StackPanel`; the
  lane is a `Border` with an `ItemsControl` of rank/name/ComboBox rows.
  The duplicated accessible name (caption vs lane) already exists in
  today's mock (card button vs select) — keep them distinct
  (`Edit …` vs `… arrangement order`).
- **Lens:** `:pointerover` and `:focus-within` styles drive opacity and
  the split-line brush; the preview button itself must **not** contain the
  ComboBox (nested interactives) — sibling overlay, exactly as mocked.
- All three: respect `prefers-reduced-motion` equivalents (disable the
  lift/wake transitions), and re-check at 200% scaling and high contrast —
  ghost numerals and 55%-opacity pills are the first things to verify.

## Questions for Jeff

1. **Window size:** all three widen cards to fill the current 584px shell
   (219px each) instead of growing the window. Is 584px still the right
   default width for two monitors, or should the shell grow and cards stay
   proportionally larger (e.g. true 16:9 at 256px wide)?
2. **Discoverability appetite:** is Lens's hover/focus chrome acceptable as
   the shipped default, or do you want every control always fully visible
   (Poster) with wake-up effects as enhancement only? My recommendation
   above assumes the latter; Desk is the alternative if you'd rather move
   ordering out of the cards altogether.

## Assumptions made

- Shell, sidebar, header copy, Identify, and Unavailable/Forget behaviour
  stay exactly as in the current mock; only the monitor cards (and, in
  Desk, the new lane) change.
- The preview panes illustrate the `Halves (Left/Right)` preset as clean
  split glass (round 2 removed the placeholder client-window squares);
  in the real UI the outlines come from the M1 projection, not literals.
- Round-2 answers from Jeff: fixed-size tiles (window grows/wraps around
  them up to defined maximums, two-up for now); Lens-style hover wake is
  acceptable for non-critical chrome.
- Resolution text (e.g. `2560 × 1440`) is shown as a caption/overlay extra;
  drop it if you want strict parity with today's card contents.
- Names shown: Dell U2723QE (monitor 1), ASUS ProArt PA279CV (monitor 2),
  LG 27GL850 unavailable — same as the current mock. Desk's lane shortens
  the ASUS name to “ASUS PA279CV” to fit the slot; flag if that's unwanted.
