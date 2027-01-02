# avalonia-m3-1-update-infrastructure - Intent and Specifications

## Summary

M3.1 shipped in [0.9.0](https://github.com/Jed-Tech/anchor-up/releases/tag/v0.9.0) with a single, statically hosted Velopack update feed for Anchor Up on Windows. Users can discover newer versions with a small metadata request and decide when to visit the release page. The same distribution infrastructure should support automatic updates in a later milestone.

## Problem

The original M3 checker read pages of GitHub Releases metadata to find the highest eligible version. Each page includes release notes and asset details that the app does not need for discovery. The amount of data can grow with the repository's release history. The earlier release process also kept Velopack update packages internal, leaving no public feed for future in-app updates.

## Scope

- Use Velopack's native discovery against one lightweight static feed without scanning GitHub release history or downloading package contents during a check.
- Give all Windows users the same update path through beta and stable versions. A release included in the feed remains eligible even when GitHub marks it as a prerelease.
- Include publication of the feed and corresponding update packages in the release workflow. Advertised versions should have accessible packages and a working release page.
- Preserve manual checks in About, optional startup checks in Settings (off by default), update notifications and the user-initiated View release action.
- Keep the app responsive and distinguish a failed check from a successful check that finds no newer version.

## Out of Scope

- In-app package downloads, installation, automatic updates and update-related restarts.
- Separate beta and stable feeds or user-facing channel selection.

## Constraints

- M3.1 supersedes M3's paginated Releases API and internal-only full package and feed requirements for 0.9.0. Setup remains the user-facing installer. Preserve the M3 source, licensing, checksum and publication approval requirements.
- Keep checks asynchronous, bounded to 15 seconds and free of periodic polling. Preserve schema-2 settings, including the existing startup opt-in. Only a user action may open the project's release page.
- The repository, release downloads and feed are public. Installed clients must be able to read the feed and access releases without GitHub credentials.

## Success Criteria

- A successful check makes one HTTPS feed request, regardless of release history. It reads one full-package entry without release notes and makes zero Releases API, package or installer requests. The [published feed](https://jed-tech.github.io/anchor-up/updates/releases.win.json) was 321 bytes.
- A newer valid version triggers the existing notification and View release action even across skipped versions or a GitHub prerelease. Equal or older versions offer no update or downgrade.
- Disabled startup checks make no request. An enabled startup check and a manual check use the same discovery rules. The UI stays responsive and overlapping checks do not duplicate requests.
- An unavailable, malformed, empty or inconsistent feed reports a failed check within the timeout. It cannot trigger navigation, download, installation or restart.
- The public feed identifies the approved build. Its version, package size and digest match the anonymous GitHub Release download. Offline tests rejected stale versions, conflicting retries and corrupt packages.
- A website redeployment preserved the exact feed bytes. Historical asset retention needs a second release to verify.

## Decisions

- Ship M3.1 with 0.9.0 so every public installation uses the Velopack feed from its first update check.
- Use Velopack's `SimpleWebSource` with a single `win` channel. Host `releases.win.json` on GitHub Pages under `/updates/` and keep update packages on GitHub Releases.
- Reference packages by absolute, version-specific GitHub Release asset URLs. GitHub's prerelease label does not control feed eligibility.
- Automate publication with GitHub Actions. Publish the feed only after the referenced packages are publicly accessible and their checksums have been verified. Website deployments must preserve the feed.
- List only the latest full package in the feed. Retain all published releases, artifacts and detailed release notes on GitHub Releases. Revisit feed retention when introducing automatic downloads.

## Open Questions

No unresolved product decisions for 0.9.0. Hosted recovery and cross-release retention are follow-ups in the [plan](plan.md#risks--follow-ups).
