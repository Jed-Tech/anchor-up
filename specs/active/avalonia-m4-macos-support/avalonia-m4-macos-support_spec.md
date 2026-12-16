# avalonia-m4-macos-support - Intent and Specifications

## Summary

Milestone 4 of the [Avalonia roadmap](../../AVALONIA-ROADMAP.md). **Deferred** until
after the Windows release (Milestone 3) and access to macOS hardware with real EVE
clients. Adds a separately validated macOS backend reusing the shared C# core and
Avalonia UI.

## Problem

The shared C#/Avalonia app can run on macOS, but Windows handles, pixel coordinates,
activation rules, and display identities do not transfer. Mac support requires proof
that real Mac EVE windows expose the operations our workflow needs.

## Scope

- Feasibility proof on real Mac EVE clients before committing to full parity:
  discovery, bounds reading, moving, resizing, minimum sizes, activation, stacking,
  and multi-client identity.
- Mac-native display/window/shell adapters behind the platform interfaces established
  in Milestones 1–2, reusing preset intent, ordering, and shared policy while handling
  macOS coordinate/scaling conventions explicitly. Windows constants (`640×480` floor,
  `1040×739` preference, `10 px` spacing, half-up integer pixel rounding) do not
  transfer to Mac; define Mac sizing/rounding from real Mac evidence and never quantize
  fractional Mac desktop points.
- Explicit Accessibility permission onboarding and clear denied/revoked outcomes,
  plus identifying any further permissions from demonstrated needs.
- Explicit documentation of supported Dock/menu-bar, display-change, Spaces, and
  fullscreen combinations (unsupported modes fail clearly rather than approximating
  Windows behavior).
- Native Mac fixture tests, accessibility checks, compiled-app checks, real Mac/EVE
  evidence, Windows regression checks, and a declared minimum macOS version/architecture
  and signing/notarization plan.

## Out of Scope

- Blocking the Windows release, claiming Windows evidence establishes Mac behavior,
  Linux/mobile support, game-memory access, gameplay broadcasting, or macOS security
  bypasses.

## Open Questions (revisit when Milestone 4 opens)

- Supported macOS versions and Apple Silicon / Intel architectures.
- Which Spaces/fullscreen modes are supported vs. explicitly reported as unsupported.
- Any deliberate Mac-specific policy variations (activation/stacking, manual release,
  global shortcuts).
- Available Mac hardware, testers, and Apple Developer signing/notarization access.
