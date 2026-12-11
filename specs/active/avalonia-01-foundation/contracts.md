# Phase 1 contract baseline

Status: contract revision 1 is implemented. The [handoff](handoff.md) links the exact public signatures. This document defines the shared boundary. Exact public members
below should be represented consistently in C# and checked by consumer tests;
workers request revisions from the coordinator rather than forking models.

## Coordinates and identity

| Concept | Required representation and semantics |
| --- | --- |
| `DesktopRect` | Finite X/Y/Width/Height; nonnegative dimensions; top-left origin with positive Y downward; explicit `CoordinateSpace`. Geometry is in canonical backend desktop units, never implicitly UI DIPs. Negative origins are valid. |
| `CoordinateSpace` | `WindowsPhysicalPixels` or `MacDesktopPoints`; unknown contexts are errors. Windows targets have integral coordinates. Mac is representable without a Mac implementation or a fake conversion. |
| `PixelSize` | Positive integer raster width/height describing the active pixel dimensions. This is not physical size in inches or a guaranteed panel-native mode. |
| `DisplayDescriptor` | Opaque runtime `DisplayId`, persisted `MonitorIdentityEvidence`, bounds, work area, current `PixelSize`, UI scale, coordinate context, primary status, and optional friendly name. Bounds/work area use the same space; UI scale is not a blanket coordinate multiplier. |
| `MonitorIdentityEvidence` | Optional device path, manufacturer/product/serial evidence when available, connector/context hints, and legacy device name. No one signal is declared permanently unique. |
| `DisplaySnapshot` | Immutable descriptors plus a monotonically changing session revision when placement-affecting topology changes. Runtime IDs are not persisted as permanent identities. |
| `MonitorBinding` / `MonitorMatchResult` | Persisted evidence and explicit resolved/missing/ambiguous result with candidate IDs. No silent first-candidate selection. |
| `WindowIdentity` | Opaque session token backed by process-creation and window-lifecycle identity in the backend. No raw HWND, platform struct, or assumed stable window title crosses the contract. |
| `WindowDescriptor` / `WindowObservation` | Identity, process start order, current visible bounds/context, state flags, and capability/readiness information. Identity is revalidated before future native effects. |
| `WindowConstraints` | State `Known`, `Unknown`, or `Unsupported`; optional minimum visible extent with display/context/revision, evidence source, and reason. Unknown is never encoded as zero minimum or permission to assume fit. |

Reject NaN/infinity, negative sizes, duplicate runtime IDs, mismatched coordinate
contexts, and references to absent displays. Do not implement the real display
matching algorithm or EVE minimum-size discovery in phase 1.

## Layout and arrangement messages

| Concept | Required representation and semantics |
| --- | --- |
| `LayoutDefinition` / `LayoutPosition` | Ordered positions bound to monitor evidence, preset identifier/parameters, and explicit overflow/overlap policy. Store relative intent, not runtime HWNDs or stale absolute targets. |
| `NormalizedRect` | Finite monitor-work-area fractions for relative intent. Initial supported shapes remain a phase 4 decision; overlapping targets are represented explicitly rather than silently clamped. |
| `LayoutRequest` | Layout definition, immutable display snapshot, resolved bindings, and supplied window constraints. Pure inputs; no backend calls inside layout math. |
| `LayoutResolution` | Ready/needs-information/invalid status, ordered `ResolvedTarget` values, and typed `FitFinding` messages such as overlap, missing/ambiguous monitor, unknown constraints, and cannot-fit. Include the snapshot revision. |
| `ResolvedTarget` | Position ID, runtime display ID, canonical desktop rectangle/context, constraint evidence/revision, and permitted overlap information. Native effects never use it without revision/identity revalidation. |
| `ArrangeRequest` | Explicit All/New mode and a layout request. The engine resolves targets using the injected layout resolver. New/All are user actions, never events inferred from app startup. |
| `BatchProgress` / `BatchOutcome` | Batch identity, lifecycle status, per-window intended/observed bounds where available, attempts, reason/error, and counts. Track execution provenance `Simulated` versus `Native`; failures and releases remain distinct. |
| `AppSettingsV1` | Schema version, layout intent, monitor bindings, game executable/class/optional path, typed shortcut bindings, default tray action, and diagnostic preference. Only models/serialization checks are phase 1 scope. |
| `LegacyImportInput` / `LegacyImportResult` | Supplied INI text and mapping evidence produce a proposed settings object plus unresolved bindings/shortcuts and warnings. Never read or overwrite the real legacy file implicitly. |

The layout resolver does not allocate clients or own next-slot/session history.
The arrangement engine owns those policies and consumes layout resolutions. UI
code only edits intent, requests actions, and presents results.

## Provider boundaries

Use cancellation-aware tasks for native operations and explicit immutable messages.
Keep these ordinary interfaces; no service host, database, transport protocol,
global registry, or event bus is needed.

| Interface | Public responsibility | Future owner |
| --- | --- | --- |
| `IDisplaySource` | `GetSnapshotAsync` and a subscription for placement-affecting snapshot changes. Subscriptions are disposable; reads have no movement side effects. | A |
| `IMonitorBindingResolver` | Resolve supplied bindings against a supplied snapshot and return explicit match results. | A |
| `IWindowBackend` | `DiscoverAsync`, `ObserveAsync`, `GetConstraintsAsync`, `RestoreAsync`, `MoveAsync`, `ActivateAsync`, and disposable lifecycle/manual-interaction subscription. Each operation returns an explicit result and accepts identity/context/cancellation where relevant. | B |
| `ILayoutResolver` | Resolve a supplied `LayoutRequest` to `LayoutResolution` without I/O, mutation, or session allocation. | C |
| `IArrangementEngine` | Read current session/batch state, explicitly `StartAsync`, explicitly `CancelAsync`, and subscribe to batch progress/outcomes. The real implementation composes A/B/C; state ownership is never duplicated in the UI. | B |
| `ISettingsStore` | Load/save settings with schema-validation results and an explicit storage root supplied by composition. | D |
| `ILegacySettingsImporter` | Parse supplied legacy input using an injected binding resolver. A proposed import is not a committed file write. | D |
| `IAppShellAdapter` | Identify overlay, tray/shortcut lifecycle, and associated app requests; explicit opt-in activation and disposal. Do not register global hooks in phase 1. | D |

The phase 1 backend substitutes implement these boundaries with scripted results
and call counters. An unconfigured production provider returns unavailable or is
not registered; it must never manufacture a successful native operation.

## Shared scenario inventory

Each scenario supplies explicit independent expected facts, not values calculated
by calling the production resolver under test. Do not implement all future algorithms
merely to make the scenario inventory executable.

| ID | Inputs and expected facts to carry across lanes |
| --- | --- |
| S01 | Two 1920 x 1080 displays at 100% scaling with explicit reserved taskbar area; four ordered compatibility positions and repeat-and-stack intent. The observed 1040 x 739 limit is labeled installation-specific evidence. |
| S02 | One selected display plus an unselected connected display; no target may reference the unselected display. |
| S03 | Unequal displays, one at a negative desktop origin and one portrait; preserve signs and distinguish work area from bounds. |
| S04 | Mixed UI scaling; Windows desktop bounds remain physical pixels and convert to UI DIPs only at the presentation boundary. |
| S05 | Two same-model monitors with incomplete evidence; binding result is ambiguous, not whichever display was enumerated first. |
| S06 | A saved monitor disappears or the topology revision changes; stale target findings require revalidation, not silent reassignment. |
| S07 | Known minimum exceeds work area; cannot-fit is distinct from permitted overlap. Unknown minimum produces needs-information rather than a fit guarantee. |
| S08 | Scripted busy/progress, failed, released/cancelled, and completed engine responses; provenance stays Simulated and startup/navigation issue no arrange requests. |
| S09 | A normalized layout/settings object round-trips under schema version 1; unknown schema, invalid fractions, and unresolved bindings yield explicit validation results. |

Four small consumer checks cover A (read snapshot/resolve binding), B (observe a
synthetic identity and request a scripted operation), C (consume layout inputs and
return a supplied result), and D (load supplied settings and request a scripted
batch). Their purpose is boundary compatibility and independence. Full allocation,
preset behavior, native display enumeration, and window placement remain later work.

## Contract revision and handoff

The coordinator owns `Core/Contracts/`, common scenarios, project references, and
the application composition root. A requested contract change states the affected
consumers and updates their checks together. The handoff records revision 1, exact
member signatures implemented, any deviation from this baseline, commands run, and
evidence limitations. A provisional document alone does not unlock implementation
agents; SC1-SC9 and each later phase's own planning still apply.
