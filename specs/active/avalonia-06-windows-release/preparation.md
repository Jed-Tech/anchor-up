# Windows release preparation

## Local packaging evidence

A locked Release rehearsal ran with .NET SDK 10.0.405. Output went to an
ignored integration-worktree directory under `.tools/avalonia/`. Reproduce
the framework-dependent build from the repository root on Windows x64 with
an absolute output directory.

```powershell
$rehearsal = Join-Path (Get-Location).Path ('.tools/avalonia/release-rehearsal-' + [guid]::NewGuid().ToString('N'))
./avalonia/tools/Dotnet.ps1 publish src/EveWindowArranger.Desktop -c Release --no-self-contained '-p:RestoreLockedMode=true' --disable-build-servers -o $rehearsal
```

The rehearsal produced a Windows x64 PE apphost, its dependencies manifest,
and a runtime configuration targeting `Microsoft.NETCore.App` 10.0.0.
It contained 78 files totaling 589,216,548 bytes. It included no AutoHotkey
interpreter or scripts, test outputs, or settings files. Most of the size
came from native assets for multiple operating systems and architectures.
The runtime remains a deployment prerequisite for this packaging mode.
[Microsoft .NET publishing reference](https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-publish)

The locked trial with `-r win-x64` stopped at restore with NU1004. The
Desktop, Core and Windows lock files have no matching runtime target.
Once the distribution format is decided, add and review the runtime-specific
lock graph before testing the smaller payload. Rehearse from those locks and
verify the actual packaged build before release.

## Dependency evidence

The rehearsal dependency manifest recorded 23 package entries. Local
package metadata identified 22 as MIT and
`Avalonia.Angle.Windows.Natives` 2.1.27548.20260419 by its packaged
`LICENSE` file. The package set includes Avalonia, CommunityToolkit.Mvvm,
HarfBuzzSharp, SkiaSharp, MicroCom.Runtime and Tmds.DBus.Protocol. Review
embedded native dependency notices for the chosen payload and select the
application license before distribution.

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
