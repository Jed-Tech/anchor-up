# avalonia-release-workflow-optimization - Intent and Specifications

## Summary

**Deferred until 0.9.0 is published and both M3 and M3.1 are closed.** This standalone change has no milestone number and adds no gates to the first release.

Make routine Windows releases faster for maintainers by shortening SDK provisioning, matching verification to the changes and reusing reviewed artifacts. Aim for a cached candidate build of 1–2 minutes and a routine release of approximately 7–12 minutes. These are estimates to validate against measured runs.

## Problem

The three Windows candidate runs below spent most of their time provisioning the pinned .NET SDK. The workflow downloaded and extracted it on each fresh runner. The combined provisioning step accounted for 633 of 698 seconds (91%) on January 1. The existing timings do not isolate download, checksum verification and extraction.

| GitHub Actions run | Checkout | SDK provisioning | Build and package | Upload | Total job |
| --- | ---: | ---: | ---: | ---: | ---: |
| [2026-12-21](https://github.com/Jed-Tech/anchor-up/actions/runs/50734482288) | 6 s | 8m 53s | 58 s | 3 s | 10m 05s |
| [2026-12-31](https://github.com/Jed-Tech/anchor-up/actions/runs/53015879386) | 7 s | 7m 10s | 45 s | 5 s | 8m 11s |
| [2027-01-01](https://github.com/Jed-Tech/anchor-up/actions/runs/53230262938) | 6 s | 10m 33s | 49 s | 5 s | 11m 38s |

Totals include runner setup and cleanup. Repeated disposable VM runs also delayed M3 when changes affected only text, documentation or a narrow part of the application. The GitHub job durations exclude those VM waits and hands-on review.

## Scope

### Faster Windows candidates

- Cache the pinned SDK in GitHub Actions using the SDK version, operating system, architecture and expected SHA-512 as the cache identity. Preserve checksum verification for restored and downloaded SDK archives.
- Evaluate `curl.exe` in place of Windows PowerShell's `Invoke-WebRequest` on cache misses. Measure cache hits and misses separately, including transfer, verification, extraction, dependency restore, build, packaging and upload.
- Consider NuGet caching only if restore timings justify the added maintenance. Preserve locked dependency resolution.

### Verification proportional to the change

Use the following defaults in the maintainer release guide and repository guidance for future agents. Choose checks for the actual affected behavior. Reserve disposable VMs for risks that need a clean Windows environment.

| Change | Default evidence |
| --- | --- |
| Documentation only | Diff and link review |
| Copyright or text | Local build and focused checks of affected screens or package metadata |
| UI | Headless tests and local visual review |
| Application logic | Relevant automated suites |
| Dependency upgrade | Targeted compatibility, packaging and licensing checks |
| Installer or updater behavior | Targeted VM scenarios covering the affected paths |
| Major distribution change | Full VM installation, upgrade, recovery and uninstall lifecycle |

Freeze the candidate before final verification. Reuse successful evidence when the relevant inputs and behavior are unchanged, including across documentation-only changes. Record which revision and artifacts the evidence covers. Repeat affected checks when inputs change. Run independent checks concurrently while keeping shared desktop tests serialized.

### Routine release experience

Keep the reviewed binaries through draft creation and publication. Automate checksum comparisons, draft preparation and feed verification. Retain explicit human approval for publication. Keep SPAR records proportionate to the change by linking existing evidence and documenting exceptions, remaining risks and decisions once.

| Activity | Estimated duration |
| --- | ---: |
| Local automated checks | 1–2 min |
| Cached GitHub Actions candidate | 1–2 min |
| Hands-on smoke test | 2–5 min |
| Automated draft creation | 1 min |
| Approval and publication | 1 min |
| Update feed verification | 1 min |

Measure elapsed time as well as individual steps so overlapping work and waiting time are visible. Track exceptional VM work separately. The approval estimate assumes a reviewer is available and sets no deadline for review.

## Out of Scope

- Changing the 0.9.0 candidate, reopening M3 or M3.1, or delaying their closeout.
- Changing application features, update channels, installer behavior or supported platforms.
- Removing artifact integrity checks, licensing obligations, publication approvals or permissions for desktop and live EVE testing.

## Constraints

## Success Criteria

## Decisions

## Open Questions

- How much time do cache restoration, download and extraction each consume on a hosted Windows runner? Is dependency restore still significant after SDK caching?
- Which changes invalidate earlier evidence or warrant expanding a targeted VM check to the full lifecycle?
- How should runner queue time, reviewer availability and feed propagation be reported alongside the routine release target?
