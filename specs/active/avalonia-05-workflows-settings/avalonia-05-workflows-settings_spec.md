# avalonia-05-workflows-settings - Intent and Specifications

## Summary

Phase 5 of the [Avalonia migration](../../AVALONIA-ROADMAP.md). Runs as lane D after
phase 1 using substitute monitor, layout, arrangement, and identity-resolution
responses while phases 2-4 proceed. Completion requires their real implementations
integrated into the app. Status: initial Specify draft.

## Problem

Reliable native operations are insufficient for sharing the app if people cannot
identify displays, choose a fitting preset, understand its sequence, and invoke it
confidently. The replacement must also preserve useful existing settings without
damaging the current app's configuration.

## Scope

- User workflows for selecting/identifying monitors, choosing presets and fill
  order, previewing actual topology and required overlap, saving configuration,
  and invoking Arrange all/new with cancellation and concise outcome feedback.
- Review unresolved or missing monitor assignments and invalid fit before movement.
- Preserve on-demand behavior, tray default action, hotkey preferences, and the
  principle that navigating or changing a setting does not secretly arrange clients.
- Preserve intentional hide-to-tray behavior and clear busy-state feedback, without
  preselecting a detailed page/component structure during Specify.
- A durable, versioned settings model with validation and recovery from invalid
  data. Migrate applicable existing monitor assignments, tray preference, hotkeys,
  game matching, and diagnostic preference without overwriting legacy settings.
- Resolve legacy display names using phase 2 evidence; require reassignment when
  mapping is ambiguous rather than guessing.
- Stable automation identifiers, accessible names, keyboard navigation, readable
  monitor/position information, scaling, and high-contrast behavior. A graphical
  preview must have a usable non-visual representation.
- Avalonia headless behavior checks, selected live accessibility workflows,
  persistence/migration checks, and rendered appearance checks. Agents must be
  able to verify outcomes beyond screenshots or internal success messages.
- Own views/view-models, preview and identify-overlay rendering, settings parsing/
  storage/import, and app tray/shortcut adapters plus their tests. The coordinator
  owns final composition and shared contracts; phase 2 owns identity resolution,
  phase 3 session state/control, and phase 4 layout calculations.
- Use representative missing-display, fit/overlap, unknown-size, busy, cancelled,
  failed, and successful responses from phase 1 scenarios while native providers
  are under development. Do not implement duplicate policy in the UI to simulate
  those outcomes or report successful native placement from a substitute response.
- Check legacy parsing and persistence with isolated settings and a substitute
  resolver, then integrate real monitor matching. Live UI automation, tray/focus
  checks, previews, and overlays share the desktop reservation with native tests.
- End-to-end completion replaces substitutes with real phases 2-4 and checks the
  full workflow. A separately passing mocked UI is an intermediate result only.

## Out of Scope

- A freeform visual editor, layout capture, character assignments, multiple named
  activity profiles, sharing/import/export, automatic placement, or cloud accounts.
- A permanent AutoHotkey backend or enabling startup registration implicitly.
- Pixel-for-pixel recreation of the existing theme at the cost of native correctness
  or accessibility. Exact visual direction remains a later design choice.

## Constraints

## Success Criteria

## Decisions

## Open Questions

- Should the first UI retain the existing visual direction and navigation vocabulary,
  or simplify around configuration and arrangement? Resolve during phase planning.
- Where should replacement settings live while both apps remain usable, and what
  version/migration policy prevents accidental overwrites or repeated imports?
- How should two concurrently running controllers be handled to avoid competing
  hotkeys or contradictory moves? Recommend an explicit ownership/conflict message.
- Which tray and global-hotkey semantics require platform-specific boundaries now
  so Mac support does not require restructuring shared workflows later?

