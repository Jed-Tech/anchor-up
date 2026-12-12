# Avalonia C# migration roadmap

Status: Phase 1 is implemented, verified, and archived. Phases 2-5 have verified independent implementations and subsequent integration evidence; full production workflows and release validation remain open. Phases 6-7 remain drafts. See the [Phase 1 handoff](completed/avalonia-01-foundation/handoff.md).
Phase numbers identify workstreams, not a required serial execution order.

PR #2 (`459143d`) merged the warm-industrial Clients screen and left navigation
(Clients / Windows / Settings) into the no-argument Avalonia Windows shell
(`PrivateWindow`). Ordinary automated tests passed 139, failed 0, and skipped 2
opt-in Windows checks: Contracts 57, Headless 35, Windows 47. A fresh private
x64 package was built and its zero-argument launch verified. Windows and Settings
screen design remains open; native dark caption appearance varies on Windows 10.
The earlier supervised two-client EVE run did not independently measure focus or
stacking. Public release gates remain open; see [release preparation](active/avalonia-06-windows-release/preparation.md).

Build Eve Window Arranger as a C# desktop application with Avalonia. Release on
Windows first, with a shared arrangement model and a separate native backend that
allow macOS support later. Prioritize correct window discovery, position, size,
stacking, monitor geometry, pixel dimensions, scaling, and monitor identification.

Each phase has its own SPAR spec. Phase 1 now includes constraints, testable success
criteria, decisions, a [plan](completed/avalonia-01-foundation/plan.md), and a
[contract baseline](completed/avalonia-01-foundation/contracts.md). Phases 6–7 retain
their initial Specify structure until their own planning. Open questions distinguish
remaining experiments from settled choices.

## Phases and release boundary

| Phase | Specification | Ready to start | Required to complete |
| --- | --- | --- | --- |
| 1 | [Foundation and testability](completed/avalonia-01-foundation/avalonia-01-foundation_spec.md) | None | Buildable shared contracts, test substitutes, and disjoint ownership agreed. |
| 2 | [Windows monitor discovery and identity](active/avalonia-02-monitor-discovery/avalonia-02-monitor-discovery_spec.md) | Phase 1 | Native display/identity evidence and compatibility with the shared contracts. |
| 3 | [Windows placement parity](active/avalonia-03-placement-parity/avalonia-03-placement-parity_spec.md) | Phase 1; use supplied display snapshots and explicit fixture targets | Real phase 2 discovery integrated with native placement; independently measured parity. |
| 4 | [Adaptive preset layouts](active/avalonia-04-adaptive-layouts/avalonia-04-adaptive-layouts_spec.md) | Phase 1; use simulated displays and sizing constraints | Layout calculations integrated with phases 2 and 3 and checked on representative native windows. |
| 5 | [Avalonia workflows and settings](active/avalonia-05-workflows-settings/avalonia-05-workflows-settings_spec.md) | Phase 1; use simulated monitor, layout, and arrangement responses | Real phases 2-4 wired into accessible workflows, settings, tray, and shortcuts. Legacy monitor-assignment migration is deferred. |
| 6 | [First Windows release](active/avalonia-06-windows-release/avalonia-06-windows-release_spec.md) | Packaging/test-matrix preparation after phase 1, as capacity allows | Phases 2-5 integrated and final compiled-build, desktop, hardware, and EVE checks complete. |
| 7 | [macOS backend and release](active/avalonia-07-macos-support/avalonia-07-macos-support_spec.md) | After the Windows release and access to Mac/EVE validation | Separate Mac implementation and evidence, plus Windows regression checks. |

The proposed first public Windows release includes adaptive presets. Phase 3
provides an earlier native parity checkpoint. Keep the existing seven spec names
so links and future SPAR records remain stable. Complete each workstream's SPAR
planning before its implementation; independent workstreams may then run together.
Phases 2–7 follow their own planning and implementation checkpoints.

## Parallel execution waves

| Wave | Coordinator | Concurrent worker scopes | End condition |
| --- | --- | --- | --- |
| 0: foundation | Own phase 1 and stabilize the minimum shared contracts. | Optional read-only discovery of current behavior, platform compatibility, and test tooling. | Other agents can compile against the contracts and exercise representative substitutes. |
| 1: independent development | Own shared definitions, integration, and dependency decisions. | A: phase 2 displays; B: phase 3 native windows/session policy; C: phase 4 layout calculations; D: phase 5 workflows/settings. | Each lane produces its own verified results; native evidence is distinguished from simulated results. |
| 2: incremental integration | Combine ready providers and consumers at the checkpoints below. | Unblocked lanes continue; release preparation from phase 6 can proceed in spare capacity. | Real native parity, adaptive placement, and full app workflows verified together. |
| 3: Windows release validation | Coordinate final build and one desktop test schedule. | Isolated non-desktop regression checks and release documentation may overlap. | Phase 6 evidence supports the declared Windows release scope. |
| 4: later Mac work | Revisit phase 7 using Windows implementation evidence. | Mac workstreams are determined when scheduled. | Separate Mac release criteria satisfied. |

Four workers plus a coordinator is the useful peak for the current scope, not a
requirement to keep five agents busy. Use fewer when work is small or waiting on a
decision. Release preparation is an opportunistic lane, not a fifth permanent
worker. Avoid delegating tightly coupled small edits merely to increase concurrency.

## Foundation handoff for parallel work

Phase 1 implemented the following shared concepts. See the
[contract baseline](completed/avalonia-01-foundation/contracts.md) and
[handoff](completed/avalonia-01-foundation/handoff.md) for signatures and evidence.

| Shared agreement | Why independent work needs it |
| --- | --- |
| Monitor identity, snapshot revision, bounds, work area, scale, and coordinate units | Display discovery, layout math, settings, and previews must interpret the same data. |
| Window identity and sizing constraints, including unknown/unsupported results | Layouts can handle supplied constraints before native EVE sizing is proven. |
| Layout definition, ordered positions, resolved targets, and fit/overlap findings | Layout calculation can be separate from movement and UI rendering. |
| Arrange all/new, cancel, session assignment ownership, progress, and outcomes | The UI can use a substitute engine while the native engine is developed. |
| Settings schema and legacy-import input/output boundaries | Persistence can proceed before real monitor matching is available. |
| Representative immutable scenarios and isolated test/fixture contracts | Agents test against compatible examples without sharing mutable test state. |

Every coordinate-bearing value needs an explicit space/unit convention. The display
lane owns desktop geometry; the native window lane owns frame conversion and
observed window constraints; the layout lane consumes these values without
inventing DPI conversions or a universal EVE minimum. The engine owns session
allocation and window state; the UI requests actions and displays their outcomes.

Do not let phase 1 grow into a complete generic automation framework. It ends when
the minimal build and consumer checks make these independent starts possible.
An unproven runtime limit can remain an explicit unknown in the agreed model.
Material product questions still need resolution in the affected lane's planning.

## Agent ownership and shared changes

The Phase 1 handoff records exact, disjoint source and test paths for these
ownership areas.

| Owner | Exclusive area | Outside that owner's edits |
| --- | --- | --- |
| Coordinator | Shared contracts/scenarios, project and dependency files, application composition, shared test harness, and integration/release evidence | Feature internals assigned to a worker, unless ownership is explicitly handed back. |
| A: displays | Windows display discovery, matching, topology-change reporting, and their tests | Window operations, Avalonia controls, and settings persistence. |
| B: placement | Windows window control, native lifecycle/frame handling, shared arrangement/session policy, and their tests | Preset geometry, display matching, and app controls. |
| C: layouts | Shared preset geometry, position ordering definitions, fit/overlap calculations, and their tests | Window operations, session allocation, monitor discovery, and UI controls. |
| D: workflows/settings | Avalonia views/view-models, previews/identify overlays, settings storage/import, app tray/shortcut adapters, and their tests | Native display/window implementations and layout algorithms. |

- Workers request shared contract, dependency, or project-file changes from the
  coordinator. They do not create private copies of shared models or change another
  lane's API to unblock themselves.
- The coordinator assesses affected consumers, updates shared definitions once,
  and checks consumers before resuming work on the changed contract.
- Display identification is deliberately split: A supplies reliable monitor
  metadata; D renders the identify overlay and owns its UI lifecycle.
- Legacy settings parsing belongs to D; identity resolution belongs to A. D can
  test parsing and migration against a substitute resolver before A is complete.
- B owns the arrangement state machine and capability/constraint results. C owns
  pure target calculation; D does not implement either policy a second time.
- Use disjoint files in a shared workspace. Separate worktrees are an option only
  when available; neither isolation choice removes the need for shared contracts.
- Use separate output/settings directories for simultaneous checks. Isolate build
  intermediates too, or serialize restore/build operations that share them.
- Each handoff states owned files, contract revision, checks run, remaining unknowns,
  and whether evidence is simulated, fixture-based, or actual EVE/hardware behavior.

## Integration checkpoints

These are real dependencies, not reasons to postpone independent development.
Start integrating compatible results as soon as they are ready instead of waiting
for every lane to finish.

| Checkpoint | Inputs | Evidence needed |
| --- | --- | --- |
| Native placement parity | A + B, using explicit compatibility-layout targets | Real display snapshots and independently measured separate-process placement, activation, stacking, and cancellation. A fixture controller is sufficient; the final UI is not required. |
| Adaptive native placement | A + B + C | Real discovery and sizing results feed preset resolution and movement. Verify fit/overlap reporting and actual geometry, including failure/unknown-constraint behavior. |
| Complete application workflow | A + B + C + D | Real providers replace substitutes. Verify configuration, preview, persistence/migration, identify overlays, tray/hotkey requests, and outcomes end to end. |
| Windows release | Integrated app + phase 6 | Final compiled artifact and the declared hardware/OS coverage, with no simulated result presented as native release evidence. |

Substitute-backed UI and layout checks never establish placement parity, correct
hardware identification, or a releasable app. A stream is not complete merely
because it compiles against a substitute.

## Desktop scheduling

Only one owner may use the interactive desktop at a time for fixture placement,
focus/stacking checks, identify overlays, live UI automation, previews, or real EVE
checks. All such operations share one explicit desktop reservation; separate
processes or worktrees do not isolate foreground state. Workers may continue
editing and running isolated non-desktop checks while waiting.

Headless suites also follow their runner's UI-thread and shared-state rules. Run
independent processes with isolated state where supported rather than assuming all
tests can execute concurrently. Preserve explicit skipped-prerequisite results.

## Product direction carried forward

- Arrangement remains explicitly requested. Startup, client discovery, navigation,
  and monitor reconnection do not move EVE windows automatically.
- Preserve Arrange all, Arrange new, cancellation, manual-adjustment protection,
  oldest-process-first allocation, and deliberate later-above-earlier stacking.
- Use the current M1-left, M1-right, M2-left, M2-right cycle as a compatibility
  example, not a permanent architectural restriction.
- Respect desktop work areas and EVE sizing limits. Do not silently change the
  number of positions or substitute a different monitor to make a layout fit.
- Restore monitor assignments independently by exact saved desktop position and
  resolution; missing or ambiguous matches require explicit reassignment.
- No gameplay input broadcasting, game-memory access, or modification of EVE
  settings. Preserve the existing window-management-only scope.
- Keep the current AutoHotkey app available during migration. Port the placement
  behavior into C#; a permanent AutoHotkey helper is not the proposed destination.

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
- Existing `lib/Distributor.ahk` and `lib/Windows.ahk` separate policy and native
  operations; existing tests include independent fixture processes.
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

## Next planning checkpoint

The verified Phase 1 foundation enables phases 2–5 to prepare their own SPAR plans
in parallel. Phase 6 preparation may overlap, with completion subject to the
integration checkpoints above.

The [wave 1 coordination handoff](AVALONIA-WAVE-1.md) links the lane handoffs,
their approval decisions and shared validation procedures.

