# avalonia-07-macos-support - Intent and Specifications

## Summary

Phase 7 of the [Avalonia migration](../../AVALONIA-ROADMAP.md). Deferred beyond the
first Windows release; depends on phase 6 and access to macOS with actual EVE
clients. Add a separately validated Mac backend while reusing the shared app.
Status: initial Specify draft, not an implementation commitment or Windows blocker.
Parallelizing the Windows work does not pull Mac implementation into those lanes.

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
- Reuse the shared contracts established for parallel Windows work; propose changes
  through a coordinator with checks of existing Windows consumers. Choose separate
  Mac display, native-window, and UI integration ownership when this phase is planned,
  using the same start-versus-completion distinction and serialized desktop checks.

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

