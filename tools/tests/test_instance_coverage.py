import json
from pathlib import Path
import subprocess
import sys
import tempfile
import unittest


SCRIPT = Path(__file__).resolve().parents[1] / "instance_coverage.py"


class CoverageTests(unittest.TestCase):
    def invoke(self, classes, *options):
        with tempfile.TemporaryDirectory() as directory:
            dump = Path(directory) / "snapshot.json"
            dump.write_text(json.dumps({"Classes": classes}), encoding="utf-8")
            return subprocess.run(
                [sys.executable, str(SCRIPT), str(dump), "--json", *options],
                check=False, capture_output=True, text=True,
            )

    def test_exact_names_and_classifications(self):
        result = self.invoke([
            {"Name": "Part"},
            {"Name": "part"},
            {"Name": "MissingClass", "Tags": ["Deprecated"]},
            {"Name": "Camera", "Tags": ["NotCreatable"]},
            {"Name": "Workspace", "Tags": ["Service", "NotCreatable"]},
            {"Name": "InternalThing", "Tags": ["NotScriptable"]},
            {"Name": "AbstractThing", "Tags": ["Abstract"]},
        ])
        self.assertEqual(result.returncode, 0, result.stderr)
        report = json.loads(result.stdout)
        self.assertEqual(report["api_creatable_count"], 3)
        self.assertEqual(report["registered_creatable"], ["Part"])
        self.assertEqual(report["missing_creatable"], ["MissingClass", "part"])
        self.assertEqual(report["deprecated_creatable"], ["MissingClass"])
        self.assertEqual(report["registered_but_excluded_api"], ["Camera"])
        self.assertIn("Folder", report["registered_not_in_snapshot"])
        self.assertEqual(report["excluded_api"]["Workspace"], ["NotCreatable", "Service"])
        self.assertEqual(len(report["excluded_api"]), 4)
        self.assertRegex(report["snapshot_sha256"], r"^[a-f0-9]{64}$")

    def test_scoped_report_filters_transitive_descendants(self):
        result = self.invoke([
            {"Name": "Object", "Superclass": "<<<ROOT>>>", "Tags": ["NotCreatable"]},
            {"Name": "ValueBase", "Superclass": "Object", "Tags": ["Abstract"]},
            {"Name": "StringValue", "Superclass": "ValueBase"},
            {"Name": "MissingValue", "Superclass": "StringValue", "Tags": ["Deprecated"]},
            {"Name": "Workspace", "Superclass": "Object", "Tags": ["Service"]},
            {"Name": "Part", "Superclass": "Object"},
        ], "--under", "ValueBase")
        self.assertEqual(result.returncode, 0, result.stderr)
        report = json.loads(result.stdout)
        self.assertEqual(report["scope"], {"base_class": "ValueBase", "includes_base_class": True})
        self.assertEqual(report["api_creatable_count"], 2)
        self.assertEqual(report["registered_creatable"], ["StringValue"])
        self.assertEqual(report["missing_creatable"], ["MissingValue"])
        self.assertEqual(report["deprecated_creatable"], ["MissingValue"])
        self.assertEqual(report["excluded_api"], {"ValueBase": ["Abstract"]})
        self.assertEqual(report["registered_not_in_snapshot"], [])

    def test_scope_and_parent_metadata_errors(self):
        root = {"Name": "Object", "Superclass": "<<<ROOT>>>"}
        fixtures = [
            ([root], "object", "case-sensitive"),
            ([root, {"Name": "Child", "Superclass": "Ghost"}], "Object", "missing"),
            ([root, {"Name": "Child", "Superclass": "Other"}, {"Name": "Other", "Superclass": "Child"}], "Object", "cycle"),
            ([root, {"Name": "Child", "Superclass": "Other"}, {"Name": "Other", "Superclass": "Child"}], "Child", "cycle"),
            ([root, {"Name": "Child", "Superclass": ["Object"]}], "Object", "non-empty string"),
        ]
        for classes, ancestor, expected in fixtures:
            with self.subTest(expected=expected):
                result = self.invoke(classes, "--under", ancestor)
                self.assertEqual(result.returncode, 2)
                self.assertIn(expected, result.stderr)

    def test_invalid_snapshot_fails(self):
        result = self.invoke([{"Name": "Part"}, {"Name": "Part"}])
        self.assertEqual(result.returncode, 2)
        self.assertIn("unique", result.stderr)


if __name__ == "__main__":
    unittest.main()
