# Windows update publication

This section covers the M3.1 handoff from a reviewed Windows candidate. The M3 release owner retains control of draft, tag and publication approval.

## Candidate review

Run `./avalonia/tools/Release.ps1 -Mode dry-run` locally. Dirty rehearsals use the committed source archive and cannot ship. For release, use the Windows candidate workflow on the approved clean main commit. Record the run ID, commit, tag and hashes from candidate.json. Verify the reviewed Setup, matching source and full package against their SHA-256 files. Verify the feed digest and inspect its one full entry. Run `python -B avalonia/tools/test_update_site.py` for offline publication checks.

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
