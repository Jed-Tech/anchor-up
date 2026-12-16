# Phase 2 display-surface integration request

> **Historical proposal, not the shipped API.** Revision 2 is merged and archived.
> Follow the [surface contract](../../completed/avalonia-contract-revision-2/contracts.md#snapshot-and-selection)
> and [Phase 2 plan](plan.md). `DisplayDescriptor.UnavailableReason` already exists.
> Phase 2 still owes native mapping, numbering, confirmed mirror grouping, exact
> restoration and failure reporting. The coordination requests below are historical.

## Contract proposal

- Extend saved monitor binding intent to carry the desktop bounds selected by
  the user: X, Y, width, height and coordinate space. On Windows these are
  integral physical desktop pixels. Persist the selected surface's bounds, not
  its work area, scale, runtime display ID, Windows ordinal or hardware identity.
  `DisplayDescriptor.Bounds` already has the required shape. The position and
  resolution rule means exact equality of all five values; active raster size is
  distinct from desktop bounds and is not an additional matching requirement.
- Resolve each saved binding against the current snapshot independently: zero
  matching surfaces is Missing, one is Resolved, and multiple are Ambiguous.
  Physical identity does not change the result. An assignment with no saved
  bounds is invalid input, not an ordinary disconnected surface. See the
  [Phase 5 state contract](../../active/avalonia-05-workflows-settings/integration-request.md).
- Represent mirrored outputs that share a reliably established desktop surface
  as one selectable surface. Where the surface mapping cannot be established,
  expose an unavailable reason to the consumer and prohibit selecting it for
  placement. Revision 1 has no such capability field; coordinator and affected
  lanes should choose whether to extend the descriptor or introduce an equivalent
  result. Do not silently present two coincident targets as independent surfaces.
- Keep runtime display IDs scoped to a continuous attachment. A resolved ID is
  valid only against its snapshot; saved bounds are the restoration intent.
  Discovery continues reporting placement-affecting changes and read failures.
  Phase 3.5 fixes the snapshot for the duration of a batch.

## Consumer work and acceptance

- Coordinator: agree the shared representation and serialization/versioning,
  update shared contracts and composition, and coordinate affected consumers.
- Phase 2: map native observations to placement surfaces, implement exact-bounds
  matching, and cover unique, missing, ambiguous, reordered, negative-origin and
  mirrored cases. Preserve identity evidence for diagnostics, not restoration.
- Phase 3: skip Missing before target validation, not stale, ambiguous or
  unavailable required surfaces. Block if no eligible target remains.
- Phase 5: preserve absent entries and saved priority; compress visible order
  only. Verify automatic exact return and explicit forget per 5.7c–f.
- Verify affected Contracts, Windows and Headless suites with isolated state;
  exercise save/reload and resolution across consumers. Collect read-only native
  mirrored-hardware evidence in a coordinated desktop slot before Phase 2
  acceptance, distinguishing fixture coverage from observed hardware.

## Revision 1 baseline

Existing clone fixtures and native snapshot diagnostics
can support the eventual hardware comparison. The current resolver still does
not automatically restore assignments, and the existing snapshot does not expose
an unavailable-surface reason; do not claim the integration is complete.
