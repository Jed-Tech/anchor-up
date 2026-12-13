# Windows release preparation

## Local Windows x64 package

Run from the repository root on Windows with the workspace .NET SDK 10.0.405.

```powershell
./avalonia/tools/BuildWindowsPackage.ps1
```

The script builds a locked, unsigned Release payload in the ignored
`.tools/avalonia/windows-x64-package-*/app/` directory. The run directory
contains a file-by-file `SHA256SUMS.txt`, a summary and the build log.
The payload needs a compatible .NET 10 runtime.
[Microsoft .NET publishing reference](https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-publish)

The initial `-r win-x64` trial hit NU1004 because the regular Desktop, Core
and Windows locks have a portable dependency graph. The opt-in MSBuild
profile selects separate `packages.win-x64.lock.json` files for the app and
its references. The regular graphs are identical, and every x64 dependency
version and package hash matches its portable entry. The framework-dependent
profile skips downloading framework runtime packs that are outside its
payload.

Two locked builds with separate output and intermediate directories produced
identical SHA-256 values for all 40 files, totaling 134,025,892 bytes. Both
payloads had an unsigned Windows x64 PE apphost, a `win-x64` dependency
manifest and `Microsoft.NETCore.App` 10.0.0 in the runtime configuration.
The package has no AutoHotkey interpreter or scripts, test results, or settings.

For this profile, compiler path mapping stabilizes symbols across build
directories. The Desktop assembly embeds its portable PDB so the XAML
compiler cannot reinsert an external intermediate path. Ordinary project
builds keep their existing settings.
[Microsoft C# compiler options](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/compiler-options/code-generation#debugtype)


## Dependency evidence

The Windows x64 manifest records 19 packages. Local package metadata
identifies 18 as MIT and `Avalonia.Angle.Windows.Natives`
2.1.27548.20260419 by its packaged `LICENSE` file. Review embedded native
dependency notices for the chosen payload and select the application
license before distribution.

## Merged private Windows shell

PR #2 (`459143d`) merged the warm-industrial Clients screen and left navigation
(Clients / Windows / Settings) into the no-argument Avalonia Windows shell
(`PrivateWindow`). The ordinary automated suites passed 139 tests with 0 failures
and 2 opt-in Windows checks skipped: Contracts 57, Headless 35, Windows 47. A
fresh private x64 package was built and its zero-argument launch verified.
Windows and Settings screen design remains open; native dark caption appearance
can vary on Windows 10. Phase 1 is archived in the
[completed foundation folder](../../completed/avalonia-01-foundation/handoff.md).
This private package evidence does not close the public release gates below.

## Windows-first internal build

### Supervised two-client check

With Jeff present, the private two-slot build was tested with two restored EVE
clients and two 1920 × 1080 work areas. The first client moved from (480, 75)
to (0, 0), retaining its 1040 × 1080 frame. After Jeff manually moved it to
(35, 629) and opened a second client, Arrange New left the first at (35, 629)
and moved the second from (807, 221) to (1920, 0). Arrange All then placed the
first at (0, 0) and left the second at (1920, 0); both remained 1040 × 1080.
Jeff triggered each arrange operation. Focus and stacking were not independently
measured during this run. The two-client build passed 125 automated tests, with
2 interactive checks skipped. Each window is preflighted separately, so a batch can
partially succeed if a later window cannot be moved.

The private-build direction is move-only: preserve the current visible window
size, reject a window that does not fit its assigned slot, and require a new
review if the display snapshot changes. Do not restore, resize, activate, or
move clients automatically. Settings for this composition are isolated under
`LocalAppData/AnchorUp/PrivateWindows` and are only saved on request.

The current private backend permits one or two eligible clients per batch;
each destination is a full explicitly assigned work area. The preview rejects
overlapping slots and the move-only engine does not repeat slots at capacity.
This does not detect overlap with unrelated desktop windows. It compares the
observed source frame again immediately before the move, but Windows does not
make that comparison and the subsequent move atomic. Concurrent dragging is
not supported: do not touch the client during an arrange operation.

### Supervised synthetic reset

During Jeff's verification, the synthetic Arrange All reset passed: after a
fixture was manually moved, Arrange All returned the fixtures to their assigned
rectangles. Arrange New had also preserved a manually moved synthetic fixture
in two supervised checks.

### Separately authorized one-client smoke

During Jeff's verification, the one-client move passed with his eligible EVE
client. The subsequent supervised two-client check is recorded above.

Defer broad hardware coverage, tray and hotkeys, installer choice, signing and
macOS for the private first build. The public release gates below still apply.

## Validation still needed

| Area | Evidence and remaining check |
| --- | --- |
| Windows 10 x64 | Development and isolated fixture checks ran on build 19045. Repeat startup, workflow, and shutdown from the final package. |
| Windows 11 x64 | Final-package validation needs an available Windows 11 environment. |
| Display configurations | Two 1920 × 1080 displays at 100% were observed. Mixed-scale coordinates have fixture coverage. Mixed-DPI hardware, portrait, hot-plug and broader work-area cases remain open for the release claim. |
| Real EVE | Fixture evidence covers placement mechanics. EVE sizing, manual adjustments and foreground invocation need separately authorized checks. |
| Shell and settings | Verify the [Phase 5 decisions](../avalonia-05-workflows-settings/avalonia-05-workflows-settings_spec.md#decisions) in the final package: isolated production-equivalent storage and recovery, startup, activation, tray, shortcuts, exit, notifications and log privacy. |

Decide the first distribution format, runtime packaging, application license
and signing expectation. Use those decisions to finalize the release spec and
supported Windows and hardware claims.
