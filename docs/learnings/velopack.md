# Velopack installation and update notifications for Anchor Up

2026-12-20. Research based on Velopack 1.2.161 documentation and source.
No Velopack installer, installation, or upgrade was tested in this investigation.

## Preferred direction for the Windows beta

Jeff favors **option B, installation with update notifications**. The goal is
to make Anchor Up easy to keep using after the first download. A per-user
installer gives people a stable Start menu entry, a known installation
location, and an uninstall entry in Windows Settings.

For the unsigned 0.9.0 beta, the proposed experience is:

1. Download one setup EXE from the official GitHub release. Run it, see a
   branded progress screen, and let Anchor Up open when installation finishes.
2. In Settings, offer **Check for updates** and an optional **Check on startup**
   preference. A check reads public release metadata from GitHub. Explain
   that network request before enabling periodic checks.
3. If a newer eligible version exists, show its version and a **View release**
   link. Open the project's GitHub release page only when requested. Show
   release notes and a prominent installer link there.
4. Save any edits, finish active arrangements, and choose **Exit** from the
   tray before running the new installer. Closing the window can leave the
   application running.

Keep downloads, installation, and restarts under user control. A failed or
rate-limited check must leave the app usable. Distinguish a failed check
from a successful check that found no update. Avoid blocking startup or
interrupting an arrangement with a modal prompt.

This is a product preference for review in [M3](../../specs/active/avalonia-m3-windows-release/plan.md).
The active spec and plan still need to incorporate the installer and notification
scope before implementation. Automatic updating remains deferred.

## Why investigate Velopack

- [Velopack](https://github.com/velopack/velopack/tree/1.2.161) is MIT-licensed.
  Its license is compatible with GPLv3. Preserve its notices and review any
  new bundled components before distribution.
- The latest stable release found was [1.2.161](https://github.com/velopack/velopack/releases/tag/1.2.161)
  from September 29, 2026. GitHub also listed an October prerelease. The
  [C# library](https://github.com/velopack/velopack/blob/1.2.161/src/lib-csharp/Velopack.csproj)
  targets .NET 10. The [Avalonia sample](https://github.com/velopack/velopack/blob/1.2.161/samples/CSharpAvalonia/CSharpAvalonia.csproj)
  uses Avalonia 12.1.2 on .NET 8. Anchor Up's exact combination still needs testing.
- [Inno Setup](https://jrsoftware.org/isinfo.php) offers more control over
  wizard screens and compression. Velopack supplies a path to full and delta
  updates, GitHub release integration, and future macOS packaging. Notification
  checks alone would also work with Inno Setup or a standalone executable.
- A standalone EXE is convenient to try, but users manage its location and
  replacement. The earlier Anchor Up preview also extracted native libraries
  to a cache and needed adjacent license files for its About links.

## Windows integration findings

The [Windows packaging guide](https://docs.velopack.io/packaging/operating-systems/windows)
describes a stable root launcher and a replaceable application directory.
Use the package ID `AnchorUp-EVE` to reduce naming collisions with other
applications. Keep **Anchor Up** as the display name. The agreed layout is

```text
%LOCALAPPDATA%\AnchorUp-EVE\
    AnchorUp.exe             Stable launcher, assuming that executable name
    Update.exe               Velopack helper
    current\                 Application, runtime, licenses and notices

%LOCALAPPDATA%\AnchorUp-EVE-Data\
    settings.json            User settings and saved layouts
```

**Migrate existing data before running Setup.** Development builds currently
store user data in `%LOCALAPPDATA%\AnchorUp-EVE\`, the future install directory.
The [installer](https://github.com/velopack/velopack/blob/1.2.161/src/bins/src/commands/install.rs)
can replace that entire directory, and the
[uninstaller](https://github.com/velopack/velopack/blob/1.2.161/src/bins/src/commands/uninstall.rs)
removes its contents. Waiting until the installed app's first launch risks
losing saved layouts.

Before the first installation, back up existing settings, recovery files and
logs outside the install tree. Verify the migrated data in `AnchorUp-EVE-Data`
before allowing Setup to proceed. If the destination already contains data,
preserve both copies until conflicts are resolved. The application must use
the new data path going forward.

Keep the package ID stable across upgrades. Point opt-in
Windows sign-in registration at the stable launcher and verify that it
forwards `--startup`. Check cleanup of that registration on uninstall.

The [Windows pack command](https://github.com/velopack/velopack/blob/1.2.161/src/vpk/Velopack.Vpk/Commands/Packaging/WindowsPackCommand.cs)
defaults to Desktop and Start menu shortcuts. Choose the desired locations
explicitly. The [installer](https://github.com/velopack/velopack/blob/1.2.161/src/bins/src/commands/install.rs)
normally starts the app after interactive installation. It can prompt about
prerequisites or an existing installation. After overwrite confirmation it
can forcibly stop a running copy. Test unsaved edits and tray behavior before
promising a safe upgrade.

The [C# integration guide](https://docs.velopack.io/getting-started/csharp)
places the bootstrap call at the beginning of `Main`. In Anchor Up this
must precede single-instance handling and Avalonia initialization so installer
events cannot restore an existing window or start a normal session. The
[bootstrap source](https://github.com/velopack/velopack/blob/1.2.161/src/lib-csharp/VelopackApp.cs)
enables automatic application of already-downloaded updates by default.
For notification-only behavior, explicitly disable that setting and omit
download and installation calls.

```csharp
VelopackApp.Build().SetAutoApplyOnStartup(false).Run();
```

## GitHub releases and trust

The planned `0.9.0` beta has tag `v0.9.0` and GitHub's pre-release flag.
GitHub's latest stable release endpoint will omit it. For a notification-only
prototype, query published releases, exclude drafts, include prereleases for
beta users, and compare parsed versions against the installed version.
Test the transition to stable `1.0.0`. The inspected [GitHub source](https://github.com/velopack/velopack/blob/1.2.161/src/lib-csharp/Sources/GithubSource.cs)
supports prerelease filtering and reads the first ten releases. Account for
that limit if stable releases become buried beneath beta releases.

Use the pinned SDK wrapper and a locally pinned `vpk` tool in GitHub Actions.
Derive the package version from `avalonia/Version.props`. Keep the existing
manual draft, tag, and publication approvals. The [Actions example](https://docs.velopack.io/distributing/github-actions)
includes automatic publication and a global tool install, which do not fit
this repository's workflow.

Make the installer the prominent user download. Publish matching GPL
Corresponding Source and SHA-256 checksums. If adopting Velopack's update
feed later, retain the release index and full packages, plus optional deltas
generated from prior releases. Measure actual delta savings.

An unsigned installer can trigger SmartScreen or antivirus warnings.
Velopack does not establish Windows publisher trust. Its [package verification](https://github.com/velopack/velopack/blob/1.2.161/src/lib-csharp/UpdateManager.cs)
checks size and hashes against release metadata. Someone able to replace
both metadata and package could supply a matching hash. Before enabling
in-app installation, establish authenticated release verification, safe
failure recovery, and protection against unintended downgrades. Revisit
[Windows signing](https://docs.velopack.io/packaging/signing) for the app,
setup executable and updater.

## Prototype checklist

Use a disposable Windows VM without a preinstalled .NET runtime. Keep tests
isolated from live EVE clients and personal settings.

- Measure the installer download, installed footprint, and cache after an
  upgrade. The earlier 47.36 MB ZIP and 49.20 MB standalone EXE measurements
  do not establish Velopack's size. Review against the 30 MB threshold.
- Verify standard-user installation, splash, shortcuts, first launch,
  license links, Windows warnings, and absence of automatic sign-in registration.
- Test migration from the development data path before Setup, including an
  occupied destination and an interrupted migration. Verify that saved layouts
  survive installation, upgrade, uninstall, and reinstall.
- Exercise a simulated 0.9.0 to 0.9.1 upgrade with the app closed, hidden to
  tray, and holding unsaved edits. Check saved layouts and quiet sign-in launch.
- Test offline, rate-limited, malformed, draft, older, beta, and stable release
  responses. Confirm no update payload is downloaded by notification checks.
- Verify uninstall behavior, settings retention, interrupted installation
  recovery, and repeatability of two clean package builds.
