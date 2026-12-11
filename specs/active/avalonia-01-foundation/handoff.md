# Phase 1 handoff

Completed on Fractal-Meshify under `spar-act`. Contract revision 1 is ready for
the display, placement, layout, and workflow lanes to use in their own planned
work. The Windows shell uses simulated data and has no native provider.

## Toolchain and coverage

- Windows 10 Pro 22H2 x64, build 19045. The workspace-local Microsoft SDK is
  `10.0.405` with .NET runtime `10.0.16`. All seven projects target `net10.0`.
  `global.json` disables roll-forward and prereleases.
- The Microsoft `dotnet-sdk-10.0.405-win-x64.zip` SHA-512 was verified before
  extraction. The published hash is
  `0f6f74b00a3a610520f722ae54ef00fdd5039df797eae23f42ed705a0d7d156759ca4aedbf888f5039d60d75e9a547e330e03e3f73a567a06c519fb09237c282`.
- Seven lock files reproduce the direct package versions. Avalonia,
  Avalonia.Desktop, Avalonia.Themes.Fluent, and Avalonia.Headless.XUnit resolved
  to `12.2.1`, CommunityToolkit.Mvvm to `8.4.2`, xunit.v3 to `3.2.2`,
  xunit.runner.visualstudio to `4.0.2`, and Microsoft.NET.Test.Sdk to `18.13.0`.
  The tests use VSTest with the xUnit v3 adapter.
- Local startup, clean exit, UI Automation, and rendering passed on Windows 10.
  Avalonia lists Windows 10 22H2 x64 as Tier 2. This is empirical compatibility
  with this machine and pinned stack. See [Avalonia support](https://docs.avaloniaui.net/docs/supported-platforms)
  and the [.NET 10 supported OS table](https://github.com/dotnet/core/blob/main/release-notes/10.0/supported-os.md).
- Windows reported two 1920 × 1080 desktop displays. Mixed-DPI behavior,
  physical monitor identity, and real EVE placement were outside these checks.
  Windows 11 24H2+ x64 and the Windows hardware matrix remain Phase 6 coverage.
  macOS and its hardware inventory remain Phase 7 coverage.

## Acceptance evidence

Commands below were run from the repository root. Run IDs refer to
`.tools/avalonia/<run-id>/`. Test runs contain `summary.json`, `results.trx` and
`commands.log`. The desktop runs contain JSON summaries and evidence described
below. A suite with skipped coverage retains its pass, fail, and skip counts.

| Criteria | Command and result |
| --- | --- |
| SC1 | `.tools/dotnet/dotnet.exe --version` reported `10.0.405`. `./avalonia/tools/Dotnet.ps1 restore EveWindowArranger.sln`, `build EveWindowArranger.sln --no-restore`, and `restore EveWindowArranger.sln --locked-mode` succeeded. The build reported zero warnings and errors. |
| SC2 | Started `avalonia/src/EveWindowArranger.Desktop/bin/Debug/net10.0/EveWindowArranger.Desktop.exe` against the local SDK with isolated data. The titled window opened and shut down with code 0. Initial `startup-a403b74f21d140caa5c7c9206bb3c878/startup.txt`. Final UIA and preview also exited normally using `--data-root`. |
| SC3–SC4 | `./avalonia/tools/Test.ps1 -Suite Contracts` passed 8, failed 0, skipped 0. Run `contracts-0089a79cb49b40aba6343acf22e8e8ac`. A read and matched a display snapshot with ambiguous identity and a revision change. B observed a fixture identity and received simulated, stale, and failure results. C consumed one selected display and explicit unknown sizing. D loaded schema 1 and submitted and cancelled a sample batch. |
| SC5 | `./avalonia/tools/Test.ps1 -Suite Headless` passed 4, failed 0, skipped 0. Run `headless-a80617a5ecec46efa7d7c16e5cd75b08`. Fluent startup and selection were idle. The real sample view exercised bound input, simulated busy, cancel, and failure. Live evidence also recorded zero requests before the button and zero native operations. |
| SC6 | The contract and headless wrappers wrote per-run TRX and JSON. `./avalonia/tools/Test.ps1 -Suite Windows` passed the native availability boundary and skipped the native implementation test, with 1 passed, 0 failed, 1 skipped. Run `windows-f5cbde4f0f314c3bb029a9c5d7ce5772`. The skip reason comes from the per-test TRX entry. |
| SC7 | `./avalonia/tools/CheckUi.ps1` passed with WinApp CLI `0.7.1`. Run `uia-b1baf433673c48f6a71b33ea348201dd`. WinApp inspected the tree, read `PresetSingle`, selected `PresetTwo` via UIA, invoked `RunSample`, and read `SampleStatus` as `Simulated: Completed`. State recorded 1 simulated arrange request and 0 native calls. `./avalonia/tools/Preview.ps1` passed in `preview-1354afc71486451b9127b26156f8fc4d`. The first capture method returned a blank frame. One screen-region fallback yielded `foundation.png`, which showed all three presets, both buttons, and the ready status. |
| SC8 | The final Contracts, Headless, and Windows invocations started concurrently at 03:30:24 UTC with distinct data, bin, obj and results paths. Contracts and Windows TRX execution overlapped. The SDK and NuGet packages were shared within the workspace. `./avalonia/tools/TestDesktopReservation.ps1` passed in `reservation-0140983bf61d43b4859169e4e520d893`. Its second process timed out in 3 seconds, returned code 1 and `Blocked`, and wrote no shell state. The mutex was reacquired after release. |
| SC9 | Readme, revision-1 interfaces, ownership, scenarios, existing behavior, commands, and coverage are recorded here and in the [Avalonia README](../../../avalonia/README.md). SHA-256 matched all 40 entries recorded before implementation, including legacy AHK source, tools, fixtures, release artifacts, and in-workspace settings. AppData settings retained a last-write time before implementation. The baseline has no AppData hash. Git metadata was absent, so preservation used the hash manifest and scoped file review. |

Desktop verification was serial and limited to the owned Avalonia process.
The shell was composed solely with the sample engine. No EVE windows or
production settings APIs were used. The first SDK start generated a development
certificate. That certificate was removed, and both SDK entry points disable
future certificate generation. The system SDK stayed at `8.0.428`.

## Revision 1 contracts and scenarios

The following source files define the public signatures. Use them as the
reference for consumers and request shared changes through the coordinator.

| Contract group | Source and entry points |
| --- | --- |
| Displays and coordinates | [Displays.cs](../../../avalonia/src/EveWindowArranger.Core/Contracts/Displays.cs) owns `DesktopRect`, `PixelSize`, display snapshots and monitor matches. `IDisplaySource.GetSnapshotAsync` / `Subscribe` and `IMonitorBindingResolver.Resolve` carry the snapshot revision, explicit units, and ambiguous candidate IDs. |
| Windows and constraints | [Windows.cs](../../../avalonia/src/EveWindowArranger.Core/Contracts/Windows.cs) owns `WindowIdentity`, `WindowDescriptor`, `WindowObservation`, `WindowConstraints`, and typed operation results. `IWindowBackend` exposes `DiscoverAsync`, `ObserveAsync`, `GetConstraintsAsync`, `RestoreAsync`, `MoveAsync`, `ActivateAsync`, and `Subscribe`. Window tokens are opaque and sizing has explicit known, unknown, and unsupported states. |
| Layouts | [Layouts.cs](../../../avalonia/src/EveWindowArranger.Core/Contracts/Layouts.cs) owns `LayoutDefinition`, `LayoutRequest`, `LayoutResolution`, `ResolvedTarget`, and findings. `ILayoutResolver.Resolve(LayoutRequest)` receives immutable inputs. Targets retain their context and revision via constraints. |
| Arrangement | [Arrangement.cs](../../../avalonia/src/EveWindowArranger.Core/Contracts/Arrangement.cs) owns requests, batch progress, outcomes, and assignment state. `IArrangementEngine` exposes `ReadState`, `StartAsync`, `CancelAsync`, and `Subscribe`. |
| Settings and app shell | [Settings.cs](../../../avalonia/src/EveWindowArranger.Core/Contracts/Settings.cs) owns `AppSettingsV1`, typed shortcuts, `SettingsJson.Read` / `Write`, and import proposals. `ISettingsStore` takes an explicit data root. `ILegacySettingsImporter.ProposeAsync` takes supplied data, and `IAppShellAdapter` exposes explicit activation, identify, subscription, and disposal. |

[Scenarios.cs](../../../avalonia/tests/EveWindowArranger.TestSupport/Scenarios.cs)
contains explicit facts for S01 ordered compatibility positions and installation
sizing evidence, S02 unselected displays, S03 negative origins and portrait,
S04 mixed scale with physical pixel coordinates, S05 ambiguous identity,
S06 missing monitor and stale revisions, S07 oversize and unknown constraints,
S08 simulated busy/completed/failed/released/cancelled outcomes, and S09
schema round-trip and bad input. The tests use per-test scripted providers and
shared immutable facts. `FixtureProtocol.cs` pairs expected versus independently
measured bounds, focus, and stack position with an allowable fixture identity.

## Ownership

Paths are relative to `avalonia/`. The coordinator owns shared contracts and
takes requests for build references or package changes. Each owner edits only
the listed areas. Serialize real-desktop activity using
`Local\EveWindowArranger.DesktopTests`. Keep legacy checks out of the same
desktop time window because they do not acquire this mutex.

| Owner | Exclusive write areas |
| --- | --- |
| Coordinator | `src/EveWindowArranger.Core/Contracts/`, `src/EveWindowArranger.Desktop/Composition/`, `src/EveWindowArranger.Desktop/Foundation/`, app root files, project and solution files, locks and build config, `tests/EveWindowArranger.TestSupport/`, `tests/EveWindowArranger.Core.Tests/Contracts/`, shared tools and integration evidence. |
| A · Displays | `src/EveWindowArranger.Windows/Displays/`, `tests/EveWindowArranger.Windows.Tests/Displays/`. Provides display metadata for D and binding resolution for settings import. |
| B · Placement | `src/EveWindowArranger.Windows/WindowControl/`, `src/EveWindowArranger.Core/Arrangement/`, `tests/EveWindowArranger.Windows.Tests/WindowControl/`, `tests/EveWindowArranger.Core.Tests/Arrangement/`. Owns allocation and session state. |
| C · Layouts | `src/EveWindowArranger.Core/Layouts/`, `tests/EveWindowArranger.Core.Tests/Layouts/`. Owns target geometry and fit findings. |
| D · Workflows/settings | `src/EveWindowArranger.Desktop/Views/`, `ViewModels/`, `Platform/` within that project, `src/EveWindowArranger.Core/Configuration/`, `tests/EveWindowArranger.Desktop.Tests/Workflows/`, `tests/EveWindowArranger.Core.Tests/Configuration/`. Owns overlays, import and app workflows. |

## Existing behavior to carry forward

- Startup, discovery and navigation are idle. Arrange all explicitly resets
  allocation. Arrange new handles unarranged or previously failed clients and
  protects arranged or manually released clients.
- Arrange oldest process first. Preserve explicit monitor assignments and the
  M1-left, M1-right, M2-left, M2-right compatibility order. Respect work areas
  and measured sizing limits.
- Verify actual visible-frame placement, foreground transitions, later-above-earlier
  stacking, final focus, and manual release. Cancel releases pending jobs.
- Keep production AppData settings and legacy import separate from fixture data.
  Preserve tray and shortcut behavior through the Phase 5 workflows. The
  [technical brief](../../../TECHNICAL_BRIEF.md) and [validation record](../../../VALIDATION.md)
  describe the existing behavior and prior AHK evidence.
