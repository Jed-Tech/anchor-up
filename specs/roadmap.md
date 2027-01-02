# Product roadmap

This is a high-level view of current work, intended next steps, and ideas saved
for later. See the [Avalonia migration roadmap](AVALONIA-ROADMAP.md) and active
specs for implementation details and release criteria.

## Completed

- Foundation, Contract Revision 2, and Monitor Discovery are complete and archived
  (merged on `main` at `2a7eefa`).
- **M1 — Layout & Placement** is complete and archived ([spec](completed/avalonia-m1-layout-and-placement/avalonia-m1-layout-and-placement_spec.md) | [execution record](completed/avalonia-m1-layout-and-placement/plan.md)).
- **M2 — Workflows & Settings** is complete and archived ([spec](completed/avalonia-m2-workflows-and-settings/avalonia-m2-workflows-and-settings_spec.md) | [execution record](completed/avalonia-m2-workflows-and-settings/plan.md)).

- **M3 — Windows Release** shipped the [0.9.0 beta](https://github.com/Jed-Tech/anchor-up/releases/tag/v0.9.0) ([spec](completed/avalonia-m3-windows-release/avalonia-m3-windows-release_spec.md) | [execution record](completed/avalonia-m3-windows-release/plan.md)).
- **M3.1 — Establish Update Infrastructure** shipped notification-only update checks ([spec](completed/avalonia-m3-1-update-infrastructure/avalonia-m3-1-update-infrastructure_spec.md) | [execution record](completed/avalonia-m3-1-update-infrastructure/plan.md)).

## Eligible for planning

- [Release Workflow Optimization](active/avalonia-release-workflow-optimization/avalonia-release-workflow-optimization_spec.md) covers SDK provisioning, selective VM use and reuse of verified artifacts.

## Later

- Consider an ordered-list alternative to the Windows monitor diagram.
- Add percentage-based Window Size alongside per-monitor pixel sizing.
- **M4 — macOS Support** ([spec](active/avalonia-m4-macos-support/avalonia-m4-macos-support_spec.md)) after Windows release and access to Mac/EVE hardware.
- Revisit deferred ideas such as capturing an arrangement, a freeform editor,
  character-specific assignments, named layouts, and layout sharing.
