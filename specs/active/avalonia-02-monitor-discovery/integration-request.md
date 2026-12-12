# Phase 2 display-surface integration request

Status: the coordinator will bundle this request with shared-contract changes
from phases 3–5 into a single Contract Revision 2 integration checkpoint after
Jeff finishes those phases. Shared contracts and consumers have not yet been
changed. The seven phase specs remain in place; this is not a new phase.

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
  bounds cannot automatically resolve; legacy-assignment migration is deferred
  until after the first Windows release. Coordinate persisted schema/versioning
  with Phase 5 rather than silently treating a missing value as a match.
- Represent mirrored outputs that share a reliably established desktop surface
  as one selectable surface. Where the surface mapping cannot be established,
  expose an unavailable reason to the consumer and prohibit selecting it for
  placement. Revision 1 has no such capability field; coordinator and affected
  lanes should choose whether to extend the descriptor or introduce an equivalent
  result. Do not silently present two coincident targets as independent surfaces.
- Keep runtime display IDs scoped to a continuous attachment. A resolved ID is
  valid only against its snapshot; saved bounds are the restoration intent.
  Discovery continues reporting placement-affecting changes and read failures.
  Phase 3 will decide the response during an active batch.

## Consumer work and acceptance

- Coordinator: agree the shared representation and serialization/versioning,
  update shared contracts and composition, and coordinate affected consumers.
- Phase 2: map native observations to placement surfaces, implement exact-bounds
  matching, and cover unique, missing, ambiguous, reordered, negative-origin and
  mirrored cases. Preserve identity evidence for diagnostics, not restoration.
- Phase 3: consume resolved surface IDs and snapshots; decide batch behavior for
  topology changes separately as part of its placement-speed review.
- Phase 5: save selected bounds, restore each binding independently, and present
  unresolved or unavailable surfaces for user action. Do not silently migrate
  legacy assignments lacking bounds in this release.
- Verify affected Contracts, Windows and Headless suites with isolated state;
  exercise save/reload and resolution across consumers. Collect read-only native
  mirrored-hardware evidence in a coordinated desktop slot before Phase 2
  acceptance, distinguishing fixture coverage from observed hardware.

## Independent Phase 2 work

Continue read-only discovery and lane-owned fixtures where they do not require a
shared contract change. Existing clone fixtures and native snapshot diagnostics
can support the eventual hardware comparison. The current resolver still does
not automatically restore assignments, and the existing snapshot does not expose
an unavailable-surface reason; do not claim the integration is complete.
