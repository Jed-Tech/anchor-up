# Eve Window Arranger

A small AutoHotkey v2 utility for arranging EVE Online windows across two monitors.
**Nothing moves automatically.** Launch clients, then use a button, tray action, or
shortcut when you are ready.

Updated 2026-10-27. This is a functional prototype with live placement, foreground,
and stacking checks. Mixed-DPI hardware validation remains open.
See [validation](VALIDATION.md) for performed checks and limitations.

The earlier 0.1.0.0 seven-client live arrangement completed in **4.08 seconds**, with
correct placement, foreground order, and stacking confirmed. Timing depends on
client readiness and machine load.

Project documentation:

- [Anchor Up branding plan](docs/branding.md) records the chosen name and proposed rollout.
- [EVE and Windows learnings](docs/learnings/README.md): observed external behavior
  and the findings that informed the design.
- [Technical brief](TECHNICAL_BRIEF.md): implementation details and engineering handoff.
- [Validation checkpoint](VALIDATION.md): performed checks and remaining work.

## Run it

Requires Windows 10 version 1703 or later, two active monitors, and ordinary
**windowed** EVE clients. Settings and logs are stored in your Local AppData folder.

The tray and app windows use the selected four-panel icon. Keep
`assets\eve-window-arranger.ico` with the scripts when copying this app.

Install [AutoHotkey v2](https://www.autohotkey.com/) and double-click
`EveWindowArranger.ahk`. Alternatively, use a portable AutoHotkey v2 executable:

```powershell
& 'C:\path\to\AutoHotkey64.exe' 'C:\path\to\EveWindowArranger.ahk'
```

This checkout already has an official portable v2.0.30 runtime downloaded for
testing; no AutoHotkey installation or startup registration was performed:

```powershell
& '.\.tools\AutoHotkey\AutoHotkey64.exe' '.\EveWindowArranger.ahk'
```

A portable x64 **0.2.0.1 test build** with the redesigned control panel is available at
`dist\EveWindowArranger.exe`. Double-click it in File Explorer; AutoHotkey does
not need to be installed. Exit a running source-script copy before starting the
EXE so the two versions do not compete for shortcuts. Settings are shared through
Local AppData. The selected icon is embedded; no external icon file is required.

1. Open **Windows**, then click **Monitors...** in the control panel.
2. Use **Identify displays** to show the actual device name on each display.
   Choose the two displays you want to call Monitor 1 and Monitor 2, then Save.
   The dropdown order is not assumed to match Windows Display Settings numbers.
3. Launch EVE clients. Existing clients are also eligible when the utility starts.
4. Open **Clients**. Use **Arrange all clients** for a fresh layout, or **Arrange
   new clients** to place only unhandled windows. The utility waits for placement
   to settle, then leaves each window alone.

Closing the control panel hides it to the tray. A **single left-click** on the tray
icon runs your saved default action. Right-click opens exactly three menu items:
**Arrange Clients**, **Control Panel**, and **Exit**. Arrange Clients runs the same
default action; Control Panel reopens the controls.

Choose **Arrange new clients** or **Arrange all clients** under **Tray default
action** in **Settings**. Changes save immediately. A new installation defaults
to Arrange all; an existing saved preference is preserved. This preference affects
the tray only: **Arrange all clients** stays the Clients page's primary/default
button. Enter/Space on a focused actionable control activates that control;
navigation and configuration pages never invoke a hidden arrangement default.
**Hide to tray** remains available during arrangement. **Cancel** appears in its
reserved footer position only while a batch is running.

## Actions and behavior

| Action | Behavior |
| --- | --- |
| Arrange new clients / Ctrl+Alt+F11 | Arrange windows not yet handled during this utility session. Preserve previously arranged and manually released windows. |
| Arrange all clients / Ctrl+Alt+F12 | Explicitly rearrange every matching visible game window, including minimized/maximized windows. Restart allocation at Monitor 1 left. |
| Cancel (shown while arranging) | Release queued windows immediately. Windows already moved stay where they are. A later Arrange new skips released windows; Arrange all includes them. |

The cycle is **Monitor 1 left -> Monitor 1 right -> Monitor 2 left -> Monitor 2
right -> repeat**. Slots are reserved before any movement, so simultaneous clients
receive distinct successive assignments. Within a batch, clients are ordered by
game-process launch time, **oldest first**. Discovery order is used only to break
ties, such as multiple windows belonging to the same process. This does not read
or promise the exact Windows taskbar thumbnail order.

Movement is sequential through the entire cycle: M1L, M1R, M2L, M2R, then repeat.
The Clients page shows a live count such as **7 EVE clients open.**, two arrangement
buttons, and concise outcome feedback. Both arrangement buttons are disabled while
running. Count refresh preserves the final feedback. Diagnostic placement details
remain in the log, with optional pending counts in the tray tooltip. An already correctly positioned client may
be processed without visibly changing position.

Closing a client removes its record without moving other clients or changing the
next slot. Arrange new also preserves manual moves, resizes, minimization, and
maximization of already handled clients. An explicit arrangement restores the
eligible minimized/maximized windows it is being asked to arrange.

Each active placement has a six-second deadline and at most four move attempts.
Each window waits for its predecessor, including windows in different slots.
A ready batch of six clients usually takes several seconds to settle.
After its visible frame stays at the target for 100 ms, each client is brought to
the foreground. Once Windows confirms activation, the next client starts without
an additional final wait. The last client remains active. Later clients sit above earlier
clients in the same slot. This does not enable always-on-top; existing topmost
windows can still cover normal clients. Intentional topmost settings are preserved.
If Windows refuses activation, the placement is reported as unsuccessful and can
be retried with Arrange new. Beginning a manual drag/resize, or minimizing/maximizing after placement
has begun, releases that window. If EVE is still loading and placement fails, wait
for it to become ready and click Arrange new again; its reserved slot is retained.

This version intentionally implements the agreed **on-demand** workflow. There is
no automatic-placement mode and therefore no automatic-placement pause toggle.
While idle, client counts refresh once per second only when the control panel is
visible and focused, with an immediate refresh on focus gain. Losing focus,
minimizing, or hiding the panel stops count polling. Opening controls and requesting
an arrangement also refresh counts. The fast timer runs only during a batch and
stops after completion, cancellation, or failure. Passive lifecycle hooks remain.

## Matching Windows Snap

Placement uses each selected monitor's current work area, including any space
Windows reserves for taskbars. Physical pixel coordinates and DWM visible frame
bounds account for invisible resize borders. The code supports negative display
coordinates and recomputes frame offsets when moving across displays with different
DPI. If a selected display disappears or its work area changes during a batch, the
batch stops; recheck the assignments and arrange again.

**EVE can be wider than half a monitor.** In this live setup, Windows Snap produces
a 1,040-pixel-wide visible EVE window on a 1,920-pixel-wide display. The utility
uses the measured **1040 × 739 physical-pixel minimum**, defined by
`MinimumWidth` and `MinimumHeight` in `lib/Distributor.ahk`, instead of querying each
client. Targets use the larger of half the work-area width and 1040 pixels,
anchored to the chosen edge. Left/right stacks consequently overlap by 160 pixels,
just as they do with manual snapping. A work area smaller than the fixed minimum
is reported as an unsuccessful placement. These constants are for the observed
100% scaling setup; they are not automatically adjusted for other display scaling.
If another setup needs different minimums, revisit these constants.

This reproduces the visible layout; it does not register a native Windows Snap
group or send Windows-key shortcuts.

## Detection, identity, and settings

The defaults were verified against the local live EVE client:

- Game process: `C:\EVE\SharedCache\tq\bin64\exefile.exe`
- Main game window class: `trinityWindow`
- Launcher: a separate `eve-online.exe` process with class `Chrome_WidgetWin_1`

Only visible, unowned, resizable main windows matching `exefile.exe` and the game
class qualify. Hidden IME windows, tool windows, the launcher, updater, and crash
monitor are excluded. Window titles are not used to identify clients.

By default, either Tranquility or Singularity clients can match. To restrict
detection to one installation, set `[Game] Path` in settings.ini to the exact
exefile.exe path. Leave it blank to accept both installations.

History is held in memory, using window handles and process creation identities.
A native destruction event removes the old record, guarding against handle reuse.
Restarting the utility clears this history and the slot counter. Existing windows
become eligible again, but remain untouched until an arrange action.

Settings live in `%LOCALAPPDATA%\Eve Window Arranger\settings.ini`, with the log
`arranger.log` in the same folder. Paste `%LOCALAPPDATA%\Eve Window Arranger`
in File Explorer's address bar to open that folder. On first run, an existing
`EveWindowDistributor.ini` or `EveWindowArranger.ini` beside the app is copied there
without modifying the old file. Existing AppData settings always take precedence.
The old script name remains as a compatibility launcher for existing shortcuts.

See [EveWindowArranger.ini.example](EveWindowArranger.ini.example) for all supported settings. Exit the utility
before editing `settings.ini`; restart to apply changes. Hotkeys use
[AutoHotkey v2 syntax](https://www.autohotkey.com/docs/v2/Hotkeys.htm); set a binding
to an empty value to disable it. Device names can change after a hardware/display
configuration change, so identify displays again if the assignments no longer fit.

To include pending counts in the tray tooltip, exit the app, change the following
in `settings.ini`, then restart. The Clients page stays concise even with this flag
enabled. Detailed automatic logging remains enabled independently.

```ini
[Diagnostics]
Enabled=1
```

The local log records discovery, slot reservations, and outcomes; it rotates at
approximately 256 KB. For detailed troubleshooting, the separate read-only
[tools/InspectEve.ahk](tools/InspectEve.ahk) script reports display areas, window/process details, bounds,
and DPI. No data is transmitted. No gameplay inputs, game-memory reads,
or EVE file/settings modifications are used.

For a read-only inspection from this checkout, run:

```powershell
& '.\.tools\AutoHotkey\AutoHotkey64.exe' /ErrorStdOut '.\tools\InspectEve.ahk' --game-only |
    Out-File '.\diagnostics.txt' -Encoding utf8
```

This creates a local report without arranging windows. It can contain EVE character
names and machine-specific paths.

## Optional startup at sign-in

Do this only if you want it; the utility never enables startup itself.

1. Create a shortcut to the script (with an installed v2 file association), or to
   the portable interpreter with the script path as its argument.
2. Add `--tray` after the script path if you want it to start with controls hidden:
   `"C:\path\AutoHotkey64.exe" "C:\path\EveWindowArranger.ahk" --tray`.
3. Open your per-user Startup folder using `shell:startup` in File Explorer's
   address bar and put the shortcut there.
4. Remove the shortcut to disable startup. Starting at sign-in still moves no EVE
   windows until you request an arrangement.

For the EXE, create a shortcut to `EveWindowArranger.exe` directly; its optional
argument is simply `--tray`, with no interpreter path required.

## Build the standalone test executable

The repeatable build uses the official [Ahk2Exe compiler](https://github.com/AutoHotkey/Ahk2Exe)
with the portable AutoHotkey v2.0.30 x64 base:

```powershell
.\tools\Build.ps1
```

On a checkout missing the compiler, `-Bootstrap` downloads the pinned official
Ahk2Exe 1.1.37.02a2 archive and verifies its published SHA-256. The base runtime
must already be available; use `-BasePath 'C:\path\AutoHotkey64.exe'` if necessary.
`-CompilerPath` and `-OutputDirectory` can override their respective locations.
No installer, compression tool, or startup registration is used.

The build outputs `EveWindowArranger.exe`, `build-info.json` with source/runtime/
compiler hashes, a short README, and the interpreter license under `dist`.
Compilation is uncompressed. Close the compiled app before rebuilding its EXE.
This is a local test build; application licensing and public distribution
preparation are separate work.

The source's `SetMainIcon` compiler directive embeds
`assets\eve-window-arranger.ico` as the executable icon. Leave Ahk2Exe's custom
icon field empty, or select that same file. The compiled EXE needs no external
icon file.

The `#Include` files are incorporated into the executable. Recipients do not need
AutoHotkey installed. Each Windows user has settings in their own Local AppData
folder; configure monitors on first run. The compiler stays portable in `.tools`;
the standalone test EXE has been built and smoke-tested without a system-wide
AutoHotkey installation.

## Development and verification

Regression checks cover placement, timer/status and navigation behavior, saved
settings and tray routing, native font metrics at simulated 100/125/150/200% scales,
and six independent desktop fixture placements. Native focus checks require the normal desktop and explicitly skip
when the sandbox cannot provide foreground access. These counts describe the
latest per-suite evidence; see [VALIDATION.md](VALIDATION.md) for exact run scope.

- `EveWindowArranger.ahk`: entry point.
- `lib/App.ahk`: control panel, tray, settings, shortcuts, automatic logs, and timers.
- `lib/PanelTheme.ahk`: warm native-control drawing, fonts, accessible navigation, DPI changes, and system high-contrast fallback.
- `lib/Settings.ahk`: per-user INI storage, one-time legacy migration, and saved default action.
- `lib/Distributor.ahk`: discovery, session records, slot allocation, bounded jobs,
  native lifecycle/manual-move events. No GUI dependencies.
- `lib/Windows.ahk`: DPI context, work areas, sizing constraints, frame conversion,
  and native window movement.
- `tests/RunTests.ahk`: integration tests using synthetic native windows; never
  moves EVE windows. Requires two active displays.
- `tests/CrossProcessTests.ahk`: six separate fixture processes, including delayed
  message handling and stack-order assertions.
- `tests/AppTimerTests.ahk`: actual app timer start/stop, idle behavior, and refresh checks.
- `tests/SettingsTests.ahk`: migration, persistence, default-action routing, and exact tray menu checks.
- `tests/PanelDesignTests.ahk`: native font/layout checks at four simulated scales; `--capture` saves isolated app renders for review.
- `tests/CompiledTests.ahk`: isolated standalone-EXE integration test with six synthetic clients.
- `tools/Build.ps1`: pinned portable compiler bootstrap, x64 build, and build metadata.
- `tools/InspectEve.ahk`: read-only live window/process/frame inspection.

Run tests from PowerShell:

```powershell
.\tests\RunTests.ps1 -AutoHotkeyPath 'C:\path\to\AutoHotkey64.exe'
```

The test runner defaults to the portable interpreter in this checkout's `.tools`
folder and runs all five source suites. For routine edits, select only the relevant
suite(s):

```powershell
.\tests\RunTests.ps1 -Suite Settings
.\tests\RunTests.ps1 -Suite Main,CrossProcess
```

Available suites are `Main`, `CrossProcess`, `AppTimer`, `Settings`, and
`PanelDesign`; `-Suite All` runs all of them. Suites always run sequentially.

For routine navigation, UI text, and displayed settings checks, run
`.\tools\CheckUi.ps1` first. It requires Microsoft WinApp CLI (`winapp ui`) and
desktop access. It opens the real UI with isolated settings and no matching EVE
clients, checks Clients/Windows/Settings through accessibility data, then closes.
It checks both app and engine Arrange-call counters, pending jobs, and the
arrangement timer to verify navigation never starts arrangement. Output is a short
PASS summary with elapsed time; failures return a nonzero exit code. The whole
check is bounded to 15 seconds (`-TimeoutSeconds` overrides it); `-WinAppPath` and
`-AutoHotkeyPath` override tool locations. Use this instead of broader suites for
routine display-only edits; keep the existing suites for persistence, timers,
placement, and release validation.

For appearance changes, capture the affected page:

```powershell
.\tools\Preview.ps1 -Page Clients
```

Choose `Clients`, `Windows`, or `Settings`. The command opens an isolated preview
with temporary settings, saves `.tools/preview/clients.png` (or the selected page),
prints its absolute path, and closes the preview. It uses the portable runtime by
default; override it with `-AutoHotkeyPath`. Capture times out after 10 seconds
(`-TimeoutSeconds` overrides this). A failed capture returns an error without
returning an older image. These are native window renders, not live desktop or
mixed-DPI hardware verification. This replaces the ad hoc preview helpers in
`.tools`; full scaling checks remain in `PanelDesignTests.ahk --capture`.

The runner explicitly reports skipped foreground-dependent assertions when their
desktop permission prerequisite is absent. For controlled stack/focus testing,
run this on the normal desktop and click **Run test** in its controller:

```powershell
& '.\.tools\AutoHotkey\AutoHotkey64.exe' '.\tests\CrossProcessTests.ahk' --interactive
```

After building, run the compiled smoke test on the normal desktop, avoiding input
until it finishes:

```powershell
& '.\.tools\AutoHotkey\AutoHotkey64.exe' /ErrorStdOut '.\tests\CompiledTests.ahk'
```

It copies only the EXE to a temporary folder, redirects Local AppData for its child
processes, and configures detection exclusively for its own six synthetic clients.
It checks compiled placement/foreground behavior, icons, preferences, diagnostics,
`--tray`, menu callbacks, single-instance replacement, and Exit. It does not move
EVE clients or alter the user's real settings. Native menu-command tests do not
replace a physical Explorer tray-click check of the compiled app.

Six synthetic windows appear, activate in launch order, and close automatically.
Avoid interacting during that test. See [VALIDATION.md](VALIDATION.md) for performed checks and outstanding
live hardware checks. New behavior should go in the policy layer, with Windows API
details kept in the native layer; automatic placement can later call the same
arrangement engine without duplicating its geometry logic.
