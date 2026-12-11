---
name: subagent-coordination
description: Coordinates subagent delegation across four role tiers (Light Explorer, Light Worker, Mid-Worker, High-Reasoner) with explicit model selection, context hygiene, parallel safety, escalation rules, and concise delegation narration. Use when spawning subagents, planning parallelizable workstreams, offloading noisy logs/CI/tests, delegating mechanical sweeps, or isolating work in a distinct subsystem.
---

# Subagent Coordination

Delegate deliberately to protect the main thread's context, gain safe parallelism, and match reasoning cost to the task.

## 1. Main Thread vs. Delegate

Do the work directly in the main thread when:
- It takes 1–2 quick reads, searches, or small edits in the current working area.
- The task is tightly coupled to the current conversation state and takes less effort to do than to brief.

Delegate when:
- **Context hygiene:** Reading noisy output (CI logs, build/test loops, wide repo sweeps) or exploring a separate subsystem would clutter the main thread.
- **Parallelism:** Two or more independent tasks can run at the same time.
- **Mechanical volume:** Repetitive, well-defined edits span many files.
- **Fresh or deep perspective:** A stuck bug, risky area, complex design, or separate domain benefits from an isolated specialist.

## 2. Role Tiers

Resolve each role to its agent profile and select the explicit model from [models.yaml](models.yaml) for your platform and tier. Follow the invocation rules below.

| Role | Profile name | Model Tier | Best Used For | Spawn Posture |
| :--- | :--- | :--- | :--- | :--- |
| **Light Explorer** | `light-explorer` | `light` | Read-only lookups, symbol tracing, log/CI summaries, dependency checks, diff triage | Autonomous; freely parallelizable |
| **Light Worker** | `light-worker` | `light` | Repetitive, mechanical, unambiguous edits (renames, boilerplate, formatting, structured migrations) | Autonomous when spec is clear & file scope is disjoint |
| **Mid-Worker** | `mid-worker` | `mid` | Feature slices, builds, QA, writing/running tests, smoke tests, isolated subsystems | Selective: use for parallel work, noisy test/build loops, or a distinct subject area |
| **High-Reasoner** | `high-reasoner` | `heavy` | Planning, judging trade-offs, diagnosing bugs subagents failed to solve, risky areas, high-complexity coding, creative/inventive work, outside domain expert | Deliberate: use only when lower tiers are insufficient or parallel deep work / fresh domain expertise is genuinely needed |

## 3. Deliberate Model Selection

Before spawning any subagent, read [models.yaml](models.yaml):

1. **Always use an explicit tier model**—via a launch parameter on Cursor or the pinned native profile on Claude Code and Codex (leaving launch-time model/effort unset on those platforms so the file pin applies). Never rely on implicit parent inheritance.
2. **Fallback on unavailability:** If the primary model for a tier is unavailable or rate-limited, use the tier's `fallback` model (never silently jump up a tier) and note `(fallback)` in the spawn narration.

## 4. Parallelization & Ownership

- **Read-only (`Light Explorer`):** Spawn in parallel freely.
- **Writers (`Light Worker`, `Mid-Worker`, editing `High-Reasoner`):** Run in parallel **only** when each agent has **strictly disjoint file ownership** (or runs in an isolated git worktree). Never let two agents edit the same files concurrently.

## 5. Five-Item Briefing Checklist

Every subagent starts cold. Keep every handoff prompt tight and include all 5 items:

1. **Goal:** One-sentence objective.
2. **Exact Scope:** Specific files, directories, symbols, or commands (and explicit file ownership for writers).
3. **Constraints:** Read-only vs. allowed edits, conventions to follow, things not to touch.
4. **Definition of Done:** What verification or evidence completes the task.
5. **Output Format:** Tell the subagent the format you need returned.

## 6. Escalation Ladder

- **Light Explorer** hits ambiguity → returns findings and stops; main decides next step.
- **Light Worker** hits an edge case or design question → skips that file and reports back; main handles it or delegates to `Mid-Worker`.
- **Mid-Worker** fails the same check/approach **twice**, or discovers unexpected complexity → stops and reports the exact failure; main either resolves it directly or escalates to **High-Reasoner** with the failure summary attached.

## 7. Delegation Narration (Always On)

Keep delegation transparent with a concise 2-beat narration:

- **At spawn (1 line):**
  `[Subagent: <Role> | <model>] Why: <1-phrase reason> — Scope: <target>`
- **On return (1 line, only when notable):**
  Note if it saved significant context, hit a boundary, used a fallback model, or triggered an escalation.

## Platform Invocation

| Platform | Project agents / skill / trigger | User agents / skill / trigger |
| --- | --- | --- |
| Cursor | `.cursor/agents/`, `.cursor/skills/subagent-coordination/`, `.cursor/rules/subagent-coordination.mdc` | `~/.cursor/agents/`, `~/.cursor/skills/subagent-coordination/`, `~/.cursor/rules/subagent-coordination.mdc` |
| Claude Code | `.claude/agents/`, `.claude/skills/subagent-coordination/`, `CLAUDE.md` | `~/.claude/agents/`, `~/.claude/skills/subagent-coordination/`, `~/.claude/CLAUDE.md` |
| Codex | `.codex/agents/`, `.agents/skills/subagent-coordination/`, `AGENTS.md` | `~/.codex/agents/`, `~/.agents/skills/subagent-coordination/`, `~/.codex/AGENTS.md` |

Claude Code also honors `CLAUDE_CONFIG_DIR` for its user configuration. Codex uses `CODEX_HOME` for its user agents and trigger. If Codex lists both copies of this skill, use the project copy in this repository. Both copies share the same playbook.

### Cursor

Use the role name as `subagent_type` and pass the explicit `tiers.<tier>.cursor.model` or `fallback` on the spawn. Cursor's launch-time model selection controls the run. If a custom profile cannot be invoked by name, use a general-purpose subagent (or a read-only explorer for Light Explorer), pass the selected model, and include the role constraints and output format from `.cursor/agents/<role>.md`.

### Claude Code

Use the Agent tool with the role name as `subagent_type`. The native profile pins the exact model ID. Leave the Agent tool's optional `model` parameter unset because an invocation-time alias takes precedence over the file pin. The file pin normally takes precedence over `CLAUDE_CODE_SUBAGENT_MODEL` and the parent model. Check that forced model overrides and model allowlists permit the intended selection. Project profiles take precedence over user profiles with the same name. Light Explorer allows only Read, Glob, and Grep.

Use the profile's pinned `effort` by leaving launch-time effort unset. An invocation can override the pin, and `CLAUDE_CODE_EFFORT_LEVEL` takes precedence over both. [Claude Code subagent effort](https://code.claude.com/docs/en/sub-agents#choose-an-effort-level)

If a primary fails, start a Claude Code session with an explicit `--agents` override for that role. Copy the native role's description, prompt, and tool restrictions. Set `model` to the tier's `fallback` and set `effort` to `fallback_effort` if present. Omit `effort` for the Haiku 4.5 fallback. Relaunch the role and label it `(fallback)`. Check the running model and effort in `/tasks`. [Claude Code subagents](https://code.claude.com/docs/en/sub-agents#choose-a-model)

### Codex

Spawn by the custom role name using Codex's subagent tool. The TOML pins both model and reasoning effort, which take precedence over spawn options, global defaults, and parent settings. Light Explorer inherits the parent sandbox and follows an explicit read-only instruction.

If a primary fails, use an unpinned general agent only when the spawn tool accepts an explicit model and reasoning effort. Pass the tier's `fallback` and `fallback_model_reasoning_effort` and include the original role's instructions and reporting format in the brief. Otherwise report the unavailable model so the user can configure a same-tier fallback deliberately. A spawn override on the pinned role would keep its primary. Use `/subagents` to inspect running delegates. [Codex subagents](https://developers.openai.com/codex/subagents/)

## Additional Resources

- Model tier configuration: [models.yaml](models.yaml)
