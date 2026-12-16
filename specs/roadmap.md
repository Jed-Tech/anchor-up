# Product roadmap

This is a high-level view of current work, intended next steps, and ideas saved
for later. See the [Avalonia migration roadmap](AVALONIA-ROADMAP.md) and active
specs for implementation details and release criteria.

## Now

- Phase 2 (Monitor Discovery) passed Q53, was accepted and archived, and
  was verified on `main` at `2a7eefa` (PR #22).
- Phase 4 (Adaptive Layouts) is ready for planning. [Q2, Q3 and Q6](active/avalonia-04-adaptive-layouts/decision-packet.md)
  are pending Dev Manager discussion and Jeff's decisions.

## Next

- After Jeff approves the reconciled plan, implement layouts (4), followed
  by placement (3), workflows (5) and Windows release validation (6).
  Contract Revision 2 is completed and archived.

## Later

- Consider an ordered-list alternative to the Windows monitor diagram.
- Add percentage-based Window Size alongside per-monitor pixel sizing.
- Develop and release the macOS backend after the Windows release and access to
  Mac and EVE validation.
- Revisit deferred ideas such as capturing an arrangement, a freeform editor,
  character-specific assignments, named layouts, and layout sharing.
