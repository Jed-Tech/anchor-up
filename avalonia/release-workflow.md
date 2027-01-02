# Windows release and update publication

The release owner approves the draft, tag and publication separately. A passing candidate build grants none of those approvals.

## Build and select a revision

Use Windows x64, Git, PowerShell, `just`, the [pinned SDK](README.md#manual-build-and-sdk-setup), Python 3.11+ and an authenticated GitHub CLI. Use a clean checkout and set `$env:DOTNET_ADD_GLOBAL_TOOLS_TO_PATH='false'` for this shell. No user or machine PATH changes are needed. Candidate dispatch needs Actions write access. The draft job needs Actions read and Contents write. Configure the `windows-draft` environment with required reviewers and main-only deployments before dispatch. An environment name alone does not enforce approval.

1. Check `just version`. Keep 0.9.0 for the first beta. For subsequent releases use exactly one of `just patch`, `just minor` or `just major` and inspect `git diff -- avalonia/Version.props`. The version must be numeric and the tag must be its exact value prefixed with v. Versions below 1.0.0 are GitHub prereleases.
2. Run `just build` and then `just run`. Use `just build debug` and `just run debug` for development. Confirm About and exit from the tray. Runs use fresh temporary settings. Use an installed candidate to test persistence.
3. Review `git diff --check` and the intended diff. Commit the reviewed changes and push through the project's normal main integration process. Verify `git status --porcelain` is empty and local HEAD matches pushed main. Do not create a tag.
4. Run `just release dry-run` locally. Then use `just release` to dispatch **Windows candidate**. Download `anchor-up-review-<full commit>` into an empty directory. Save the original bundle outside the checkout. The candidate is bound to this commit even if documentation advances main.

## Candidate review

Dirty rehearsals use the committed source archive and cannot ship. Compare Setup size and installed footprint against the accepted approximately 59 MB download and 167 MB installation. Review unexpected growth. Compare SHA-256 for Setup, matching source and full package against their sidecars. Verify the feed digest and inspect its single full entry. Compare the payload manifest with the locked dependency inventory and [license review](dependency-licenses.md). Check the unmodified MPL-2.0 license, corresponding source, notices and SkiaSharp pin. Resolve incompatibilities before release.

Run Contracts and Headless with `./avalonia/tools/Test.ps1 -Suite <name>`. Run Windows, NativeFixtures and NativeAdaptiveFixtures serially on a disposable Windows desktop. Exercise installation, upgrade, recovery, uninstall, persistence, all arrangement commands and the update states. Record Windows builds, known coverage gaps and the release owner's hands-on review. Live EVE requires separate permission.

## Prepare and rehearse the draft

Review [candidate-pin.json](releases/candidate-pin.json) against the successful run on main and [the release notes](releases/v0.9.0.md). For each new candidate record its workflow run ID, exact commit, tag and SHA-256 of the original `candidate.json`. Preserve the original JSON including the rehearsal flag. Review these inputs on main before dispatch.

From the repo root, use a fresh output directory each time. The local command has no GitHub writes.

```powershell
python -B avalonia/tools/test_windows_draft.py
python -B avalonia/tools/test_update_site.py
python -B avalonia/tools/windows_draft.py C:\review\candidate C:\review\staged
```

The reviewed source ZIP contains a rehearsal disclaimer. Staging replaces only the generated introduction in SOURCE-ARCHIVE.md, writes a deterministic ZIP and verifies every other entry byte for byte. The original `ProjectSourceSha256` in candidate.json refers to the rehearsal ZIP. The public ZIP has its own checksum. On a new candidate the command prints the proposed digest and refuses an unreviewed value. Inspect the staged archive, rebuild from a clean extraction using SOURCE-ARCHIVE.md and compare the payload, full package, installer and feed. Record the approved public ZIP digest in `source_sha256` and repeat staging. The installer, full package and metadata must remain byte-identical.

**2027 candidate.** Candidate `f8daa22` rebuilt identically from its release source. [Actions run 53230262938](https://github.com/Jed-Tech/anchor-up/actions/runs/53230262938) matched all 11 review files. Velopack uses the current year for Setup copyright. Repeat verification after any calendar-year change. The final Windows VM verified this candidate. The release owner still approves draft creation separately.

## Draft only

The draft job stops while `rebuild_verified` is false in the candidate pin. Set it to true in a reviewed change only after resolving the discrepancy and recording successful verification. Reset it for each new candidate.

After approval, run **Windows release draft** on main. Enter `draft v0.9.0 f8daa22c9ba68dd70b2da0c4b436a2b0c0ae347a` for the pinned candidate. Check the environment review before allowing the job. It downloads the original run, checks provenance, refuses existing tags and releases, creates a prerelease draft at the pinned commit and downloads all eight assets again to verify them. It cannot publish through this script.

Review the draft title, commit, prerelease flag, notes, installer and source links, update package, three checksum files and two recovery JSON files. A partial upload leaves an unpublished draft. Inspect the draft ID in the log, compare assets with the staged directory and obtain approval before removing a failed draft. Never overwrite an existing release or rerun against an unresolved draft. Obtain separate approval for creating the tag and publishing from the reviewed draft. Verify the resulting tag resolves to the pinned SHA.

## Release and Pages

**Before every upgrade, including silent Setup**, save edits, finish arrangements and choose Exit from the tray. Confirm the application process has exited. Closing the window only hides it. If Setup reports access denied while renaming the installation folder, confirm the process is gone and retry the same verified installer. Preserve user data.

The candidate workflow requests 90 days of artifact retention. Before publication, archive the approved candidate record and its feed digest independently of Actions. Attach the exact reviewed `candidate.json` and `releases.win.json` to the GitHub release alongside the downloads below. These are recovery metadata. The candidate's rehearsal flag describes the build stage, not publication approval.

1. Confirm the repository is public and Pages uses GitHub Actions. Restrict the github-pages environment to main and require review. Confirm the default project URL works without a custom-domain redirect. Preserve the last good site artifact before deployment.
2. Use the M3 draft review process. Attach the reviewed Setup, corresponding source, full nupkg and all three SHA-256 files. Identify Setup as the user download. Preserve MPL-2.0 source instructions, unsigned warnings and tray Exit guidance. Do not upload the internal ZIP. Verify draft hashes and obtain publication and tag approval separately.
3. After publication run **Windows update Pages** on main with the approved candidate run ID and published tag. Select bootstrap only for the first v0.9.0 when the feed returns 404. Use refresh thereafter. The workflow verifies the public full package without credentials and stages the reviewed feed. The GitHub prerelease label does not affect discovery.
4. Check `https://jed-tech.github.io/anchor-up/updates/releases.win.json` anonymously after cache propagation. Compare its bytes with the review bundle. Record installed and older-client checks per the VM checklist. Keep past releases intact.

## Recovery and website changes

If the Actions artifact has expired, leave the run ID blank and enter the independently recorded `FeedSha256` in `recovery_feed_sha256`. Use the same tag and bootstrap or refresh rules as above. The workflow downloads the two metadata files from the published release, checks the feed digest, then verifies the tag commit, clean review record and public package as usual. Do not take the trusted digest from the files being recovered. This path needs no website directory.

If validation fails, leave the last deployment intact. Check tag, run, commit and public package hashes. Retry the same reviewed run for transient errors. Never replace published bytes under an existing version. Restore the last verified complete site artifact through the protected Pages environment if deployment failed after cutover. Verify the public response again.

For website-only changes select website and supply the latest published tag. This mode requires the production website directory and carries forward the verified live feed without needing expired candidate artifacts. Never deploy website prototypes. Revisit retention and authenticity before enabling automatic downloads.
