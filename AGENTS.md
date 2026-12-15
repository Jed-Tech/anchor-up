<!-- spar-kit:start -->
SPAR workflow:
- SPAR work is tracked in `specs/` (`active/` and `completed/`).
- SPAR is the source of truth for planning, execution, and documentation.
- When an active spec is complete, suggest running `spar-retain` as part of closeout before proposing the release commit and push.

Failure handling:
- If an approach fails or is unclear, do not switch to a less ideal approach. Stop, explain the issue, offer options and ask before proceeding.
<!-- spar-kit:end -->

# Host safety

- Never modify persistent Windows User or Machine PATH for development, including
  indirectly through SDK first use. Use the pinned Avalonia wrappers. Set
  `DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false` in process scope before any SDK call,
  including probes, and propagate it to every child. Never use `setx` for setup.
- Prefer process-scoped changes. Obtain explicit authorization before changing
  persistent Windows environment variables, the registry, services, security
  policies, drivers, filesystem permissions or scheduled tasks.
- Reuse verified SDKs. Serialize installation, keep repeated provisioning
  idempotent across agents and worktrees, and isolate per-run artifacts.
  Follow the [toolchain checks](avalonia/README.md#toolchain-safety).
- Tests must leave no persistent Windows changes. Before display configuration
  tests, capture the original configuration and ensure it can be restored.
  Restore and verify it even on failure or cancellation. Stop and report any
  unexpected persistent change. Never automatically rewrite PATH.

# Verification

- Run the smallest relevant existing suite once after the final edit. Use
  `./tests/RunTests.ps1 -Suite Settings` (or `Main`, `CrossProcess`, `AppTimer`,
  `PanelDesign`). Pass multiple suites with `-Suite Main,CrossProcess`.
- For routine navigation, labels, or displayed settings, start with
  `./tools/CheckUi.ps1` (requires WinApp CLI and desktop access). It uses
  accessibility data and reports failures; screenshots are for appearance.
- Match deeper checks to the change: settings persistence/tray -> Settings;
  timers -> AppTimer; fonts/scaling/layout -> PanelDesign; placement/native Windows behavior ->
  Main and CrossProcess. Documentation edits need only a diff review.
- Add tests for meaningful new behavior or bug fixes, not cosmetic edits.
- For visual changes, run `./tools/Preview.ps1 -Page Clients` (or `Windows`,
  `Settings`) and inspect the returned PNG. Try at most one fallback if capture fails, then
  report visual verification unavailable and continue.
- Broaden testing only for failures, shared behavior changes, or releases.
  Keep desktop tests sequential. Rebuild the EXE only when needed for the task.
- Report what passed, failed, or was skipped. Default `RunTests.ps1` runs all
  source suites; releases also need the compiled smoke test.

# Cursor Cloud specific instructions

Grok Build Linux VMs install pinned PowerShell 7 and the workspace SDK 10.0.405
via `.cursor/environment.json` (`baseInstall` and `install` run
`avalonia/tools/InstallLinuxToolchain.sh`). Wrappers resolve `.tools/dotnet/dotnet`
on Linux and `.tools/dotnet/dotnet.exe` on Windows.

Linux cloud agents can run the Avalonia rewrite with the repo wrappers:

```powershell
pwsh ./avalonia/tools/Dotnet.ps1 --version
pwsh ./avalonia/tools/Dotnet.ps1 build EveWindowArranger.sln --artifacts-path .tools/avalonia/build '-p:RestoreLockedMode=true' --disable-build-servers
pwsh ./avalonia/tools/Test.ps1 -Suite Contracts
pwsh ./avalonia/tools/Test.ps1 -Suite Headless
```

Windows-only (do not run on Linux): `Test.ps1 -Suite Windows`,
`NativeFixtures`, and `NativeAdaptiveFixtures`; `CheckUi.ps1`,
`CheckWorkflowUi.ps1`, `Preview.ps1`, `TestDesktopReservation.ps1`,
`TestFixtureHandshake.ps1`; and the legacy AutoHotkey suites in
`./tests/RunTests.ps1`. Those need Win32, an interactive desktop, AutoHotkey,
and/or WinApp CLI.

On Linux, Contracts and Headless skip tests that exercise Windows file-share
replacement. One Contracts arrangement-cancellation count currently fails on
Linux (`ActiveBatchRejectsAnotherStartAndCancellationReleasesPendingReservations`);
do not change that product test from this infrastructure work.
