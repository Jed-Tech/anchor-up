# `specs/`

This directory holds **change folders** for SPAR work. Each subfolder under a stage directory is one named change. Repository root = `<root>`. Paths are `specs/<stage>/<change-name>/`.

## Layout

| Folder | Role |
|--------|------|
| **`active/`** | Changes in the SPAR pipeline (specify -> plan -> act). **Retain** archives from here to **`completed/`**. |
| **`completed/`** | Closed-out changes: the folder moved here as a unit after retention; no duplicate under **`active/`**. |

`<change-name>` is one folder per change: short, descriptive, and safe as a directory name.

In each change folder, the spec file is **`<change-name>_spec.md`** (underscore before `spec.md`; spelling matches the folder). **`plan.md`** keeps that name.

Use the SPAR skills for phase guidance: `spar-specify`, `spar-plan`, `spar-act`, and `spar-retain`.

## Avalonia C# migration

See the [Avalonia migration roadmap](AVALONIA-ROADMAP.md) for seven linked phase
specifications: foundation, monitor discovery, placement parity, adaptive layouts,
app workflows/settings, the first Windows release, and deferred macOS support.
Phase numbers are stable identifiers, not a serial schedule. After the foundation
contract handoff, phases 2-5 can run in parallel with disjoint agent ownership;
phase 6 preparation can overlap, while native integration and desktop validation
remain explicit checkpoints. The roadmap defines start/completion dependencies,
ownership, and the shared desktop reservation.
Archived Phase 1 has a completed [implementation plan](completed/avalonia-01-foundation/plan.md),
[contract baseline](completed/avalonia-01-foundation/contracts.md), and
[research notes](completed/avalonia-01-foundation/research.md). Phases 2-5 have independent implementations and integration evidence; phases 6-7
remain drafts. The private Windows shell has since been implemented; see the roadmap
for its current status and release gates.
