"""Stage a reviewed Windows release locally. Only the protected workflow can create a draft."""
import argparse
import hashlib
import json
import os
from pathlib import Path
import re
import shutil
import subprocess
from zipfile import ZipFile, ZipInfo

from prepare_update_site import FEED, verify, version

REPO = "Jed-Tech/anchor-up"
API = f"repos/{REPO}"
SETUP = "AnchorUp-EVE-win-Setup.exe"
NOTES = "SOURCE-ARCHIVE.md"


def require(condition, message):
    if not condition:
        raise ValueError(message)


def digest(data):
    return hashlib.sha256(data).hexdigest().upper()


def release_source(original, target, commit):
    # Fixed metadata and stored entries give identical bytes on Windows and Linux.
    with ZipFile(original) as src, ZipFile(target, "w") as out:
        names = src.namelist()
        require(len(names) == len(set(names)) and NOTES in names, "Unexpected source inventory")
        for name in sorted(names):
            data = src.read(name)
            if name == NOTES:
                marker = b"- Version (committed avalonia/Version.props):"
                require(data.count(marker) == 1 and commit.encode() in data, "Missing rebuild information")
                data = b"# Anchor Up release source\n\n" + data[data.index(marker):]
            info = ZipInfo(name)
            info.create_system = 3
            info.external_attr = 0o100644 << 16
            out.writestr(info, data)
    with ZipFile(original) as src, ZipFile(target) as out:
        require(sorted(src.namelist()) == out.namelist(), "Source inventory changed")
        for name in src.namelist():
            if name != NOTES:
                require(src.read(name) == out.read(name), f"Source changed: {name}")


def stage(review, output, pin):
    tag, commit = pin["tag"], pin["commit"]
    beta = version(tag)[0] == 0
    require(re.fullmatch("[0-9a-f]{40}", commit), "Expected full commit SHA")
    record = (review / "candidate.json").read_bytes()
    require(digest(record) == pin["candidate_sha256"], "Unapproved candidate record")
    candidate = json.loads(record)
    require(candidate["Prerelease"] is beta and candidate["Dirty"] is False, "Unexpected release flags")
    package = f"AnchorUp-EVE-{tag[1:]}-full.nupkg"
    verify(review, commit, tag, [tag], None, lambda url, timeout: (review / package).open("rb"))
    original = f"AnchorUp-{tag[1:]}-source-{commit[:7]}-rehearsal.zip"
    source = original.replace("-rehearsal.zip", ".zip")
    for name, field in ((SETUP, "SetupSha256"), (package, "FullPackageSha256"),
                        (original, "ProjectSourceSha256")):
        path = review / name
        expected = candidate[field]
        require(digest(path.read_bytes()) == expected, f"Invalid bytes: {name}")
        require((review / (name + ".sha256")).read_text().strip() == f"{expected}  {name}",
                f"Invalid checksum file: {name}")
    require((review / SETUP).stat().st_size == candidate["SetupBytes"], "Setup size mismatch")
    require((review / FEED).stat().st_size == candidate["FeedBytes"], "Feed size mismatch")
    output.mkdir(parents=True, exist_ok=False)
    for name in (SETUP, package, SETUP + ".sha256", package + ".sha256", "candidate.json", FEED):
        shutil.copyfile(review / name, output / name)
    release_source(review / original, output / source, commit)
    checksum = digest((output / source).read_bytes())
    (output / (source + ".sha256")).write_bytes(f"{checksum}  {source}\n".encode())
    print(f"Release source SHA-256: {checksum}")
    require(checksum == pin["source_sha256"], "Release source must be reviewed before drafting")
    return {p.name: digest(p.read_bytes()) for p in sorted(output.iterdir())}


def gh(*args, body=None):
    return subprocess.run(["gh", *args], input=body, stdout=subprocess.PIPE, check=True).stdout


def api(path, *args, body=None):
    return json.loads(gh("api", path, *args, body=body))


def check_run(pin):
    run = api(f"{API}/actions/runs/{pin['run_id']}")
    require(run["head_sha"] == pin["commit"] and run["head_branch"] == "main"
            and run["head_repository"]["full_name"] == REPO and run["conclusion"] == "success"
            and run["path"] == ".github/workflows/windows-candidate.yml"
            and run["event"] == "workflow_dispatch", "Unexpected candidate run")


def create_draft(pin, output, assets, notes):
    tag, commit = pin["tag"], pin["commit"]
    require(not api(f"{API}/git/matching-refs/tags/{tag}"), "Tag already exists or conflicts")
    pages = api(f"{API}/releases?per_page=100", "--paginate", "--slurp")
    require(all(r["tag_name"] != tag for page in pages for r in page), "Release or draft already exists")
    request = dict(tag_name=tag, target_commitish=commit, name=f"Anchor Up {tag}",
                   draft=True, prerelease=version(tag)[0] == 0, body=notes)
    draft = api(f"{API}/releases", "--method", "POST", "--input", "-", body=json.dumps(request).encode())
    release = f"{API}/releases/{int(draft['id'])}"
    print(f"Review draft {draft['id']}. If interrupted, inspect this draft before retrying.")
    for name in assets:
        current = api(release)
        require(all(current[k] == v for k, v in request.items()), "Draft identity or notes changed")
        api(f"https://uploads.github.com/{release}/assets?name={name}", "--method", "POST",
            "-H", "Content-Type: application/octet-stream", "--input", str(output / name))
    current = api(release)
    require(all(current[k] == v for k, v in request.items()), "Unexpected draft state")
    require(sorted(a["name"] for a in current["assets"]) == sorted(assets), "Draft inventory mismatch")
    for asset in current["assets"]:
        data = gh("api", f"{API}/releases/assets/{int(asset['id'])}", "-H", "Accept: application/octet-stream")
        require(digest(data) == assets[asset["name"]], f"Download mismatch: {asset['name']}")
    require(not api(f"{API}/git/matching-refs/tags/{tag}"), "Unexpected tag after drafting")
    print("Draft and all downloads verified. Publication requires separate approval.")


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("review", type=Path)
    parser.add_argument("output", type=Path)
    parser.add_argument("--draft", action="store_true")
    args = parser.parse_args()
    root = Path(__file__).resolve().parents[1] / "releases"
    pin = json.loads((root / "candidate-pin.json").read_text())
    tag = pin["tag"]
    notes = (root / f"{tag}.md").read_text(encoding="utf-8").strip()
    if args.draft:
        require(pin.get("rebuild_verified") is True, "Release source rebuild verification is on hold")
        require(os.getenv("GITHUB_REPOSITORY") == REPO and os.getenv("GITHUB_REF") == "refs/heads/main"
                and os.getenv("GITHUB_EVENT_NAME") == "workflow_dispatch"
                and os.getenv("CONFIRM_DRAFT") == f"draft {tag} {pin['commit']}", "Draft approval missing")
        check_run(pin)
        gh("run", "download", str(pin["run_id"]), "--repo", REPO, "--name",
           "anchor-up-review-" + pin["commit"], "--dir", str(args.review))
    assets = stage(args.review, args.output, pin)
    require(all(s in notes for s in (SETUP, next(n for n in assets if n.endswith(".zip")), "MPL-2.0")),
            "Release notes do not match staged artifacts")
    if args.draft:
        create_draft(pin, args.output, assets, notes)
