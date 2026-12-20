# EVE and Windows window-management learnings

Recorded 2026-10-22; reviewed 2026-10-23. These notes describe the external behavior we investigated,
not the organization of this project's code.

- [EVE window behavior](eve-window-behavior.md): processes, window identity,
  startup placement, and observed minimum size.
- [EVE minimum-size experiments](eve-minimum-size.md): manual and forced resizing,
  two window DPI values, and six combinations of window DPI and display scaling.
- [Windows placement](windows-placement.md): physical coordinates, visible frames,
  Snap geometry, work areas, and stack order.
- [Inspection and validation](inspection-and-validation.md): how observations were
  obtained, environment limitations, and what remains unknown.

Treat measurements as observations from this installation and display setup.
Do not turn a single observation into a guarantee for every EVE version, display
scale, or Windows configuration.

The latest observed live batch arranged seven EVE clients in 4,359 ms with correct
foreground order and later-above-earlier stacking. Earlier unresolved-stack notes
are historical stages, not the current result. Product behavior and settings belong
in [the README](../../README.md), implementation in
[the technical brief](../../TECHNICAL_BRIEF.md), and exact test scope in
[the validation record](../../VALIDATION.md).

## Windows distribution

- [Velopack installation and update notifications](velopack.md) covers the
  proposed beta experience, integration risks, prototype checks, and
  2026-12-20 live Windows measurements.

