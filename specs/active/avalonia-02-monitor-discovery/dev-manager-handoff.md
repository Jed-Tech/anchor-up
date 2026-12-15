# Phase 2 dev-manager handoff

**Resume at P2-08.** P2-00–07 are complete. This checkpoint includes the
production changes, diagnostics, tests and [Windows SDK safeguards](../windows-toolchain-safety/report.md).
Use a checkout containing this checkpoint. Q53 hardware acceptance remains open.

**Next action: ask Jeff to approve the [Q53 query fix](q53-virtual-clone-fix.md).**
All 113 Clone samples failed target matching. The virtual-aware comparison
matched every time, but production still uses the standard database query.
Jeff restored Extend; the reservation is released.

Latest pre-fix results: locked build clean; Contracts 121, Headless 47,
Windows 128 passed, two opt-in skips. See the [plan](plan.md) for run IDs.

Use local Windows agents only, normal speed. After approval: implement, test,
get a fresh Skilled Worker review, then reserve Q53 with Jeff. He switches
modes manually. Acceptance, retention approval and merge approval remain
separate. Verify merged main before Phase 4.
