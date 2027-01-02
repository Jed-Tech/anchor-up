# Implementation Plan - avalonia-m3-1-update-infrastructure

## Summary

Version 0.9.0 shipped notification-only discovery through one 321-byte Pages request. The approved full package is stored with Setup on GitHub Releases.

## Approach

Use the pinned Velopack SimpleWebSource at `https://jed-tech.github.io/anchor-up/updates/` for channel `win`. Read the feed through GetReleaseFeed and compare its single full version with the existing app version. This keeps installed and unpacked builds on the same path without requiring an installed UpdateManager or invoking download or apply operations. Keep the existing ReleaseCheck result and locally constructed release link.

Derive the feed from the packager output for the reviewed commit. Use one Pages deployment for the website and updates directory. Keep the read-only candidate workflow separate from approved production publication. Prove the complete flow with isolated fixtures before the first release, then verify the live endpoints.

## Execution Constraints

- Follow the [M3 release gates](../avalonia-m3-windows-release/plan.md). Coordinate changes with the M3 lead before candidate freeze. Preserve prior test records as historical evidence.
- Use pinned wrappers and process-only tool settings. Serialize desktop suites with permission. Use disposable Windows VMs for installation tests. Leave live EVE and the user's installation untouched.
- Keep credentials out of the app. Restrict release writes and Pages deployment permissions to their respective trusted jobs. Rehearsals must never publish, change visibility or create public test tags.

## Tasks

- [x] **1. Align release contracts.** Update conflicting M3 requirements, release input checks, VM checklist and release guide. Confirm the Pages project URL, website deployment owner and public repository readiness before locking the endpoint. Keep Setup as the recommended download and preserve the internal ZIP.
- [x] **2. Prepare the reviewed feed.** Extend BuildWindowsInstaller.ps1 and Release.ps1 to retain the exact full package and generated feed in the candidate review bundle. Match package ID, win channel, version, tag, commit, size and hashes to candidate evidence. Emit only the current full entry with its version-specific HTTPS GitHub download URL and required Velopack fields. Omit notes and deltas. Round-trip through the pinned reader.
- [x] **3. Replace discovery.** In ReleaseCheck.cs replace pagination and prerelease filtering with the approved feed. Enforce the existing deadline and response size bound through a cancellable transport, disable redirects for discovery and inspect outgoing query parameters for unnecessary identifiers. Reject unexpected entries, versions, package identities and URLs. Keep the About and Settings behavior, startup default, single in-flight check and fixed project link. Update stale API-specific wording and tests.
- [x] **4. Automate publication.** Promote only reviewed artifacts tied to the approved SHA and tag. Verify public asset access and hashes anonymously before deploying the feed. Use GitHub's Pages artifact and deployment actions with a complete site artifact. Serialize deployments, reject older versions or conflicting same-version hashes and permit identical retries. Ensure website-only runs include the current approved feed. Retain the prior good site artifact for recovery.
- [x] **5a. Rehearse discovery and packaging.** Exercise 0.9.0 and simulated 0.9.1, verify the revised clean candidate and extracted source, and document publication, retry and recovery.
- [x] **5b. Verify the final Windows candidate.** Record the original and replacement VM results through f8daa22.
- **5c. Partial, carried forward.** Hosted bootstrap and website refresh succeeded. No concurrent deployment or rollback was induced against production. See Risks / Follow-ups.
- [x] **6. Verify production at release.** Verify public downloads and the live feed, then confirm current and older version behavior through the installed checker. Historical asset retention can first be checked on the next release.

## Execution record

- **Website refresh.** [Run 53243698810](https://github.com/Jed-Tech/anchor-up/actions/runs/53243698810) deployed the site without the candidate download step. A subsequent anonymous feed check returned HTTP 200 and the same 321 bytes and SHA-256 as bootstrap.

- **Live 0.9.0 bootstrap.** [Run 53240473686](https://github.com/Jed-Tech/anchor-up/actions/runs/53240473686) deployed the [Windows feed](https://jed-tech.github.io/anchor-up/updates/releases.win.json) using candidate run 53230262938. Anonymous HTTP 200, 321 bytes, SHA-256 `419A7E3CC6D190A1E1DA6E2AC752794E774554B3A3EEAE5112D8A08858C99C6C`. An isolated harness called the installed f8daa22 assembly against the live feed. Version 0.9.0 reported current and a simulated 0.8.9 returned the correct public v0.9.0 release link. This first deployment did not exercise concurrent deployment or rollback.

- **2027 replacement at f8daa22.** [Run 53230262938](https://github.com/Jed-Tech/anchor-up/actions/runs/53230262938) matched all 11 review files, including the 321-byte feed with SHA-256 `419A7E3CC6D190A1E1DA6E2AC752794E774554B3A3EEAE5112D8A08858C99C6C`. The installed package on Jeff's PC matches the approved candidate bytes. The [final VM](https://cursor.com/agents/bc-be7b8a02-1959-5812-8592-1044a32cf9a3) confirmed the feed URL and size, the 584 × 166 About view with 2026–2027 attribution, checking, failure, current and available states, and both License and Website links. The rebuild hold was cleared before drafting. Hosted bootstrap and live checks passed as recorded above. Earlier evidence below refers to prior builds.

- **2027-01-01 final VM at 888b6e2.** Server 2022 matched the 59,678,969-byte Setup, 321-byte feed and pinned SkiaSharp binary. Idle, checking (Checking for updates…), up-to-date, available and failure states fit at 584 × 166. Each check made one feed request. F/G, cancel and confirmed downgrade passed. The one-second retry after forced closure succeeded. Continue requiring tray Exit. See the [M3 VM record](../avalonia-m3-windows-release/plan.md#2027-01-01-final-windows-server-2022-vm-at-888b6e2). Hosted publication was outside this run.

- **VM evidence at 5ba02ad.** Server 2022 passed Contracts 213, Headless 99, Windows 141 (2 expected skips), both native suites 1 each and publication checks 4. Two clean builds including extracted source matched. Setup 59,678,984 bytes, full package 52,149,512 bytes, feed 321 bytes. All 17 discovery scenarios passed in the harness. Installed checks sent one GET without query, API or package traffic. No live Pages verification.
- **Earlier installer exceptions at 5ba02ad.** F/G were partial after a hidden silent upgrade failed to rename the installation directory. The final run above supersedes this result. K remains untested without browser download provenance.
- **Local follow-up.** Updated progress text and added repeated-click and sizing coverage (Headless 100 passed). Candidate retention requested for 90 days. Recovery uses archived release metadata and an independently recorded feed digest. Exercise this path in Actions before relying on it. The VM hashes above predate these changes.

- **2026-12-31, 888b6e2.** The repository is public. GitHub confirmed HTTPS Pages at https://jed-tech.github.io/anchor-up/ using Actions. The Windows update Pages workflow owns deployment. No production website directory is required for bootstrap. The feed returns HTTP 404 before first publication. No tag, public release or deployment yet.
- **Candidate evidence.** [Run 53015879386](https://github.com/Jed-Tech/anchor-up/actions/runs/53015879386) passed. All 11 review files matched the clean local build. The source rebuild matched Setup, package, ZIP and feed. The 321-byte feed SHA-256 is `FBC3BD4F00D5390E10B77B1050BCAF1C2520829B8D9B380787C822B653F8ED40`. See the [M3 validation record](../avalonia-m3-windows-release/plan.md#validation-strategy).
## Validation Strategy

- Headless and contract tests exercised one-request discovery, invalid responses, startup opt-in and existing UI behavior. A VM harness exercised 17 cases including the 15-second timeout. The final installed checker also reached the public endpoint with current and simulated older version inputs.
- Five offline publication tests covered stale and conflicting runs, repeat publication, missing or corrupt assets, archived bootstrap and website preservation. The live workflow verified anonymous package access before deployment. See the [M3 release verification](../avalonia-m3-windows-release/plan.md#public-release-verification) for the eight downloads.

## Risks / Follow-ups

- Keep the shared Pages concurrency group. Verify overlapping dispatches, failed deployment recovery and expired-artifact recovery in an isolated rehearsal when the deployment workflow changes. The first live run did not establish these behaviors.
- At the next release verify the 0.9.0 assets remain accessible while the feed advertises only the new package.

- **First publication (tasks 5–6).** The public package must exist before the first live feed can pass verification. Minimize the gap, retry deployment with the same reviewed artifact and treat a missing feed as a temporary failure. Never advertise a fictitious release.
- **Pages caching and site replacement (tasks 4–6).** Check the canonical URL after propagation. Restore the previous complete deployment if required. Do not delete historical packages.
- **Future automatic downloads (task 1 and [roadmap](../../AVALONIA-ROADMAP.md)).** Revisit delta retention, package authenticity and installation safeguards before enabling downloads. Notification-only verification does not establish safe automatic installation.
