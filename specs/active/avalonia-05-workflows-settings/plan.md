# Implementation Plan - avalonia-05-workflows-settings

## Summary

Prove settings persistence, reviewed import, and explicit user workflows using
revision 1 providers in an isolated worktree.

## Approach

Keep JSON storage and import in Core. Inject A's binding resolver and retain
legacy evidence for review. Build a standalone Avalonia workflow view that
consumes injected presets, snapshots, constraints, fit and arrangement results.
Encapsulate tray, shortcut and overlay lifetimes behind an injected host.

## Execution Constraints

- Edit only Lane D paths and this active spec folder.
- Use a separate settings and build root for each check. Read supplied INI
  text only and use headless Avalonia. Keep the existing app composition intact.

## Tasks

- [x] Implement schema 1 persistence and proposal-only import, with disk and
  parser coverage.
- [x] Implement and exercise accessible selection, ordering, identify, preview,
  settings review/save, arrangement and cancellation.
- [x] Implement and exercise explicit shell activation, conflict, request
  forwarding, hide/restore and overlay cleanup using a headless host.
- [x] Run Contracts and Headless and record the results and integration dependencies.
- [x] Connect explicit in-session monitor selection to preflight with Lane A's
  conservative resolver. Keep runtime IDs out of settings and clear choices when
  the display revision changes or configuration is replaced.
- [x] Pass the current game filter and display revision to sizing, handle
  display-read failures, and exercise A, B and C logic through the headless view
  with substituted display I/O, window effects and shell.
- [x] Record headless evidence and document the shared wiring request in the Lane D
  handoff.

## Validation Strategy

Run `./avalonia/tools/Test.ps1 -Suite Contracts` for actual isolated filesystem
and import checks. Run `./avalonia/tools/Test.ps1 -Suite Headless` for Avalonia
controls and scripted layout, engine and shell outcomes. Review owned paths and
run `git diff --check`.

Both suites ran with SDK 10.0.405. Contracts passed 15 with zero failures or
skips (`contracts-b21e4249e7424af78b46927a2fae85e1`). It used real files in
temporary directories and a scripted identity resolver. Headless passed 17
with zero failures or skips (`headless-0add84f981fa4f3b891b00d99f184bf1`).
It drove Avalonia controls, keyboard input, and scripted layout, arrangement
and shell responses. Summaries and TRX are under `.tools/avalonia/<run-id>/`.
Live accessibility, appearance, native movement and native shell checks await
integration and a reserved desktop slot.

The follow-up from `b46f191` ran Headless with SDK 10.0.405 and locked packages.
All 20 tests passed with zero failures or skips
(`headless-cec396eafe634cbea6f6a47d39bccd43`). The three added checks exercised
explicit confirmation through A's evidence matcher, C's adaptive preview and
B's simulated release, invalidation after topology or game filter changes,
and recovery after a substituted display read failure. Settings files stayed
under the run's data directory. New code and tests are limited to Desktop,
so Headless was the targeted suite for this follow-up.

## Risks / Follow-ups

- The [shared wiring request](handoff.md#shared-wiring-request-for-the-coordinator)
  covers startup, providers and a consistent game filter for sizing and
  execution.
- Resolve production navigation, settings location, repeat-import policy, native
  tray/shortcut semantics and controller ownership before live acceptance.
  The headless shell registers a settings snapshot on activation. Editing
  shortcut bindings in the production UI, updating an active registration,
  and handling process ownership remain follow-up work.
  Reserve a desktop slot for live accessibility, appearance and shell checks.
