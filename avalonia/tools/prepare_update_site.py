"""Validate a reviewed candidate against a public release before staging Pages."""
import hashlib
import json
import re
import shutil
import sys
from pathlib import Path
from urllib.error import HTTPError
from urllib.request import urlopen

PROJECT = "https://github.com/Jed-Tech/anchor-up"
FEED = "releases.win.json"


def version(tag):
    if not re.fullmatch(r"v(?:0|[1-9][0-9]*)(?:\.(?:0|[1-9][0-9]*)){2}", tag):
        raise ValueError("Expected a canonical version tag")
    return tuple(map(int, tag[1:].split(".")))


def verify(review, commit, tag, published_tags, current, fetch=urlopen):
    candidate = json.loads((review / "candidate.json").read_text(encoding="utf-8-sig"))
    if candidate["Dirty"] or candidate["Commit"] != commit or candidate["Tag"] != tag:
        raise ValueError("Review does not match release")
    if tag not in published_tags or max(map(version, published_tags)) != version(tag):
        raise ValueError("Release is missing or superseded")
    data = (review / FEED).read_bytes()
    if hashlib.sha256(data).hexdigest().upper() != candidate["FeedSha256"]:
        raise ValueError("Unreviewed feed")
    return verify_package(data, tag, candidate["FullPackageSha256"], current, fetch)


def verify_package(data, tag, expected_hash, current, fetch):
    asset, = json.loads(data)["Assets"]
    name = f"AnchorUp-EVE-{tag[1:]}-full.nupkg"
    url = f"{PROJECT}/releases/download/{tag}/{name}"
    if (asset["Version"] != tag[1:] or asset["PackageId"] != "AnchorUp-EVE"
            or asset["Type"] != "Full" or asset["FileName"] != url
            or asset["SHA256"] != expected_hash):
        raise ValueError("Unexpected package identity")
    if current is not None:
        previous, = json.loads(current)["Assets"]
        old = version("v" + previous["Version"])
        if old > version(tag) or (old == version(tag) and current != data):
            raise ValueError("Refusing regression or conflicting same-version feed")
    with fetch(url, timeout=60) as response:
        package = response.read(asset["Size"] + 1)
    if (len(package) != asset["Size"] or hashlib.sha256(package).hexdigest().upper() != asset["SHA256"]
            or hashlib.sha1(package).hexdigest().upper() != asset["SHA1"]):
        raise ValueError("Public package does not match review")
    return data


def stage(commit, tag, mode, tags, fetch=urlopen):
    current = None
    try:
        with fetch("https://jed-tech.github.io/anchor-up/updates/" + FEED, timeout=15) as response:
            current = response.read(16385)
    except HTTPError as error:
        if error.code != 404 or mode != "bootstrap" or tags != [tag] or tag != "v0.9.0":
            raise
    if mode == "website":
        if not Path("website").is_dir() or version(tag) != max(map(version, tags)):
            raise ValueError("Expected a production website and latest published tag")
        asset, = json.loads(current)["Assets"]
        data = verify_package(current, tag, asset["SHA256"], current, fetch)
    else:
        data = verify(Path("review"), commit, tag, tags, current, fetch)
    if Path("website").is_dir():
        shutil.copytree("website", "site")
    updates = Path("site/updates")
    updates.mkdir(parents=True, exist_ok=True)
    (updates / FEED).write_bytes(data)
    print(f"Verified {tag}, {len(data)} bytes")


if __name__ == "__main__":
    stage(*sys.argv[1:], json.loads(Path("tags.json").read_text()))
