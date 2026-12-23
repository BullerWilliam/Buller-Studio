import sys
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from coverage_probe import fixture_source, parse_records


class CoverageProbeTest(unittest.TestCase):
    def test_deterministic_generation(self):
        names = ["table.pack", "assert", "table.unpack"]
        fixture = fixture_source(names, "function")
        self.assertEqual(fixture, fixture_source(reversed(names), "function"))
        self.assertEqual(3, fixture.count('print("PROBE:'))
        self.assertIn("table and table.pack", fixture)
        self.assertEqual(fixture_source(["Workspace", "Players"], "service"),
                         fixture_source(["Players", "Workspace"], "service"))
        self.assertIn('{"Players","Workspace"}', fixture_source(["Players", "Workspace"], "service"))

    def test_bad_inventory(self):
        for names in (["bad;error()"], ["assert", "assert"], []):
            with self.assertRaises(ValueError):
                fixture_source(names, "function")

    def test_complete_records(self):
        self.assertEqual({"Players": "present", "Workspace": "missing"},
                         parse_records("SERVICE:Players\nSERVICE_MISSING:Workspace\nScript finished.\n",
                                       {"Players", "Workspace"}, "service"))
        result = parse_records("PROBE:assert:function\nPROBE:buffer.copy:nil\nScript finished.\n",
                               {"assert", "buffer.copy"}, "function")
        self.assertEqual(2, len(result))
        self.assertEqual(1, sum(v == "function" for v in result.values()))

    def test_incomplete_or_duplicate_records(self):
        for log in ("PROBE:assert:function\n", "Script finished.\n",
                    "PROBE:assert:function\nPROBE:assert:function\nScript finished.\n",
                    "PROBE:other:function\nScript finished.\n"):
            with self.assertRaises(ValueError):
                parse_records(log, {"assert"}, "function")


if __name__ == "__main__":
    unittest.main()
