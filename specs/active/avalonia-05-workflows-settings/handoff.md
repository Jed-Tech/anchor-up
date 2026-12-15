# Phase 5 workflow handoff

Use the [spec](avalonia-05-workflows-settings_spec.md), [production plan](plan.md)
and [Revision 2 request](integration-request.md). Contract Revision 2 is completed
and archived; delivery order is Phase 2 → 4 → 3 → 5, so Phase 5 implementation
has not started. Windows and Settings still need
visual review; use the merged Clients shell rather than a second production view.

## Historical Revision 1 notes

The remaining sections record the earlier substitute integration and its wiring
proposal only. They do not define production settings, detection or prerequisites.

### Follow-up from main b46f191

- `WorkflowViewModel` accepts Lane A's resolver as-is. Choosing Assign display
  confirms a current surface explicitly. A topology revision change, failed
  read, load, or accepted import clears these confirmations. A save keeps
  monitor evidence and layout intent. Lane A still decides whether saved
  evidence restores automatically. The preview lists ambiguous candidates.
- The sizing delegate receives the draft `GameMatch` and current
  `DisplaySnapshot`. Supply cached current-revision records for that game
  filter. Unavailable or out-of-revision evidence leaves fit unresolved through
  Lane C. The delegate runs on the UI dispatcher and should avoid blocking I/O.
- The headless integration uses A's evidence matcher with supplied topology,
  B's engine with a scripted window backend, and C's pure layout resolver.
  The harness uses a substitute shell and an explicit temporary settings root.

### Shared wiring request for the coordinator

1. Add a coordinator-owned fixture-only startup path for `WorkflowWindow`.
   Supply the initial snapshot and settings, explicit data root, C's
   `AdaptiveLayoutResolver` and the chosen preset catalog, A's display source
   and binding resolver, and B's engine with a fixture-scoped window backend.
   Keep the shell supplied as an explicit dependency and reserve desktop use
   for the live acceptance run. The composition owns provider lifetimes.
2. Give preview sizing and execution the same captured game filter. The
   existing `ArrangeRequest` carries mode and layout, and B's discovery takes
   only a cancellation token. Coordinate with B on a filter-bound fixture
   backend or an explicit request field before wiring editable game filters to
   discovery. A shared contract edit would affect B, D and their fixture tests.
3. Revision 1 represented an unresolved match only as missing or ambiguous.
   The [current request](integration-request.md) supersedes this wiring proposal.
