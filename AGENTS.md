<!-- spar-kit:start -->
SPAR workflow:
- SPAR work is tracked in `specs/` (`active/` and `completed/`).
- SPAR is the source of truth for planning, execution, and documentation.
- When an active spec is complete, suggest running `spar-retain` as part of closeout before proposing the release commit and push.

Failure handling:
- If an approach fails or is unclear, do not switch to a less ideal approach. Stop, explain the issue, offer options and ask before proceeding.
<!-- spar-kit:end -->

# Sub-agent delegation (T3 Code)

- Launch sub-agent workers via T3 Code's `delegate_task` (never native `Task`), so Jeff can view and interact with the child thread.
- For Muse Ember 1.1 Max 300K workers, call `orchestrator_capabilities` first and target `providerInstanceId: "cursor"`, `model: "muse-ember-1.1"`, with `options: { contextWindow: "300k", reasoning_effort: "max" }`.
- Never silently substitute `muse-wonder-1.0`, `1m` context, another model, or native `Task`. If unavailable, stop and report it.

# Safety guardrails

- **Live EVE:** Never move, focus, or otherwise touch live EVE clients without Jeff's explicit permission.
- **No persistent Windows changes:** Never modify User/Machine PATH (`setx` or SDK first-use), registry, services, or scheduled tasks without explicit authorization. Always use pinned Avalonia wrappers and set `DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false` in process scope (details: `avalonia/README.md#toolchain-safety`).
- **Clean restoration:** Tests must leave no persistent Windows or display changes; capture and restore display config even on failure/cancellation.

# Verification

- Run the smallest relevant Avalonia suite once after final edits via `./avalonia/tools/Test.ps1 -Suite <name>` (`Contracts`, `Headless`, `Windows`, `NativeFixtures`, `NativeAdaptiveFixtures`). Keep desktop tests serialized; report passed, failed, and skipped counts.
- **Linux cloud VMs:** Run only `Contracts` and `Headless` with `pwsh ./avalonia/tools/Test.ps1` (build with `pwsh ./avalonia/tools/Dotnet.ps1`). All `Windows`, `Native*`, and desktop UI scripts are Windows-only.
- **Legacy AHK** (only if editing legacy files): `./tests/RunTests.ps1 -Suite <Settings|Main|CrossProcess|AppTimer|PanelDesign>` and `./tools/CheckUi.ps1`.
- Documentation-only edits need only a diff review.
