# Implementation Plan - avalonia-01-foundation

## Summary

Implement the smallest executable C#/Avalonia foundation that gives agents A-D a
shared contract and safe substitutes. Follow the [spec](avalonia-01-foundation_spec.md)
and [contract baseline](contracts.md). Status: implemented, verified, and archived. This plan records the Phase 1 execution context; later phases extend the application. See the
[handoff](handoff.md) for acceptance evidence. Phase 1 owns the contract handoff.
Phases 2–5 follow their own plans.

## Approach

### Toolchain and compatibility baseline

- Use SDK 10.0.405, .NET 10, and portable `net10.0` targets. Pin SDK selection in
  `avalonia/global.json` with `rollForward: disable` and `allowPrerelease: false`.
  Invoke a workspace-local SDK from `.tools/dotnet/` via wrappers, with working
  directory `avalonia/`. Do not change the system .NET 8 installation or machine PATH.
- Pin Avalonia, Avalonia.Desktop, Avalonia.Themes.Fluent, and
  Avalonia.Headless.XUnit to 12.2.1; CommunityToolkit.Mvvm to 8.4.2; xunit.v3 to
  3.2.2; xunit.runner.visualstudio to 4.0.2; Microsoft.NET.Test.Sdk to 18.13.0.
  Use Central Package Management and package lock files. Package metadata research
  is recorded in [research.md](research.md); a real locked restore/build is required.
- Use the VSTest-compatible xUnit v3 project route consistently; do not combine
  Microsoft Testing Platform command flags with a VSTest wrapper. Confirm headless
  discovery early. Add no mocking, DI-container, logging, or UI-component packages
  solely for the foundation; use explicit composition and small scripted fakes.
- Treat Windows 10 22H2 x64 as a local compatibility gate. The observed machine
  is build 19045 with SDK 8.0.428 and WinApp CLI 0.7.1. A .NET 10 startup failure
  requires a decision before changing baselines. Windows 11 24H2-or-later x64 remains
  an unverified release target, and Mac implementation is deferred.

### Project boundaries

Create these new projects under `avalonia/` without moving existing files:

| Project path | Role and references |
| --- | --- |
| `src/EveWindowArranger.Core/` | Portable contracts and later layout/session/configuration logic. No Avalonia or Windows references. |
| `src/EveWindowArranger.Windows/` | Later guarded Windows-native implementations; references Core only. No native providers run in phase 1. |
| `src/EveWindowArranger.Desktop/` | Avalonia executable and composition; references Core/Windows. Platform-specific calls are guarded and composition selects substitutes in the foundation shell. |
| `tests/EveWindowArranger.TestSupport/` | Ordinary library with immutable scenarios, scripted providers, call counters, evidence DTOs, and fixture protocol definitions; references Core only. |
| `tests/EveWindowArranger.Core.Tests/` | Contract invariants, four independent consumer checks, schema/scenario tests, and later core feature tests. |
| `tests/EveWindowArranger.Windows.Tests/` | Buildable home for future display/window checks; only meaningful phase 1 boundary checks now, with native implementation explicitly unavailable. |
| `tests/EveWindowArranger.Desktop.Tests/` | Avalonia headless tests using the real sample views and scripted providers. |

Create `avalonia/EveWindowArranger.sln`, `Directory.Build.props`,
`Directory.Packages.props`, `global.json`, and explicit package lock files. No
solution-wide Windows target or WinForms/WPF dependency is needed. Use standard
Fluent controls in a clearly labeled Foundation / simulated-data shell; detailed
product UI design remains phase 5. Keep runtime app code independent of the
TestSupport library: test composition supplies fakes, and demo-only sample
providers live under coordinator-owned `Desktop/Foundation/`.

### Exact ownership after the foundation handoff

All paths in this table are relative to `avalonia/`. Phase 1's coordinator creates
the scaffolding and hands these areas off only after their consumer checks pass.
Directories belonging to the same project remain disjoint writer scopes.

| Owner | Writable source/test areas after handoff |
| --- | --- |
| Coordinator | `src/EveWindowArranger.Core/Contracts/`; `src/EveWindowArranger.Desktop/Composition/` and `Foundation/`; all `.csproj`, `.sln`, package locks, dependency/build configuration; `tests/EveWindowArranger.TestSupport/`; `tests/EveWindowArranger.Core.Tests/Contracts/`; shared tooling and integration evidence. |
| A: displays | `src/EveWindowArranger.Windows/Displays/`; `tests/EveWindowArranger.Windows.Tests/Displays/`. |
| B: placement | `src/EveWindowArranger.Windows/WindowControl/`; `src/EveWindowArranger.Core/Arrangement/`; `tests/EveWindowArranger.Windows.Tests/WindowControl/`; `tests/EveWindowArranger.Core.Tests/Arrangement/`. |
| C: layouts | `src/EveWindowArranger.Core/Layouts/`; `tests/EveWindowArranger.Core.Tests/Layouts/`. |
| D: workflows/settings | `src/EveWindowArranger.Desktop/Views/`, `ViewModels/`, `Platform/`; `src/EveWindowArranger.Core/Configuration/`; `tests/EveWindowArranger.Desktop.Tests/Workflows/`; `tests/EveWindowArranger.Core.Tests/Configuration/`. |

Coordinator ownership includes root app files such as Program, App, manifests,
view registration, and test-project setup. A/B keep interop declarations in their
own areas unless the coordinator explicitly extracts a shared helper. D owns
identify overlay rendering while A supplies metadata. D owns legacy parsing/storage
while A owns matching. B owns the session state machine while C owns target math.
Workers request project/contract changes; they do not edit shared files in parallel.

## Execution Constraints

- Only `spar-act` starts implementation. Do not install dependencies, create C#
  projects, launch prototype windows, or start A-D during this planning task.
- During implementation, permitted foundation writes are under `avalonia/`,
  `.tools/dotnet/`, `.tools/avalonia/`, the phase 1 spec folder, scoped output ignores
  in `.gitignore`, and documentation links/status. Preserve legacy app/source/tools,
  real AppData settings, and EVE sessions. No Git metadata currently exists; use
  disjoint ownership without assuming worktrees or initializing Git implicitly.
- Bootstrap the pinned SDK only from Microsoft distribution metadata and verify
  the published archive checksum before extraction. Validate the extraction path
  stays under `.tools/dotnet/`. If network/access prerequisites fail, stop with the
  exact error; do not select .NET 8, elevate, or install system-wide as a workaround.
- Phase 1 contains contracts and small substitutes, not native placement, generic
  plugin infrastructure, production migration, or all future preset algorithms.
- Desktop wrappers share `Local\EveWindowArranger.DesktopTests` as an interprocess
  reservation held across app startup, interaction, capture, and cleanup. Bounded
  wait failures are reported. Legacy scripts do not acquire this reservation, so
  the coordinator must never schedule them concurrently with new desktop checks.
- Give every invocation a run ID and isolated data/results/build-intermediate
  directory under `.tools/avalonia/`. Shared restore/build is serialized unless
  outputs/intermediates are demonstrably isolated. Do not claim headless in-process
  parallelism when Avalonia application/dispatcher state is shared.
- No production native provider is registered. Test/demo outcomes carry Simulated
  provenance; unknown data is explicit, and absent implementations cannot return
  successful native outcomes. Temporary demo settings require an explicit root.
- Keep tests proportional: run relevant new suites once after final changes;
  broaden for shared-contract changes or failures. Existing AHK suites are not
  evidence for new C# behavior and need not run when their code is untouched.
- A failed product capability or incompatible test stack is surfaced for a decision.
  Do not hide it with mouse-coordinate fallback, silent dependency downgrades, or
  skipped mandatory criteria.

## Tasks

- [x] **T1 - Provision the local toolchain and record the environment (SC1, SC2).**
  Verify OS/build, installed tools, writable roots, and official SDK 10.0.405
  archive/checksum. Provision under `.tools/dotnet/` and verify its version. Record
  that vendor Windows 10 support differs from intended empirical compatibility.
  Stop on bootstrap/runtime failure. This resolves the toolchain part of OQ1.
- [x] **T2 - Scaffold and prove the dependency baseline (SC1, SC2).**
  Create the projects/configuration listed above, with nullable checks and explicit
  package pins. Restore, build, generate package locks, then perform a locked
  restore. Start/close the minimal compiled Avalonia shell on this machine using
  temporary data and no native providers. Confirm the chosen xUnit route discovers
  a meaningful test, rather than reporting an empty suite as passed. Record actual
  resolved versions and startup evidence; stop if the baseline cannot work. Resolves
  OQ1 and the initial package-compatibility part of OQ2. Add only scoped generated
  output ignores; leave current code and scripts intact.
- [x] **T3 - Implement contract revision 1 and independent scenario facts (SC3).**
  Implement [contracts.md](contracts.md) using immutable records/collections,
  ordinary interfaces, explicit coordinate context, revision/identity validation,
  typed results, and cancellation. Include AppSettingsV1 models and serialization
  validation without production storage/import. Represent S01-S09 with independent
  expected facts. Do not implement real geometry allocation, discovery, movement,
  or monitor matching. Check reference boundaries and rejection of invalid values.
- [x] **T4 - Add scripted providers and four independent consumer checks (SC4).**
  Provide reusable scripted implementations and counters in TestSupport. Verify A
  can consume display/matching data, B window/engine data, C layout data, and D
  settings/command data independently. Include unknown constraints, ambiguous
  identity, changed revision, cancellation, and failure. These checks establish
  compatible boundaries, not production native correctness. Publish the exact
  implemented signatures and ownership table before later writers use them.
- [x] **T5 - Compose the safe foundation shell (SC5).**
  Use standard Avalonia controls and a small MVVM view model to display sample
  monitor/preset information and scripted progress/outcomes. A sample selection,
  explicit sample command, and cancel provide testable UIA/headless interactions.
  Startup/navigation remain idle. Use stable AutomationIds and accessible names;
  label all sample results simulated. Register no native backend, global shortcut,
  production tray action, or real settings importer. Keep dependency wiring in
  coordinator-owned composition files rather than inside views.
- [x] **T6 - Establish bounded, isolated test commands (SC6, SC8).**
  Add wrappers under `avalonia/tools/` for SDK invocation, suite selection, isolated
  results, and the desktop reservation. Core.Tests covers meaningful contract and
  four-consumer scenarios; Desktop.Tests covers real view bindings, selection,
  explicit command/cancel, and zero startup/navigation effects. Use Avalonia's
  headless runner and Fluent theme. Validate its discovery/execution with the
  pinned xUnit integration, resolving OQ2. Emit TRX plus a concise JSON summary
  containing run/suite, outcome, evidence type, counts, failure/skip reasons, and
  artifact paths. A test failure returns nonzero; no tests/unimplemented suites are
  explicit skips. Check two isolated non-desktop invocations and a bounded competing
  desktop reservation without manipulating EVE. Do not add a production placement
  engine merely to exercise future tests.
- [x] **T7 - Prove live agent/UIA inspection and review the sample render (SC7).**
  Add separate `avalonia/tools/CheckUi.ps1` and `Preview.ps1` wrappers, following the
  existing bounded/isolated approach without modifying the AHK tools. Reserve the
  desktop, start the compiled sample with temporary data, and use installed WinApp
  CLI 0.7.1 to locate stable IDs, read/change the selection, invoke the sample
  action, and assert resulting status and zero native calls. Capture and inspect
  one actual sample render; at most one capture fallback, then explicitly report
  visual verification unavailable. Capture failure is distinct from UIA failure.
  Close only owned processes and release the reservation. Resolve OQ3 or record the
  exact blocked/failed criterion; do not claim full handoff when SC7 is unmet.
- [x] **T8 - Verify and publish the foundation handoff (SC1-SC9).**
  Run the smallest relevant new checks once after final edits; broaden only for
  failures/shared behavior changes. Review the diff and legacy-file hashes. Record
  actual commands/results, runtime/package locks, scenario inventory, implemented
  contracts, lane ownership, desktop scheduling, and supported-versus-tested matrix
  in `avalonia/README.md` and this folder's `handoff.md`. Carry Windows 11/mixed-DPI/
  Mac gaps to phase 6/7 (OQ4), never mark them passed. Report readiness per criterion:
  non-desktop lanes can be described as unblocked if appropriate, but phase 1 is
  complete only when mandatory local criteria are established. Suggest `spar-retain`
  at closeout; do not start later implementation or publish automatically.

T1-T2 are the compatibility gate. T3-T4 establish contracts before consumer feature
work. T5-T7 establish the safe app and agent-testing path; T8 is the handoff. A-D
planning may use the completed baseline, but their implementations remain governed
by their own SPAR plans. Do not add four writers to bootstrap the same shared files.

## Validation Strategy

The following commands were used during implementation. The handoff records the
results. Wrappers resolve the local SDK, use `avalonia/` as working
directory, and record the exact invoked command and tool versions.

| Check | Invocation or evidence | Scope |
| --- | --- | --- |
| Environment and local SDK | `.tools/dotnet/dotnet.exe --version`; environment report | SC1/OQ1; no installed .NET 8 fallback. |
| Restore/build | Wrapper-run restore, build, and subsequent `restore --locked-mode` against `avalonia/EveWindowArranger.sln` | SC1/SC2/OQ2; actual compatibility, not computed NuGet framework metadata alone. |
| Contracts/consumers | `./avalonia/tools/Test.ps1 -Suite Contracts` | SC3/SC4; explicit S01-S09 inputs and expected facts, no desktop requirement. |
| UI behavior | `./avalonia/tools/Test.ps1 -Suite Headless` | SC5/SC6; selection, binding, explicit command/cancel, zero automatic effects. |
| Isolated execution | Distinct run IDs/state/build outputs for concurrent non-desktop checks; reservation contention check | SC8; no shared dispatcher or build-output race. |
| Live UIA | `./avalonia/tools/CheckUi.ps1` with 15-second default timeout, configurable bounded override | SC2/SC7/OQ3; compiled shell only, IDs and observed state, own process cleanup. |
| Appearance | `./avalonia/tools/Preview.ps1` with 10-second default timeout and image review | Appearance evidence only; no mixed-DPI/native placement claim. |
| Preservation/handoff | Legacy source/settings hash comparison, reference-boundary review, final handoff checklist | SC9; document exact ownership and real gaps. |

Use fixture allowlists and explicit provider composition as the safety boundary,
not a test name or a presumed empty EVE session. Future fixture protocols retain
independent native measurement and separate-process identity; full fixture movement
tests are phase 3. Native foreground/desktop absence must produce a distinct skip
or blocked result and leave the associated mandatory criterion incomplete.

## Risks / Follow-ups

| Risk | Resolution or explicit follow-up |
| --- | --- |
| .NET 10 is missing and Windows 10 is outside current Microsoft support tables | T1-T2 prove bootstrap and sample startup. No implicit downgrade or OS change; a failed compatibility gate is surfaced before further work. |
| NuGet metadata is not proof the pinned packages build/run together | T2 locked restore/build and T6 headless discovery/execution; stop before accepting an incompatible runner mix. |
| SDK/package download access is restricted | T1-T2 report the exact access problem. No elevation, system install, substitute feed, or framework change without a decision. |
| UIA/tool or interactive desktop limitations | T7 records separate inspect/invoke/state/capture evidence. An inaccessible desktop cannot be disguised as product success. |
| Overbuilding the shared foundation | T3-T5 are bounded to revision-1 contracts, small substitutes, and sample controls. Real backend/layout/settings features remain in their own specs. |
| Parallel agents collide on project files or build state | T4 publishes ownership; T6 proves state/output isolation and desktop serialization before T8 handoff. |
| Legacy INI/hotkey syntax does not map cleanly to typed shortcuts | Phase 1 models unresolved shortcut/import warnings. Phase 5 resolves parsing; no real migration or implicit registration now. |
| Windows 11, mixed-DPI, and Mac access remain unknown | T8 inventories coverage. Phase 6 owns Windows release claims; phase 7 owns Mac feasibility and validation. |
| Docs or scenario fakes are mistaken for completed native behavior | T4/T8 record provenance and readiness per SC1-SC9. Historical AHK evidence and simulated success never satisfy C# native release checks. |
