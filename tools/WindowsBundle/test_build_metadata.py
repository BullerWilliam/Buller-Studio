import json
from pathlib import Path
import tempfile
import unittest

from build_metadata import build_info, publish_adjacent

PACKS = ["Microsoft.NETCore.App.Runtime.win-x64", "Microsoft.NETCore.App.Host.win-x64", "Microsoft.WindowsDesktop.App.Runtime.win-x64"]


class BuildMetadataTests(unittest.TestCase):
    def setUp(self):
        temporary = tempfile.TemporaryDirectory()
        self.addCleanup(temporary.cleanup)
        self.root = Path(temporary.name)
        self.editor = self.root / "editor.json"
        self.player = self.root / "player.json"
        self.restore = {
            "packageFolders": {"/private/account/cache": {}},
            "project": {"restore": {"sources": {"https://credential:secret@example.invalid": {}}},
                        "frameworks": {"net8": {"downloadDependencies": [{"name": p, "version": "[8.0.23, 8.0.23]"} for p in PACKS]}}},
            "targets": {"net8/win-x64": {"Test.Lib/1.2.3": {"type": "package", "runtime": {"lib/library.dll": {}}}}}
        }
        self.editor.write_text(json.dumps(self.restore))
        self.player.write_text(json.dumps(self.restore))

    def test_versions_only_and_fail_closed(self):
        result = build_info(self.editor, self.player, "8.0.417", "4.11.0-3.25569.22 (3fb752d4)", "a"*40, "b"*40)
        self.assertEqual(result["packages_with_runtime_assets"], {"test.lib": "1.2.3"})
        self.assertEqual(set(result["runtime_packs"].values()), {"8.0.23"})
        self.assertEqual(result["toolchain"]["dotnet_sdk"], "8.0.417")
        value = json.dumps(result)
        for unused in ("secret", "/private", "library.dll", "example.invalid"):
            self.assertNotIn(unused, value)
        with self.assertRaisesRegex(ValueError, "Invalid compiler version"):
            build_info(self.editor, self.player, "8.0.417", "/home/user", "a"*40, "b"*40)
        self.restore["targets"]["net8/win-x64"]["Other/1.0"] = {"type": "package", "runtime": {"lib/other.dll": {}}}
        self.player.write_text(json.dumps(self.restore))
        with self.assertRaisesRegex(ValueError, "different Windows package sets"):
            build_info(self.editor, self.player, "8.0.417", "4.11.0", "a"*40, "b"*40)

    def test_requires_windows_runtime_target_even_with_downloaded_runtime_packs(self):
        from notices import collect
        windows = self.restore["targets"].pop("net8/win-x64")
        for targets in ({}, {"net8": windows}, {"net8/win-arm64": windows}):
            with self.subTest(targets=list(targets)):
                self.restore["targets"] = targets
                self.editor.write_text(json.dumps(self.restore))
                self.player.write_text(json.dumps(self.restore))
                with self.assertRaisesRegex(ValueError, "Missing win-x64 restore target"):
                    collect(self.editor)
                with self.assertRaisesRegex(ValueError, "Missing win-x64 restore target"):
                    build_info(self.editor, self.player, "8.0.417", "4.11.0", "a"*40, "b"*40)

    def test_adjacent_publication_never_overwrites(self):
        staged, output = self.root / "input.json", self.root / "build.zip.build.json"
        staged.write_bytes(b"fixture")
        publish_adjacent(staged, output)
        staged.write_bytes(b"different")
        with self.assertRaises(FileExistsError):
            publish_adjacent(staged, output)
        self.assertEqual(output.read_bytes(), b"fixture")
