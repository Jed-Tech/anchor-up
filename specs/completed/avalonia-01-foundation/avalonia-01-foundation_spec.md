# avalonia-01-foundation - Intent and Specifications

## Summary

Phase 1 of the [Avalonia migration](../../AVALONIA-ROADMAP.md). Establish a C# and
Avalonia foundation for a Windows-first application whose core arrangement logic
can later be used with a Mac backend. Establish the minimum shared-contract handoff
that lets phases 2-5 start in parallel. Status: Phase 1 implemented, verified, and archived. The scope and constraints below describe the foundation at its handoff; later phases extend the application. See the [handoff](handoff.md).
See [implementation plan](plan.md), [contract baseline](contracts.md), and
[research and environment evidence](research.md).

## Problem

The working application is written in AutoHotkey and assumes the user's personal
setup. Moving directly into new UI features could lose proven placement behavior
or couple the replacement to Windows throughout. AI-assisted development also needs
repeatable checks rather than screenshot-only verification.

## Scope

- A buildable desktop foundation and clear separation of shared arrangement policy,
  Windows-native integration, and Avalonia presentation.
- A proposed dependency baseline, including supported Windows versions, checked
  against the user's Windows 10 environment before package versions are pinned.
- Read-only or synthetic initial execution; opening the new app must not arrange
  live EVE clients. Preserve the current app and its settings during migration.
- A compatibility inventory derived from existing behavior, tests, and learnings.
- A testing foundation for deterministic core checks, Avalonia headless checks,
  and later independent cross-process desktop measurement.
- AI-friendly test output with explicit pass/fail/skip status and separate expected
  and observed values. Headless checks must not be reported as native validation.
- A small early accessibility/automation feasibility check, including stable
  identifiers, to establish what agents can inspect and drive.
- A shared model that permits platform-specific coordinate conversion, window
  identities, and capability differences without introducing a Mac implementation.
- A buildable shared agreement on monitor snapshots/identity/coordinates, window
  identities and known/unknown sizing constraints, ordered layouts/resolved targets,
  engine commands/outcomes, and settings/import boundaries. Supply representative
  immutable scenarios and test substitutes so consumers can start independently.
- Exact, disjoint ownership of source and test files, with one coordinator owning
  shared contracts, dependency/project files, test infrastructure, and app wiring.
- Shared scenario/contract checks distinguish compatible substitutes from actual
  native evidence. Keep this phase small enough to unblock parallel work; complete
  monitor discovery, movement, preset algorithms, and workflows belong to their lanes.
- A shared desktop reservation for all native focus/movement, overlays, previews,
  and UI automation; separate outputs/state for concurrent non-desktop checks.

## Out of Scope

- Full EVE placement, adaptive presets, finished app workflows, release packaging,
  or implementation of macOS operations.
- Removing or rewriting the existing AutoHotkey application and its test runner.
- Full production settings migration, production hotkeys/tray ownership, or a
  finished application theme. Their interfaces and isolated test data are in scope.
- Installing a system-wide SDK, changing machine PATH, initializing Git, or
  upgrading Windows as part of establishing the local development foundation.

## Constraints

- Keep all new application projects under `avalonia/`. Preserve the current
  AutoHotkey application, tools, executable, real settings, and running EVE clients.
- Use C#/.NET 10 and Avalonia with explicit dependency versions. The installed
  .NET 8 SDK is not an implicit fallback. A local SDK bootstrap and restore must
  succeed before the foundation is reported as executable.
- Windows x64 is the first target. Windows 10 22H2 build 19045 is a required local
  compatibility experiment; Windows 11 24H2-or-later x64 is the release-validation
  target. See the handoff for local validation. Distinguish empirical Windows 10
  compatibility from upstream vendor support; stop for a decision if startup fails.
- Shared contracts/core and the Avalonia app target portable `net10.0`. The Windows
  assembly contains guarded Windows-only code; shared contracts contain no HWNDs,
  Win32 structures, Avalonia controls, or assumptions that Mac coordinates are pixels.
- Phase 1 composes only deterministic substitutes. No live EVE enumeration/movement,
  global shortcut registration, tray takeover, legacy import/write, or runtime
  allocation policy is activated by the foundation shell or its smoke checks.
- Contracts use explicit coordinate context, stable session identity, immutable
  snapshots, topology revisions, and known/unknown/unsupported constraint states.
- Workers cannot modify shared contracts, project files, or another lane's files.
  A coordinator owns those changes and validates affected consumers.
- Desktop tests and visual capture are serialized and time-bounded. Unit/headless
  results are never presented as proof of native placement or mixed-DPI hardware.

## Success Criteria

1. **SC1 - Reproducible toolchain:** the chosen local SDK reports its pinned version;
   all scaffold projects restore and build with the selected packages. Dependency
   lock files exist and a subsequent locked restore succeeds. No SDK/PATH or legacy
   application configuration is changed outside the workspace.
2. **SC2 - Local compatibility:** the new Avalonia shell starts and exits on the
   observed Windows 10 x64 environment with isolated data. Record SDK/runtime,
   framework, OS/build, command, and outcome. A failure blocks the phase 1 handoff;
   Windows 11 remains explicitly unverified until a suitable environment is tested.
3. **SC3 - Portable contracts:** the contracts described in [contracts.md](contracts.md)
   compile without desktop dependencies, represent every listed scenario, and
   reject malformed values without guessing missing sizing/identity information.
4. **SC4 - Independent consumers:** four compile-level consumers for A/B/C/D use the
   same contracts and immutable scenarios without native providers or duplicated
   models. Each can exercise a representative request/result path in isolation.
5. **SC5 - Safe shell:** startup and navigation cause zero arrange requests and zero
   native operations. Explicit sample actions are labeled simulated; cancellation,
   progress, and failure responses can be exercised through a controlled substitute.
6. **SC6 - Repeatable tests:** meaningful contract/scenario tests and Avalonia
   headless binding/input tests execute with pass/fail/skip counts, normal nonzero
   failure exit codes, and structured results in an invocation-specific directory.
   Empty or unavailable native suites are reported as skipped, not green coverage.
7. **SC7 - Agent-visible controls:** bounded live UIA checks inspect stable IDs,
   read and change a sample selection, invoke a sample command, and observe its
   resulting state on the compiled shell. No coordinate-click fallback may mask a
   UIA failure. An inaccessible desktop can be recorded as a blocked check, but
   SC7 must be established before the UI lane's automation handoff is marked ready.
8. **SC8 - Test isolation:** concurrent non-desktop invocations have separate settings,
   results, packages/build intermediates as needed, and no mutable scenario state.
   Competing desktop requests serialize or time out explicitly and release ownership.
9. **SC9 - Parallel handoff:** the contract baseline, exact ownership table, scenario
   inventory, runnable check commands, known limitations, and existing behavior
   checklist are documented. All consumer checks pass before phases 2-5 are called
   ready to begin their own implementation plans.

## Decisions

- **D1 - Stack:** .NET 10 LTS, Avalonia 12.2.1, Fluent theme, and
  CommunityToolkit.Mvvm 8.4.2. SDK baseline 10.0.405, with prereleases disabled
  and roll-forward disabled for reproducibility; update the pin deliberately when
  needed. The pinned baseline was restored and built in T2.
- **D2 - Tests:** xUnit.net v3 3.2.2, Avalonia.Headless.XUnit 12.2.1,
  xunit.runner.visualstudio 4.0.2, and Microsoft.NET.Test.Sdk 18.13.0 using the
  VSTest route. Keep the xUnit core aligned with the headless package's declared
  dependency rather than substituting deprecated xUnit v2 or an unverified major.
- **D3 - Layout:** three production assemblies (Core, Windows, Desktop), three test
  assemblies, and a shared test-support library under `avalonia/`. Exact paths and
  ownership are in the plan. No Windows implementation or Avalonia types in Core.
- **D4 - Native integration:** use .NET `LibraryImport`/P/Invoke in the Windows
  assembly when native work begins; no permanent AHK helper or additional native
  interop package is required for the phase 1 contract handoff.
- **D5 - Settings:** version-1 JSON settings contract with typed shortcut bindings,
  game matching, monitor bindings, ordered layout intent, tray action, and diagnostic
  preference. Persistence/import implementation belongs to D in phase 5. Phase 1
  reads/writes only explicitly supplied temporary test data, never the legacy INI.
- **D6 - Automation:** try the installed WinApp CLI 0.7.1 first through UIA on the
  new shell. Keep the old CheckUi/Preview scripts intact; add separate Avalonia
  wrappers during implementation. Appium is not a second framework to install now.
- **D7 - Scheduling:** one coordinator initially owns scaffolding/contracts and a
  common desktop-test reservation. Separate source/test areas enable A/B/C/D after
  the handoff; isolated build state is required before simultaneous writers test.
- **D8 - Compatibility:** preserve Windows 10 as an explicitly tested compatibility
  goal, not a claim of Microsoft servicing support. Provision SDK locally under
  `.tools/dotnet/`; if the selected baseline cannot run on this machine, stop and
  surface the evidence before changing framework/runtime or OS requirements.

## Validation questions

See the [handoff](handoff.md) for the observed outcomes and remaining release coverage.

- **OQ1 - Local runtime compatibility:** can the pinned .NET/Avalonia stack actually
  start on this Windows 10 22H2 machine? Resolved by [T1 and T2](plan.md#tasks);
  a failed bootstrap/startup is an explicit stop, not permission to downgrade.
- **OQ2 - Package/runner integration:** does the researched package baseline restore,
  discover, and execute headless tests together? Resolved by [T2 and T6](plan.md#tasks).
- **OQ3 - Live automation:** can the installed WinApp CLI inspect the new shell and
  drive its selection/button by UIA? Resolved by [T7](plan.md#tasks). If blocked by
  the desktop, report that boundary and keep SC7 incomplete; if product/tool
  incompatibility is demonstrated, ask before selecting another automation stack.
- **OQ4 - Additional coverage:** what Windows 11, mixed-DPI, and later Mac hardware
  is available? Record the inventory in [T8](plan.md#tasks) and carry untested cases
  to phase 6/7; their absence does not block the phase 1 contract foundation.

