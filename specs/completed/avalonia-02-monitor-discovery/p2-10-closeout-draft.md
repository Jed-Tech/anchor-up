# P2-10 closeout (draft) — Phase 2 Monitor Discovery

**Historical template. The [completed closeout](p2-10-closeout.md) supersedes all status and signature fields below.**
This is the closeout packet to fill in and sign once the evidence slots
below are recorded. It claims no Windows suite pass, no Skilled Worker
review pass, and no supervised hardware pass: those run on Jeff's Windows
PC, and no result for them is recorded here. It is not acceptance,
retention (`spar-retain`), or merge approval, and it authorises no Phase
4 implementation and no Phase 3 B2+ code.

- Plan task: **P2-10 — Closeout** in [plan.md](plan.md). The lead requests
  separate `spar-retain` approval after acceptance; the Copy-writer
  assists with approved records; Jeff's approval is obtained for each PR
  merge; merged `main` is verified before Phase 4 starts. A merge alone
  does not constitute acceptance or retention.
- Mapping this packet closes against: [P2-09 acceptance review](p2-09-acceptance.md),
  [Q53 fix note](q53-virtual-clone-fix.md),
  and the [dev-manager handoff](dev-manager-handoff.md).
- Sequential order ([roadmap](../../AVALONIA-ROADMAP.md#sequential-delivery)):
  Revision 2 → 2 → 4 → 3 → 5 → 6. **Phase 4 implementation stays gated on
  Phase 2 being accepted and merged; Phase 3 B2+ code stays after
  Phase 4.** Nothing here implies otherwise.

## Evidence slots — fill in before signing

Complete these in the handoff order (Windows suite → fresh review →
supervised retry). Skips are never counted as passes, fixture passes are
not hardware acceptance, and a cloud static review or this paperwork does
not replace the fresh Skilled Worker review. Leave a slot blank rather
than entering a result that was not recorded.

| Gate | Required evidence | Result (fill in) | Run / commit IDs (fill in) |
| --- | --- | --- | --- |
| 1. Windows suite (OPEN-W) | Post-fix Windows suite on Jeff's Windows PC at the integrated fix commit, including the `VirtualCloneDiagnosticTests` query-boundary fixture and retained cross-view counterexamples; locked build result | Passed / failed / skipped: ____ | Run ID: ____<br>TRX counts (passed/failed/skipped): ____<br>Commit: ____ |
| 2. Fresh Skilled Worker review (OPEN-R) | Fresh, read-only, independent review by a Skilled Worker who did not implement the fix; record role, model, environment, scope, rationale, and findings, with any findings resolved and independently re-checked | Verdict: ____<br>Findings: ____ | Reviewer (not the implementer): ____<br>Model / environment: ____<br>Scope / commits reviewed: ____ |
| 3. Supervised Q53 retry (OPEN-H) | Reserved three-stage check with Jeff switching modes by hand (one minute per stage): Extend → Duplicate (one selectable surface, two confirmed routes) → restored Extend; advancing revisions; redacted journal outcomes; Jeff's Identify observations | Stage outcomes: ____<br>Duplicate surface: ____<br>Restored bindings: ____ | Run ID: ____<br>Journal: ____<br>Commit: ____ |

Derived expectation to compare gate 1 against (**prediction, not a
result** — P2-09 draft, static review F-06): pre-fix 128 passed,
0 failed, 2 opt-in skips plus one added fixture predicts
129 passed, 2 skipped (129 passed, 0 failed, 2 opt-in skips) *if* the
new fixture passes and nothing else changes. Record the actual TRX
counts in the slot above; do not overwrite them with the prediction.

Final P2-09 collection (before signing): Fast Checker collects the final
build, suite, and diff evidence on integrated code, updates the P2-09
draft to a final mapping, and reports any remaining gaps to Jeff.

- [ ] Final P2-09 mapping collected on integrated code; gaps reported
- [ ] All three evidence slots above filled from recorded results

## Acceptance statement (unsigned) — sign only when the slots are filled

> Phase 2 Monitor Discovery is accepted on the basis of the evidence
> recorded in the slots above, as mapped in the final P2-09 mapping.
>
> Scope of this acceptance (requires Jeff's confirmation at signing —
> P2-09 draft, static review F-07): only Jeff's two-monitor,
> single-GDI-monitor Duplicate shape proven on his hardware (one
> matching GDI monitor, two active routes/targets). This acceptance
> does not cover mixed clone/extend subgroups or other drivers or
> operating systems, which remain fail-closed and open.

Accepted by Jeff: ______________________________  Date: ________________

Lead: ______________________________  Date: ________________

Signing this statement is acceptance only. It is not `spar-retain`
approval and not merge approval; those remain separate gates below.

## Retain checklist (`spar-retain`) — separate approval, after acceptance

Do not start retention until Jeff explicitly approves closeout.
Retention is not triggered by acceptance or by a merge.

- [ ] Jeff's separate `spar-retain` approval obtained (date/method: ____)
- [ ] Stop and ask instead if the implementation appears incomplete,
      validation is missing and cannot be explained honestly, final
      behaviour contradicts the spec unapproved, broader documentation
      updates are needed but unapproved, or a destination file already
      exists under `specs/completed/`
- [ ] Spec reconciled with what shipped: Summary, Problem, Scope and
      Out of Scope accurate; Constraints updated for durable
      requirements; Success Criteria reflect shipped and validated
      outcomes; Decisions record important choices; stale Open
      Questions resolved or removed, keeping only questions that
      materially affect future work (F-04 wording included — see below)
- [ ] Plan reconciled as the execution record: tasks checked or
      explicitly explained; Validation Strategy reflects what actually
      ran and what could not be validated; Risks / Follow-ups capture
      unresolved risks and deferred work; Approach and Execution
      Constraints do not contradict what shipped; scratch notes and
      duplicate lines removed
- [ ] Useful optional artifacts preserved unless clearly obsolete or
      Jeff asked for their removal
- [ ] Broader documentation updates proposed specifically and approved
      by Jeff before applying; if none are warranted, that is recorded
      rather than silently edited
- [ ] Whole folder archived:
      `specs/active/avalonia-02-monitor-discovery/` →
      `specs/completed/avalonia-02-monitor-discovery/`, with no copy
      left under `specs/active/` and no silent overwrite or merge if a
      destination file already exists
- [ ] Closeout summary recorded: archived path, spec/plan
      reconciliation, documentation updates made or skipped, retained
      follow-ups

## F-04 staffing wording — decision needed from Jeff

The [plan](plan.md#execution-constraints) staffing bullet says
"local T3 Windows only, normal speed, no cloud agents", while the P2-08
record states that a Skilled Worker (Muse Ember 1.1 Max 300K) on Grok
Build cloud (Linux) implemented the Q53 fix at `be58433`. Jeff approved
the *query fix* on Dec 15, 2026, but no exception to, or amendment of,
the staffing constraint for cloud implementation is recorded (static
review F-04; the review makes no finding that the work was
unauthorised). The plan's staffing bullet itself is **not** edited by
this paperwork. Jeff: choose one option and sign below before retain
reconciles Execution Constraints.

**Option A — Approved exception for cloud implementation.** Record that
Jeff approves an exception for the cloud (Linux) implementation of
`be58433`, with the local Windows gates retained unchanged (Windows
suite, fresh independent Skilled Worker review, supervised Q53 retry).
The staffing bullet stays as the general policy; the exception, its
scope, rationale, and date are recorded in the plan/closeout record.

**Option B — Plan amendment.** Amend the staffing bullet (at retain
reconciliation, with Jeff's approval) to record that cloud
implementation plus local Windows verification is acceptable for
Phase 2 — or more broadly, as Jeff decides — while preserving the fresh
Skilled Worker review and Windows gates. The amendment records what
Jeff approves; it does not silently backdate approval.

Until one option is chosen, the contradiction stays an open question,
not resolved by this draft. Cloud static reviews and other cloud
documentation work are the read-only checker category described in the
handoff; they do not cure the wording.

Jeff's choice (A / B / other): ________________  Date: ________________
Signature: ______________________________

## Merge `integration/2026-12-15` → `main` checklist

- [ ] Final P2-09 mapping and signed acceptance statement above are in
      place on the integration branch
- [ ] `spar-retain` approval obtained (separate gate above) and the
      retain reconciliation and archive move completed on the
      integration branch, so the merge to `main` carries the folder at
      `specs/completed/avalonia-02-monitor-discovery/`
- [ ] Integration tip and PR set reviewed; no unrelated changes included
- [ ] Jeff's explicit approval for this merge to `main` obtained

Merge approval by Jeff: ______________________________  Date: ________________

- [ ] Merge performed. PR / merge commit: ____  Date: ____
- [ ] No claim made that the merge alone constitutes acceptance or
      retention

## Verify merged `main` checklist

- [ ] `main` fetched; merged-main commit recorded: ____
- [ ] Accepted work verified present on `main`: Q53 fix, final P2-09
      mapping, signed acceptance statement, and the retained folder at
      `specs/completed/avalonia-02-monitor-discovery/` with no copy
      left under `specs/active/`
- [ ] Verified by: ____________________  Date: ________________

## Phase 4 gate sign-off

Phase 4 implementation does not start until every line below is signed.
Phase 3 B2+ code stays after Phase 4.

- [ ] Phase 2 accepted (statement above signed)
- [ ] Phase 2 merged to `main` with Jeff's explicit approval
- [ ] Merged `main` verified present and correct (checklist above)
- [ ] `spar-retain` complete and the archived folder verified on
      merged `main` (checklists above)

Phase 4 gate cleared (Phase 4 plan reconciliation with merged `main`
and Jeff's approval for the Phase 4 step still apply before any
Phase 4 implementation):

Jeff: ______________________________  Date: ________________
Lead: ______________________________  Date: ________________

Signing here records only that the Phase 2 gate above is cleared. It
does not by itself authorise Phase 4 implementation, and it does not
authorise Phase 3 B2+ code.

## Explicit non-claims

- No Windows suite result, Skilled Worker review verdict, or supervised
  Q53 hardware result is recorded or claimed as passed in this draft.
- No acceptance, `spar-retain`, or merge approval is claimed.
- No Phase 4 implementation or Phase 3 B2+ code is authorised by this
  draft, and no sequential-delivery order is implied beyond
  Revision 2 → 2 → 4 → 3 → 5 → 6.
