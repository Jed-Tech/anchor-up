# Cloud Agent environments

Grok Build reads **one** `platform` per environment file (`ubuntu` or `windows`).
This repository keeps Linux and Windows setup in separate files so Ubuntu agents
stay on the existing bootstrap.

## Linux (default)

`.cursor/environment.json` is the Ubuntu file. Leave it unchanged. Linux VMs
run `avalonia/tools/InstallLinuxToolchain.sh` from `baseInstall` and `install`.

## Windows

Cloud agents already on a Windows VM: follow the ordered runbook in
[WINDOWS-VM-TESTING.md](WINDOWS-VM-TESTING.md).

Do not set `"platform": "windows"` on `.cursor/environment.json`. That would
switch every auto-created environment for this repo to Windows.

Windows setup is a committed PowerShell script plus an optional environment
file you attach in the dashboard:

1. Create a Cloud Agent environment for this repository.
2. Set **Platform** to **Windows**.
3. Set the environment.json location to `.cursor/environment.windows.json`
   (or leave that location on None and paste the `install` command from that
   file into the dashboard **install** field).
4. Run a successful Build. Incremental builds can rerun `install`; the script
   is idempotent and skips pinned tools that are already present.

`environment.windows.json` installs:

- .NET SDK **10.0.405** (official `win-x64` zip, SHA-512 verified) into
  `.tools/dotnet` for `avalonia/tools/Dotnet.ps1`
- PowerShell **7.7.1** portable zip into `.tools/pwsh` — not `winget install
  Microsoft.PowerShell` (the MSIX fails on Server 2022 with “No applicable app
  licenses found”)
- AutoHotkey **2.0.19** from the GitHub release zip into `.tools/AutoHotkey` —
  not `autohotkey.com/download/ahk-v2.zip` (HTTP 403)
- a locked NuGet restore of `avalonia/EveWindowArranger.sln` via
  `avalonia/tools/Dotnet.ps1 restore … --locked-mode`, so the snapshot has a
  warm package cache

Nothing is added to User or Machine PATH. Use
`./avalonia/tools/Dotnet.ps1` and `.tools/pwsh/pwsh.exe` / `.tools/AutoHotkey/AutoHotkey64.exe`.
`pwsh` is not on `PATH`; call `.tools/pwsh/pwsh.exe`. Process-scoped
`DOTNET_ROOT` is only needed when invoking `DisplayTools.exe` directly.

Allowlist note: if the environment restricts egress, allow
`builds.dotnet.microsoft.com` and `github.com`.

## Virtual displays (opt-in)

The Windows image may include the MikeTheTech Virtual Display Driver. The
default single display is **1024x768**, which is too small for native fixtures
(they need a **1240x880** work area). This is **not** part of install.

```powershell
.\.cursor\windows-vdd-displays.ps1 -Action Apply
.\.cursor\windows-vdd-displays.ps1 -Action Restore
```

`Apply` takes ownership of `C:\VirtualDisplayDriver`, sets `<count>2</count>`
in the image’s `vdd_settings.xml`, and sends `SETDISPLAYCOUNT 2` to
`\\.\pipe\MTTVirtualDisplayPipe` (that step adds a second **1024x768**
display). It then calls `ChangeDisplaySettingsEx` **per display** with
`CDS_RESET` so both are **1920x1080**. Do not use the `CDS_NORESET`-then-apply
pattern (it returns `-5` / `DISP_CHANGE_BADPARAM`). Layout is verified with
Win32 `GetMonitorInfo` (WinForms `Screen.AllScreens` can keep reporting
1024x768). Expected after Apply: two 1920x1080 monitors, work area about
1920x1040 each.

`Restore` puts the previous XML back, sends `SETDISPLAYCOUNT 1`, and resets
the remaining display to 1024x768. Capture and restore display config around
tests; do not leave dual displays enabled.
