# P2-09 Windows monitor discovery acceptance review

**Jeff accepted Phase 2 for its specified scope on December 15, 2026.** The lead
found evidence for all eight [success criteria](avalonia-02-monitor-discovery_spec.md#success-criteria).
[Retention is complete](p2-10-closeout.md). Merge approval is pending. This record
supersedes the [pre-verification draft](p2-09-acceptance-draft.md).

## Tested revision and evidence

Local Windows, 15 December 2026, `integration/2026-12-15` at
`3f909151fa968e8017775d6249280a5f297e8f46`. The lead and operators checked
HEAD at execution. TRX and summary files do not embed the commit. Relative
to main `0c534ba` the only Avalonia changes were `WindowsNativeDisplayReader.cs`,
`MonitorSequenceCapture.cs` and `VirtualCloneDiagnosticTests.cs`. Shared
contracts stayed unchanged. The working changes during collection were
documentation only. Both committed and working diffs passed `git diff --check`.

The lead observed SDK 10.0.405 and a locked solution build with zero warnings
and errors. The preserved `q53-c8810693efae4f3b8e175b0142805b1f` artifacts
show all seven projects and locked restore. The build console supplied the
warning count. Use the [pinned wrappers](../../../avalonia/README.md#toolchain-safety)
with the workspace package cache and the process PATH opt-out.

```powershell
./avalonia/tools/Dotnet.ps1 build EveWindowArranger.sln --artifacts-path $artifacts '-p:RestoreLockedMode=true' --disable-build-servers
./avalonia/tools/Test.ps1 -Suite Contracts
./avalonia/tools/Test.ps1 -Suite Headless
./avalonia/tools/Test.ps1 -Suite Windows
```

The final suite summaries and TRX files under `.tools/avalonia/<run-id>` agree.
The build and Windows results were reused from the same code. Contracts and
Headless were run on Windows to include the cases skipped on Linux.

| Evidence | Run ID | Passed | Failed | Skipped |
| --- | --- | ---: | ---: | ---: |
| Contracts | `contracts-6cb3e9da9b58458b809bcd6210dfdd14` | 121 | 0 | 0 |
| Headless | `headless-438d98e6a0a44052b506418661773482` | 47 | 0 | 0 |
| Windows deterministic | `windows-17640950ae85408eadae4b8e3e5270cd` | 129 | 0 | 2 |
| Q53 automatic rollback | `windows-80747d5882904d76aa9f237e04368664` | 1 | 0 | 0 |
| Q53 manual return | `windows-070bacfd32704857a8bd8d04365622b0` | 1 | 0 | 0 |

The first Contracts attempt `contracts-ea3d1b403f92474d8042f398ae674ce6`
ended without TRX when output streams failed to close. The successful retry
used bundled PowerShell. The two Windows skips were the reserved synthetic
fixture movement check (outside display discovery) and the opt-in live
desktop check (run separately twice). No placement result is claimed.

## Criterion decisions

Each row identifies passing tests or native observations. The earlier draft
preserves the test file inventory and implementation history.

| Criterion | Evidence and disposition |
| --- | --- |
| C1 descriptors | Windows `EmptyAndGeneratedInventoriesKeepArbitraryCounts`, `SignedPortraitMixedScaleViewsKeepSourceGeometryAndResolveExactly` and the downstream replay verify immutable inventory snapshots, signed portrait bounds, separate physical raster, UI scale and reserved work areas. |
| C2 lifecycle | Windows `ReadReorderingAndFriendlyNameUpdatesKeepTheRevision` and all eight `PlacementChangesAdvanceTheRevisionAndNotify` cases distinguish presentation refresh from placement changes. Detach retires IDs. Reentrant and disposal tests cover queued delivery, including failure. |
| L2 defaults | Contracts `DefaultsUsePrimaryThenLowestEligibleNumberAndBoundsBasedKeys`, `DefaultsFilterUnavailableIgnoreOrderAndSelectAtMostTwo` and `DefaultsBlockOnMultiplePrimariesOrAmbiguousSecondaryNumbers` cover natural defaults, exclusions, sole unnumbered vs competing candidates and ties. Explicit empty, disabled and newcomer cases preserve intent. Headless checks guard settings and drafts. |
| L3 saved bindings | Windows `ResolveSavedRequiresExactDesktopRectTuple` and the remaining `ResolveSaved` cases cover all four outcomes, invalid inputs, independent ordering and validation. Hardware changes and taskbar-only changes cannot replace the full bounds tuple. |
| L4 reliability | Windows number collision, ownership, missing EDID, coincident view and cross-view cases preserve independent surfaces and explain uncertainty. Failure, empty inventory and recovery have distinct notifications. Headless `PrivateWorkflowFailureClearsAssignmentsAndRecoveryRequiresExplicitReassignment` confirms the private safeguard. Both Q53 runs demonstrated one mirror surface. |
| C6 selection | Contracts `ReorderRewritesOnlyEnabledConnectedPositionsAndReturnPreservesSavedOrder` and `ExplicitIntentNeverFallsBackToDefaultsOrDispatchesPartialEvidence` cover reserved positions, disabled entries, NoEnabled and NoneConnected. Replay omits missing B before validation and blocks required ambiguity or unavailability. Adaptive and batch tests verify no dispatch on invalid or stale targets. |
| C7 command isolation | Contracts `R2_05_TopologyChangeOnlyAffectsTheNextCommand`, `R2_05_FailedCaptureDoesNotDispatchOrReserve` and both busy directions check one acquisition per admitted All/New, none on busy rejection, and preserved reservations. Headless preview and refresh tests verify no client probes, automatic arrangement or replacement of active intent. |
| Q53 and replay | Both live runs passed the three stages below. [Synthetic replay inputs](../../../avalonia/tests/EveWindowArranger.Windows.Tests/Displays/DownstreamDisplayFixtures.cs) and [passing replay tests](../../../avalonia/tests/EveWindowArranger.Windows.Tests/Displays/DownstreamDisplayReplayTests.cs) supply Phase 4 with signed mixed-scale geometry, B's work-area change, A/B/C → A/C → A/B/C and blocker cases. Phase 4 owns projection. |

## Native evidence and review

The [reserved procedure](windows-run-packet.md) ran only the live desktop
test with `-MonitorSequence -TimeoutSeconds 240`, one minute per stage.
Both runs began with two independent 1920×1080 displays at 100%, left
primary at (0,0) and right at (1920,0). Duplicate reported one available
surface at the primary bounds with two routes and two distinct sources.
Binding 1 resolved and 2 was Missing. Both exact bindings resolved on return.
The stage JSON supplies source counts. The journals establish the sequence.

- Automatic rollback advanced 1 → 2 → 4. Jeff left Keep changes unconfirmed.
  Both restored work areas initially measured 1080 pixels high.
- Manual return advanced 1 → 2 → 3. Duplicate lasted about 30 seconds.
  The restored JSON records work-area heights of 1040 left and 1080 right.
  This second run satisfies the manual return requirement.

Both starting work areas were 1040 pixels high. Subsequent read-only Windows
Forms checks showed both back at 1040 after each run. These follow-up reads,
Jeff's confirmations and Identify observations (left 1, right 2), reservation
release and unchanged PATH hashes are operator observations outside the stage
files. Times in the [plan](plan.md) come from journals. No general Windows
Identify parity, mixed clone subgroup, other driver or persistence claim follows.

Local Windows Muse Ember 1.1 Max 300K Fast Checkers ran the deterministic
Windows suite and independently reconciled build artifacts, diff, TRX and
hardware records. The lead verified the disputed right work-area value
directly from the manual run JSON. A fresh local Skilled Worker on the same
model reviewed the production query, rejection paths, redaction and fixtures
before the supervised runs. No blocker remained. The earlier cloud fix and
static review are historical exceptions to local staffing, recorded separately.

The helper fixture cannot prove native invocation. The live runs exercised
the guarded join. The lead checked exact restored bindings separately because
the harness can accept Missing when geometry changes. Remaining limits include
native error injection, diagnostic attachment coverage and non-atomic work-area
reads. Keep raw logs local. Only the redacted findings belong in the handoff.
