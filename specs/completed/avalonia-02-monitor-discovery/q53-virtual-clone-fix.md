# Q53: Match Windows virtual clone targets consistently

Jeff approved the correction implemented at `be58433`. Windows regression,
independent review and both supervised checks passed at `3f90915`.
See [accepted evidence](p2-09-acceptance.md) for the tested scope.

## Hardware evidence

The observations below explain the original failure before the fix.


On Jeff's two-monitor Windows desktop, Extend exposed two independent
1920×1080 surfaces. Duplicate showed the same image on both panels. Windows
reported two active source names and two targets, but only one matching
primary desktop monitor. The original name-only join rejected the second
source. The guarded join now handles that shape only with explicit clone proof.

In supervised run `windows-76cb93f6af704eefab1fc6ddc71c4fb6`, **all 113 Clone
samples** failed only `TargetSetMismatch`. These are samples from one run,
not 113 independent hardware tests.

| Observation | Result |
| --- | --- |
| Active routes, virtual-aware | Two distinct available targets; both source rectangles matched the primary desktop. |
| Database query used by the join | Clone, two distinct targets, but the set differed from the active set. |
| Virtual-aware comparison after rejection | Clone and both exact active targets in 113 of 113 samples. |

The comparison ran later and could not authorize a join. Jeff restored Extend
before timeout. The final stable pair still had revision 1 because the reader
never published Duplicate. That is **not** proof of restoration.

Local evidence: `.tools/avalonia/windows-76cb93f6af704eefab1fc6ddc71c4fb6/data/duplicate.jsonl`.
Inspect `CloneRejection` and `VirtualDatabase` on Clone rows in that
historical file. It was produced before `be58433`, so its `VirtualDatabase`
label holds the virtual-aware comparison (Clone with both exact targets,
113/113) that could not authorize a join. Post-fix journals instead write
the renamed `StandardDatabase` property: a standard-mode
(`QDC_DATABASE_CURRENT`, 0x04) diagnostic only, never a fallback. In the
observed shape its set is expected not to match the virtual-aware active
routes (`MatchesActive` false, where the historical virtual-aware
comparison was true). That is a meaning change, not a pure rename — do
not read post-fix `StandardDatabase` rows as if they were the historical
`VirtualDatabase`
rows. The final
`duplicate.json` describes the last observed state, not the entire attempt.
These ignored artifacts may not exist in a fresh checkout.

## Implemented correction

In [WindowsNativeDisplayReader](../../../avalonia/src/EveWindowArranger.Windows/Displays/WindowsNativeDisplayReader.cs),
`ReadPaths` uses `QDC_ONLY_ACTIVE_PATHS | QDC_VIRTUAL_MODE_AWARE` (0x12).
`ReadCore` now calls `ReadVirtualAwareDatabaseTopology`, so the guarded join
compares against `QDC_DATABASE_CURRENT | QDC_VIRTUAL_MODE_AWARE` (0x14) for
both database buffer sizing and query, between the two active-route reads.

1. Pass `virtualAware: true` at the guarded join. Use the same
   `QDC_DATABASE_CURRENT | QDC_VIRTUAL_MODE_AWARE` (0x14) flags for
   `GetDisplayConfigBufferSizes` and `QueryDisplayConfig`. Keep this query
   between the two active-route reads. Do not promote a later journal sample.
2. Keep exact, distinct target membership, Clone topology, one matching
   primary monitor, coherent source ownership, available targets and matching
   source modes. Do not merge independent monitors by position or size.
3. Keep diagnostic query modes clearly labeled. A second virtual-aware query
   would only repeat the production mode; remove that redundancy or explicitly
   label a standard-mode comparison. Never use it as a fallback.

See Microsoft's [QueryDisplayConfig flags](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-querydisplayconfig)
and the [research notes](plan.md#q53-investigation). This result concerns the
observed configuration, not every Windows driver or mixed clone/extend setup.

## Regression checks for future changes

- Add a regression at the query boundary: standard and virtual-aware database
  responses both say Clone with two targets, but only the latter matches the
  live set. Assert the sizing and query flags. Injecting a preselected topology
  into the join alone cannot catch this bug.
- Retain [negative cases](../../../avalonia/tests/EveWindowArranger.Windows.Tests/Displays/CrossViewCloneTests.cs)
  for stale or conflicting evidence. Run the locked build and deterministic
  Windows suite, then obtain fresh independent local Skilled Worker review.
- With Jeff ready, follow the [reserved Q53 procedure](plan.md#validation-strategy).
  Jeff alone switches modes. Allow one minute per stage. Expect two independent
  surfaces → one available surface with two confirmed routes → two independent
  surfaces. Require advancing revisions and restore only original exact tuples.
  Record redacted outcomes and Jeff's Identify observations. A timeout, skipped
  stage or fixture pass is not hardware acceptance.
