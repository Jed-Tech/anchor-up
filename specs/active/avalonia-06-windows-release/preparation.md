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

## Windows-first internal build

### Supervised two-client check

With Jeff present, the private two-slot build was tested with two restored EVE
clients and two 1920 × 1080 work areas. The first client moved from (480, 75)
to (0, 0), retaining its 1040 × 1080 frame. After Jeff manually moved it to
(35, 629) and opened a second client, Arrange New left the first at (35, 629)
and moved the second from (807, 221) to (1920, 0). Arrange All then placed the
first at (0, 0) and left the second at (1920, 0); both remained 1040 × 1080.
Jeff triggered each arrange operation. Focus and stacking were not independently
measured during this run. Each window is preflighted separately, so a batch can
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

### Supervised synthetic reset (not yet run)

From the repository root, first build the Debug Desktop project with SDK
10.0.405. The following uses the existing synthetic fixture and reserves the
desktop until the workflow window closes; it does not launch the real-client
backend. Run only when Jeff is present and the desktop is available:

```powershell
$sdk = 'C:\Users\jedde\GithubRepos\eve-window-distributor\.tools\dotnet'
$env:DOTNET_ROOT = $sdk
$env:DOTNET_ROOT_X64 = $sdk
& "$sdk\dotnet.exe" build ./avalonia/src/EveWindowArranger.Desktop -c Debug -p:RestoreLockedMode=true --disable-build-servers
if ($LASTEXITCODE -ne 0) { throw 'Debug build failed.' }
$root = Join-Path (Get-Location) ('.tools/avalonia/supervised-reset-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $root | Out-Null
$env:EVE_FOUNDATION_TEST_ROOT = (Resolve-Path $root).Path
$env:EVE_NATIVE_WORKFLOW_INTERPRETER = 'C:\Users\jedde\GithubRepos\eve-window-distributor\.tools\AutoHotkey\AutoHotkey64.exe'
$env:EVE_NATIVE_WORKFLOW_SCRIPT = (Resolve-Path ./tests/Fixture.ahk).Path
$mutex = [Threading.Mutex]::new($false, 'Local\EveWindowArranger.DesktopTests')
$held = $false
try {
    $held = $mutex.WaitOne(0)
    if (!$held) { throw 'The desktop reservation is in use.' }
    Start-Process -FilePath ./avalonia/src/EveWindowArranger.Desktop/bin/Debug/net10.0/EveWindowArranger.Desktop.exe -ArgumentList @('--native-workflow-fixture', '--data-root', ('"' + $env:EVE_FOUNDATION_TEST_ROOT + '"')) -Wait
} finally {
    if ($held) { $mutex.ReleaseMutex() }
    $mutex.Dispose()
}
Write-Host "Evidence directory: $root"
```

Choose the display already selected by the fixture, click Assign display, and
confirm the preview is ready. Click Arrange All; confirm both fixtures reach
their assigned rectangles. Drag one fixture, wait until the drag ends, and
click Arrange All again. Both should return to the previewed rectangles.
Close the workflow and check `workflow-evidence-warning.txt` and
`workflow-state.json` (`MissedEvidenceWrites` and `FixtureFrame`). This is
the existing fixture arrangement engine, not the new production backend.

### Separately authorized one-client smoke (not yet run)

After the code review, headless rerun and synthetic reset, Jeff must explicitly
authorize movement of his one eligible EVE client. With only that client open,
launch `./avalonia/src/EveWindowArranger.Desktop/bin/Debug/net10.0/EveWindowArranger.Desktop.exe`
without fixture arguments. Select and explicitly assign a display, review the
full-work-area preview, and confirm the current client dimensions fit. Keep the
mouse off the client while clicking Arrange All. Check that its dimensions,
focus and stacking are unchanged and that its visible frame moved to the work
area origin. After the command ends, drag it manually and click Arrange New;
confirm the manual position remains. Stop if the app reports stale or failed
evidence. Do not save or load settings during this check.

Arrange New preserved the moved synthetic fixture in two supervised checks.
The final Arrange All reset remains unverified because the fixture app exited
while replacing its evidence file.

1. Use one supervised synthetic rerun to verify the reset. Drag a fixture to
   establish manual adjustment, then invoke Arrange All and confirm both
   fixtures return to their assigned rectangles. Check the run directory for
   `workflow-evidence-warning.txt` and record any missed snapshots.
2. Complete headless verification and review of the in-progress private
   composition and real-client backend, including the move-only limitations.
3. Build the internal Windows x64 package. With explicit consent for real-client
   effects, run one smoke check that assigns a monitor, reviews the preview,
   invokes Arrange All, then checks that Arrange New preserves a manually moved
   client. Use this check to decide whether the internal build is ready.

Defer broad hardware coverage, tray and hotkeys, installer choice, signing and
macOS for the private first build. The public release gates below still apply.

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
