# Phase 1 planning evidence

Status: read-only environment and documentation research. No SDK was installed,
packages restored, C# projects created, or prototype app launched during planning.
References were checked while preparing this plan; revalidate deliberately if the
implementation baseline changes. These observations are not runtime acceptance.

## Local environment

| Observation | Evidence |
| --- | --- |
| OS/process architecture | Windows NT 10.0.19045.0; x64 OS and process. |
| Installed SDK | `dotnet --list-sdks`: 8.0.428 only, under Program Files. |
| Installed runtimes | Microsoft.NETCore.App, Microsoft.AspNetCore.App, and Microsoft.WindowsDesktop.App 8.0.34. |
| .NET 10 | Not installed in the discovered system SDK/runtime inventory. |
| WinApp CLI | `winapp --version`: 0.7.1; `winapp ui --help` exposes inspect, get-value/property, invoke, set-value, wait-for, and related commands. No Avalonia interaction has been tested. |
| Existing UI tools | `tools/CheckUi.ps1` and `tools/Preview.ps1` are AHK-specific, bounded, isolated checks; they cannot validate the proposed C# app unchanged. |
| Existing behavior | Technical brief and AHK source document on-demand placement, process creation identity, native frame alignment, bounded retries, foreground verification, and manual-release behavior. |
| Workspace | No `.git` metadata detected. No Git initialization or worktrees were created. |

No current monitor inventory, Windows 11 machine, mixed-DPI setup, or actual Mac
test environment was verified during this planning task. Those are explicit
coverage questions, not presumed available hardware.

## Selected versions and upstream evidence

| Selection | Primary source | Interpretation |
| --- | --- | --- |
| SDK 10.0.405 / .NET runtime 10.0.16 | [Microsoft .NET 10 downloads](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) | Exact local-bootstrap baseline; actual Windows 10 startup remains T1-T2. |
| Avalonia 12.2.1 | [NuGet package](https://www.nuget.org/packages/Avalonia/12.2.1) | Explicit package pin; metadata includes `net10.0` compatibility. |
| Avalonia.Desktop 12.2.1 | [NuGet package](https://www.nuget.org/packages/Avalonia.Desktop/12.2.1) | Desktop app foundation. |
| Avalonia.Themes.Fluent 12.2.1 | [NuGet package](https://www.nuget.org/packages/Avalonia.Themes.Fluent/12.2.1) | Standard controls/theme for the sample, without extra custom controls. |
| Avalonia.Headless.XUnit 12.2.1 | [NuGet package](https://www.nuget.org/packages/Avalonia.Headless.XUnit/12.2.1) | Declares xunit.v3.extensibility.core >= 3.2.2; do not copy an older xUnit v2 example blindly. |
| xunit.v3 3.2.2 | [NuGet package](https://www.nuget.org/packages/xunit.v3/3.2.2) | Conservative alignment with the headless dependency; execution compatibility still needs T6. |
| xunit.runner.visualstudio 4.0.2 | [NuGet package](https://www.nuget.org/packages/xunit.runner.visualstudio/4.0.2) | VSTest adapter baseline. |
| Microsoft.NET.Test.Sdk 18.13.0 | [NuGet package](https://www.nuget.org/packages/Microsoft.NET.Test.Sdk/18.13.0) | Test host/tooling baseline. |
| CommunityToolkit.Mvvm 8.4.2 | [NuGet package](https://www.nuget.org/packages/CommunityToolkit.Mvvm/8.4.2) | Minimal standard MVVM support. |

Availability and computed target compatibility do not establish a successful
restore, binary integration, headless test discovery, or desktop startup. T2/T6
are the actual evidence gates. Do not silently replace pins during execution.

## Compatibility and automation findings

- [Avalonia supported platforms](https://docs.avaloniaui.net/docs/supported-platforms)
  lists Windows 10 22H2 x64 as tier 2/best effort and Windows 11 24H2 as tier 1.
- [Microsoft .NET Windows installation/support guidance](https://learn.microsoft.com/en-us/dotnet/core/install/windows)
  and [.NET 10 supported OS list](https://github.com/dotnet/core/blob/main/release-notes/10.0/supported-os.md)
  do not establish supported servicing for ordinary Windows 10 22H2. Successful
  local execution would establish empirical compatibility only. Preserve that
  distinction in the phase 1 handoff and later release claims.
- [SDK selection](https://learn.microsoft.com/en-us/dotnet/core/tools/global-json)
  supports explicit versions and roll-forward policy. Keep selection local to the
  new `avalonia/` subtree and invoke its SDK explicitly.
- [Local SDK install mechanism](https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-install-script)
  supports an explicit version/install directory. Actual execution should use the
  official artifact/checksum and avoid machine-level installation/PATH changes.
- [Avalonia headless platform](https://docs.avaloniaui.net/docs/testing/setting-up-the-headless-platform)
  replaces native windowing. It supports simulated input and optional Skia renders;
  those results do not establish native placement or true hardware scaling.
- [Avalonia xUnit setup](https://docs.avaloniaui.net/docs/testing/headless-xunit)
  requires the headless test integration and application/theme setup; respect its
  dispatcher and isolation rules.
- [WinApp UI automation](https://learn.microsoft.com/en-us/windows/apps/dev-tools/winapp-cli/ui-automation)
  describes UIA inspection and interaction. Installed help is the authority for
  version 0.7.1 syntax; current online examples may describe newer versions.
- [Avalonia desktop automation](https://docs.avaloniaui.net/docs/testing/ui-testing-with-appium)
  explains stable AutomationIds and platform accessibility. Appium remains a possible
  later tool choice, not an assumed prerequisite to install for phase 1.

## Planning conclusions

1. Select the explicit baseline above and resolve executable compatibility first.
2. Existing WinApp CLI availability supports trying the current workflow; it does
   not yet prove inspection/invocation works on the new sample.
3. Use supplied data, typed unknowns, and independent consumers to unblock parallel
   agents without pretending native providers exist.
4. Resolve the remaining empirical questions through named T1/T2/T6/T7/T8 tasks.
   No unresolved product choice requires inventing additional first-release scope.
