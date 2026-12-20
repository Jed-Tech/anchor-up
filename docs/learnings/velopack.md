# Velopack installation and update notifications for Anchor Up

2026-12-20. Research based on Velopack 1.2.161 documentation and source,
followed by a live Windows VM prototype of installer, migration, upgrade,
uninstall, and notification-only GitHub checks. See
[Prototype test results (2026-12-20)](#prototype-test-results-2026-12-20)
for measurements. SmartScreen on an internet-downloaded MOTW file remains
untested.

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
  uses Avalonia 12.1.2 on .NET 8. The 2026-12-20 prototype ran Velopack 1.2.161
  against Anchor Up's exact **.NET 10.0.16 + Avalonia 12.2.1** stack on a
  self-contained `win-x64` publish. It worked after keeping the desktop
  assembly name `EveWindowArranger.Desktop` so `avares://` URIs still resolve.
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
    Anchor Up.exe            Stable stub (named from --packTitle, with a space)
    Update.exe               Velopack helper
    current\                 EveWindowArranger.Desktop.exe, runtime, licenses
    packages\                Cached full nupkg (~51 MB)

%LOCALAPPDATA%\AnchorUp-EVE-Data\
    settings.json            User settings and saved layouts
```

The 2026-12-20 prototype confirmed this layout. The stub is `Anchor Up.exe`,
not `AnchorUp.exe`. The process inside `current\` keeps the project assembly
name `EveWindowArranger.Desktop.exe`. Changing `AssemblyName` to `AnchorUp`
broke `avares://EveWindowArranger.Desktop/Assets/...` and crashed on first
paint.

**Migrate existing data before running Setup.** Development builds currently
store user data in `%LOCALAPPDATA%\AnchorUp-EVE\`, the future install directory.
The [installer](https://github.com/velopack/velopack/blob/1.2.161/src/bins/src/commands/install.rs)
can replace that entire directory, and the
[uninstaller](https://github.com/velopack/velopack/blob/1.2.161/src/bins/src/commands/uninstall.rs)
removes its contents. Waiting until the installed app's first launch risks
losing saved layouts. The live prototype confirmed Setup **deletes** a
pre-existing `settings.json` in the install directory. It does not copy it
to `AnchorUp-EVE-Data`.

Before the first installation, back up existing settings, recovery files and
logs outside the install tree. Verify the migrated data in `AnchorUp-EVE-Data`
before allowing Setup to proceed. If the destination already contains data,
preserve both copies until conflicts are resolved. The application must use
the new data path going forward.

Keep the package ID stable across upgrades. Point opt-in
Windows sign-in registration at the **stable stub** (`Anchor Up.exe`) and
verify that it forwards `--startup`. The prototype stub does forward
`--startup`, but `WindowsShell.SetStartup` currently writes
`Environment.ProcessPath`, which is `current\EveWindowArranger.Desktop.exe`.
Velopack uninstall **does not** remove a custom Run key.

The [Windows pack command](https://github.com/velopack/velopack/blob/1.2.161/src/vpk/Velopack.Vpk/Commands/Packaging/WindowsPackCommand.cs)
defaults to Desktop and Start menu shortcuts. Choose the desired locations
explicitly. `--shortcuts StartMenuRoot` created `Programs\Anchor Up.lnk` and
no Desktop shortcut. The shortcut **target** is `current\EveWindowArranger.Desktop.exe`,
not the stub. The [installer](https://github.com/velopack/velopack/blob/1.2.161/src/bins/src/commands/install.rs)
normally starts the app after interactive installation. It can prompt about
prerequisites or an existing installation. After overwrite confirmation it
forcibly stops a running copy. The prototype killed a tray-hidden instance
and a dirty editor with **no** unsaved-edits dialog.

The [C# integration guide](https://docs.velopack.io/getting-started/csharp)
places the bootstrap call at the beginning of `Main`. In Anchor Up this
must precede single-instance handling and Avalonia initialization so installer
events cannot restore an existing window or start a normal session. The
[bootstrap source](https://github.com/velopack/velopack/blob/1.2.161/src/lib-csharp/VelopackApp.cs)
enables automatic application of already-downloaded updates by default.
For notification-only behavior, explicitly disable that setting and omit
download and installation calls. The prototype verified
`--veloapp-install` fast-exit hooks from this call.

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
that limit if stable releases become buried beneath beta releases. The live
mock confirmed a first page of ten prereleases hides `v1.0.0`. Prefer a
direct GitHub Releases JSON query with pagination over `GithubSource` for
notification-only checks. `GithubSource.GetReleaseFeed` also downloads each
release's `releases.win.json` asset; that is not a nupkg, but it is still a
file download.

Use the pinned SDK wrapper and a locally pinned `vpk` tool in GitHub Actions.
Derive the package version from `avalonia/Version.props`. Keep the existing
manual draft, tag, and publication approvals. The [Actions example](https://docs.velopack.io/distributing/github-actions)
includes automatic publication and a global tool install, which do not fit
this repository's workflow. Install `vpk` with `--tool-path` (or a local
manifest), not `dotnet tool install -g`. The 1.2.161 `vpk` apphost is
framework-dependent: it needs process-scoped `DOTNET_ROOT` pointing at the
pinned SDK. Do not `setx` PATH.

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

- [x] Measure the installer download, installed footprint, and cache after an
  upgrade. Setup is 58,986,426 bytes (58.99 MB), above the 30 MB threshold and
  larger than the earlier 47.36 MB ZIP / 49.20 MB standalone EXE.
- [x] Verify standard-user installation, splash, shortcuts, first launch,
  license links, Windows warnings, and absence of automatic sign-in registration.
- [x] Test migration from the development data path before Setup, including an
  occupied destination and an interrupted migration. Verify that saved layouts
  survive installation, upgrade, uninstall, and reinstall.
- [x] Exercise a simulated 0.9.0 to 0.9.1 upgrade with the app closed, hidden to
  tray, and holding unsaved edits. Check saved layouts and quiet sign-in launch.
- [x] Test offline, rate-limited, malformed, draft, older, beta, and stable release
  responses. Confirm no update payload is downloaded by notification checks.
- [x] Verify uninstall behavior, settings retention, interrupted installation
  recovery, and repeatability of two clean package builds.
- [ ] SmartScreen / MOTW on an internet-downloaded Setup EXE (not testable on
  this VM: local files had no Zone.Identifier stream).

## Prototype test results (2026-12-20)

Live Windows Server 2022 Datacenter x64 Grok Build VM. Standard user
`windows-cl6crql\docker`. No system-wide .NET (`dotnet` absent from PATH,
`DOTNET_ROOT` unset for Setup launches, no HKLM install location). Pinned
SDK at `.tools/dotnet` is 10.0.405. Isolated under `%LOCALAPPDATA%`. No live
EVE clients. Prototype code was temporary and reverted; this file is the
only lasting change.

### Toolchain and versions

| Piece | Version / notes |
| --- | --- |
| Velopack NuGet | 1.2.161 (latest stable on nuget.org; 1.3.39-g8d2844f is a prerelease) |
| `vpk` CLI | 1.2.161, installed with `dotnet tool install vpk --version 1.2.161 --tool-path <temp>` |
| .NET | SDK 10.0.405, self-contained runtime pack 10.0.16, RID `win-x64` |
| Avalonia | 12.2.1 |
| App versions packed | `0.9.0` and `0.9.1` from `avalonia/Version.props` |
| Pack ID / title | `AnchorUp-EVE` / `Anchor Up` |
| Channel | `win` (vpk default) |

`vpk` 1.2.161 is a framework-dependent net10 apphost. Without
`DOTNET_ROOT`/`DOTNET_ROOT_X64` it fails with "You must install .NET to run
this application." Set those only in process scope for pack jobs. The
**Setup EXE is self-contained**: with `DOTNET_ROOT` unset and no `dotnet` on
PATH, silent and interactive installs both exited 0. Nuspec
`runtimeDependencies` was empty, so Setup logged "Checking application
pre-requisites..." and continued. No .NET runtime download prompt appeared.

Omitting `--runtime win-x64` prints `No architecture specified with --runtime, defaulting to x86` twice, but the nuspec still recorded
`machineArchitecture` `x64` / `rid` `win-x64` from the published PE. Pass
`--runtime win-x64` anyway. The x64 Setup was 58,986,426 bytes versus
58,633,230 bytes without the flag (about 353 KB for the 64-bit stub).

Do not set `<AssemblyName>AnchorUp</AssemblyName>`. That renamed the
published EXE and made Avalonia look up
`avares://EveWindowArranger.Desktop/Assets/eve-window-arranger.ico`, which
crashed on first window create (Event Log `.NET Runtime` 1026 /
`FileNotFoundException`). `--packTitle "Anchor Up"` already names the
stable stub `Anchor Up.exe`. Keep `--mainExe EveWindowArranger.Desktop.exe`.

`vpk pack` verified `VelopackApp.Run()` in
`EveWindowArranger.Desktop.Program.Main`. Unsigned warning: 223 app files
plus the Setup EXE were not signed. `Get-AuthenticodeSignature` on Setup:
`NotSigned`. Local Setup had no `Zone.Identifier` ADS.

Logs: `%LOCALAPPDATA%\velopack\velopack.log` (Setup/Update) and
`velopack_AnchorUp-EVE.log` (stub + locator).

### Package sizes

Bytes are exact. MB uses 1,000,000 bytes to match Velopack's own disk-space
text (`this package requires 217.45 MB`).

Working pack used for live install (`--runtime win-x64`,
`--shortcuts StartMenuRoot`, `--mainExe EveWindowArranger.Desktop.exe`):

| Artifact | Bytes | MB |
| --- | ---: | ---: |
| `AnchorUp-EVE-win-Setup.exe` 0.9.0 | 58,986,426 | 58.99 |
| `AnchorUp-EVE-0.9.0-full.nupkg` | 51,456,954 | 51.46 |
| `AnchorUp-EVE-win-Portable.zip` 0.9.0 | 51,442,171 | 51.44 |
| `AnchorUp-EVE-win-Setup.exe` 0.9.1 | 58,986,400 | 58.99 |
| `AnchorUp-EVE-0.9.1-full.nupkg` | 51,456,928 | 51.46 |
| `AnchorUp-EVE-0.9.1-delta.nupkg` | 142,179 | 0.14 |
| Self-contained publish folder (230 files) | 215,404,663 | 215.40 |
| Installed `%LOCALAPPDATA%\AnchorUp-EVE` 0.9.0 | 167,463,532 | 167.46 |
| `current\` after install | 110,299,051 | 110.30 |
| `packages\` after 0.9.0 install (full nupkg) | 51,456,705 | 51.46 |
| Installed tree after 0.9.1 upgrade | 167,464,335 | 167.46 |
| `packages\` after 0.9.1 upgrade (0.9.1 full nupkg only) | 51,456,928 | 51.46 |
| User data `%LOCALAPPDATA%\AnchorUp-EVE-Data` | ~1,200 | 0.001 |

Delta generation (`vpk pack` of 0.9.1 into a folder that already held 0.9.0):
"Delta processed 0228 files. 0007 patched, 0221 unchanged, 0000 new, 0000 removed."
Delta is **99.72%** smaller than the 0.9.1 full nupkg
(`1 - 142179/51456928`). That saving is for a one-line version bump. It does
not predict savings for feature releases. Setup always embeds the **full**
nupkg (bundle offset 7,529,472, length 51,456,705 in the 0.9.0 Setup log),
so the user download is the 59 MB Setup, not the 0.14 MB delta.

Comparison:

- 30 MB download threshold: **miss**. Setup is 58.99 MB (~2.0×).
- Prior 47.36 MB ZIP: Setup is **11.63 MB larger**.
- Prior 49.20 MB single-file EXE: Setup is **9.79 MB larger**.
- Installed footprint 167 MB is much larger than the download because
  `current\` is uncompressed (~110 MB) **and** `packages\` keeps a full
  nupkg (~51 MB).

`vpk pack --exclude` already drops `*.pdb`. `createdump.exe` and native
debug binaries still ship in the self-contained payload. Size work for M3
is payload trimming, not Velopack overhead (the Setup stub is ~7.5 MB).

### Repeatability

Two clean `0.9.0` publishes to separate folders, then two `vpk pack` runs
(without `--runtime`, minutes apart, same machine):

- Publish trees: **0 file hash differences**. `AnchorUp.exe` SHA-256
  `BD1D9ED87AC00B39892D459750CA3438C9D9C910D56C3DE4DDD614AB8BCAE64E` in both
  (that pair used the temporary `AssemblyName=AnchorUp` build).
- `AnchorUp-EVE-0.9.0-full.nupkg`, portable ZIP, Setup EXE, `RELEASES`, and
  `releases.win.json` were **byte-identical** across the two packs
  (nupkg SHA-256 `D0C670D9D9DBBD608D07F495A4CB6D46613572791B5C55AFEBCBA8C9C9CC0DD1`).
- `assets.win.json` hashes differed only because the three filenames were
  serialized in a different array order. Same members.
- Nupkg entry timestamps are DOS epoch `1980-01-01`.

.NET 10 locked publish plus Velopack's nupkg timestamps made two consecutive
unsigned packs reproducible here. Do not treat that as a guarantee across
agents, SDK patches, or file-touch order. Still emit SHA-256 sums.

### Names, shortcuts, and first launch

Observed install tree:

```text
%LOCALAPPDATA%\AnchorUp-EVE\
    Anchor Up.exe            483,840-byte stub (from packTitle)
    Update.exe               5,223,936 bytes
    current\                 EveWindowArranger.Desktop.exe + runtime + LICENSE.txt
    packages\                AnchorUp-EVE-<ver>-full.nupkg
```

- Start Menu: `%APPDATA%\Microsoft\Windows\Start Menu\Programs\Anchor Up.lnk`
  with `--shortcuts StartMenuRoot`. **No Desktop shortcut.** A second pack
  with `--shortcuts Desktop` wrote `<shortcutLocations>Desktop</shortcutLocations>`
  in the nuspec (not installed). Default if omitted is `Desktop,StartMenuRoot`.
- Shortcut target: `...\AnchorUp-EVE\current\EveWindowArranger.Desktop.exe`
  (working directory `current\`), **not** the stub. Velopack updates that
  `.lnk` on upgrade. AUMID `velopack.AnchorUp-EVE`.
- Add/Remove Programs: HKCU `Uninstall\AnchorUp-EVE`, DisplayName `Anchor Up`,
  `UninstallString` = `Update.exe --uninstall`, quiet =
  `Update.exe --uninstall --silent`, DisplayVersion matches the installed
  package.
- Interactive Setup with no `--splashImage`: dialog title **Anchor Up Setup**,
  heading **Installing Anchor Up**, text **Setting up Anchor Up 0.9.0, please wait…**,
  green progress bar, OK button. Visible about 1–2 seconds. Not a branded
  splash. `--silent` logs `Will not show splash because silent mode is on`
  and does not auto-launch.
- Interactive Setup auto-launches the app (Clients). `--silent` does not.
- About **GNU GPLv3** opened `current\LICENSE.txt` in Notepad. **Third-party
  notices** opened `current\THIRD-PARTY-NOTICES.txt` in Notepad. Links resolve
  via `AppContext.BaseDirectory` (`current\`).
- No UAC. No SmartScreen. No unknown-publisher dialog on this VM.
- Closing with X hides to tray. Tray menu: Arrange all / Arrange new /
  Cancel arrangement / Open Anchor Up App / Exit. Exit from the tray quits.

### Pre-install data migration

Setup **wipes** `%LOCALAPPDATA%\AnchorUp-EVE\`. A marked `settings.json` and
`layout-marker.txt` placed there before Setup were gone afterwards
(`MarkerSurvivedInInstall=false`, `settingsInInstall=false`). They were
**not** moved to `AnchorUp-EVE-Data`. `--silent` on a non-empty install dir
logs `User chose to overwrite existing installation`, renames the old folder
for rollback, then deletes it on success.

A prototype migrator (not shipped) was exercised:

| Case | Result |
| --- | --- |
| Clean: dest empty | Copied source into `AnchorUp-EVE-Data`. Left source in place until Setup. Marker file removed. |
| Occupied dest | Left existing dest `settings.json` untouched. Copied source into `migrated-from-dev-<timestamp>\`. Both markers survived. |
| Interrupted then retry | Wrote `.migration-in-progress` and `settings.json.partial`, then stopped. Retry treated dest as occupied (partial file counts as data) and copied into a sidecar folder. Dest root still had only the partial, not a complete `settings.json`. |

Recommendation: treat dest as empty when it contains only the marker and
`*.partial` files, then finish the original clean copy. Occupied dest with
real settings must keep both copies. Never let Setup run until
`AnchorUp-EVE-Data\settings.json` is verified.

After a correct migrate-then-Setup, the saved `GUI-LAYOUT-MARKER` /
HalvesLeftRight layout loaded on first launch as an **unavailable** monitor
(VM display is 1024×768, saved bounds were 1920×1080). Uninstall retained
that file. Reinstall still showed it. Upgrade 0.9.0 → 0.9.1 left it in
place.

### Sign-in registration and `--startup`

Default preferences have `startWithWindows: false`. Fresh install created
**no** Run key.

The stub forwards arguments: `Anchor Up.exe --startup` → Update.exe
`start -- --startup` → `current\EveWindowArranger.Desktop.exe --startup`.
Launch log: `Args=[--startup]`. Quiet start: process running, no Clients
window (tray only).

Checking **Start Anchor Up with Windows** wrote

```text
HKCU\Software\Microsoft\Windows\CurrentVersion\Run\AnchorUp-EVE
  "C:\Users\Docker\AppData\Local\AnchorUp-EVE\current\EveWindowArranger.Desktop.exe" --startup
```

That is `Environment.ProcessPath` inside `current\`, **not** the stub.
`current\` is replaced on upgrade; the filename is stable today but this is
the wrong registration target. Register `"%LOCALAPPDATA%\AnchorUp-EVE\Anchor Up.exe" --startup`.

Velopack uninstall left that Run key pointing at a now-missing EXE. Setup
does not create or clear it. Product uninstall (or `SetStartup(false)`
before uninstall) must delete `AnchorUp-EVE`.

### Upgrades 0.9.0 → 0.9.1

`--silent` with the app closed: exit 0, `sq.version` became 0.9.1, data
survived, `packages\` held only the 0.9.1 full nupkg.

Interactive Setup, app **closed**: prompt **Anchor Up is already installed** /
"Version 0.9.0 is currently installed. Would you like to update to version
0.9.1?" / Installed at `...\AnchorUp-EVE` / Cancel, Open Install Directory,
Update. Progress dialog, then auto-launch 0.9.1.

Interactive Setup, app **hidden to tray**: same Update prompt. Hidden
process was killed with **no** extra dialog. Auto-launch opened the window
(not tray-only). Ghost tray icons remained in the overflow for killed
PIDs.

Interactive Setup, app **open with unsaved editor** (width 800, Unsaved
changes badge): same Update prompt. Clicking Update **destroyed the window
immediately**. No Anchor Up unsaved-edits dialog. Reopened editor showed
the default 1014 px; the 800 px edit was gone. Saved layouts in
`AnchorUp-EVE-Data` were untouched. About showed 0.9.1. Progress dialog
could linger a second after relaunch.

Downgrade 0.9.1 → 0.9.0: **A newer version of Anchor Up is already installed** /
"Downgrading is not recommended..." / Cancel, Open Install Directory,
**Downgrade**. Clicking Downgrade also killed the running app without a
further prompt.

After upgrade, Start with Windows stayed checked and the Run value was
unchanged (still the `current\` path). Quiet `--startup` after 0.9.1 still
forwarded.

### Uninstall, interrupted Setup, reinstall

`Update.exe --uninstall --silent` exit 0:

- `%LOCALAPPDATA%\AnchorUp-EVE` removed
- Start Menu shortcut removed
- ARP entry removed
- `%LOCALAPPDATA%\AnchorUp-EVE-Data` **kept** (`settings.json`, logs)
- Custom Run key **kept**

Killing Setup ~400 ms into `--silent` left a partial tree (~100 MB:
stub, `Update.exe`, partial `current\`, lock, nupkg). Re-running Setup
`--silent` recovered to a full 167 MB install (`current\EveWindowArranger.Desktop.exe`
present). Silent mode auto-confirmed overwrite.

Reinstall after uninstall loaded the surviving `GUI-LAYOUT-MARKER` layout.

### Notification-only GitHub check matrix

Standalone checker used `HttpClient` against a local mock of
`GET /repos/Jed-Tech/anchor-up/releases`. No `DownloadUpdatesAsync` /
`ApplyUpdatesAndRestart`. Installed version treated as `0.9.0`, prereleases
included (beta). **PayloadDownloads = 0** in every case (no `.nupkg`
requests).

| Scenario | Result |
| --- | --- |
| Offline / connection refused (`127.0.0.1:1`) | `failed-check` / `connection` (`HttpRequestException`) |
| 403 + `X-RateLimit-Remaining: 0` | `failed-check` / `rate-limited` |
| 429 + `Retry-After: 60` | `failed-check` / `rate-limited` |
| Body `{not-json` | `failed-check` / `malformed-json` |
| `draft: true` v0.9.1 | `up-to-date` / `no-eligible-release` (draft skipped) |
| Older v0.8.0 prerelease | `up-to-date` (newest ≤ installed) |
| Newer beta v0.9.1 prerelease | `update-available` 0.9.1 |
| v1.0.0 stable plus v0.9.1 beta | `update-available` 1.0.0 |
| v1.0.0 buried as 11th behind ten newer prereleases, first page of 10 | `update-available` v0.9.11 only; **1.0.0 missing** |

Failed checks are distinct from `up-to-date`. The app process is unrelated
and stayed unused for this matrix.

`GithubSource` (Velopack 1.2.161) is a poor fit for notification-only:

- `GetReleases` uses `per_page=10&page=1` only. Same 10-release trap.
- The `GithubRelease` DTO has no `draft` property, so drafts are not
  filtered in-process (GitHub omits them for anonymous callers; authenticated
  tokens can leak them).
- `GetReleaseFeed` downloads each matching `releases.{channel}.json` /
  `RELEASES` asset. That is metadata, not a nupkg, but it is still a download.
- `UpdateManager.CheckForUpdatesAsync` requires `VelopackApp.Build().Run()`
  or an `IVelopackLocator` (standalone call threw
  `No VelopackLocator has been set`).

Product check: paginated GitHub Releases JSON, skip `draft`, include
prereleases for beta, compare parsed tags, never download assets.

### Surprises and gotchas

1. Setup **destroys** `%LOCALAPPDATA%\AnchorUp-EVE`. Migrate first or users
   lose dev `settings.json`.
2. Stable stub is `Anchor Up.exe` (space) from `--packTitle`, not `AnchorUp.exe`.
3. Start Menu `.lnk` and Run-key registration both targeted `current\`, not
   the stub. Forward `--startup` through the stub; register the stub.
4. Uninstall does not remove a custom Run key.
5. Running Setup while the app is open **force-stops** it. Unsaved editor
   work is lost. Ghost tray icons remain.
6. Interactive Setup always auto-launches a visible window, even if the
   previous instance was tray-hidden or started with `--startup`.
7. `AssemblyName` must stay `EveWindowArranger.Desktop` for `avares://`.
8. `vpk` needs `DOTNET_ROOT`; Setup does not.
9. Always pass `--runtime win-x64` and explicit `--shortcuts`.
10. Deltas are excellent for tiny version bumps; the user still downloads a
    ~59 MB Setup. The 30 MB threshold is not met without shrinking the
    self-contained payload.
11. Two consecutive unsigned packs were byte-identical here except
    `assets.win.json` key order.
12. No branded splash without `--splashImage`.
13. Velopack warns on unsigned files; this VM showed no SmartScreen because
    the EXE was local and had no MOTW.

### Recommendations for the M3 spec and plan

1. Adopt Velopack 1.2.161 for the per-user Setup. Pin `vpk` via `--tool-path`
   (or a repo-local tool manifest) in CI. `DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false`.
2. Change the app data root to `%LOCALAPPDATA%\AnchorUp-EVE-Data` and ship a
   **pre-Setup** migrator: clean copy, occupied-dest sidecar, resume from
   marker without treating `*.partial` as real dest data. Block Setup until
   the dest file is verified.
3. Keep `VelopackApp.Build().SetAutoApplyOnStartup(false).Run();` as the
   first line of `Main`. Do not call download/apply APIs.
4. Pack with `--packId AnchorUp-EVE --packTitle "Anchor Up" --packAuthors Jed-Tech --mainExe EveWindowArranger.Desktop.exe --runtime win-x64 --shortcuts StartMenuRoot --icon <ico>`. Add `--splashImage` if a branded splash is required. Do not rename the assembly.
5. Point **Start with Windows** at the stub
   `"%LOCALAPPDATA%\AnchorUp-EVE\Anchor Up.exe" --startup`. Delete that Run
   value on uninstall (Velopack will not).
6. Release notes / Settings copy: Exit from the tray before running a new
   Setup; closing the window is not enough; unsaved editor work will be
   killed. Setup may offer Update or Downgrade.
7. Implement notification checks with paginated GitHub Releases JSON, not
   `GithubSource`. Distinguish failed check vs up to date. No nupkg
   downloads.
8. Publish Setup SHA-256 and GPL corresponding source. Treat 58.99 MB as
   the current download size; payload slimming is a separate task if the
   30 MB goal remains.
9. Keep generating deltas in the release folder for a future in-app updater;
   they are not the beta download.

### Remaining unknowns

- SmartScreen and antivirus on a **browser-downloaded** Setup with a Mark of
  the Web. Not reproduced here (no `Zone.Identifier`, local path).
- Behavior on Windows 11 24H2 / consumer Defender compared with this Server
  2022 VM.
- Shortcut repair after a user pins `current\EveWindowArranger.Desktop.exe`
  and a future rename of that EXE.
- Delta size for a real feature delta, not a version-only bump.
- Authenticated GitHub API returning drafts to `GithubSource` (no `draft`
  field on the DTO).
- First-run on a machine that *does* lack Visual C++ / WebView prerequisites
  if `--framework` is later added. Self-contained with empty
  `runtimeDependencies` did not prompt.
- Whether a `--splashImage` GIF/PNG meets the "branded progress screen"
  preference better than the stock progress dialog.
