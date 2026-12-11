# Lane D handoff for SPAR planning

[Draft spec](avalonia-05-workflows-settings_spec.md) · [Wave coordination](../../AVALONIA-WAVE-1.md)

## Ownership and inputs

Own `src/EveWindowArranger.Desktop/Views/`, `ViewModels/` and `Platform/`
within Desktop, `src/EveWindowArranger.Core/Configuration/`,
`tests/EveWindowArranger.Desktop.Tests/Workflows/` and
`tests/EveWindowArranger.Core.Tests/Configuration/` under `avalonia/`.
Coordinate edits to the existing foundation preview and UIA entry points if a
new workflow view needs to be launched by them. Use revision 1 substitutes in
tests. The coordinator owns composition, app startup and shared automation.

## Independent work after approval

1. Implement schema-1 load/save via explicit isolated roots and
   `SettingsJson`. Test valid round trip, invalid and unknown schema, and a
   failed save that preserves the previous valid file. Implement legacy import
   as a proposal using supplied INI text and an injected binding resolver. Use
   `EveWindowArranger.ini.example` as a syntax reference. Test old names,
   missing and ambiguous matches, blank or unmappable shortcuts, game filters,
   diagnostics and tray preference. Apply a reviewed proposal only on explicit
   save to the Avalonia store.
2. Build accessible selection, identify, preview, ordering, settings and
   arrange/cancel workflows against scripted outcomes. Include a keyboard-
   usable summary of selected display, fit, overlap and fill order. Check
   stable automation IDs, explicit actions, busy/cancel/release/failure and
   simulated provenance. Verify startup, navigation and settings edits
   generate zero arrange requests.
3. Design tray/shortcut and overlay lifecycle around explicit adapter
   activation and disposal. Test scripted registration success and conflict,
   request forwarding, hide-to-tray and cleanup. Defer real global registration
   and overlays to an isolated, reserved desktop run.
4. Run Contracts for Core configuration tests and Headless for Avalonia
   workflows. At integration use A for identity/displays, B for arrangement and
   C for fit and geometry. Use live accessibility checks for interaction,
   screenshots for appearance, and real tray/hotkey checks for invocation
   context. Run those checks serially under the reservation.

## Acceptance and decisions

- Proposed first UI uses a compact configuration and arrangement flow with
  familiar Arrange all/New labels. Proposed storage uses a distinct Avalonia
  per-user root and explicitly reviewed imports. Jeff needs to confirm
  navigation direction, production settings location and import-repeat policy,
  and how concurrent legacy/Avalonia controllers should be handled.
- Revision 1 supports explicit activation and an operation reason for conflicts.
  If coordinated ownership requires a cross-controller lease, first determine
  whether Avalonia can detect the existing legacy app without modifying it.
  Escalate any shared lifecycle or persisted schema requirement to the
  coordinator. An automatic import marker may require persistence design beyond
  the current `AppSettingsV1`. Use sandbox roots and substitutes to prove the
  independent workflow first.
