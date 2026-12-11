# avalonia-04-adaptive-layouts - Intent and Specifications

## Summary

Phase 4 of the [Avalonia migration](../../AVALONIA-ROADMAP.md). Runs as lane C after
phase 1 using simulated display snapshots and supplied sizing constraints, in
parallel with phases 2, 3, and 5. Completion requires integration with real discovery
and placement from phases 2 and 3. Status: initial Specify draft.

## Problem

The current fixed two-monitor/four-position cycle cannot express other people's
monitor selections or placement preferences. Merely dividing screens into equal
regions can also request sizes EVE cannot accept.

## Scope

- A layout describes selected displays and an ordered list of monitor-relative
  positions rather than a global fixed slot count.
- Different selected monitors may use different presets. Unselected monitors do
  not receive arranged clients. One-monitor arrangements are supported.
- Adaptive preset geometry uses current work areas and backend-provided sizing
  constraints. Propose full-work-area and two-side-by-side presets as the initial
  set; additional splits remain an explicit scope choice below.
- A configurable position sequence, with the existing M1-left/M1-right/M2-left/
  M2-right example representable without special-case allocation logic.
- Assess fit before movement and describe any required overlap or unsupported
  target. Do not silently change the number of positions to make a preset fit.
- Retain repeat-and-stack as the proposed overflow baseline, consistent with the
  current app. Alternative overflow policies require a deliberate product choice.
- Preserve manual-adjustment, cancellation, retry-assignment, foreground, and
  missing-monitor behavior assigned to phase 3; layout calculations must not take
  ownership of the engine's allocation/session state.
- Deterministic scenarios cover unequal sizes, odd pixel widths, reserved work
  areas, portrait layouts, negative origins, scale differences, undersized targets,
  and allocation beyond the available positions. Native checks cover representative
  cases without confusing simulated geometry with actual monitor validation.
- Own pure preset/position geometry and fit/overlap findings plus their tests. Use
  phase 1 contracts for snapshot revisions, coordinate units, ordered positions,
  and sizing constraints. Native operations belong to phase 3 and preview rendering
  belongs to phase 5.
- Provide deterministic scenarios to the UI through the coordinator-owned shared
  definitions. Implement no private competing models or DPI-conversion rules.
  Include explicit handling of unknown constraint information.
- Integrate real phase 2 snapshots and phase 3 sizing/control at the adaptive native
  placement checkpoint. Passing pure calculations alone does not complete this phase.

## Out of Scope

- Capture-my-arrangement, freeform region drawing, arbitrary cross-monitor regions,
  per-character rules, automatic placement, and changing desktop display settings.
- Sharing/importing layouts or managing multiple named activity profiles.
- Finished configuration screens, which belong to phase 5.

## Constraints

## Success Criteria

## Decisions

## Open Questions

- Does the initial preset set include only full-work-area and halves, or also thirds
  and an adjustable main/secondary split? Recommend full-work-area and halves first.
- Is edge-anchored overlap accepted by default with clear preview, or does it need
  an explicit opt-in? The user's current halves overlap because of EVE minimum width.
- What should happen when one position cannot fit? Recommend preflight rejection
  with actionable feedback before a batch starts, rather than silently omitting it.
- Should a layout change clear session assignments only after explicit confirmation,
  or take effect on the next Arrange all while Arrange new retains prior assignment
  semantics? Define this before adding saved layout editing.
- What preflight result represents unknown sizing constraints? Agree it with the
  placement and UI contracts before promising a layout fits.

