# M3 Windows installer verification

Test the exact handoff SHA supplied for this run in Jed-Tech/anchor-up.
Record the branch and full SHA in the report. Use the handoff revision
for all checks, including the installed About layout and update behavior.
Use disposable x64 Windows VMs only. Prefer consumer Windows 11 24H2 and
Windows 10 22H2 where available. Identify Server editions separately. Use a
standard user, no live EVE clients, no real user data and no global SDK or
runtime on the install image. Use snapshots to isolate destructive cases.
Only exercise app-owned settings, shortcuts and registry entries inside
the disposable profile. Leave Windows security enabled. No publication,
workflow dispatch, tagging, commits, pushes or changes to Jeff's PC.

## Build and identify the inputs

1. Check out the supplied SHA in a clean clone. Verify `git rev-parse HEAD`,
   empty `git status --porcelain`, and `git ls-files --eol '*.axaml'` showing
   `w/lf`. Provision the local SDK per [the README](../../../avalonia/README.md).
   Use PowerShell 5.1 or PowerShell 7 for both builds and record which
   one was used. From the repository root run

   ```powershell
   $ErrorActionPreference = 'Stop'
   $env:DOTNET_ADD_GLOBAL_TOOLS_TO_PATH = 'false'
   $build = ./avalonia/tools/BuildWindowsPackage.ps1 -TimeoutSeconds 300 | ConvertFrom-Json
   if ($build.Outcome -ne 'Passed') { throw $build.Reason }
   $summary = Join-Path (Split-Path $build.Manifest) 'summary.json'
   $pack = ./avalonia/tools/BuildWindowsInstaller.ps1 -Summary $summary | ConvertFrom-Json
   $pack | Format-List
   if ((Get-FileHash $pack.Setup).Hash -ne $pack.SetupSha256) { throw 'Setup mismatch' }
   ```

   Also verify `libSkiaSharp.dll` in the payload `app` folder hashes to
   the reviewed pin
   `9F01058A37F223FD03CE5E25CDF7A7D986EA5421CC6F291DC27520E646138A44`
   (enforced locally by `TestReleaseInputs.ps1`). Report any mismatch
   as a blocker; do not substitute hashes from earlier builds.
2. Retain 0.9.0 Setup, checksum, manifest, both summaries and pack log.
   Run `./avalonia/tools/BuildSourceArchive.ps1` on the clean clone. Extract
   its rehearsal ZIP outside Git, provision the same SDK and set process-only
   `$env:SourceRevisionId` to the full handoff SHA. Repeat step 1's build
   commands there. Compare payload manifest, ZIP, full package and Setup
   SHA-256. Report mismatches with differing filenames. Do not substitute
   hashes from earlier uncommitted builds.
3. In a separate disposable copy of the same revision, run
   `./avalonia/tools/Version.ps1 patch` once. Verify only Version.props changed
   to 0.9.1. Repeat the package and installer commands. Label 0.9.1 as a
   local upgrade fixture. Keep the two identically named Setup files in
   distinct folders. Verify both SHA-256 values on the install VM.

## Lifecycle scenarios

Record each ID independently. Restore a clean snapshot between branches
of the test. Wait for any active arrangement to finish before running Setup.

| ID | Action and expected evidence |
|---|---|
| A | Install 0.9.0 interactively. Record progress, elevation, trust prompts, antivirus response, runtime prompts and exit code. Expect no UAC or runtime download, visible Clients and correct icon. At 584 × 166 verify the About version, copyright, License opening `current\LICENSE.txt` (MPL 2.0) and Website opening `https://github.com/Jed-Tech/anchor-up#readme`. Confirm `current\THIRD-PARTY-NOTICES.txt` ships without a button. |
| B | Verify the Start menu shortcut opens the app, no Desktop shortcut, one Apps entry and no default sign-in value. Check the stable launcher and current app paths below. Record Setup, installed tree, current and package cache bytes. |
| C | From a fresh snapshot install with `--silent`. Expect no launch. Launch from Start, save a distinctive monitor layout and preferences, choose tray Exit, then relaunch. Verify schema 2, saved layout, backups and logs under the data root only. No migration expected. |
| D | Enable Start with Windows. Verify the quoted stable command below. Launch that command after tray Exit. Expect tray-only startup, then one window on normal launch. Disable and verify value removal. Enable again for upgrade. |
| E | Check the manual button beside Version in About. At 584 × 433 verify Settings → Tray & startup shows Check for Updates on startup directly below Start Anchor Up with Windows without scrolling. Verify GitHub tooltips, default-off behavior and opt-in persistence. Test offline failure and slow requests without blocking startup or navigation. Where network evidence is available verify one GET to https://jed-tech.github.io/anchor-up/updates/releases.win.json per check, record response bytes, no Releases API requests,, no asset downloads or automatic restart. Record any available version and user-initiated release link. No real releases needed. |
| F | Snapshot installed 0.9.0 with saved layout. Run interactive 0.9.1 Setup, cancel at Update and verify 0.9.0 remains usable. Then exit and upgrade. Verify 0.9.1 in About and Apps, shortcut works, quiet start still works, saved settings and layout survive, old cache retired. Repeat silently from the snapshot. |
| G | Independently repeat the upgrade with the old app hidden to tray and with a disposable unsaved editor change. Record forced exit, stale icons, visible relaunch and loss of draft separately from saved data. Confirm the warning in Settings. Verify no duplicate process persists. |
| H | Offer 0.9.0 over 0.9.1. Record the downgrade warning, cancel and confirm 0.9.1 remains. Only in a separate snapshot exercise an explicit downgrade and check saved data. |
| I | Uninstall through Apps with sign-in enabled. Verify removal of the install tree, shortcut, Apps entry and app-owned Run value. Verify retained settings and logs. Reinstall and confirm layout recovery. Record whether retained opt-in is reapplied on launch. Repeat silent uninstall via Update.exe --uninstall --silent. |
| J | In a disposable snapshot interrupt only the launched test Setup during extraction, then rerun the same verified Setup. Verify one functional installation, valid shortcuts and intact existing user data. Record timing and any partial state. |
| K | If a legitimate browser download is available, verify its hash and Zone.Identifier before testing SmartScreen and Defender. Report local copies without Mark of the Web as untested for internet trust prompts. Do not upload the installer or bypass a block. |

## Paths and report

- Installation uses `%LOCALAPPDATA%\AnchorUp-EVE\` with `Anchor Up.exe`,
  `Update.exe`, `current\EveWindowArranger.Desktop.exe` and `packages\`.
  The managed Start menu shortcut may point into `current\`.
- Data uses `%LOCALAPPDATA%\AnchorUp-EVE-Data\`. The Run value named
  `AnchorUp-EVE` under `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`
  must contain the expanded absolute path in quotes followed by ` --startup`,
  for example `"C:\Users\Tester\AppData\Local\AnchorUp-EVE\Anchor Up.exe" --startup`.
- Return OS edition and build, account privileges, SDK and runtime presence,
  exact Git SHA, versions, hashes and sizes, plus pass/fail/blocked/skipped
  per ID and subcase. Include expected vs actual behavior, reproduction
  steps, redacted screenshots or log excerpts, and VM cleanup status.
  Capture installer logs under `%LOCALAPPDATA%\velopack\`. Report blockers
  independently and continue safe unrelated cases. Do not change the code.
