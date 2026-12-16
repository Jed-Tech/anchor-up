# avalonia-07-macos-support - Intent and Specifications

## Summary

Phase 7 of the [Avalonia migration](../../AVALONIA-ROADMAP.md). Deferred beyond the
first Windows release; depends on phase 6 and access to macOS with actual EVE
clients. Add a separately validated Mac backend while reusing the shared app.
Status: initial Specify draft, not an implementation commitment or Windows blocker.

## Problem

The shared C#/Avalonia interface can run on macOS, but Windows handles, coordinates,
activation rules, and display identities do not transfer. Mac support requires
proof that actual EVE windows expose the operations needed by our workflow.

## Scope

- Establish feasibility on real Mac EVE clients before committing to full behavior
  parity: discovery, reading bounds, movement, resizing, minimum sizes, activation,
  stacking, and multiple-client identity.
- Mac-native monitor geometry/identity and window operations behind the boundaries
  established during the Windows work. Reuse preset intent, ordering, and applicable
  shared policy while handling Mac coordinate/scaling conventions explicitly.
- Explicit Accessibility permission onboarding and clear denied/revoked permission
  outcomes. Identify any further permissions from demonstrated needs.
- Investigate Dock/menu-bar reservations, display changes, Spaces, fullscreen modes,
  and application/window activation differences. State supported combinations rather
  than silently approximating Windows behavior.
- Share configuration semantics and accessible workflows where appropriate; retain
  platform-specific monitor mappings and tray/menu behavior.
- Independent native fixture tests, accessibility checks, compiled-app checks,
  real Mac hardware and EVE evidence, and Windows regression evidence.
- A declared minimum macOS version/architecture set and distribution approach,
  including signing/notarization requirements where applicable.
- Reuse shared Windows workflow logic and [Phase 5 decision 5.5f platform boundaries](../avalonia-05-workflows-settings/avalonia-05-workflows-settings_spec.md#decisions).
  Evaluate actual Mac capabilities in Phase 7, not through speculative Windows-era
  stubs. One phase lead owns integration, serialized desktop checks and regression
  checks for Windows consumers of any contract changes.

## Out of Scope

- Blocking the Windows release, claiming Windows evidence establishes Mac behavior,
  or promising unchanged stacking/foreground semantics without real verification.
- Linux/mobile support, game-memory access, gameplay broadcasting, macOS security
  bypasses, or expanding into unsupported fullscreen/Spaces automation by default.
- Rewriting the shared UI solely to add Mac-native operations.

## Constraints

## Success Criteria

## Decisions

## Open Questions

- Which macOS versions and Intel/Apple Silicon machines should be supported, and
  which can run the required EVE configuration and selected Avalonia/.NET versions?
- Can actual EVE windows be identified, resized, and activated reliably through
  supported Mac APIs, with independently observed results?
- Which Spaces/fullscreen behaviors can be supported, and which should produce an
  explicit unsupported-mode message in the first Mac release?
- Which Windows policies require a deliberate Mac-specific variation, particularly
  activation/stacking, manual-release observation, and global shortcuts?
- What Mac hardware, packaging/signing access, and testers are available when this
  deferred phase is scheduled?

