# Eve Window Arranger Avalonia foundation

The no-argument Windows shell opens the private Clients screen with navigation
for Clients, Windows, and Settings. The earlier Phase 1 foundation shell uses
simulated presets and outcomes. See the [roadmap](../specs/AVALONIA-ROADMAP.md)
for private build evidence and remaining release work.

## Build and run

Run these commands from the repository root in PowerShell. The wrappers select
the workspace SDK from `.tools/dotnet/` (`dotnet.exe` on Windows, `dotnet` on
Linux) and run it with `avalonia/` as its working directory. On a fresh Windows
workspace, provision the pinned Windows x64 SDK using Microsoft’s release
metadata and verify the published SHA-512 before extraction. Grok Build Linux
VMs install the same SDK 10.0.405 plus PowerShell 7 through
`.cursor/environment.json`. See the [toolchain evidence](../specs/completed/avalonia-01-foundation/handoff.md#toolchain-and-coverage).

```powershell
./avalonia/tools/Dotnet.ps1 --version
./avalonia/tools/Dotnet.ps1 restore EveWindowArranger.sln --locked-mode
./avalonia/tools/Dotnet.ps1 build EveWindowArranger.sln --no-restore
./avalonia/tools/Dotnet.ps1 run --project src/EveWindowArranger.Desktop --no-build
```

The desktop verification wrappers use the foundation sample and pass an explicit
per-run data root for the state evidence.

## Verification

```powershell
./avalonia/tools/Test.ps1 -Suite Contracts
./avalonia/tools/Test.ps1 -Suite Headless
./avalonia/tools/Test.ps1 -Suite Windows
./avalonia/tools/TestDesktopReservation.ps1
./avalonia/tools/CheckUi.ps1
./avalonia/tools/Preview.ps1
```

Contracts and Headless are the Linux cloud-agent suites. Windows,
NativeFixtures, NativeAdaptiveFixtures, CheckUi, CheckWorkflowUi, Preview,
desktop reservation, and fixture handshake stay Windows-only.

Each check writes a `summary.json` and, where applicable, `commands.log`, TRX, or
a PNG under `.tools/avalonia/<run-id>/`. Tests have separate data, binaries, and
MSBuild intermediates. The locked restores share NuGet's workspace package cache.
Run the desktop checks one at a time, including alongside the legacy UI scripts,
which do not participate in the Avalonia mutex.

See the [contract baseline](../specs/completed/avalonia-01-foundation/contracts.md)
and [Phase 1 handoff](../specs/completed/avalonia-01-foundation/handoff.md) for the
exact ownership table, scenario inventory, local evidence, and remaining
Windows 11, mixed-DPI, and macOS coverage.
