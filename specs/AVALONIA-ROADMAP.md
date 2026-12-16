# Anchor Up: Avalonia roadmap

Phase 1, Contract Revision 2 and Phase 2 are archived. Jeff accepted
[Phase 2 discovery](completed/avalonia-02-monitor-discovery/p2-10-closeout.md)
on `integration/2026-12-15` at `3f90915`. PR #22 merged the accepted work
and archive into `main` at `2a7eefa`. Both were verified on main.

**Next is Phase 4 planning.** Q2, Q3 and Q6 are pending Dev Manager
discussion in the [decision packet](active/avalonia-04-adaptive-layouts/decision-packet.md).
Resolve them with Jeff and obtain approval of the reconciled plan before
implementation. Phase 5 product decisions remain recorded.
This roadmap supersedes the [parallel wave](AVALONIA-WAVE-1.md)
for execution. The [foundation handoff](completed/avalonia-01-foundation/handoff.md)
and [original contracts](completed/avalonia-01-foundation/contracts.md) remain evidence.

PR #2 (`459143d`) merged the warm-industrial Clients screen and left navigation
(Clients / Windows / Settings) into the no-argument Avalonia Windows shell
(`PrivateWindow`). Ordinary automated tests passed 139, failed 0, and skipped 2
opt-in Windows checks: Contracts 57, Headless 35, Windows 47. A fresh private
x64 package was built and its zero-argument launch verified. Windows and Settings
screen design remains open; native dark caption appearance varies on Windows 10.
The earlier supervised two-client EVE run did not independently measure focus or
stacking. Public release gates remain open; see [release preparation](active/avalonia-06-windows-release/preparation.md).

## Sequential delivery

Phase numbers are stable identifiers. **Revision 2 → 2 → 4 → 3 → 5 → 6** is
implementation order. One engineering lead owns the current step, including shared
wiring, fixtures and validation. Only that lead may delegate bounded subagent work
within the step. No concurrent development of other phases. Earlier lane names
in evidence identify responsibilities, not independently scheduled teams.
The active lead takes the coordinator responsibilities referenced in older plans.

Before each step, reconcile its SPAR plan with merged main and obtain approval.
Verify and merge the step into main before beginning the next. Record outstanding
checks with the phase that can perform them. A merge does not close a phase:
retain only after required evidence and approval. Never waive a failed prerequisite
or substitute simulated results for required native evidence.

## Engineering ownership and staffing

The principal engineer also manages delivery: own design, integration, evidence
and the recommendation to advance. Jeff retains product and approval decisions.
The following are planned assignments, not launches or permission to start.

| Step | Assistance | Why and where to draw the line |
| --- | --- | --- |
| Revision 2 | Per [task decisions](completed/avalonia-contract-revision-2/plan.md#staffing-decisions) | Keep shared contracts and wiring with the lead. |
| 2 Discovery | Higher-reasoning review | Challenge false matches, mirror uncertainty and reconnect behavior before supervised hardware checks. |
| 4 Layout | Worker | Expand preset and edge-case fixtures from independent expected values. Lead owns solver and rounding. |
| 3 Placement | Higher-reasoning review | Trace identity reuse, cancellation, partial effects and session resets before native verification. |
| 5 Workflows | Worker, then higher-reasoning review | Cover six invocation paths headlessly; independently check persistence, draft isolation and shell lifecycle before desktop checks. |
| 6 Windows release | Worker | Collect package and smoke evidence. Lead reconciles gaps and makes the release recommendation; no delegated publishing. |
| 7 macOS | No assignment yet | Reassess platform expertise only when the deferred phase opens with real hardware access. |

At each task start, confirm or revise the assignment in its active plan. Record
the actual role, model, environment, scope and reason (or lead only). At close,
record findings, evidence and any escalation; summarize these to Jeff before
advancing. Workers get bounded edits or checks. Higher-reasoning reviews are
independent and read-only. Stop on ambiguity or a lost safeguard; do not retry
the same failed worker approach more than twice or change providers silently.

Prefer Grok Build Cloud for portable work and T3 on Windows when required.
Use Muse Ember 1.1 Max for workers and fast checks during the temporary offer;
availability and cost were due for reconfirmation on December 15, 2026 —
reconfirm before further assignments.
Confirm the execution environment separately from model availability.

## Contract Revision 2

One shared checkpoint, not an eighth phase (completed and archived; see
[handoff](completed/avalonia-contract-revision-2/handoff.md)). The [Revision 2 spec](completed/avalonia-contract-revision-2/avalonia-contract-revision-2_spec.md)
defines scope. Use the [contract reference](completed/avalonia-contract-revision-2/contracts.md)
for shared semantics and the [implementation plan](completed/avalonia-contract-revision-2/plan.md)
as the archived execution record. No production features ship in this checkpoint.
The four requests are supporting inputs:

- [Phase 2 surface facts](completed/avalonia-02-monitor-discovery/integration-request.md)
  and [Phase 5 saved intent](active/avalonia-05-workflows-settings/integration-request.md):
  versioning, exact bindings, mirror availability, absent vs all-disabled and
  Missing filtered before target validation. Keep shell services platform-local.
- [Phase 4 geometry](active/avalonia-04-adaptive-layouts/integration-request.md)
  and [Phase 3 effects](active/avalonia-03-placement-parity/handoff.md#b1-shared-change-request-contract-revision-2):
  stable ordered slots, natural-size inputs, anchors, resizable policy, batch
  capabilities, committed-change scope and distinct intended/adjusted/observed results.

## Phase gates

| In order | Deliver and verify before advancing | Evidence requiring later integration |
| --- | --- | --- |
| [2 Discovery](completed/avalonia-02-monitor-discovery/avalonia-02-monitor-discovery_spec.md) | Real read-only snapshots, exact restoration, mirror grouping and unavailable reasons. | [Mirror hardware passed](completed/avalonia-02-monitor-discovery/p2-09-acceptance.md) on Jeff's two panels. Phase 3 consumes fresh snapshots and Phase 5 restores persisted selections. |
| [4 Layout](active/avalonia-04-adaptive-layouts/avalonia-04-adaptive-layouts_spec.md) | Eight presets, natural sizes, ordered slots and visible-anchor checks against Phase 2 data. | 3 measures corrections with native windows; 5 verifies preview and save/reload. |
| [3 Placement](active/avalonia-03-placement-parity/avalonia-03-placement-parity_spec.md) | One snapshot per command, guarded effects, session resets, independent geometry/stack/focus and benchmark evidence. | 5 verifies all six application invocation paths; controller runs alone cannot establish parity. |
| [5 Workflows](active/avalonia-05-workflows-settings/avalonia-05-workflows-settings_spec.md) | Review Windows/Settings visuals; integrate actual providers, persistence, shell, accessibility and six invocation paths. | 6 repeats release-critical checks on the final package. |
| [6 Windows release](active/avalonia-06-windows-release/avalonia-06-windows-release_spec.md) | Close required integration gates, verify distribution, hardware and EVE claims. Publishing requires separate approval. | Record limitations without claiming untested coverage. |
| [7 macOS](active/avalonia-07-macos-support/avalonia-07-macos-support_spec.md) | Deferred until Windows release and real Mac/EVE access. | Require Mac evidence and Windows regression checks. |

## Product direction

- Explicit All/New only. No movement on launch, navigation, save or reconnect.
  Keep oldest-first reservations, repeat-and-stack, manual release and cancellation.
- Restore by exact desktop bounds and coordinate space, not hardware. Preserve
  missing entries; never replace customized intent with adaptive defaults.
- Use current work areas and visible anchors. Do not change count or monitor to
  avoid overlap. No gameplay inputs, memory access or game settings changes.
- Serialize all desktop work including previews and overlays. Reserve the desktop
  explicitly; obtain separate authorization for live EVE effects.

## Architecture direction to refine in planning

| Boundary | Responsibility |
| --- | --- |
| Shared C# core | Presets, monitor-relative layout intent, placement order, session/job policy, settings models, and outcome definitions. |
| Windows backend | Native window identity, display topology/identity, pixel/frame measurements, coordinate conversion, movement, activation, and lifecycle observation. |
| Avalonia desktop app | Configuration, accessible interaction, previews, feedback, and platform-specific tray/menu integration through an explicit boundary. |
| Future Mac backend | Mac-specific discovery, permissions, coordinates, window operations, and capability reporting. |

Phase 1 selects .NET 10 LTS (SDK 10.0.405) and Avalonia 12.2.1, with exact project,
dependency, and ownership details in its plan. The workspace-local SDK, locked
dependencies, and compiled shell passed the Windows 10 compatibility gate. See
the [handoff](completed/avalonia-01-foundation/handoff.md) for tested coverage.
Avoid speculative abstractions beyond the concrete Windows/Mac boundary.

Shared layout intent must not assume that every OS uses Windows physical pixels
as its desktop coordinate system. Native handles, DPI contexts, frame insets, and
OS-specific identifiers stay behind backend boundaries.

## Validation direction across phases

Testing starts in phase 1 and grows with each capability. Phase 6 gathers release
evidence; it is not the start of testing.

| Evidence | Purpose and limitation |
| --- | --- |
| Deterministic C# tests | Check geometry, allocation, identity matching, and failure policy against explicit expected results using simulated displays. |
| Avalonia headless tests | Check control behavior, binding, validation, and optional renders. These do not prove native placement or real DPI behavior. |
| Accessibility automation | Exercise the compiled app through stable control identifiers; evaluate the existing WinApp CLI approach before choosing additional tooling. |
| Separate-process desktop fixtures | Measure actual visible rectangles, focus, event order, and stacking independently of the engine's own success reports. |
| Real hardware and EVE | Validate EVE constraints, mixed scaling, unequal displays, negative origins, portrait layouts, reserved work areas, and disconnect/reconnect on claimed configurations. |

AI agents should have bounded commands, isolated settings, structured expected and
observed results, and screenshots when appearance matters. Tests must distinguish
passed, failed, and skipped checks. Missing desktop/foreground prerequisites are
not a pass. Run desktop tests sequentially; normal regression tests target fixtures,
not the user's EVE sessions. Report actual hardware coverage rather than claiming
that simulated monitors establish physical compatibility.

## Deferred product ideas

Capture-my-arrangement, a freeform drag-and-drop editor, character-specific
assignment, multiple named activity layouts, layout sharing/import/export, and
automatic placement were discussed or suggested but are not assumed requirements
for the first release. Revisit them as separate changes. Mac is phase 7 and does
not block the Windows release.

## Starting evidence and references

- [Current technical brief](../TECHNICAL_BRIEF.md), [validation record](../VALIDATION.md),
  and [external behavior learnings](../docs/learnings/README.md).
- The measured 1040 x 739 EVE minimum describes one 100% scaling setup. It is not
  a verified universal minimum or a rule to multiply blindly by display scaling.
- [Avalonia overview](https://docs.avaloniaui.net/docs/welcome) and
  [supported platforms](https://docs.avaloniaui.net/docs/supported-platforms).
  Avalonia's current support tiers make Windows 10 compatibility an explicit
  dependency-selection and hardware-validation question.
- [.NET support policy](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core).
- [Windows native interop from C#](https://learn.microsoft.com/en-us/dotnet/standard/native-interop/pinvoke),
  [display topology](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-querydisplayconfig),
  and [monitor device information](https://learn.microsoft.com/en-us/windows/win32/api/wingdi/ns-wingdi-displayconfig_target_device_name).
- [Avalonia headless tests](https://docs.avaloniaui.net/docs/testing/setting-up-the-headless-platform)
  and [desktop automation](https://docs.avaloniaui.net/docs/testing/ui-testing-with-appium).

