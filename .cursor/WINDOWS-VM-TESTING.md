# Windows VM testing runbook (cloud agents)

Plain steps for a Grok Build Windows VM. Do not change product code, tests, or flags. Do not edit `.cursor/environment.json` (Linux). Restore the display layout when you are done.

## 1. Setup

1. From the repo root, if `.tools\dotnet` is missing, run `.cursor\windows-setup.ps1`.
2. Set **process-scoped** `DOTNET_ROOT` to `.tools\dotnet` (`DisplayTools.exe` needs it). Do not use `setx` or other persistent PATH/SDK changes.
3. Build with `avalonia\tools\Dotnet.ps1` (version, locked restore, then build). See `.cursor\README.md`.

## 2. Windows suite

On the **default single display** (1024x768 is fine here):

```powershell
.\avalonia\tools\Test.ps1 -Suite Windows
```

Expect **129 passed / 2 skipped**.

## 3. Two displays

Native fixtures need a **work area of at least 1240x880**. The default VDD display is too small.

```powershell
.\.cursor\windows-vdd-displays.ps1 -Action Apply
```

Take ownership of `C:\VirtualDisplayDriver` if needed (the helper elevates). Verify with Win32 **GetMonitorInfo**, not WinForms `Screen.AllScreens` (that API can stay at 1024x768). Expect two 1920x1080 monitors, work area about 1920x1040 each. Restore with `-Action Restore` when finished.

## 4. NativeFixtures / NativeAdaptiveFixtures

The agent is the operator. When the **Anchor Up fixture controller** window appears, use computer use to click **Run focus check** in that window. Never change code or flags to skip that prompt.

```powershell
.\avalonia\tools\Test.ps1 -Suite NativeFixtures
.\avalonia\tools\Test.ps1 -Suite NativeAdaptiveFixtures
```

## 5. Q53 supervised Extend → Duplicate → Extend

Follow the packet; do not invent a shorter procedure:

- [windows-run-packet.md](../specs/completed/avalonia-02-monitor-discovery/windows-run-packet.md)
- [q53-virtual-clone-fix.md](../specs/completed/avalonia-02-monitor-discovery/q53-virtual-clone-fix.md)
- [p2-09-acceptance.md](../specs/completed/avalonia-02-monitor-discovery/p2-09-acceptance.md)

Start in **Extend**. Switch only with `DisplaySwitch.exe /clone` and `DisplaySwitch.exe /extend`, and only **after each stage file is accepted**. Confirm clone with **QueryDisplayConfig** before recording Duplicate evidence.

Passing reference on **main** `9f57e94`, run `windows-e1fec491922545919e00fa17cdef4772`: extend rev1; duplicate rev2 `OneSurfaceWithTwoRoutes` `CrossViewClone` true; extend-restored rev3. No revert dialog appeared.

## 6. Still needs Jeff’s real PC

A Windows VM does **not** cover:

- Packet step (b)
- Settings **Identify** on physical panels
- Live EVE runs
- Any claim about mixed real drivers
