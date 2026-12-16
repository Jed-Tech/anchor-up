# Phase 2 closeout — Windows monitor discovery

Jeff accepted the [P2-09 results](p2-09-acceptance.md) and approved
SPAR retention in this session on December 15, 2026. He separately
approved the roadmap status and archive reference updates. This records
those decisions in place of the unsigned [planning template](p2-10-closeout-draft.md).

## Accepted on integration

The tested revision was `3f909151fa968e8017775d6249280a5f297e8f46`
on `integration/2026-12-15`. PR #11 already supplied the initial changes
on main. The remaining Q53 query correction passed locally with the
pinned SDK, a clean locked build and a fresh independent review.

- Contracts 121, Headless 47 and Windows 129 passed with no failures.
  Two Windows opt-ins were skipped in the deterministic run. Synthetic
  movement remains outside this phase. The live monitor test passed twice.
- Jeff's two-panel setup produced one confirmed surface in Duplicate and
  restored both exact bindings in Extend. The second run verified manual
  return after the first reverted automatically. Work areas settled after
  the initial snapshots. The [plan](plan.md) records the measurements.
- The hardware result covers this configuration. Other drivers, mixed
  clone subgroups and general equivalence to Windows Identify are unproven.
  Phase 4 consumes the [replay fixtures](plan.md#phase-4-replay-handoff).
  Phase 3 owns placement. Phase 5 owns persistent restoration and the UI.

## Retention and remaining gates

The [spec](avalonia-02-monitor-discovery_spec.md), plan, evidence,
review, historical notes and runbook are retained together under
`specs/completed/avalonia-02-monitor-discovery/`. Raw evidence stays local.
The cloud implementation and local validation are documented in the plan.
No change to the standing staffing policy was approved here.

1. Include this record with the integration changes and review the final diff.
2. Obtain Jeff's explicit approval before merging integration to main.
3. Verify the merged main revision contains the virtual-aware query and
   tests, acceptance mapping and complete archive with no active duplicate.
   Record that revision before starting Phase 4. The remaining Phase 4
   decisions and implementation approval still apply.
