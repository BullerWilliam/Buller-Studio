import json
from pathlib import Path
import subprocess
import sys
import tempfile
import unittest


SCRIPT = Path(__file__).resolve().parents[1] / "instance_coverage.py"


class CoverageTests(unittest.TestCase):
    def invoke(self, classes):
        with tempfile.TemporaryDirectory() as directory:
            dump = Path(directory) / "snapshot.json"
            dump.write_text(json.dumps({"Classes": classes}), encoding="utf-8")
            return subprocess.run(
                [sys.executable, str(SCRIPT), str(dump), "--json"],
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

    def test_invalid_snapshot_fails(self):
        result = self.invoke([{"Name": "Part"}, {"Name": "Part"}])
        self.assertEqual(result.returncode, 2)
        self.assertIn("unique", result.stderr)


if __name__ == "__main__":
    unittest.main()
