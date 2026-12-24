import json
from pathlib import Path
import tempfile
import unittest
from unittest.mock import patch
from zipfile import ZipFile

import notices


class RestoreNoticeConsistencyTest(unittest.TestCase):
    def setUp(self):
        work = tempfile.TemporaryDirectory()
        self.addCleanup(work.cleanup)
        self.root = Path(work.name)
        self.editor = self.root / "editor"
        self.player = self.root / "player"
        self.output = self.root / "notices.zip"
        for cache in (self.editor, self.player):
            for package, docs in notices.RUNTIME_PACKS.items():
                version = cache / package / "8.0.23"
                version.mkdir(parents=True)
                (version / (package + ".nuspec")).write_text(
                    '<package><metadata><license type="expression">MIT</license></metadata></package>',
                    encoding="utf-8")
                for name in docs:
                    (version / name).write_bytes(b"identical fixture notice")
            assets = {
                "targets": {"net8.0/win-x64": {}},
                "project": {"frameworks": {"net8.0": {
                    "downloadDependencies": [{"name": package, "version": "[8.0.23, 8.0.23]"}
                                             for package in notices.RUNTIME_PACKS]
                }}},
                "packageFolders": {str(cache): {}},
            }
            (cache / "project.assets.json").write_text(json.dumps(assets), encoding="utf-8")
        self.key = "microsoft.windowsdesktop.app.runtime.win-x64"
        self.player_version = self.player / self.key / "8.0.23"

    def generate(self):
        notices.main(self.editor / "project.assets.json", self.player / "project.assets.json", self.output)

    def test_inconsistent_restore_notice_bytes_are_rejected(self):
        (self.player_version / "license").write_bytes(b"different player license")
        with self.assertRaisesRegex(ValueError, "Editor and player notices differ"):
            self.generate()
        self.assertFalse(self.output.exists())

    def test_missing_player_package_is_not_hidden_by_editor_cache(self):
        (self.player_version / (self.key + ".nuspec")).unlink()
        with self.assertRaisesRegex(FileNotFoundError, "Restored package metadata not found"):
            self.generate()
        self.assertFalse(self.output.exists())

    def test_inconsistent_license_metadata_is_rejected(self):
        (self.player_version / (self.key + ".nuspec")).write_text(
            '<package><metadata><license type="expression">BSD-3-Clause</license></metadata></package>',
            encoding="utf-8")
        with self.assertRaisesRegex(ValueError, "Editor and player notices differ"):
            self.generate()
        self.assertFalse(self.output.exists())

    def test_interrupted_notice_write_leaves_no_partial_output_and_can_retry(self):
        write = notices.write_file
        def fail_after_partial_write(archive, doc, name):
            write(archive, doc, name)
            raise OSError("simulated notice output interruption")
        with patch.object(notices, "write_file", side_effect=fail_after_partial_write):
            with self.assertRaisesRegex(OSError, "simulated notice output interruption"):
                self.generate()
        self.assertFalse(self.output.exists(), "partial notice archive must not become final output")
        self.assertEqual(list(self.root.glob(".buller-notices-*")), [])
        self.generate()
        with ZipFile(self.output) as archive:
            self.assertIsNone(archive.testzip())
            self.assertIn("INDEX.txt", archive.namelist())
        first = self.output.read_bytes()
        with self.assertRaises(FileExistsError):
            self.generate()
        self.assertEqual(self.output.read_bytes(), first)
        self.assertEqual(list(self.root.glob(".buller-notices-*")), [])

    def test_identical_notices_from_separate_caches_pass(self):
        self.generate()
        with ZipFile(self.output) as archive:
            self.assertEqual(archive.read(f"packages/{self.key}/8.0.23/license"), b"identical fixture notice")
            self.assertIsNone(archive.testzip())
