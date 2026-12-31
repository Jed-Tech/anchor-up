"""Offline publication checks using synthetic versions and an in-memory package."""
import hashlib
import io
import json
import tempfile
import unittest
from contextlib import chdir
from pathlib import Path
from urllib.error import HTTPError

from prepare_update_site import FEED, PROJECT, stage, verify


class UpdateSite(unittest.TestCase):
    def setUp(self):
        folder = tempfile.TemporaryDirectory()
        self.addCleanup(folder.cleanup)
        self.review = Path(folder.name)
        self.package = b"fixture"
        self.sha = "a" * 40
        self.tag = "v0.9.1"
        self.asset = dict(PackageId="AnchorUp-EVE", Version="0.9.1", Type="Full",
                          FileName=f"{PROJECT}/releases/download/v0.9.1/AnchorUp-EVE-0.9.1-full.nupkg",
                          SHA256=hashlib.sha256(self.package).hexdigest().upper(),
                          SHA1=hashlib.sha1(self.package).hexdigest().upper(), Size=len(self.package))
        self.data = json.dumps({"Assets": [self.asset]}).encode()
        self.previous = self.data.replace(b"0.9.1", b"0.9.0")
        (self.review / FEED).write_bytes(self.data)
        record = dict(Dirty=False, Commit=self.sha, Tag=self.tag, FullPackageSha256=self.asset["SHA256"],
                      FeedSha256=hashlib.sha256(self.data).hexdigest().upper())
        (self.review / "candidate.json").write_text(json.dumps(record))

    def check(self, current=None, tags=None):
        def download(url, timeout):
            self.assertEqual(self.asset["FileName"], url)
            return io.BytesIO(self.package)
        return verify(self.review, self.sha, self.tag, tags or [self.tag], current, download)

    def test_upgrade_retry_and_history(self):
        history = [f"v0.8.{i}" for i in range(250)] + [self.tag]
        self.assertEqual(self.check(self.previous), self.check(self.data, history))
        self.assertEqual(self.check(), self.data)

    def test_website_refresh_preserves_live_bytes(self):
        def fetch(url, timeout):
            return io.BytesIO(self.data if url.endswith(FEED) else self.package)
        with chdir(self.review):
            Path("website").mkdir()
            Path("website/index.html").write_text("fixture")
            stage("", self.tag, "website", [self.tag], fetch)
            self.assertEqual(Path("site/index.html").read_text(), "fixture")
            self.assertEqual((Path("site/updates") / FEED).read_bytes(), self.data)

    def test_bootstrap_from_archived_review_without_website(self):
        def fetch(url, timeout):
            if url.endswith(FEED):
                raise HTTPError(url, 404, "Missing", {}, None)
            return io.BytesIO(self.package)

        with chdir(self.review):
            Path("review").mkdir()
            Path("review", FEED).write_bytes(self.previous)
            record = json.loads(Path("candidate.json").read_text())
            record.update(Tag="v0.9.0", FeedSha256=hashlib.sha256(self.previous).hexdigest().upper())
            Path("review/candidate.json").write_text(json.dumps(record))
            with self.assertRaises(HTTPError):
                stage(self.sha, "v0.9.0", "refresh", ["v0.9.0"], fetch)
            with self.assertRaises(ValueError):
                stage("b" * 40, "v0.9.0", "bootstrap", ["v0.9.0"], fetch)
            stage(self.sha, "v0.9.0", "bootstrap", ["v0.9.0"], fetch)
            self.assertEqual((Path("site/updates") / FEED).read_bytes(), self.previous)

    def test_stale_or_conflicting(self):
        with self.assertRaises(ValueError):
            self.check(tags=[self.tag, "v0.10.0"])
        with self.assertRaises(ValueError):
            self.check(self.data + b" ")
        with self.assertRaises(ValueError):
            self.check(self.data.replace(b"0.9.1", b"1.0.0"))

    def test_corrupt_or_missing_assets(self):
        self.package = b"changed"
        with self.assertRaises(ValueError):
            self.check()
        with self.assertRaises(FileNotFoundError):
            verify(self.review, self.sha, self.tag, [self.tag], None, lambda *a, **kw: open(self.review / "missing", "rb"))
        (self.review / FEED).write_bytes(self.previous)
        with self.assertRaises(ValueError):
            self.check()


if __name__ == "__main__":
    unittest.main()
