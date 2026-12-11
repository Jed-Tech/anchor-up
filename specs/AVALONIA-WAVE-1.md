# Avalonia wave 1 coordination

[Roadmap](AVALONIA-ROADMAP.md) · [Phase 1 handoff](active/avalonia-01-foundation/handoff.md) · [Contract revision 1](active/avalonia-01-foundation/contracts.md)

## Lane readiness

Each handoff defines a bounded independent start and the acceptance work
that depends on another lane. The phase specs remain drafts. Approve the
bounded scope in each lane, settle the decisions needed by that scope, and
complete SPAR planning before implementation.

| Lane | Independent start after approval | Completion dependency |
| --- | --- | --- |
| [A · Monitors](active/avalonia-02-monitor-discovery/handoff.md) | Descriptor mapping, revision behavior and matching cases using supplied evidence. | Read-only Windows evidence, identity/mirror policy and actual snapshots for B and D. |
| [B · Placement](active/avalonia-03-placement-parity/handoff.md) | Simulated session policy and isolated native unit tests using known targets. | Runnable separate-process fixture and real A discovery, with independent foreground, geometry and stacking measurement. |
| [C · Layouts](active/avalonia-04-adaptive-layouts/handoff.md) | Pure geometry, ordered positions and typed fit cases from supplied snapshots and constraints. | Preset/overlap policy and real A+B adaptive placement. |
| [D · Workflows and settings](active/avalonia-05-workflows-settings/handoff.md) | Sandbox persistence/import and headless workflows with substitutes. | UI/storage and controller-ownership decisions, composition with A+B+C and live workflow checks. |

Integrate at three checkpoints: A+B for native compatibility placement, A+B+C
for adaptive placement, then A+B+C+D for the full workflow. The coordinator owns
shared contracts/scenarios, project and lock files, composition, shared tools and
integration evidence. If a lane needs a shared change, record the requested
semantics, impacted consumers and checks before changing the baseline. Use a
single coordinator edit for shared changes and rerun affected consumer checks.

## Checkout and validation isolation

- This workspace folder contains the Phase 1 source, pinned local SDK and
  historical run records. Phase 1 shipped in this folder before it had Git
  metadata. The local baseline is on `main`; create linked worktrees from its
  verified first commit. Confirm each native chat's checkout and baseline
  before granting write scope. The roadmap also allows disjoint directories
  in a shared checkout. Use the pinned toolchain and isolated settings and
  outputs in either setup.
- Keep lane fixtures and expected facts in the owned test directories. Shared
  scenario inputs are immutable. Use a distinct run ID, settings/data root,
  results path and build/intermediates per invocation under
  `.tools/avalonia/`. The existing `Test.ps1` produces this isolation and
  shares the workspace package cache. Serialize any restore/build using
  shared output directories. Keep fixture settings and explicit INI inputs
  separate from legacy files and production AppData.
- The runner currently maps Contracts to Core.Tests, Headless to Desktop.Tests
  and Windows to Windows.Tests. Its evidence labels describe the foundation.
  Record actual provenance in lane results. Coordinate any shared change for
  filters, new evidence labels or a fixture runner. Keep live fixture tests off
  the ordinary suite path until a desktop-aware entry point is available.
- The coordinator assigns live desktop slots. Hold
  `Local\EveWindowArranger.DesktopTests` from startup through cleanup for
  fixture movement, focus/stacking, live UIA, overlays, tray/hotkeys, previews
  and any authorized EVE check. Schedule legacy desktop tests in a different
  slot because they bypass this mutex. Treat an unavailable prerequisite as
  blocked or skipped and record the reason. Normal checks use only owned
  fixture processes. Each lane reports paths, revision, commands, outcomes
  and whether evidence is simulated, fixture-based, hardware or actual EVE.

## Phase 1 closeout

The Phase 1 plan tasks are checked and the active handoff has the exact contract
and evidence record. Its cited summary files show Contracts 8 passed,
Headless 4 passed, and Windows boundary 1 passed with 1 native implementation
skip. The UIA, preview and reservation summaries each report Passed. The
Windows skip is expected for the foundation. Phase 1 has no additional
non-destructive closeout prerequisite for lane planning.

Schedule `spar-retain` separately when Jeff approves archive and reference
updates. It moves the entire Phase 1 folder, including the handoff, contracts,
plan, research and spec, to `specs/completed/avalonia-01-foundation/`.
Update inbound links together in the roadmap, specs README, Avalonia README,
this coordination file and any later references. The specs README also has a
stale sentence about application implementation that belongs in that closeout
review. Keep the active path available to the lane chats until the move and
reference update are coordinated.
