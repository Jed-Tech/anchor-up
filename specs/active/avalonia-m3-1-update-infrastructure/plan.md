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

- [ ] **1. Align release contracts.** Update conflicting M3 requirements, release input checks, VM checklist and release guide. Confirm the Pages project URL, website deployment owner and public repository readiness before locking the endpoint. Keep Setup as the recommended download and preserve the internal ZIP.
- [x] **2. Prepare the reviewed feed.** Extend BuildWindowsInstaller.ps1 and Release.ps1 to retain the exact full package and generated feed in the candidate review bundle. Match package ID, win channel, version, tag, commit, size and hashes to candidate evidence. Emit only the current full entry with its version-specific HTTPS GitHub download URL and required Velopack fields. Omit notes and deltas. Round-trip through the pinned reader.
- [x] **3. Replace discovery.** In ReleaseCheck.cs replace pagination and prerelease filtering with the approved feed. Enforce the existing deadline and response size bound through a cancellable transport, disable redirects for discovery and inspect outgoing query parameters for unnecessary identifiers. Reject unexpected entries, versions, package identities and URLs. Keep the About and Settings behavior, startup default, single in-flight check and fixed project link. Update stale API-specific wording and tests.
- [ ] **4. Automate publication.** Promote only reviewed artifacts tied to the approved SHA and tag. Verify public asset access and hashes anonymously before deploying the feed. Use GitHub's Pages artifact and deployment actions with a complete site artifact. Serialize deployments, reject older versions or conflicting same-version hashes and permit identical retries. Ensure website-only runs include the current approved feed. Retain the prior good site artifact for recovery.
- [ ] **5. Rehearse before release.** Run the validation matrix below against isolated 0.9.0 and simulated 0.9.1 builds. Record requests, bytes, hashes, suite counts and failure recovery. Re-run M3 candidate verification against the revised source and document publication, retries and rollback in the release guide.
- [ ] **6. Verify production at release.** Coordinate public visibility and approved release publication with the M3 owner. Verify the first live feed after Pages propagation from a signed-out environment. Confirm installed 0.9.0 reports current and an isolated older client discovers 0.9.0. Record the live URL, hashes and results. Verify historical assets again on the next real release.

## Execution record

- **VM evidence at 5ba02ad.** Server 2022 passed Contracts 213, Headless 99, Windows 141 (2 expected skips), both native suites 1 each and publication checks 4. Two clean builds including extracted source matched. Setup 59,678,984 bytes, full package 52,149,512 bytes, feed 321 bytes. All 17 discovery scenarios passed in the harness. Installed checks sent one GET without query, API or package traffic. No live Pages verification.
- **Installer exceptions.** F/G partial. A silent upgrade from hidden tray state failed renaming the installation directory after force-close. Retrying after exit worked. Require tray Exit before Setup. Repeat cancel, downgrade and unsaved draft scenarios on the revised candidate. K remains untested without browser download provenance.
- **Local follow-up.** Updated progress text and added repeated-click and sizing coverage (Headless 100 passed). Candidate retention requested for 90 days. Recovery uses archived release metadata and an independently recorded feed digest. Exercise this path in Actions before relying on it. The VM hashes above predate these changes.

- **1 (partial).** Aligned the M3 specification, historical plan annotations, installer VM checklist, release inputs and update publication guide. GitHub confirmed the repository is public on 2026-12-31. Pages remains disabled. The default project URL is provisional until verified without redirects. No existing Pages workflow or production website directory was present.
- **2–3 (local).** The pinned reader accepted a generated 321-byte 0.9.0 feed with one GET and no query parameters. The client limits the response to 16 KiB. Contracts passed 213/213 and Headless passed 99/99 with no skips. The new feed tests replace the old pagination tests. The final local app rehearsal on modified 4ec707a produced a 59,678,968-byte Setup and a 321-byte feed. Dirty rehearsals are ineligible for publication.
- **4–5 (partial).** The manual Pages workflow consumes an approved candidate after M3 release publication. Four offline publication tests passed, including simulated 0.9.1, 250 historical tags, repeat publication, missing or corrupt packages, stale versions and website preservation. Production Actions execution, deployment concurrency and rollback, clean candidate rebuild, installed Windows VM checks and live verification remain pending. No Pages deployment or release was made.

## Validation Strategy

- **Contracts and Headless** — use a recording transport with the actual generated feed. Cover newer, skipped, equal and older versions, malformed JSON, missing or duplicate entries, wrong product, unsafe URL, oversized response, HTTP failure, offline and timeout. Assert request counts, opt-in persistence, responsive navigation, disabled in-flight action, notification and exact release link. No automatic browser, package or installer access.
- **Publication rehearsal** — compare feed size with short and long release histories for the same candidate. Simulate missing assets, checksum mismatch, concurrent website deployment, stale and repeated runs and failed deployment. Verify the last good feed remains available or can be restored and previous release files survive.
- **Disposable Windows VM** — run the relevant Windows suites and exercise installed and unpacked builds. Use an isolated test endpoint for the future-version scenario without adding a production override. Verify the public package separately from the client with an anonymous download and digest comparison.

## Risks / Follow-ups

- **First publication (tasks 5–6).** The public package must exist before the first live feed can pass verification. Minimize the gap, retry deployment with the same reviewed artifact and treat a missing feed as a temporary failure. Never advertise a fictitious release.
- **Pages caching and site replacement (tasks 4–6).** Check the canonical URL after propagation. Restore the previous complete deployment if required. Do not delete historical packages.
- **Future automatic downloads (task 1 and [roadmap](../../AVALONIA-ROADMAP.md)).** Revisit delta retention, package authenticity and installation safeguards before enabling downloads. Notification-only verification does not establish safe automatic installation.
