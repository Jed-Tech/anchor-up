# Validation record

Updated 2026-10-28. This file separates current evidence from the historical
checkpoints below. The redesign regression checks were rerun on the real desktop.

## Current checkpoint

| Area | Recorded evidence |
| --- | --- |
| Live layout and foreground | Compiled EXE 0.1.0.0 arranged seven EVE clients in oldest-first slots 1, 2, 3, 4, 1, 2, 3 in **4,078 ms**, with zero failures. Logs show each foreground confirmation, final-client focus, and EVE Z-order 7 through 1; the user confirmed the result. |
| Preservation and sequence | Earlier live checks verified startup leaves windows untouched, Arrange new preserves manual changes, and closing/replacing a client does not rearrange survivors or fill gaps. |
| Tray | The user confirmed the source app's three-item Explorer menu and single-left-click saved default action. Compiled callbacks passed integration tests; physical compiled tray clicks remain unverified. |
| Settings migration | The renamed app copied the actual DISPLAY1/DISPLAY2 assignments to Local AppData, preserving the legacy INI. |
| Main integration | 86 assertions passed during placement-engine work. |
| App timer/status | 60 assertions on the real desktop: page visibility/defaults, feedback outcomes/persistence, conditional Cancel, manual preservation, focused polling, native focus gain/loss, and timer handoff. |
| Design/layout | 50 assertions check native text metrics at simulated 100/125/150/200% scales, page controls, and resized footer/action layout. Renders saved for visual comparison. Actual mixed-DPI hardware is unverified. |
| Settings/tray suite | 23 assertions, including missing/invalid preference defaulting to all, preserving explicit new preferences during migration, diagnostics flags, exact menu, and action routing. |
| Separate-process desktop fixtures | Six independent fixtures passed native placement and foreground event ordering, final focus, and later-above-earlier stacking. |
| Startup/syntax | New entry point and compatibility launcher validated; the simple-count source app and portable EXE opened without startup errors. |
| Portable EXE | Version 0.2.0.1 x64 built with embedded icon. 29 compiled assertions passed with six synthetic clients in 1,812 ms, including configuration tab navigation and preference persistence. Earlier 0.1.0.0 live EVE arrangement passed in 4,078 ms; no new live EVE batch was requested. Physical compiled tray clicks remain unverified. |

The latest per-suite results were recorded at different implementation stages.
They do not mean a fresh combined run occurred after every later UI text change.
The complete source runner was freshly rerun on the desktop for the redesign and
passed 86 main, 60 app, 23 settings/tray, and 50 design assertions (219 total),
plus six-process placement and native foreground/stack ordering.
The latest 4.08-second compiled EVE result is one observed batch, not a guarantee
for every machine load or startup state. The earlier source result was 4,359 ms.

Current user-facing state: warm Clients/Windows/Settings navigation; count such
as **7 EVE clients open.** and concise persistent feedback; primary Arrange all;
fixed-position contextual Cancel; focused one-second count refresh; per-user INI;
saved single-click tray default. Windows contains Monitors, Settings the tray
preference. Clients stays simple with diagnostics on; detailed logs remain enabled.

## Remaining validation

- Real mixed-DPI hardware, unequal resolutions, reserved taskbar space, negative
  monitor origins, and display disconnect/reconnect. The fixed 1040 x 739 minimum
  is based on the measured 96-DPI setup and does not adapt automatically.
- Real UI movement between different-DPI monitors and actual system high-contrast
  display. Font/layout checks at four simulated scales do not establish these.
- Controlled global-hotkey foreground behavior and other invocation/load variants.
  The user's physical tray check does not establish every permission scenario.
- Earliest startup/splash window identity, reconnects, graphics resets, and
  windowed/fullscreen transitions, if those scenarios become part of the scope.
- Physical Explorer tray clicks in the compiled app.
  The portable compiler and EXE now exist and standalone smoke checks passed;
  no installer or sign-in startup entry was installed/generated. Public distribution
  preparation remains separate.

Automatic placement is outside the current agreed product. Removed reset, capture,
and export controls are no longer pending UI-validation tasks.

## Historical checkpoints

### 2026-10-28: themed tray-action dropdown

Corrected the Settings dropdown's closed field, arrow, option backgrounds,
selection, and popup border to use the warm UI palette instead of the native white
field/blue selection. The actual native ComboBox, accessible label/value, keyboard
selection, and saved preference semantics remain intact. High-contrast item drawing
uses system colors; actual high-contrast hardware/display testing remains open.

Following AGENTS.md, targeted verification passed: tools/CheckUi.ps1 (3.09 seconds),
tools/Preview.ps1 -Page Settings with visual inspection, an isolated expanded-list
capture, and RunTests.ps1 -Suite PanelDesign (50 assertions). The rebuilt 0.2.0.1 EXE
passed all 29 compiled smoke assertions, including dropdown persistence, with the
six-fixture batch completing in 1,812 ms. The full source suite and live EVE
placement were not rerun for this cosmetic correction.

The recognized 0.2.0.0 Desktop copy was backed up locally, closed normally, updated
to the tested 0.2.0.1 EXE, and reopened. Its settings.ini hash stayed unchanged,
and its EXE hash matches dist. Captures are in .tools/preview/settings.png and
.tools/preview/dropdown-options.png.

### 2026-10-27: warm industrial Clients redesign

Implemented the approved handoff using native controls and custom GDI drawing,
with the user's additional placement of Monitors in Windows and the tray-action
dropdown in Settings. Clients contains only the live count, two arrangement
actions, concise footer feedback, conditional Cancel, and Hide to tray. The native
resizable frame and close-to-tray behavior remain intact. A black native Windows
10 caption differs from the reference's precise brown; no simulated caption is used.

The page default is always Arrange all. Missing/invalid tray preferences now
default to all, while explicit saved new/all choices survive migration and restart.
Both actions disable while running; Cancel never shifts Hide to tray, and hiding
does not cancel the batch. Success, empty, cancelled, and failed states are tested
against actual engine outcomes. Count refresh does not clear feedback or expose
extra placement statistics, including with diagnostics enabled. Normal completion
and empty results no longer produce duplicate tray balloons; logs remain detailed.

Full desktop suite: **219 assertions** (86 placement, 60 app/timer, 23 settings,
50 design), plus six independent fixture placements in 1,828 ms with six native
foreground activations and correct stacking. Standalone compiled **0.2.0.0** passed
**29 assertions**, with six synthetic clients arranged in **1,812 ms**. Temporary
settings exclude EVE and preserve the user's real INI. The engine itself did not
change; no new live EVE arrangement was performed for this redesign.

Font metrics and layout fit at simulated 100/125/150/200% scales. Native Segoe UI
count metrics require one extra physical pixel of height at 200%; layout accommodates
that without changing font size. Saved PrintWindow renders of the isolated app
are in output/clients-concepts/implemented, including all three pages and an
enlarged Clients window. Visual review checked them against the reference.

Windows accessibility inspection exposed actual labeled buttons and native radio
navigation. Keyboard Shift+Tab/arrow navigation worked. Enter on a focused navigation
row initially invoked the page default; a navigation-only native subclass fixed
this, and a repeat interactive check preserved Ready without arranging. The
desktop screenshot helper timed out twice; its coordinate-dependent mouse action
was unavailable, so no physical mouse-click validation is claimed. Programmatic
tab-control activation passed in the compiled test. Real mixed-DPI movement,
physical compiled tray clicks, and actual system high-contrast testing remain open.

The recognized 0.1.0.0 Desktop EXE was closed through its Exit callback, retained
as a local backup under .tools, and replaced with the matching tested 0.2.0.0
build. The updated Desktop app opened on Clients with **1 EVE client open.** and
**Ready.** Its settings.ini hash was unchanged. The startup log records discovery
only, with no arrangement requested and no EVE window moved.

The remainder preserves experiments and the evidence available at each stage,
including superseded focus-preserving behavior, timings, and pause-time TODOs.
Use the current checkpoint above for the app's present validation status.

## Performed with live EVE clients at the original pause

The user operated EVE and the utility controls; native read-only inspection checked
the results on Windows 10 build 19045, two 1920 x 1080 displays, and 96-DPI game windows.

| Check | Evidence / result |
| --- | --- |
| Identify real game and launcher | Confirmed `exefile.exe` / `trinityWindow`, separately from the Electron launcher and hidden support windows. |
| Character selection -> in game | Same HWND and PID; title changed. Earliest startup transition was not captured. |
| Match manual Windows Snap | Measured both sides: visible width 1040, full work-area height, correct outer frame compensation. |
| Startup preserves existing windows | Before/after snapshots of six clients had identical identities, states, and rectangles, including a minimized client. |
| Six-client cycle | Reserved slots 1, 2, 3, 4, 1, 2; all six reached the expected visible rectangles. |
| Manual move stays untouched | User moved a client and clicked Arrange new; changed bounds persisted. |
| Closure and replacement | One client closed; replacement received slot 3. All five surviving clients retained their measured rectangles. |
| Arrange all | User invoked it on the updated utility and confirmed the layout looked right; six expected rectangles and successful placement logs were recorded. |

At that pause, live native Z-order had **not** been conclusively verified. Later
foreground and immediate Z-order checks below closed that gap for the tested
control-panel batch; geometry alone was not an independent Z-order assertion.

## Automated checks at the original pause

- Main script syntax validation passed during development.
- The native-window integration suite passed **69 assertions**: allocation,
  geometry, startup preservation, restoration of initially minimized/maximized
  candidates, manual changes, closure, explicit re-layout, retry bounds, release,
  cancellation, and unavailable monitor handling.
- That 69-assertion run preceded the final `AllowSetForegroundWindow` addition.
- After that addition, the separate six-process test passed consecutive allocation,
  completion, deliberately delayed asynchronous moves, and later-above-earlier
  stack assertions with its foreground controller window.
- The complete combined runner was **not rerun after the final change** before
  pausing. Rerun it first when work resumes; do not label the final checkpoint as
  a freshly passing combined suite.

## Follow-up list recorded at the original pause

1. Keep the combined runner passing; see the resumed results below.
2. Capture live native Z-order immediately after arrangement, before further user
   interactions. Check permission-call outcomes and button/tray/global-hotkey paths.
3. Verify intentional foreground activation and shortcuts while EVE is foreground.
4. Test mixed DPI, different resolutions, negative monitor origins, reserved
   taskbar space, and monitor disconnect/reconnect on actual hardware.
5. Observe earliest startup-window identity changes if automatic placement is added.
6. Exercise monitor identification overlays, profile capture, diagnostics, and
   reset/cancel through the live UI. Some corresponding engine behavior is covered
   synthetically; these full UI paths were not all exercised.
7. Optionally compile and smoke-test a standalone EXE. Packaging and sign-in
   startup have not been performed or enabled.

## Resumed validation and corrections

- The original combined runner was rerun successfully (69 assertions plus its
  six-process check). A subsequent run exposed intermittent stack-order failure;
  the initial pass did not establish stability.
- Per-move permission results and immediate completion focus/Z-order snapshots
  were added. Live parallel placement logged accepted grants but did not establish
  the intended native stack order. Its focus HWND was unchanged at completion.
- Placement is now sequential across all slots. Five extra main assertions check
  that later jobs do not begin concurrently. A native location-event hook in the
  separate-process test observes actual placement order, independently of log or
  reservation order.
- The updated combined runner passed **74 assertions** and six-process left-first
  placement with delayed sizing handlers. Foreground-dependent assertions were
  explicitly **SKIPPED**: sandbox foreground HWND was 0 and permission returned
  error 5. The interactive test mode requires a focused controller and checks native
  stacking/focus; it fails if its prerequisite is missing.
- Sequential live placement logged seven clients finishing in slot order
  1, 2, 3, 4, 1, 2, 3, with accepted permission requests and the same foreground HWND
  at start/end. Immediate Z-order still did not establish later-above-earlier order.
- An experiment suppressing `WM_WINDOWPOSCHANGING` did not resolve that live
  Z-order issue; the additional flag was removed. It is not part of the current fix.
- The user clarified that the perceived initial ordering mismatch concerned which
  client moved first, relative to taskbar thumbnails, and confirmed that slot order
  was correct. The user chose **oldest launched client first**. The implementation
  now sorts by game-process creation time rather than discovery/Z-order; exact
  thumbnail ordering is not promised. The process fixtures discover existing
  clients as one batch to test this distinction.
- The oldest-first build was then verified live. The user confirmed that the
  earliest-launched client now starts at M1L. Seven clients completed slot order
  1, 2, 3, 4, 1, 2, 3 with an unchanged foreground HWND. This verifies launch ordering,
  slot sequence, and sampled focus preservation; it does not close the separate
  native stack-order issue.

### Targeted stacking correction

A real-desktop Z-order-only probe selected a newer client sharing a slot with an
older client. Before the request, the newer client was below the older one. Explicit
insertion behind the current foreground window moved the newer client above the
older one. Keyboard foreground stayed unchanged, and the target stayed non-topmost.
No resize or move was performed by that probe.

The application at that checkpoint used that explicit insertion point and a separate raise after
sizing settles. Existing topmost state is preserved. The full combined runner
passed **81 main assertions**, including six normal non-topmost checks and one
intentional-topmost preservation check, plus six-process launch-order/left-first
placement. Foreground-dependent assertions explicitly skipped in the sandbox.

The complete live batch test of that focus-preserving change was not completed
before the user requested foreground activation instead. Do not confuse the
successful one-window probe with a completed full application batch test.

### Bring each client forward

The utility now calls native SetForegroundWindow after geometry settles, confirms
the target is foreground, and raises it without enabling permanent always-on-top.
Activation denial retries within the active deadline and reports failure. No
gameplay key fallback is used. Earlier focus-preservation results are historical.

The combined runner passed **86 main assertions** and six-process placement.
Activation denial and explicit retry are covered. Foreground-dependent checks
explicitly skipped on the sandbox desktop; a test-only adapter bypasses activation
there while retaining native geometry operations. This is not live EVE validation.

The six-process test was also run on the normal desktop with a foreground
controller. The first run exposed lost controller permission after activating
client one. Keeping the permission grant with the controller fixed it. The rerun
passed native placement order, six foreground events in launch order, final-client
focus, and later-above-earlier stack checks.

The user then ran Arrange all with **seven live EVE clients** and confirmed that
each came forward in launch order and the last stayed active. The application log
independently records seven foreground confirmations, completed slots
1, 2, 3, 4, 1, 2, 3, and final foreground matching client seven. Its immediate
top-to-bottom EVE order is 7, 6, 5, 4, 3, 2, 1, confirming that later clients sit
above earlier clients in each shared slot. No jobs failed. This closes the live
control-panel foreground/stacking check; tray and shortcut activation remain
separate checks.

### Shorter placement waits

The user selected shorter sequential waits to improve speed. The post-move check
is now 100 ms (previously 350), stability confirmation 250 ms (previously 750),
and post-activation wait 50 ms (previously 150). The UI timer can round waits up.
The six-second active deadline, four-move limit, 350 ms readiness-error retry,
launch ordering, foreground confirmation, and manual release behavior remain.
Batch elapsed milliseconds are now logged.

The updated runner passed all **86 assertions** and six-process placement. The
normal-desktop six-process test completed in **3,687 ms**, with native foreground
events in launch order, last-client focus, and correct stacking. The sandbox run
completed its six-process arrangement in 3,719 ms with foreground checks explicitly
skipped. Main-script syntax validation passed.

The user then confirmed that the faster live EVE build preserved placement,
bring-to-front order, and final-client focus. Two seven-client batches logged
**7,563 ms** and **7,453 ms**, with seven arranged and zero failures in each.
Both immediate native stack snapshots were 7 through 1, with client seven
foreground. The second batch began with every window already at its target.
This is roughly 40% less time than the earlier approximately 13-second batch,
but above the initial 4–6-second estimate. Synthetic timing is not a measurement
of EVE performance; the remaining latency has not been profiled.

### Fixed minimums and immediate completion after activation

At the user's request, the engine now uses named constants for the observed
1040 × 739 physical-pixel minimum. The dynamic minimum-size query was removed
from the runtime native layer; the separate inspection tool retains its query.
Different display scaling no longer automatically changes the minimum target.
Frame verification remains active, so a client rejecting the target still fails
within the bounded deadline rather than silently succeeding.

The 250 ms frame stability check remains. Once native foreground activation is
confirmed, the job finishes immediately; the separate post-activation wait and
final frame check were removed. No monitoring continues after completion.

The runner passed **86 assertions** and six-process placement (3,078 ms in the
sandbox, with foreground checks explicitly skipped). The normal-desktop
six-process test passed native movement order, six foreground events in launch
order, last-client focus, and stacking in **3,140 ms**. Main-script syntax
validation passed.

The user then confirmed the live build worked correctly. The seven-client batch
completed in **6,781 ms**, with seven arranged, zero releases, and zero failures.
Each client started away from its target. Logs confirm slots 1, 2, 3, 4, 1, 2, 3,
seven foreground confirmations, final-client focus, and final EVE Z-order 7 through
1. This is about 0.7 seconds (9%) less than the previous 7,453 ms batch; the batches
had different starting bounds, so this is an observed comparison rather than an
isolated benchmark of either individual change.

### Five-second live target

The user requested a seven-client batch under five seconds. A read-only profile
of five samples measured full EVE discovery scans averaging 1.68 ms (maximum
3.58 ms), EVE enumeration 0.11 ms, and monitor resolution 0.09 ms. These operations
were left unchanged. Progress polling/post-move waits were reduced to 50 ms and
frame stability to 100 ms. Native foreground confirmation, launch-order sequencing,
four-move limit, and six-second failure bound remain. Foreground log entries now
record activation and per-client placement milliseconds.

The combined runner passed **86 assertions** and six-process placement in
1,828 ms with foreground checks explicitly skipped in the sandbox. The separate
normal-desktop six-process run passed native location/foreground order, final-client
focus, and stacking in **1,812 ms**. Main-script syntax validation passed.
The user then confirmed the live arrangement worked correctly. The seven-client
batch completed in **4,359 ms**, meeting the five-second target. All seven started
away from their targets, completed in launch-order slots 1, 2, 3, 4, 1, 2, 3, and
had confirmed foreground activation. Final focus was client seven and the native
EVE Z-order was 7 through 1. There were zero releases and zero failures.
Per-client placement times were 563–625 ms. Each activation call measured 0 ms
with A_TickCount, meaning below that measurement's resolution, not literally no
execution time. The visible result was confirmed by the user; this is one measured
successful live batch, not a guarantee under all machine/client loading conditions.

### No idle polling

The app no longer starts its recurring timer at launch. It scans when controls
open or an arrangement is requested, and runs the 50 ms timer only while jobs are
pending. Completion, cancellation, bounded failures, and unexpected tick errors
stop it. Idle counts are snapshots; native lifecycle hooks remain registered.
App orchestration moved to lib/App.ahk so its timer can be tested independently of
entry-point startup, user settings, and registered shortcuts.

The combined runner passed **86 main assertions**, six-process placement, and
**18 app timer assertions**. Foreground-dependent checks explicitly skipped in
the sandbox. The separate real-desktop six-process run passed movement/foreground
order, final focus, and stacking in 2,141 ms; all 18 app timer assertions also
passed on the real desktop. Those assertions exercise the actual app timer,
including no idle ticks/scans, on-demand discovery, completion, cancellation,
bounded activation failure, unexpected errors, and a no-eligible-client action.
Main-script syntax validation passed.

The reopened real utility recorded **0 CPU seconds over a five-second idle
sample**, compared with 0.0312 CPU seconds in the previous five-second sample
(about 0.05% of total CPU on this 12-logical-processor machine). These are short
samples with limited resolution; passive events and explicit UI actions can still
use CPU. The last seven-client live EVE arrangement remains the earlier 4,359 ms
run; no further EVE batch was requested for this timer-only change.

### 2026-10-23: focused counts, rename, tray defaults, and per-user settings

The app is now **Eve Window Arranger**, launched by EveWindowArranger.ahk.
The old source name is a compatibility launcher. Settings and logs moved to
%LOCALAPPDATA%\Eve Window Arranger, with non-destructive first-run migration of
the old adjacent INI. Existing AppData settings take precedence. The initial
default action is Arrange new; a control-panel dropdown saves new/all immediately.
Tray single-left-click and Arrange Clients use that preference. The right-click
menu contains exactly Arrange Clients, Control Panel, Exit. Other controls remain
available in the panel.

The prior no-idle-polling behavior is now refined: while idle, a visible focused
panel refreshes counts once per second and immediately on focus gain. WM_ACTIVATE
starts/stops that timer. Losing focus, minimizing, or hiding stops count polling;
active arrangements use the separate fast timer. Closing an arrangement resumes
count polling only if the panel is still focused.

Performed checks:

- The combined runner passed 86 placement assertions, six-process placement,
  27 initial app timer/preference assertions, and 19 settings/tray assertions.
  After adding focused timer handoff and Enter-key button checks, the targeted
  app suite passed all **31 assertions** in the sandbox. Native foreground checks
  explicitly skip there.
- The final real-desktop app suite passed **34 assertions**, including real focus
  gain/loss, one-second counting, active/count timer handoff, and saved Enter-key
  default buttons. Fixtures are synthetic windows, not EVE clients.
- The separate real-desktop six-process test passed movement/foreground ordering,
  final focus, and stacking in **1,828 ms**.
- Settings tests verified preservation of monitor assignments, exact game path,
  hotkeys, legacy file contents, restart persistence, existing-file precedence,
  safe fallback for invalid preferences, native menu count/labels, ClickCount=1,
  action routing, and ignoring additional tray requests during a batch.
- New entry point and compatibility launcher passed AHK syntax validation.
- The old running utility was identified by PID and exact project command line
  before replacement. The renamed app opened without startup errors and actually
  migrated DISPLAY1/DISPLAY2 assignments into the per-user settings file, leaving
  the legacy INI untouched. No EVE windows were moved by startup.

The user subsequently confirmed the physical Explorer tray behavior: right-click
shows only Arrange Clients, Control Panel, and Exit, and a single left-click runs
the selected default action. This closes the pending visible tray interaction check.
No new live EVE placement timing has been claimed for this UI/settings change.

### Simplified control panel

Removed the requested intro/explanatory lines and the Reset next slot, Select EVE
window, and Save diagnostics controls. Cancel is now contextual: it appears only
during a pending batch and disappears on success, cancellation, or failure. Footer
buttons share one row and expand while idle, avoiding an empty maintenance row.
The unused maintenance handlers were removed; automatic logging and optional INI
game-path restriction remain, with standalone inspection available separately.

Main-script syntax validation passed. The targeted app suite passed **36 assertions**
in the sandbox (foreground checks explicitly skipped) and **39 on the real desktop**,
including native focus transitions. Five added assertions cover Cancel hidden at
idle, visible during arrangement, and hidden after completion, cancellation, and
failure. No placement/native-window policy or tray/settings semantics changed.

### Simple client count and INI diagnostics flag

The normal status now reads, for example, **7 Eve clients open**, with the detected
number first. Handled/pending counts and current/next placement details are hidden
unless `[Diagnostics] Enabled=1` is set in the per-user settings.ini and the app
restarted. Pending tray-tooltip text is gated too. Missing/invalid flag values
resolve to disabled, and normal mode uses a shorter single-line status control.
Automatic logging and failure/completion notifications remain available.

Targeted settings/tray tests passed **22 assertions**; the app timer/status suite
passed **40 assertions** in the sandbox, explicitly skipping unavailable native
foreground checks. Status tests cover the exact default count text and hidden
normal tooltip, opt-in handled/pending/next-slot text, and disabling details again.
Settings tests cover default-off, explicit enablement, and invalid-value fallback.
No positioning policy changed and no further live EVE batch was requested.

### Portable 0.1.0.0 test EXE

Built dist/EveWindowArranger.exe (1,318,400 bytes, x64) using the official portable
Ahk2Exe 1.1.37.02a2 compiler and AutoHotkey v2.0.30 base. The compiler ZIP and EXE
SHA-256 values matched the official release. The selected custom icon, product
name, description, original filename, and version are embedded. build-info.json
records the exact inputs and output hash; the runtime license and a test README
are alongside it. No compression, installer, system-wide runtime installation,
or sign-in startup registration was used.

The complete source runner freshly passed **148 assertions** (86 placement,
40 app, 22 settings/tray), plus six-process placement. Foreground-dependent
sandbox assertions explicitly skipped as before.

The new compiled integration test passed **29 assertions** on the normal desktop.
Only the EXE was copied into its standalone folder, and child Local AppData was
redirected to a temporary test folder. Detection matched only its synthetic
fixture runtime/class/path. Checks included six unchanged startup rectangles,
embedded small/large GUI icons, persisted default action, compiled tray callbacks,
six-client target bounds, final-fixture foreground, later-above-earlier stacking,
restart persistence, diagnostics flag, --tray startup, single-instance replacement,
and tray Exit. The compiled six-fixture batch completed in **1,859 ms**.

Early harness attempts exposed guessed menu IDs, a transient shared-log read,
and an interpreter-only /ErrorStdOut argument being passed ahead of --tray. These
were harness issues and were corrected; no app behavior changes were required.
Failed fixture processes were cleaned up using their exact test-folder identities;
the final passing run also verified normal cleanup/Exit.

The real EXE opened from dist using the user's unchanged Local AppData INI.
No EVE clients were running at startup. The user then launched seven clients and
ran Arrange all in the compiled app, confirming that the test went well. Its log
records oldest-first slots 1, 2, 3, 4, 1, 2, 3, foreground confirmation for each,
final-client focus, and EVE Z-order 7 through 1. The batch completed in **4,078 ms**,
with seven arranged, zero releases, and zero failures; the arrangement timer stopped
afterward. Physical Explorer tray clicks in the compiled app remain unverified.

### 2026-10-23: selected app icon

Prepared option 2, including the imported upper-right deep red, as a square SVG
master, transparent 256px PNG, and multi-resolution Windows ICO. The ICO contains
16, 20, 24, 32, 40, 48, 64, 96, 128, and 256px frames; 16–32px frames align panel
edges to pixels and retain two-pixel transparent gaps. All ten frames were decoded
and checked for opaque panels, transparent center gaps, and transparent padding.

The entry point loads the ICO before GUI construction. Its Ahk2Exe directive
selects the same file for a compiled executable, whose runtime does not require
the external ICO. Windows LoadImage loaded all ten sizes; an AutoHotkey smoke
check confirmed tray selection and inheritance of both small and large GUI icons.
Main-script syntax validation and all **22 settings/tray assertions** passed.
At that icon-only checkpoint, the compiler was unavailable, so EXE embedding was
untested. The existing app was not restarted and no live EVE windows were arranged
during those icon checks. The subsequent portable build and compiled tests above
verified embedding, standalone GUI icons, and live EVE arrangement.
