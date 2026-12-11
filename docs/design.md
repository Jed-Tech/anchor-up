# Eve Window Arranger — design reference

Implement the approved Clients screen and left navigation in the existing AutoHotkey v2 application. The approved visual reference is [the warm industrial Clients mockup](../output/clients-concepts/05-warm-industrial-three-tabs.png). This written specification supplies deterministic implementation values where the generated image is approximate. It takes precedence over incidental image texture, antialiasing, and slight gradients caused by image generation.

This document is the ongoing design reference as the app develops. The currently approved foundation covers Clients and the navigation shell; add future screen specifications here after their designs are agreed upon.

## Approved scope

- Standard Windows title bar titled **Eve Window Arranger**, existing four-panel app icon, and standard minimize, maximize, close controls.
- Left navigation in this order: **Clients**, **Windows**, **Settings**. Clients is initially active.
- Clients content: live client count, primary **Arrange all clients**, secondary **Arrange new clients**, concise status feedback, conditional **Cancel**, and **Hide to tray**.
- Implement navigation chrome and the Clients screen only. Windows and Settings have no designed content yet. Keep any existing configuration functionality internally; do not invent settings or monitor controls for this screen. If tab selection is wired, those two destinations may contain empty content surfaces pending their separate design.
- No client names, lists, tables, cards, assignments, monitor diagrams, additional statistics, toolbar, new headings, default-action dropdown, or extra controls in Clients.
- No automatic arrangement on launch, tab selection, count refresh, or window activation.

## Geometry and sizing

All dimensions below are logical pixels at 96 DPI; font sizes are points. Scale geometry once for DPI. The reference is an enlarged illustration, not a request for a 1,890-pixel-wide app.

Target **584 × 166 client area**, plus native title bar and frame. On a typical 96-DPI desktop the complete window will be roughly 600 × 205; native frame metrics vary. Use actual system frame metrics rather than forcing an exact outer size. Compact fixed layout is sufficient. A standard maximize button can use the same anchored layout on a larger surface.

Coordinates below use the top-left of the client area, excluding native title bar/frame:

| Element | X | Y | Width | Height |
| --- | ---: | ---: | ---: | ---: |
| Sidebar | 0 | 0 | 100 | 166 |
| Sidebar right divider | 99 | 0 | 1 | 166 |
| Clients navigation row | 0 | 6 | 99 | 39 |
| Windows navigation row | 0 | 45 | 99 | 39 |
| Settings navigation row | 0 | 84 | 99 | 39 |
| Main surface | 100 | 0 | 484 | 166 |
| Count text box | 116 | 24 | 452 | 22 |
| Arrange all clients | 116 | 57 | 222 | 38 |
| Arrange new clients | 348 | 57 | 220 | 38 |
| Footer separator | 116 | 114 | 452 | 1 |
| Status text box | 116 | 130 | 222 | 20 |
| Cancel, running only | 348 | 125 | 70 | 28 |
| Hide to tray | 470 | 125 | 98 | 28 |

The primary and secondary action labels are centered horizontally and vertically. Other text is left aligned. Vertically center status text against footer buttons. Maintain 16px main-pane padding and 10px action gap. Sidebar text starts at x=14, with the active stripe at x=0. The sidebar's remaining lower area is simply its background; no extra row or future-tab placeholder after Settings.

When enlarged, keep sidebar 100px, main padding 16px, and footer anchored to the bottom of the main pane. Action buttons can split the available width with the same 10px gap. Do not enlarge font sizes or button heights. Sidebar grows to full client height. At the target compact size, all labels must fit without truncation. If actual font metrics require extra room, increase minimum width minimally rather than shrinking text.

## Color tokens

Use opaque sRGB values. These are the authoritative palette, normalized from sampled areas of the approved mockup.

| Token | Hex | Purpose |
| --- | --- | --- |
| frame | `#49372B` | 1px optional outer client edge |
| title-top | `#332D2A` | Native dark title-bar color request / reference |
| title-bottom | `#342F2B` | Reference title tone; no custom caption required |
| surface-top | `#2D2825` | Main surface gradient start |
| surface-bottom | `#2B2723` | Main surface gradient end |
| sidebar-top | `#342E2A` | Sidebar background start |
| sidebar-bottom | `#2F2A26` | Sidebar background end |
| nav-active-top | `#433B37` | Active navigation row start |
| nav-active-bottom | `#423B36` | Active navigation row end |
| nav-inactive-top | `#38322E` | Inactive row start |
| nav-inactive-bottom | `#39332F` | Inactive row end |
| nav-hover | `#443B34` | Inactive navigation hover |
| olive | `#A1913D` | Active navigation left stripe |
| red-top | `#732119` | Primary button start |
| red-bottom | `#651A14` | Primary button end |
| red-hover-top | `#842A20` | Primary hover start |
| red-hover-bottom | `#742119` | Primary hover end |
| red-pressed | `#57150F` | Primary pressed fill |
| bronze | `#8D6746` | Secondary borders |
| bronze-bright | `#D4A15E` | Primary default border |
| divider | `#4A3328` | Main/footer and sidebar separator |
| nav-divider | `#2C2622` | Row dividers |
| secondary-top | `#342F2A` | Secondary button start |
| secondary-bottom | `#2F2926` | Secondary button end |
| secondary-hover | `#40362D` | Secondary hover fill |
| secondary-pressed | `#28221E` | Secondary pressed fill |
| text | `#F2EFEB` | Main, navigation, button labels |
| text-secondary | `#D6D0C9` | Ready/status text |
| focus | `#BDA78B` | Keyboard focus rectangle |
| disabled-fill | `#302B27` | Disabled buttons |
| disabled-border | `#625347` | Disabled borders |
| disabled-text | `#A99E94` | Disabled labels |
| status-error | `#F0B6A8` | Error status text on dark surface |

Do not use pure black panels, cool blue accents, neon red, cyan, luminous yellow, or saturated orange. Olive marks the selected tab; bronze frames controls; deep red identifies the default arrangement action.

## Fills, borders, gradients, corners

- All listed gradients are **vertical, linear, top at 0%, bottom at 100%**, without intermediate stops. Their contrast is intentionally low.
- Main surface: surface-top → surface-bottom. Sidebar: sidebar-top → sidebar-bottom.
- Active row: nav-active-top → nav-active-bottom; 5px-wide olive stripe running the full 39px row height. Inactive rows: nav-inactive-top → nav-inactive-bottom. Flat row geometry, no rounded pill shape. Use a 1px nav-divider between rows and a 1px divider at the sidebar/main boundary.
- Primary action: red-top → red-bottom, **2px bronze-bright border**, **4px corner radius**. The strong border denotes the default action even when keyboard focus moves elsewhere.
- Secondary action, Hide to tray, and Cancel: secondary-top → secondary-bottom, **1px bronze border**, **4px radius**. Hide to tray and Cancel remain visually subordinate.
- Footer separator: 1px divider, no shadow.
- Main panel has no nested card or additional framed group. No texture bitmap, metallic noise, grain, rivets, bevels, highlights, inner shadows, bloom, or glow. The generated image's soft texture is not a required asset.
- Use the normal Windows frame rounding and DWM shadow. Do not draw a second simulated title bar, enlarge caption controls, or add an application-controlled drop shadow.

## Typography

Use **Segoe UI**, regular weight 400, throughout. Use native text rendering. No custom font download, all-caps labels, letter spacing, condensed font, or science-fiction typeface.

| Element | Font size | Weight | Color |
| --- | --- | --- | --- |
| Native title bar | System caption default | System default | System dark-caption text |
| Navigation | 11 pt | 400 | text |
| Count | 12 pt | 400 | text |
| Main action buttons | 11 pt | 400 | text |
| Footer status | 10 pt | 400 | text-secondary |
| Hide to tray / Cancel | 10 pt | 400 | text |

Do not copy the screenshot's enlarged title or count literally. Readability comes from contrast, not oversized typography. Use the existing `assets/eve-window-arranger.ico` for taskbar, title, and tray roles, at the system-requested size; do not enlarge the icon into a logo block. The PNG is only a design reference asset.

## Exact copy and states

The mockup's idle example is exactly **7 EVE clients open.** with uppercase EVE and a terminal period. In the real app, substitute the live count; use **1 EVE client open.** for one and **0 EVE clients open.** for zero. Keep it a single simple line.

| State | Status | Actions | Cancel |
| --- | --- | --- | --- |
| Initial/idle | `Ready.` | Both arrangement buttons enabled | Hidden |
| Arranging | `Arranging clients…` | Both disabled to prevent a second batch | Visible and enabled |
| Successful completion | `Arrangement complete.` | Enabled | Hidden |
| Cancelled | `Arrangement cancelled.` | Enabled | Hidden |
| Nothing eligible | `No clients to arrange.` | Enabled | Hidden |
| Failure | `Could not arrange clients.` | Enabled | Hidden |

Use actual engine results for completion/error state; never infer success merely because the job queue became empty. Detailed errors remain in existing logging/diagnostics. Error status uses status-error; all other statuses use text-secondary. No status badge, colored tile, progress bar, extra counts, or popup just to repeat normal status. Keep final feedback until the next action; refreshing the client count must not clear it. If longer actionable feedback is necessary later, design it separately rather than expanding this screen arbitrarily.

Cancel label is exactly **Cancel**. Its footer position is reserved when hidden so showing it does not shift Hide to tray or resize the window. Hide to tray remains available while arranging and must not cancel or terminate the ongoing batch. Keep the existing close-to-tray behavior.

## Primary/default behavior and interaction

- **Arrange all clients** is first in visual order, red filled, and the panel's default button. It invokes the existing arrange-all path, which currently calls `Arrange(true)`.
- **Arrange new clients** is second, outlined, and invokes `Arrange(false)`.
- Enter from the idle Clients page invokes Arrange all clients unless a different actionable control has keyboard focus; Enter/Space on a focused control activates that control. Do not globally intercept Enter in Windows/Settings or future text fields. While running, suppress default arrangement activation.
- Keep default-button styling and actual keyboard focus separate. The mockup shows the primary button focused: add a 1px dotted focus rectangle inset 4px when that button has keyboard focus. Other buttons get the same keyboard-only focus cue. Focus must remain visible after keyboard navigation; no glow.
- Primary hover uses red-hover-top → red-hover-bottom; pressed uses red-pressed. Secondary hover/pressed use the listed flat fills. Keep label position fixed; no bounce, scale, or animation. Disabled controls use disabled tokens, lose default/focus emphasis, and reject activation.
- Inactive nav hover uses nav-hover. Active Clients retains its stripe on hover. Keyboard focus on a navigation row uses the same inset focus cue. Support mouse and keyboard activation with an accessible selected state. Only one navigation row is active at a time; no tab-content design is implied for Windows/Settings.
- Logical focus order: navigation, Arrange all clients, Arrange new clients, Cancel if visible, Hide to tray. Skip hidden and disabled controls. Standard tab/arrow navigation should work without keyboard traps.
- The product's out-of-box default action is now **all**. For the tray action, make **all** the default when there is no saved explicit preference. Preserve an existing user's explicit saved tray preference; it must not change the Clients page's primary styling or default Enter behavior. This deliberately separates page default from a saved tray preference. Keep any future preference control outside this Clients screen.
- Existing hotkeys and arrangement engine semantics remain intact. Clicking or focusing the red button must not start an operation until it is activated.

## Existing project integration

This repository uses AutoHotkey v2, not a web frontend. Concentrate the UI work in `lib/App.ahk`; use the existing `assets/eve-window-arranger.ico`. Relevant methods are `ShowPanel`, `RefreshStatus`, `SaveDefaultAction`, `ArrangeDefault`, `Arrange`, `Cancel`, and `HidePanel`. Default persistence lives in `lib/Settings.ahk`; check the distinction between a missing default and an explicitly saved value before changing its initial value.

The current page exposes a Tray default action dropdown and Monitors button; neither belongs in the approved Clients layout. `RefreshStatus` currently moves those controls when busy and combines count/diagnostic text. Refactor that page update logic into separate count, concise status, and busy-state updates. Do not expose handled/pending counts or slot assignments on Clients, even when diagnostics are enabled; preserve diagnostic data in the appropriate existing logging path.

The current `SaveDefaultAction` also changes the dialog's default button. Decouple those responsibilities so a saved tray preference cannot turn Arrange new clients back into the Clients page's primary/default button.

Retain actual native Windows title bar, move/resize behavior, minimize/maximize/close affordances, system menu, and DPI handling. Request dark native caption treatment where supported. If Windows chooses a slightly different caption shade, accept that platform variation instead of replacing the title bar with a painted imitation.

A plain AutoHotkey button background setting may not reproduce themed native button fills, focus states, and gradients. Use a reusable owner-drawn Win32 control or equivalent rendering strategy where needed, while preserving actual button semantics, keyboard handling, focus visibility, and accessible labels. Draw only surfaces that require styling; avoid turning the entire application into one inaccessible image/canvas. Rendering strategy is an engineering choice; the geometry, palette, and behavior above are the contract. No framework migration is requested.

## Acceptance checks

1. At the target size, the complete window looks like the reference: compact warm dark utility, left Clients/Windows/Settings navigation, selected Clients stripe, count above two buttons, a quiet footer.
2. All exact strings fit and remain readable at 100%, 125%, 150%, and 200% display scaling. Verify moving the window between monitors with different DPI settings; geometry, fonts, focus cues, and hit targets scale together.
3. Arrange all is first, visually primary, and the actual default activation. Arrange new remains available and distinct. A saved tray preference does not change the page's default.
4. A real arrangement produces the busy state, disables both arrangement buttons, and shows Cancel without moving neighboring controls. Cancel ends the batch through the existing cancellation path. Hide to tray keeps an ongoing batch running.
5. Successful, empty, cancelled, and failed outcomes produce the correct concise feedback. Count refresh preserves that feedback.
6. Navigation and buttons work with keyboard and mouse. Focus is visible, disabled/hidden controls are skipped, and selected navigation state is exposed accessibly. Follow system high-contrast colors if high-contrast mode is enabled.
7. No extra Clients content or Windows/Settings content has been invented. No automatic window arrangement occurs while simply opening or navigating the utility.
8. Run the existing relevant settings, timer, and arrangement regression checks after wiring UI behavior. Compare a screenshot of the actual implemented Clients page with the reference at matching scale. Document any native-caption variation and any remaining mixed-DPI limitation.

Deliver the implemented Clients screen and navigation for review before designing Windows or Settings.

