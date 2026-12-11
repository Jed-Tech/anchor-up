# Eve Window Arranger Avalonia foundation

The Phase 1 Windows shell displays simulated presets and outcomes. It uses a
scripted arrangement engine, and startup and selection leave it idle. The
AutoHotkey app remains the entry point for arranging real EVE clients.

## Build and run

Run these commands from the repository root in PowerShell. The wrappers select
the workspace SDK from `.tools/dotnet/` and run it with `avalonia/` as its working
directory. On a fresh workspace, provision the pinned Windows x64 SDK using
Microsoft’s release metadata and verify the published SHA-512 before extraction.
See the [toolchain evidence](../specs/active/avalonia-01-foundation/handoff.md#toolchain-and-coverage).

```powershell
./avalonia/tools/Dotnet.ps1 --version
./avalonia/tools/Dotnet.ps1 restore EveWindowArranger.sln --locked-mode
./avalonia/tools/Dotnet.ps1 build EveWindowArranger.sln --no-restore
./avalonia/tools/Dotnet.ps1 run --project src/EveWindowArranger.Desktop --no-build
```

Choose a preset and select **Run sample**. **Missing display** shows the failure
path. **Cancel sample** is available while the simulated request is running.
The desktop wrappers pass an explicit per-run data root for the state evidence.

## Verification

```powershell
./avalonia/tools/Test.ps1 -Suite Contracts
./avalonia/tools/Test.ps1 -Suite Headless
./avalonia/tools/Test.ps1 -Suite Windows
./avalonia/tools/TestDesktopReservation.ps1
./avalonia/tools/CheckUi.ps1
./avalonia/tools/Preview.ps1
```

Each check writes a `summary.json` and, where applicable, `commands.log`, TRX, or
a PNG under `.tools/avalonia/<run-id>/`. Tests have separate data, binaries, and
MSBuild intermediates. The locked restores share NuGet's workspace package cache.
Run the desktop checks one at a time, including alongside the legacy UI scripts,
which do not participate in the Avalonia mutex.

See the [contract baseline](../specs/active/avalonia-01-foundation/contracts.md)
and [Phase 1 handoff](../specs/active/avalonia-01-foundation/handoff.md) for the
exact ownership table, scenario inventory, local evidence, and remaining
Windows 11, mixed-DPI, and macOS coverage.
