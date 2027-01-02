# Implementation Plan - avalonia-m3-1-update-infrastructure

## Summary

Ship notification-only Velopack discovery in 0.9.0. Replace the GitHub release history scan with one small Pages request. Publish the reviewed full package alongside Setup and make the feed available after verifying the public assets.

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
- [ ] **5c. Verify hosted deployment.** Verify deployment serialization and recovery during a controlled Pages rehearsal or the approved rollout. Local staging tests cannot prove hosted deployment behavior.
- [ ] **6. Verify production at release.** Coordinate public visibility and approved release publication with the M3 owner. Verify the first live feed after Pages propagation from a signed-out environment. Confirm installed 0.9.0 reports current and an isolated older client discovers 0.9.0. Record the live URL, hashes and results. Verify historical assets again on the next real release.

## Execution record

- **2027 replacement at f8daa22.** [Run 53230262938](https://github.com/Jed-Tech/anchor-up/actions/runs/53230262938) matched all 11 review files, including the 321-byte feed with SHA-256 `419A7E3CC6D190A1E1DA6E2AC752794E774554B3A3EEAE5112D8A08858C99C6C`. The installed package on Jeff's PC matches the approved candidate bytes. The [final VM](https://cursor.com/agents/bc-be7b8a02-1959-5812-8592-1044a32cf9a3) confirmed the feed URL and size, the 584 ? 166 About view with 2026?2027 attribution, checking, failure, current and available states, and both License and Website links. The rebuild hold is cleared. Hosted deployment and live feed checks remain open. Earlier evidence below refers to prior builds.

- **2027-01-01 final VM at 888b6e2.** Server 2022 matched the 59,678,969-byte Setup, 321-byte feed and pinned SkiaSharp binary. Idle, checking (Checking for updates…), up-to-date, available and failure states fit at 584 × 166. Each check made one feed request. F/G, cancel and confirmed downgrade passed. The one-second retry after forced closure succeeded. Continue requiring tray Exit. See the [M3 VM record](../avalonia-m3-windows-release/plan.md#2027-01-01-final-windows-server-2022-vm-at-888b6e2). Hosted publication was outside this run.

- **VM evidence at 5ba02ad.** Server 2022 passed Contracts 213, Headless 99, Windows 141 (2 expected skips), both native suites 1 each and publication checks 4. Two clean builds including extracted source matched. Setup 59,678,984 bytes, full package 52,149,512 bytes, feed 321 bytes. All 17 discovery scenarios passed in the harness. Installed checks sent one GET without query, API or package traffic. No live Pages verification.
- **Earlier installer exceptions at 5ba02ad.** F/G were partial after a hidden silent upgrade failed to rename the installation directory. The final run above supersedes this result. K remains untested without browser download provenance.
- **Local follow-up.** Updated progress text and added repeated-click and sizing coverage (Headless 100 passed). Candidate retention requested for 90 days. Recovery uses archived release metadata and an independently recorded feed digest. Exercise this path in Actions before relying on it. The VM hashes above predate these changes.

- **2026-12-31, 888b6e2.** The repository is public. GitHub confirmed HTTPS Pages at https://jed-tech.github.io/anchor-up/ using Actions. The Windows update Pages workflow owns deployment. No production website directory is required for bootstrap. The feed returns HTTP 404 before first publication. No tag, public release or deployment yet.
- **Candidate evidence.** [Run 53015879386](https://github.com/Jed-Tech/anchor-up/actions/runs/53015879386) passed. All 11 review files matched the clean local build. The source rebuild matched Setup, package, ZIP and feed. The 321-byte feed SHA-256 is `FBC3BD4F00D5390E10B77B1050BCAF1C2520829B8D9B380787C822B653F8ED40`. See the [M3 validation record](../avalonia-m3-windows-release/plan.md#validation-strategy).
- **Automation versus deployment.** Task 4 covers the implemented Pages workflow and five passing offline tests, including archived bootstrap without a website. Its input is a published release. M3 still owns draft creation and approvals. Hosted behavior and anonymous downloads remain unverified under 5b and 6.

## Validation Strategy

- **Contracts and Headless** — use a recording transport with the actual generated feed. Cover newer, skipped, equal and older versions, malformed JSON, missing or duplicate entries, wrong product, unsafe URL, oversized response, HTTP failure, offline and timeout. Assert request counts, opt-in persistence, responsive navigation, disabled in-flight action, notification and exact release link. No automatic browser, package or installer access.
- **Publication rehearsal** — compare feed size with short and long release histories for the same candidate. Simulate missing assets, checksum mismatch, concurrent website deployment, stale and repeated runs and failed deployment. Verify the last good feed remains available or can be restored and previous release files survive.
- **Disposable Windows VM** — run the relevant Windows suites and exercise installed and unpacked builds. Use an isolated test endpoint for the future-version scenario without adding a production override. Verify the public package separately from the client with an anonymous download and digest comparison.

## Risks / Follow-ups

- **First publication (tasks 5–6).** The public package must exist before the first live feed can pass verification. Minimize the gap, retry deployment with the same reviewed artifact and treat a missing feed as a temporary failure. Never advertise a fictitious release.
- **Pages caching and site replacement (tasks 4–6).** Check the canonical URL after propagation. Restore the previous complete deployment if required. Do not delete historical packages.
- **Future automatic downloads (task 1 and [roadmap](../../AVALONIA-ROADMAP.md)).** Revisit delta retention, package authenticity and installation safeguards before enabling downloads. Notification-only verification does not establish safe automatic installation.
