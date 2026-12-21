import hashlib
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
