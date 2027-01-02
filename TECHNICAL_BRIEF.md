# Anchor Up technical brief

Windows engineering handoff · Avalonia M3 and M3.1 complete

Anchor Up arranges EVE Online windows on demand. Launching the app, counting
clients, changing displays, editing settings and saving layouts never move game
windows. An explicit Arrange command starts placement. The Windows application
shipped as [0.9.0](https://github.com/Jed-Tech/anchor-up/releases/tag/v0.9.0). See [Windows release verification](specs/completed/avalonia-m3-windows-release/plan.md) and [update discovery](specs/completed/avalonia-m3-1-update-infrastructure/plan.md).

For development, run `.\run.cmd` from the repository root on Windows. It uses
the [pinned SDK wrapper](avalonia/README.md#toolchain-safety) to build and launch
the desktop project. The normal launch uses real Windows integrations and user
settings. Use isolated fixtures for tests. Live EVE interaction requires Jeff's
explicit approval.

## From a command to a window move

[ClientsComposition](avalonia/src/EveWindowArranger.Desktop/Composition/ClientsComposition.cs)
connects the production dependencies. Start here when tracing a command.

1. **Desktop** owns the Avalonia `PrivateWindow` and `WorkflowViewModel`.
   Clients buttons, tray actions and global shortcuts feed the same All/New
   workflow. A busy batch blocks another start. Cancel stops remaining work
   and leaves completed moves in place.
2. **Windows** supplies a display snapshot through `WindowsDisplaySource`.
   `WindowsMonitorBindingResolver` matches saved displays. Diagram numbers
   are temporary labels. Reuse of a number cannot identify a returning monitor.
3. **Core** applies `MonitorSelection` and `LayoutProjection`. The editor uses
   the same layout rules as placement. `ArrangementEngine` owns allocation,
   session history and batch execution. `WindowsWindowBackend` handles native
   window identity, movement, stacking and focus.
4. **Desktop** reports status and per-client results. A hidden app sends a
   notification for actionable problems and stays hidden. Success is silent.

**Arrange all** includes previously arranged clients. **Arrange new** uses
session history, so an unhandled client can qualify even if it was open before
Anchor Up started. Handled windows keep their positions. Default shortcuts are
`Ctrl+Alt+A` and `Ctrl+Alt+N` respectively. Button help follows the saved chord,
flags unavailable shortcuts and explains blocked commands.

## Four tabs and the monitor editor

- **Clients** shows the detected count and arrangement controls. The default
  tray left click runs Arrange all. Right click opens the menu.
- **Windows** shows physical positions. The order dropdown controls fill
  priority and saves immediately. Identify displays the diagram numbers for
  three seconds without intercepting clicks or taking focus. Missing displays
  retain their saved slots. The unavailable section is hidden when empty.
- **Settings** saves shortcut, tray, startup and logging edits immediately.
  Failed edits roll back. A shortcut already taken at startup stays saved and
  is marked unavailable. Clearing a shortcut persists across launches.
  Monitor and application resets have separate confirmations.
- **About** displays version 0.1.0 and the [project link](https://github.com/Jed-Tech/anchor-up).

Selecting a monitor replaces the rail with a draft editor. Eight presets cover
Full, two Halves orientations, Corners, horizontal, vertical and diagonal tiles,
and tiled left/right halves. Adjustable dimensions use physical pixels. Tiled
counts range from 1 to 16, with up to 32 outlines for two columns. Save publishes
the layout only after a successful write. Cancel discards the draft. Tray and
shortcut commands use committed settings throughout editing. Disconnect freezes
the preview and locks editing and saving until the same monitor returns.

Shell dimensions use logical pixels. Clients and About request 584 × 166,
Settings 584 × 433. Windows sizes to the diagram and editor height follows its
content. Each axis takes the larger of the view minimum and the user's session
preference, bounded by the work area. Automatic growth caps at 1120 × 800.
Manual resizing can exceed that cap. See [M2 §5.1q](specs/completed/avalonia-m2-workflows-and-settings/avalonia-m2-workflows-and-settings_spec.md)
and the [design references](specs/completed/avalonia-m2-workflows-and-settings/ember-designer/selected-design/README.md).

## What survives closing and restarting

The [desktop platform adapters](avalonia/src/EveWindowArranger.Desktop/Platform)
manage the shell and process lifetime. Close hides the existing window, preserving
the tab, draft and session history in memory. A second launch signals the running
instance over a current-user named pipe. Opt-in Windows startup opens quietly
in the tray. Tray Exit prompts for a dirty draft. Failed Save keeps it open.

Schema 2 stores preferences and monitor settings under `%LOCALAPPDATA%\AnchorUp-EVE\`.
There is no automatic import of the earlier AutoHotkey INI.

| Relative path | Purpose |
| --- | --- |
| `settings.json` | Committed preferences, monitor order, bindings, presets, sizes, counts and missing dates |
| `settings.json.bak` | Identical first save, then the previous valid settings for recovery |
| `preserved\` | Originals protected during repair or confirmed recovery reset |
| `logs\anchor-up.log` | Local failure summaries and optional detailed geometry and outcomes. Rotation keeps one `.1` file at a 512 KiB threshold. |

An omitted monitor list selects adaptive defaults on the primary and up to one
eligible secondary, counting mirrors once. The first committed customization
ends adaptation. Empty or all-disabled lists stay disabled. Missing monitors
can be forgotten individually or reviewed for cleanup after 180 days.

A valid backup can recover document corruption. Isolated invalid entries are
repaired separately, preserving valid entries. Read errors and unsupported
versions cannot silently trigger defaults. **Open Settings Folder** opens the
data root. Detailed logging defaults off. Diagnostics exclude window titles,
character names and accounts. No telemetry is uploaded.

## Verification boundary

The [M2 execution record](specs/completed/avalonia-m2-workflows-and-settings/plan.md)
records 211 Contracts, 93 Headless and 141 Windows passes across the milestone.
Two opt-in Windows checks were skipped. VM visual QA and Jeff's walkthrough
covered the desktop experience. M3 recorded deployed restart persistence, Release
memory and idle CPU measurements, and the separately authorized live EVE check.
The old prototype's timings do not establish Avalonia performance.

## Historical appendix — AutoHotkey v2

<details>
<summary>Original Eve Window Arranger prototype handoff, including legacy build and validation notes</summary>

Engineering handoff, updated 2026-10-28. This is a functional prototype
with live placement validation and explicit remaining checks, not a release sign-off.

## Product contract

The agreed first version is **on demand**. Starting the utility and discovering
windows do not move anything. Existing windows are eligible when the user requests
an arrangement. “New” means unhandled during this utility session, rather than
launched after the utility.

- Arrange new handles unarranged or previously failed candidates and preserves
  handled windows, including manual changes afterward.
- Arrange all intentionally replaces manual arrangements and restarts allocation
  at Monitor 1 left.
- Allocation cycles through Monitor 1 left/right, then Monitor 2 left/right.
  Closures do not fill gaps or rearrange survivors.
- Monitor assignments are explicit. The user subsequently chose oldest-launched
  client first, ordered by process creation time within each arrangement batch.
  Exact taskbar thumbnail ordering is not promised.
- Each arranged client becomes foreground once. Later occupants sit above earlier
  occupants, and the final client remains active. Normal clients are not made
  permanently always-on-top.
- The warm control panel has Clients, Windows, and Settings navigation. Clients
  contains a count such as "7 EVE clients open.", Arrange all/new, concise feedback,
  conditional Cancel, and Hide to tray. Windows contains the existing Monitors
  control; Settings contains the saved tray-action preference.
- Arrange all is always the Clients primary/default action. New installations
  also default the tray to all; an existing explicit tray preference is preserved.
- There is no automatic-placement mode in this checkpoint. The original handoff's
  automatic mode and pause toggle were superseded by the brainstorming outcome.
- No gameplay inputs, game memory access, EVE settings edits, automatic startup
  registration, or external communication are part of the product.

## Runtime and source boundaries

AutoHotkey v2; tested with the portable 64-bit v2.0.30 runtime. The PMv2 API requires
Windows 10 1703 or later. No Python/Node service, installer, database, or network
dependency is required by the utility.

| File | Responsibility |
| --- | --- |
| `EveWindowArranger.ahk` | Entry point and includes. |
| `lib/App.ahk` | Control panel, tray, shortcuts, settings, logging, timer ownership. |
| `lib/PanelTheme.ahk` | Native-control custom drawing, fonts, system colors, DPI changes, and navigation Enter handling. |
| `lib/Settings.ahk` | Local AppData INI, default action, and non-destructive first-run migration. |
| `EveWindowDistributor.ahk` | Compatibility launcher for older shortcuts; not the packaging entry point. |
| `lib/Distributor.ahk` | Discovery, session identity, allocation, job scheduling, release/cancel, lifecycle hooks. |
| `lib/Windows.ahk` | Native process/window queries, DPI contexts, work areas, target/frame geometry, movement. |
| `EveWindowArranger.ini.example` | Supported persisted configuration. |
| `tests/RunTests.ahk` | Native same-process fixtures and policy/geometry checks. |
| `tests/CrossProcessTests.ahk`, `tests/Fixture.ahk` | Six independent, delayed fixture processes and Z-order assertions. |
| `tests/RunTests.ps1` | Combined test runner, including output-based parse/failure detection. |
| `tests/AppTimerTests.ahk` | Actual app timer lifecycle with synthetic windows, idle scans, completion/cancel/error, and refresh checks. |
| `tests/SettingsTests.ahk` | Migration precedence/preservation, action persistence/routing, and exact tray menu. |
| `tools/InspectEve.ahk` | Read-only live metadata inspection; `--game-only` narrows output. |
| `tools/Build.ps1` | Portable x64 test EXE, pinned compiler bootstrap/checksums, input manifest, and runtime license copy. |
| `tests/CompiledTests.ahk` | Standalone compiled-app integration with isolated settings and six synthetic fixture clients. |
| `tests/PanelDesignTests.ahk` | Native font metrics/layout at four simulated scales; optional isolated GUI renders. |

External behavioral findings belong in [docs/learnings](docs/learnings/README.md),
separately from this implementation brief.

## Session model and scheduling

`Records` is an in-memory map keyed by HWND. Each record contains owning process
identity (`PID:creation FILETIME`), numeric creation FILETIME, discovery serial,
status, and reserved slot.
Process identity is rechecked before placement operations. Window destruction
events remove records; polling also cleans up closed handles.

Statuses are `unarranged`, `pending`, `arranged`, `released`, `failed`, and briefly
`closed` before removal. Arrange new skips `arranged` and `released`; a failed
record retains its slot for an explicit retry. Restarting clears all history.

Arrange validates monitor assignments, scans candidates, orders them by process
creation time (discovery serial breaks ties), and reserves all slots before moving.
Batch preparation runs in an AHK critical section so timer callbacks cannot begin
moving a partially reserved batch. Arrange all resets the counter and reassigns slots.

The UI timer runs every 50 ms only while a batch has pending jobs; discovery during
processing is throttled to roughly 500 ms. Opening controls and requesting an
arrangement scan immediately. A separate one-second count timer runs only while
idle and the panel is visible, non-minimized, and foreground. WM_ACTIVATE starts
and stops it without polling for focus; activation refreshes immediately, and each
count tick defensively rechecks focus. `SyncTimer` disables the fast timer on completion, cancellation, or
failure, and `RefreshStatus` updates controls without advancing the engine.
The contextual Cancel button uses the app wrapper. Passive WinEvent hooks remain for
identity cleanup and manual-release events. Jobs are
processed strictly sequentially through the whole cycle. Every job waits for its
predecessor. Placement details remain in the automatic log; diagnostics can add
pending counts to the tray tooltip but never extra Clients page statistics.
The six-second active deadline
starts when that dependency clears, not when the batch was queued.

Each job gets at most four moves, with a 50 ms delay before checking the result.
Readiness errors retain a 350 ms retry delay. A frame within
two pixels of the expected target for 100 ms is considered geometrically settled.
A native foreground activation and Z-order raise follows. GetForegroundWindow
must confirm activation; the job then completes immediately without a separate
post-activation delay/check. Refusal retries within the deadline and ultimately
fails the job. Geometry drift resets stability. The batch snapshot independently
records final stacking.
The UI's 50 ms timer can round waits upward. Batch elapsed milliseconds are logged
at completion; the six-second active deadline remains independent of these waits.
Window-query/readiness errors retry within the active deadline. Initial minimized or
maximized candidates are restored without activation via `ShowWindowAsync(4)`.
After attempts begin, minimization/maximization releases the job. Cancelling marks
queued windows released rather than putting them back in the Arrange new pool.

Monitor availability/work-area changes during a batch stop the pending jobs as
failed. No substitute display is silently chosen.

## Native integration

- `SetThreadDpiAwarenessContext(-4)` scopes physical-pixel measurements/operations;
  the previous context is restored in `finally` blocks.
- Monitor device names are persisted, while bounds/work areas are read live.
  Device names can change after hardware reconfiguration; these are not stable
  physical EDID identities or Windows Display Settings numbers.
- Detection requires matching executable/class, optional exact executable path,
  visibility, a resizable main window, no owner, and no tool-window style.
- `GetProcessTimes` with limited query access supplies creation identity. This does
  not use process-memory access.
- `DwmGetWindowAttribute(DWMWA_EXTENDED_FRAME_BOUNDS)` and `GetWindowRect` establish
  the visible/outer frame conversion.
- The arrangement engine uses `Distributor.MinimumWidth = 1040` and
  `Distributor.MinimumHeight = 739` in physical pixels. These are explicitly fixed
  to the observed 96-DPI EVE setup at the user's request. No runtime minimum-size
  query or automatic DPI scaling of these constants is performed. The inspection
  tool still independently queries limits for diagnostics.
- Visible target width is the larger of the chosen half and the fixed minimum;
  right slots anchor to the work area's right edge. A too-small work area fails.
- Movement uses `SetWindowPos(flags=0x4210)`: ASYNCWINDOWPOS,
  NOOWNERZORDER, and NOACTIVATE. For ordinary foreground/target windows, the
  insertion point is explicitly behind the foreground window. This raised an
  observed EVE client without changing focus, where generic HWND_TOP did not.
  A target already topmost uses HWND_TOPMOST to preserve that intent. An absent,
  identical, or topmost foreground window falls back to HWND_TOP for normal targets.
  After sizing settles, `Raise` calls SetForegroundWindow, then SetWindowPos with
  HWND_TOP (or HWND_TOPMOST only for an already-topmost target), flags 0x4213
  (also NOMOVE/NOSIZE). GetForegroundWindow must match the target. WinActivate
  is deliberately avoided because its fallback can send Alt.
  `AllowSetForegroundWindow(controller PID)` is called before movement to retain
  the controller's permission across activations. Granting each target instead
  revoked the controller's grant and failed after the first activation in a real
  six-process test. Permission results and pre-move/target rectangles are logged.
- Out-of-context WinEvent hooks observe MOVESIZESTART/END (`0xA..0xB`) and window
  destruction (`0x8001`), filtering to the window object and child ID zero.
  A manual move/resize start releases a pending job. Hooks and callbacks are freed
  at utility exit.

`arranged` confirms settled geometry and an observed successful activation. Focus
and Z-order are not continuously enforced afterward. Batch start/end foreground
HWNDs and immediate completion Z-order are logged. Existing topmost windows can
remain above a normal client. Controlled tests observe native foreground events
independently of the engine's own log.

## Persistence and operational state

Settings and arranger.log live in `%LOCALAPPDATA%\Eve Window Arranger`.
`settings.ini` stores two monitor device names, game executable/class/optional
path, optional shortcut overrides, and `[Preferences] DefaultAction=new|all`.
`[Diagnostics] Enabled=1` adds pending counts to the tray tooltip; absent, zero,
or invalid values keep these hidden. Clients always uses the simple punctuated
count and concise feedback. Automatic detailed logs remain enabled independently.
Apply manual diagnostics changes by restarting the app.

The example INI is [EveWindowArranger.ini.example](EveWindowArranger.ini.example).
`AppSettings` reads flags at startup and normalizes defaults without removing other
INI sections. The normal tray tooltip names the chosen action; only diagnostics
mode appends pending counts. `RefreshStatus` updates count and busy controls;
Cancel's footer position stays reserved so other controls never shift.
On first run only, AppSettings copies EveWindowArranger.ini or the former
EveWindowDistributor.ini from the app directory. The original stays intact;
existing AppData settings take precedence. Missing/invalid actions normalize to
all; explicit new/all preferences survive. Defaults are Ctrl+Alt+F11/F12. Blank bindings
disable shortcuts. Restart applies manual INI edits and also resets session history.

The Settings dropdown saves the tray action immediately. The Clients default
remains Arrange all, independently of that preference. Windows/Settings clear the
hidden Clients default. The tray has exactly Arrange Clients, Control Panel, Exit.
`A_TrayMenu.Default = "Arrange Clients"` and `ClickCount = 1` use the native AHK
single-click dispatch. ArrangeDefault reads the current preference at invocation,
ignores repeated clicks during a batch, and calls the existing Arrange path.

Monitor selection saves assignments. An exact executable path can be set in the
INI; a blank path accepts either matching installation. Game-window capture,
manual reset, and diagnostic export were removed from the app with their buttons.

Logs rotate at approximately 256 KB. The standalone InspectEve script remains
available for detailed read-only diagnostics. No data is transmitted.
`.tools`, local INI/log/diagnostic files, and `dist` are ignored. The portable runtime
is under `.tools/AutoHotkey`; no system-wide installation or startup entry was made.

At initial inspection, the workspace was not a Git repository. No Git initialization,
commit, branch, PR, or release was created during this session.

## Validation and current limitations

The latest measured live batch in the compiled 0.1.0.0 EXE arranged seven EVE clients in **4,078 ms**, with
zero failures, launch-order placement/activation, final-client focus, and immediate
native EVE Z-order 7 through 1. The user confirmed the visible result. This is one
observed batch, not a performance guarantee. The user also confirmed the source
app's actual Explorer three-item tray menu and single-left-click default action
after the rename; physical tray clicks in the compiled app remain unverified.

| Suite/evidence | Most recent recorded scope |
| --- | --- |
| Main integration suite | 86 assertions covering geometry, allocation, preservation, releases, retries, and activation denial. |
| App timer/status suite | 40 assertions in the sandbox, with unavailable foreground checks explicitly skipped. |
| Native app timer run | 39 assertions before the latest status/diagnostics-only changes, including focus gain/loss and contextual Cancel. |
| Settings/tray suite | 22 assertions covering migration, defaults, persistence, diagnostics flags, menu contents, and action routing. |
| Six independent desktop fixtures | Native placement and foreground event order, final focus, and later-above-earlier stacking passed. |

The complete source runner was freshly rerun for the EXE checkpoint and passed
148 assertions plus six-process placement; unavailable sandbox foreground checks
explicitly skipped. The standalone compiled suite passed another 29 assertions.
See [VALIDATION.md](VALIDATION.md)
for dates, observations, historical experiments, and skipped prerequisites.
`TestDistributor` is a test-only adapter for desktops that cannot expose foreground
state. Production never bypasses foreground confirmation. Interactive test mode
requires a real foreground controller instead of silently skipping that prerequisite.

The fixed 1040 x 739 minimum is a deliberate assumption for the observed 96-DPI
setup. Real mixed-DPI displays, unequal resolutions, reserved taskbar work areas,
negative origins, and disconnect/reconnect still need hardware checks. Synthetic
geometry arithmetic is not hardware validation. Earliest splash identity,
reconnects, graphics resets, and windowed/fullscreen transitions remain untested.
Global-hotkey foreground behavior needs its own controlled live check.

## Engineering follow-up

- Preserve on-demand semantics, sequential launch ordering, manual control after
  completion, and separate focused-count versus active-placement timers.
- Keep Clients simple. Detailed placement information belongs in the automatic
  log, independently of the optional diagnostic tray tooltip.
- If another display setup exposes a minimum-size mismatch, revisit the two named
  constants using measured EVE/Snap evidence. Do not claim automatic minimum-size
  adaptation from the existing DPI-aware frame conversion.
- Treat future automatic placement as a separate product decision: it needs
  startup baseline and readiness semantics, not an unconditional timer call to
  Arrange new.
- A portable x64 0.2.0.0 test EXE has passed synthetic checks; 0.1.0.0 passed live EVE checks. Complete
  the physical Explorer tray check for the compiled app. The legacy prototype is excluded from
  Windows releases. See the root README for project licensing.

Historical timing and superseded focus-preserving designs are retained in the
validation record and external learnings, rather than presented here as current
implementation or outstanding work.

## Compiled test build

Build `EveWindowArranger.ahk`, never the legacy launcher. The entry point contains
icon/name/description/version directives; its runtime icon-loading branch is
skipped when A_IsCompiled, so the EXE needs no adjacent assets or source files.
Version 0.2.0.1 uses AutoHotkey v2.0.30 x64 and portable Ahk2Exe 1.1.37.02a2.
The official compiler ZIP and EXE match their published SHA-256 values. Leave
Ahk2Exe's custom icon field empty (the `SetMainIcon` directive already embeds
`assets\eve-window-arranger.ico`), and close a running compiled app before
rebuilding its EXE.

`tools/Build.ps1` supports optional checksum-verified compiler bootstrap and
explicit base/output paths. It validates a v2 x64 PE base, compiles without
compression, stages under `.tools/build`, and copies the result to dist. Build
metadata records UTC build time, output hash, runtime/compiler hashes, and embedded
source/icon input hashes. The runtime license is copied alongside the test build.

The redesign source runner freshly passed 86 + 60 + 23 + 50 assertions and six-process
placement. CompiledTests then passed 29 assertions on the normal desktop. Its
0.2.0.0 six-fixture compiled batch took 1,812 ms with correct target bounds, last-fixture
foreground, and later-above-earlier stacking. It also checks embedded GUI icons,
settings persistence, diagnostics, --tray startup, single-instance replacement,
and actual tray command callbacks. Temporary settings target only AHK fixture
windows; the user's real INI/EVE session are excluded.

The compiled smoke harness's custom-menu IDs are specific to the pinned AHK v2.0.30
runtime (11003 through 11005); revisit them when changing that dependency. Its
startup wait uses a new log-start marker and retries brief sharing violations.
Compiled command lines use app arguments directly: unlike the interpreter test
host, the EXE is not passed /ErrorStdOut ahead of --tray.

At the earlier 0.1.0.0 checkpoint, the real EXE was opened from dist with unchanged saved settings. Its live seven-client
batch completed in 4,078 ms, with zero failures or releases, foreground confirmation
for every client, final-client focus, and EVE Z-order 7 through 1. The arrangement
timer stopped afterward. The user confirmed the test went well. Physical Explorer
tray clicks in the compiled app remain unverified; the smoke suite invokes its
actual tray callbacks programmatically.

## Warm industrial control panel (0.2.0.0)

The approved design is in output/clients-concepts/DESIGN-HANDOFF.md. The user's
explicit addition places the existing Monitors launcher in Windows and default
action dropdown in Settings. No new configuration features were invented.

The panel keeps a real resizable Windows frame, caption controls, system menu,
and native child controls. Three push-like radio buttons supply checked navigation
state and native arrow/tab handling. NM_CUSTOMDRAW paints their surfaces and the
push buttons with GDI gradients, rounded clipping, and focus cues. WM_ERASEBKGND
paints the pane/sidebar/dividers; native static controls draw their own text.
Navigation rows subclass only Enter (WM_GETDLGCODE/WM_KEYDOWN), avoiding an
accidental default arrangement while leaving other controls' keyboard behavior
intact. Subclasses, callbacks, and owned fonts are released on close.

The target client area is 584 x 166 logical pixels. The GUI is created in PMv2
context with -DPIScale; PanelTheme alone scales geometry and creates Segoe UI fonts
from point sizes and current DPI. WM_DPICHANGED replaces fonts and uses the
suggested window rectangle; WM_GETMINMAXINFO computes native minimum frame size.
Resizing splits action widths and anchors the footer. Native count font metrics
can require one extra physical pixel at simulated 200% scale. The caption requests
dark DWM treatment; this Windows 10 desktop renders it black rather than the
reference's exact brown. No replacement caption is drawn. System high-contrast
mode bypasses custom button/background rendering in favor of system colors.

Feedback is separate from count text and survives polling and navigation. Busy
disables both arrange buttons, shows Cancel, and leaves Hide to tray enabled.
Completion uses actual engine summary/counters, with explicit cancellation/error
overrides; an empty queue alone never establishes success. Normal outcomes stay
in the footer instead of duplicate tray balloons. Detailed errors remain logged.

The 2026-10-27 desktop runner passed 219 assertions (86 placement, 60 app/timer,
23 settings/tray, 50 design) plus six independent fixture placements with native
foreground/stack order checks. Compiled 0.2.0.0 passed 29 assertions; its six-fixture
batch took 1,812 ms. Review renders are under output/clients-concepts/implemented.
Keyboard navigation and Enter behavior were also observed through the Windows
accessibility interface. The screenshot helper timed out; renders use PrintWindow
on an isolated test app's own GUI. Four simulated scales are not evidence of real
mixed-DPI monitor movement, and actual high-contrast display testing remains open.

The 0.2.0.1 dropdown correction keeps the native ComboBox and string items
(CBS_OWNERDRAWFIXED | CBS_HASSTRINGS), styling both its closed face and popup
options with the same warm secondary palette and bronze borders. Native selection,
keyboard handling, Change events, persistence, and UI Automation value access
remain intact. WM_DRAWITEM supplies row rendering and system high-contrast colors;
small native subclasses handle the field, arrow, hover, focus, and popup border.
Row/field heights follow native font metrics and DPI. Owned brushes and subclasses
are released with the panel. This cosmetic correction used the targeted UI smoke
check, Settings preview, expanded-list capture, 50 design assertions, and the 29
compiled smoke assertions; the full source suite was not rerun.

## Checkout commands

- Source suites: `.\tests\RunTests.ps1 [-Suite <names>] [-AutoHotkeyPath <exe>]`
  — suites are `Main`, `CrossProcess`, `AppTimer`, `Settings`, `PanelDesign`
  (`All` = every suite), run sequentially, defaulting to the portable
  interpreter in `.tools`.
- UI smoke check: `.\tools\CheckUi.ps1` (Microsoft WinApp CLI and desktop
  access required; 15-second bound via `-TimeoutSeconds`; `-WinAppPath` and
  `-AutoHotkeyPath` override tool locations). Asserts that navigation leaves
  the Arrange-call counters, pending jobs, and arrangement timer untouched.
- Page preview: `.\tools\Preview.ps1 -Page Clients|Windows|Settings` writes
  `.tools/preview/<page>.png` and prints its path (10-second bound via
  `-TimeoutSeconds`; `-AutoHotkeyPath` overrides the interpreter).
- Interactive stack/focus run:
  `& '.\.tools\AutoHotkey\AutoHotkey64.exe' '.\tests\CrossProcessTests.ahk' --interactive`,
  then click **Run test** in its controller.
- Read-only live inspection:
  `& '.\.tools\AutoHotkey\AutoHotkey64.exe' /ErrorStdOut '.\tools\InspectEve.ahk' --game-only | Out-File '.\diagnostics.txt' -Encoding utf8`.
  Reports can contain EVE character names and machine-specific paths.

</details>
