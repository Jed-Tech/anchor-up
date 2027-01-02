# Anchor Up: Avalonia Roadmap

## Current Status

- **Completed & archived (`specs/completed/`):**
  - Phase 1 — Foundation (`avalonia-01-foundation`)
  - Contract Revision 2 (`avalonia-contract-revision-2`)
  - Phase 2 — Monitor Discovery (`avalonia-02-monitor-discovery`, merged to `main` at `2a7eefa`)
  - Merged Clients shell (`PrivateWindow`, PR #2)
  - Milestone 1 — Layout & Placement ([execution record](completed/avalonia-m1-layout-and-placement/plan.md))
  - Milestone 2 — Workflows & Settings ([execution record](completed/avalonia-m2-workflows-and-settings/plan.md))
  - Milestone 3 — Windows Release ([execution record](completed/avalonia-m3-windows-release/plan.md))
  - Milestone 3.1 — Establish Update Infrastructure ([execution record](completed/avalonia-m3-1-update-infrastructure/plan.md))

## Milestones (Sequential)

| Milestone | Folder | Focus | Best Worker Leverage |
| --- | --- | --- | --- |
| **M1 — Layout & Placement** (complete) | [avalonia-m1-layout-and-placement](completed/avalonia-m1-layout-and-placement/avalonia-m1-layout-and-placement_spec.md) | All 8 presets, natural sizing, anchors/fit rules, concurrent Win32 batch placement, stacking/focus/manual-release, and retiring legacy Rev1/move-only paths. | Expanding preset/edge-case test matrices and deleting retired Rev1/move-only files. |
| **M2 — Workflows & Settings** (complete) | [avalonia-m2-workflows-and-settings](completed/avalonia-m2-workflows-and-settings/avalonia-m2-workflows-and-settings_spec.md) | Windows diagram & monitor editor, 3-second Identify overlays, schema-2 storage & recovery, Clients wiring, tray/hotkeys/startup/single-instance, notifications & logs. | Headless UI regression tests and storage fault injection. |
| **M3 — Windows Release** (complete) | [avalonia-m3-windows-release](completed/avalonia-m3-windows-release/avalonia-m3-windows-release_spec.md) | Distribution format & license decisions, reproducible x64 package, compiled smoke checks, docs, and final Windows verification. | Final-candidate VM install/About verification, Actions run from the pushed commit, release-workflow guide, and approved tag/publication. |
| **M3.1 — Establish Update Infrastructure** (complete) | [avalonia-m3-1-update-infrastructure](completed/avalonia-m3-1-update-infrastructure/avalonia-m3-1-update-infrastructure_spec.md) | Notification-only Velopack checks using a single feed listing only the latest full package. Keep all published releases and artifacts on GitHub Releases. | Verify public feed access and update discovery from older installations. |
| **M4 — macOS Support** *(deferred)* | [avalonia-m4-macos-support](active/avalonia-m4-macos-support/avalonia-m4-macos-support_spec.md) | Deferred until after M3 and real Mac/EVE hardware access. | Fixture tests and cross-platform regression checks. |

**Published** — [Windows 0.9.0 prerelease](https://github.com/Jed-Tech/anchor-up/releases/tag/v0.9.0) with notification-only Velopack update checks.

**Eligible for planning** — [Release Workflow Optimization](active/avalonia-release-workflow-optimization/avalonia-release-workflow-optimization_spec.md). This standalone change targets faster Windows builds, selective VM testing and reuse of verified release artifacts.

**Website direct-download link (post-0.9.0 follow-up).** Add a quick-download link on the landing page (`website/`) so **Download** starts `AnchorUp-EVE-win-Setup.exe` from GitHub Releases directly, without sending visitors through the release page and its artifact list. Settle the link mechanism first: `releases/latest/download/<asset>` returns 404 (verified during the 0.9.0 website publication), while the tag-pinned asset URL works but goes stale each release — evaluate stamping the current-version asset URL during the Pages `website` deployment/release checklist, or another verified latest-asset redirect. Done when clicking Download on the live page downloads the current release's Setup exe with no manual site edit after a new release (or the release checklist includes the verified re-stamp), with page/README copy otherwise unchanged.

**When introducing automatic downloads**, revisit feed retention. Assess whether keeping recent delta packages in the feed would reduce download sizes enough to justify larger update checks.

Each active milestone has just two files: `<change-name>_spec.md` (product scope &
settled decisions) and `plan.md` (tasks, architecture, and verification).

## Single Production Architecture

One clean path with no legacy Revision 1 or move-only duplicates:

`WindowsDisplaySource` → `WindowsMonitorBindingResolver` → `MonitorSelection` →
`LayoutProjection` → `ArrangementEngine` → `WindowsWindowBackend` *(with `FixtureWindowBackend` for automated desktop tests)*.

| Layer | Responsibility |
| --- | --- |
| `EveWindowArranger.Core` | Presets, natural sizing, slot/anchor projection, session/allocation policy, schema-2 settings & recovery. |
| `EveWindowArranger.Windows` | Native display discovery, Win32 window identity/movement/stacking/focus, tray, hotkeys, startup, single-instance, overlays. |
| `EveWindowArranger.Desktop` | Avalonia UI (Clients, Windows, Settings, About), previews, draft state, and workflow coordination. |

## Ownership & Guardrails

- **Jeff owns:** Product decisions, UX/visual sign-off, major architecture or release
  trade-offs, and explicit approval before any live EVE run or public release.
- **Phase-Dev Lead owns:** Internal C# types/seams, test organization, helper design,
  and retiring legacy code without escalating routine engineering choices.
- **Non-negotiable guardrails:**
  - **Never touch live EVE clients without Jeff's explicit permission.**
  - **Verify major features and high-risk workflows with Jeff in real time on Windows**
    before closing a milestone.
  - Keep desktop tests serialized and always use the pinned SDK (`10.0.405`) wrappers.

## Delivery Roles: Phase-Dev Lead & Sub-Agent Workers

One **Phase-Dev Lead** owns the active milestone end-to-end (design, core
implementation, integration, and real-time Windows verification with Jeff).

To keep the Lead's context window clean for architecture, tricky edge cases, and
verification, the Lead is encouraged to delegate bounded, lower-judgment work to
**sub-agent workers** using **Muse Ember 1.1 Max 300K** via T3 Code's `delegate_task`
(never the native `Task` subprocess, so Jeff can view and interact with the child thread):

- **Exact `delegate_task` target:** call `orchestrator_capabilities` first, then target
  `providerInstanceId: "cursor"`, `model: "muse-ember-1.1"`, with
  `options: { contextWindow: "300k", reasoning_effort: "max" }`.
- **No silent substitution:** never fall back to `muse-wonder-1.0`, `1m` context,
  another model, or native `Task`. If `muse-ember-1.1` (`300k`) is unavailable, stop
  and tell Jeff.
- **Delegate to workers:** expanding unit/fixture test matrices from defined expected
  values, mechanical refactors or legacy-path cleanup, summarizing noisy build/test
  logs or large files, and scaffolding straightforward UI/XAML once the pattern is set.
- **Keep with the Lead:** core layout/rounding math, Win32 concurrency/stacking/focus
  logic, persistence/rollback edge cases, architectural trade-offs, and all live
  Windows/EVE checks with Jeff.
- **How to delegate:** Give each worker a narrow brief (exact files, expected behavior,
  and one verification command) and ask for a brief summary of changes/results—no
  staffing logs or formal handoff docs.
