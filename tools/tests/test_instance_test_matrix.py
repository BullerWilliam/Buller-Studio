import hashlib
import json
import os
import subprocess
from pathlib import Path
import sys
import tempfile
import unittest


sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from instance_test_matrix import build_matrix, test_index


class TestInstanceMatrix(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.root = Path(self.temp.name).resolve()
        (self.root / "Smoke").mkdir()
        (self.root / "Smoke/Check.csproj").write_text("<Project/>", encoding="utf-8")
        self.fixture = self.root / "Smoke/Program.cs"
        self.fixture.write_text("test fixture", encoding="utf-8")
        self.manifest = {
            "schema_version": 1,
            "tests": [{
                "id": "test-run",
                "platform": "windows",
                "project": "Smoke/Check.csproj",
                "source": "Smoke/Program.cs",
                "args": ["--focused"],
                "coverage": {"CFrameValue": ["value write"]},
            }],
        }
        self.audit = {
            "registered_creatable": ["CFrameValue", "Part"],
            "missing_creatable": ["RayValue"],
            "snapshot_sha256": "pinned",
        }

    def index(self):
        return test_index(self.manifest, self.root, set(self.audit["registered_creatable"]))

    def test_registration_and_test_mapping_are_separate(self):
        rows = build_matrix(self.audit, self.index())["rows"]
        self.assertEqual([(row["class"], row["registration"], row["test_mapping"]) for row in rows], [
            ("CFrameValue", "registered", "mapped"),
            ("Part", "registered", "unmapped"),
            ("RayValue", "missing", "unmapped"),
        ])
        self.assertTrue(all(row["execution"] == "not_run_by_this_tool" for row in rows))
        entry = rows[0]["tests"][0]
        self.assertEqual(entry["source_sha256"], hashlib.sha256(self.fixture.read_bytes()).hexdigest())
        self.assertEqual(entry["command"][-2:], ["--", "--focused"])

    def headless_fixture(self):
        fixture = self.root / "SmokeTests/RuntimeSmoke"
        fixture.mkdir(parents=True)
        (fixture / "RuntimeSmoke.csproj").write_text("<Project/>", encoding="utf-8")
        (fixture / "Program.cs").write_text("actual fixture", encoding="utf-8")
        harness = self.root / "SmokeTests/HeadlessRuntimeSmoke"
        harness.mkdir()
        (harness / "run.sh").write_text("fixture runner", encoding="utf-8")
        (harness / "HeadlessRuntimeSmoke.csproj").write_text("<Project/>", encoding="utf-8")
        (harness / "PlatformAdapters.cs").write_text("only adapters", encoding="utf-8")
        entry = self.manifest["tests"][0]
        entry.update(platform="headless", project="SmokeTests/RuntimeSmoke/RuntimeSmoke.csproj", source="SmokeTests/RuntimeSmoke/Program.cs", args=[])
        return entry, harness

    def test_headless_mapping_is_not_windows_or_pass(self):
        _, harness = self.headless_fixture()
        row = build_matrix(self.audit, self.index())["rows"][0]
        entry = row["tests"][0]
        self.assertEqual(row["execution"], "not_run_by_this_tool")
        self.assertEqual(entry["platform"], "headless")
        self.assertEqual(entry["command"], ["bash", "SmokeTests/HeadlessRuntimeSmoke/run.sh", "RuntimeSmoke"])
        self.assertEqual(entry["runner_sha256"], hashlib.sha256((harness / "run.sh").read_bytes()).hexdigest())
        self.assertEqual(entry["harness_project"], "SmokeTests/HeadlessRuntimeSmoke/HeadlessRuntimeSmoke.csproj")
        self.assertEqual(entry["adapters_sha256"], hashlib.sha256((harness / "PlatformAdapters.cs").read_bytes()).hexdigest())

    def test_headless_rejects_wrong_fixture_and_missing_harness(self):
        entry, harness = self.headless_fixture()
        entry["args"] = ["--focused"]
        with self.assertRaisesRegex(ValueError, "headless fixture"):
            self.index()
        entry["args"] = []
        entry["project"] = "Smoke/Check.csproj"
        entry["source"] = "Smoke/Program.cs"
        with self.assertRaisesRegex(ValueError, "headless fixture"):
            self.index()
        entry["project"] = "SmokeTests/RuntimeSmoke/RuntimeSmoke.csproj"
        entry["source"] = "SmokeTests/RuntimeSmoke/Program.cs"
        (harness / "run.sh").unlink()
        with self.assertRaisesRegex(ValueError, "missing or invalid"):
            self.index()

    def test_curated_headless_fixture_inventory(self):
        repo = Path(__file__).resolve().parents[2]
        runner = repo / "SmokeTests/HeadlessRuntimeSmoke/run.sh"
        result = subprocess.run(["bash", str(runner), "--list"], cwd=repo,
                                env={**os.environ, "DOTNET": "no-dotnet-needed-for-list"},
                                capture_output=True, text=True, timeout=5, check=True)
        fixtures = result.stdout.splitlines()
        self.assertTrue(fixtures)
        self.assertEqual(len(fixtures), len(set(fixtures)))
        manifest = json.loads((repo / "tools/instance_test_evidence.json").read_text(encoding="utf-8"))
        for entry in manifest["tests"]:
            if entry["platform"] == "headless":
                self.assertIn(Path(entry["project"]).stem, fixtures)
        for fixture in fixtures:
            self.assertTrue((repo / "SmokeTests" / fixture / "Program.cs").is_file())

    def test_exact_class_filter(self):
        rows = build_matrix(self.audit, self.index(), "RayValue")["rows"]
        self.assertEqual([row["class"] for row in rows], ["RayValue"])
        with self.assertRaisesRegex(ValueError, "not a creatable API class"):
            build_matrix(self.audit, self.index(), "rayvalue")

    def test_stale_evidence_is_rejected(self):
        with self.subTest("missing source"):
            self.manifest["tests"][0]["source"] = "Smoke/Missing.cs"
            with self.assertRaisesRegex(ValueError, "missing or invalid"):
                self.index()
        self.manifest["tests"][0]["source"] = "Smoke/Program.cs"
        with self.subTest("unregistered class"):
            self.manifest["tests"][0]["coverage"] = {"RayValue": ["value write"]}
            with self.assertRaisesRegex(ValueError, "not registered"):
                self.index()

    def test_duplicate_ids_and_outside_source_are_rejected(self):
        self.manifest["tests"].append(dict(self.manifest["tests"][0]))
        with self.assertRaisesRegex(ValueError, "unique"):
            self.index()
        self.manifest["tests"].pop()
        self.manifest["tests"][0]["source"] = str(self.fixture)
        with self.assertRaisesRegex(ValueError, "repository-relative"):
            self.index()


if __name__ == "__main__":
    unittest.main()
