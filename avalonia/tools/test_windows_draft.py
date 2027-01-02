"""Offline draft rehearsal. Never call GitHub or execute a candidate binary."""
import json
import tempfile
import unittest
from pathlib import Path
from unittest.mock import patch
from zipfile import ZipFile

import windows_draft as draft


class DraftTests(unittest.TestCase):
    def setUp(self):
        folder = tempfile.TemporaryDirectory()
        self.addCleanup(folder.cleanup)
        self.root = Path(folder.name)
        self.pin = dict(commit="a" * 40, tag="v0.9.0", run_id=1)
        self.files = {"foo.zip": draft.digest(b"sample")}
        self.releases = [[]]
        self.tags = []
        self.posts = []
        self.state = {}
        self.download = b"sample"

    def api(self, path, *args, body=None):
        if "/git/matching-refs/" in path:
            return self.tags
        if "?per_page=" in path:
            return self.releases
        if "--method" in args:
            self.assertIn("POST", args)
            self.posts.append(path)
            if body:
                self.state = dict(json.loads(body), id=12, assets=[])
            else:
                self.assertTrue(path.endswith("/releases/12/assets?name=foo.zip"))
                self.state["assets"].append(dict(name="foo.zip", id=42))
        return self.state

    def run_draft(self):
        with patch.object(draft, "api", self.api), patch.object(draft, "gh", return_value=self.download):
            draft.create_draft(self.pin, self.root, self.files, "notes")

    def test_draft_only_at_exact_commit(self):
        self.run_draft()
        self.assertTrue(self.state["draft"])
        self.assertTrue(self.state["prerelease"])
        self.assertEqual(self.state["target_commitish"], self.pin["commit"])
        self.assertEqual(2, len(self.posts))

    def test_existing_release_on_later_page(self):
        self.releases.append([dict(tag_name=self.pin["tag"])])
        with self.assertRaises(ValueError):
            self.run_draft()
        self.assertFalse(self.posts)

    def test_existing_tag(self):
        self.tags = ["v0.9.0"]
        with self.assertRaises(ValueError):
            self.run_draft()
        self.assertFalse(self.posts)

    def test_download_mismatch_leaves_draft(self):
        self.download = b"bad"
        with self.assertRaisesRegex(ValueError, "Download mismatch"):
            self.run_draft()
        self.assertTrue(self.state["draft"])

    def test_wrong_run(self):
        with patch.object(draft, "api", return_value={"head_sha": "wrong"}):
            with self.assertRaises(ValueError):
                draft.check_run(self.pin)

    def test_changed_candidate_record(self):
        (self.root / "candidate.json").write_bytes(b"{}")
        self.pin["candidate_sha256"] = "0" * 64
        with self.assertRaisesRegex(ValueError, "Unapproved"):
            draft.stage(self.root, self.root / "out", self.pin)

    def test_source_only_generated_instructions_change(self):
        old = self.root / "old.zip"
        with ZipFile(old, "w") as z:
            z.writestr("LICENSE", b"license")
            z.writestr(draft.NOTES, "REHEARSAL ONLY\n- Version (committed avalonia/Version.props): "
                       + "0.9.0\n- Source commit: " + self.pin["commit"])
        for name in ("a.zip", "b.zip"):
            draft.release_source(old, self.root / name, self.pin["commit"])
        self.assertEqual((self.root / "a.zip").read_bytes(), (self.root / "b.zip").read_bytes())
        with ZipFile(self.root / "a.zip") as z:
            self.assertNotIn(b"REHEARSAL ONLY", z.read(draft.NOTES))
            self.assertEqual(z.read("LICENSE"), b"license")


if __name__ == "__main__":
    unittest.main()
