# Implementation Plan - avalonia-05-workflows-settings

## Summary

Deliver the [approved workflows](avalonia-05-workflows-settings_spec.md#decisions)
in the existing shell. This is a production plan, not implementation approval.

## Approach

Compose Phase 2 discovery, Phase 4 layout and Phase 3 arrangement through the
[Revision 2 request](integration-request.md). Keep committed settings separate
from the monitor draft and effective snapshot. Bind all commands to one workflow.
Use injected Windows services so headless checks can drive faults deterministically.

## Execution Constraints

- Start after verified Phase 3 changes merge to main. Review outstanding native
  evidence first. Keep private move-only and test paths separate from production.
- Use SDK 10.0.405 and locked dependencies. Isolate files and OS side effects;
  serialize desktop checks, clean up registrations and obtain separate live consent.
- Stop for missing contracts or material product changes. Do not substitute a
  mock or a second geometry engine to pass an integration gate.

## Tasks

- [ ] 5A. Review rendered Windows and Settings designs alongside PR #2 Clients
  (Q48). Compare one landscape monitor, two side by side, four in a square,
  mixed portrait and landscape, maximum-density tiling (32 outlines) and small
  desktop work areas. Check aspect ratios, scrolling on each axis and preservation
  of manual resizing and maximization. Then record logical baseline dimensions
  and automatic sizing limits in the spec.
- [ ] 5B. Implement versioned storage and recovery (5.2). Test isolated round trips,
  backup rotation, interrupted replacement, read protection and both reset scopes.
  Verify isolated invalid-entry repair (Q56) and schema 1 and future-version
  rejection (Q57), including cancellation, preservation failure and confirmed reset.
- [ ] 5C. Compose saved/default state with discovery. Implement the overview,
  immediate order transactions, unavailable review/forget and three-second Identify.
  Verify mirrored numbering, reserved priorities, disabled editing and reconnect.
  Compare new surfaces before and after customization (5.7h). With a controlled
  clock, verify cleanup at 179 vs 180 days, connected but disabled monitors,
  unknown dates, failed discovery, ambiguity, cancellation, return during
  confirmation and failed writes. Forget the last record, restart and verify
  no adaptive fallback. Only an explicit layout reset restores defaults.
- [ ] 5D. Implement the single-monitor draft, navigation lock, illustrated presets,
  size/count controls and accessible preview. Verify reset triggers, Cancel and
  failed Save. Exercise Q47 with a dirty draft: disconnect, hide/restore, try
  a reused ordinal at different bounds, then restore an exact match. Check both
  save paths, retained preview, explicit Cancel and no writes on reconnect.
  Publish placement changes only after durable commit.
- [ ] 5E. Wire Clients to real All/New and cancellation. Surface no-enabled versus
  missing, busy, release, partial failure and per-client verification results.
- [ ] 5F. Implement Windows activation, tray, sign-in, global shortcuts and immediate
  Settings edits. Exercise recording, conflicts, failed-write compensation, draft
  preservation, dirty Exit and disposal. Route commands through 5E.
- [ ] 5G. Connect hidden problem notifications and bounded, privacy-filtered logging;
  verify diagnostic detail, folder access and no focus steal.
- [ ] 5H. Run integrated validation below. Record evidence and unresolved hardware
  gaps for Phase 6. Review changes before merge; do not publish a release.

## Validation Strategy

Use `./avalonia/tools/Test.ps1 -Suite <name>` for the affected suites with
isolated roots. Record build, environment, expected and observed results, run IDs,
passed/failed/skipped and cleanup. Do not count unavailable prerequisites as passes.

| Gate | Evidence required |
| --- | --- |
| Contracts | Disk and fault cases in 5B; absent versus explicit empty; exact restoration, mixed intents, count retention and session invalidation. |
| Headless | Drive 5C–5G by keyboard and control IDs; assert no incidental requests, correct draft isolation and previous effective settings after failure. |
| Windows desktop | Inspect compiled accessibility and renders at mixed scale/high contrast. Verify tray/menu, shortcuts, overlay input transparency, launch modes, second instance, notification and exit cleanup. |
| Arrangement | Run button, tray and hotkey × All/New separately on controlled fixtures, then separately authorized EVE. Record intended/adjusted/observed frames, bands, order, focus and shell visibility. Include denied focus, manual release and hidden draft cases. |

## Risks / Follow-ups

- A file write and OS registration cannot be assumed atomic. Inject failures on
  both sides, verify rollback and surface any failure to restore working state.
- Revalidate a draft's binding before commit; never apply it to a replacement
  ordinal. Apply the same check to Save and Save and exit (5.1p).
- Visual dimensions remain for 5A. Headless evidence does not establish native
  shell behavior, scaled appearance or final-package acceptance.

## Historical Revision 1 evidence only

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
