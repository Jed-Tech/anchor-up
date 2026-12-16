# Phase 2 dev-manager handoff

**Phase 2 accepted and archived on December 15, 2026.** The tested
integration revision is `3f90915`. The [closeout](p2-10-closeout.md)
lists what to verify after Jeff approves a merge to main. Phase 4
implementation remains gated. Keep the [Windows SDK safeguards](../../active/windows-toolchain-safety/report.md)
in place when reproducing the checks.

Latest Linux results for the fix: locked build 0 warnings, 0 errors;
Contracts 120 passed, 1 skipped; Headless 46 passed, 1 skipped (Windows
file-share replacement on both). A read-only Grok 4.5 checker passed the
fix with one Low finding (stale fix note), corrected in `89f4021`.
Post-fix Windows at `3f90915` passed 129 tests, including the query-boundary
fixture, with zero failures and two opt-in skips. See the [plan](plan.md)
for run IDs.

The fresh local Muse Ember 1.1 Max 300K Skilled Worker review passed for
supervised retry. The lead verified the Windows suite evidence separately.
Supervised run `windows-80747d5882904d76aa9f237e04368664` passed at
`3f90915` with revisions 1 → 2 → 4. Duplicate matched the original
primary bounds with two confirmed routes. Jeff selected Duplicate and
left Keep changes unconfirmed. Windows automatically restored Extend
about 15 seconds later. Both bindings resolved again and Jeff confirmed left 1
and right 2. A second supervised run at the same commit,
`windows-070bacfd32704857a8bd8d04365622b0`, passed with manual return
and revisions 1 → 2 → 3. Duplicate remained active for about 30 seconds.
Both bindings resolved again. Follow-up reads verified the original
work areas after transient height differences on both runs. See the
[plan](plan.md) for timings and evidence. Final local runs passed all 121
Contracts and 47 Headless tests. The [final review](p2-09-acceptance.md)
maps the eight criteria to the verified results.

The [Windows run packet](windows-run-packet.md) remains the procedure
for reproducing the supervised check if needed.
