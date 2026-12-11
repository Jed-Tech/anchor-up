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

## Validation still needed

| Area | Evidence and remaining check |
| --- | --- |
| Windows 10 x64 | Development and isolated fixture checks ran on build 19045. Repeat startup, workflow, and shutdown from the final package. |
| Windows 11 x64 | Final-package validation needs an available Windows 11 environment. |
| Display configurations | Two 1920 × 1080 displays at 100% were observed. Mixed-scale coordinates have fixture coverage. Mixed-DPI hardware, portrait, hot-plug and broader work-area cases remain open for the release claim. |
| Real EVE | Fixture evidence covers placement mechanics. EVE sizing, manual adjustments and foreground invocation need separately authorized checks. |
| Shell and settings | Final-package checks still need approved production storage, migration, tray, shortcuts, restart and legacy-controller coexistence behavior. |

Decide the first distribution format, runtime packaging, application license
and signing expectation. Use those decisions to finalize the release spec and
supported Windows and hardware claims.
