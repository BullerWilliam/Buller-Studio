import json
from pathlib import Path
import sys
import unittest

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import instance_constructor_probe as probe


class InstanceConstructorProbeTests(unittest.TestCase):
    def test_inventory_matches_official_creatable_filter(self):
        classes = [
            {"Name": "Instance", "Superclass": "<<<ROOT>>>", "Tags": ["NotCreatable"]},
            {"Name": "Part", "Superclass": "Instance"},
            {"Name": "OldPart", "Superclass": "Part", "Tags": ["Deprecated"]},
            {"Name": "Service", "Superclass": "Instance", "Tags": ["Service"]},
            {"Name": "Internal", "Superclass": "Instance", "Tags": ["NotScriptable"]},
            {"Name": "Abstract", "Superclass": "Instance", "Tags": ["Abstract"]},
        ]
        self.assertEqual(probe.eligible_inventory(json.dumps({"Classes": classes}).encode()),
                         {"OldPart": "Part", "Part": "Instance"})
        classes[1]["Superclass"] = "MissingBase"
        with self.assertRaises(ValueError):
            probe.eligible_inventory(json.dumps({"Classes": classes}).encode())

    def test_fixture_creates_fresh_scene_detached_and_guards_destroy(self):
        expected = {"Part": "BasePart", "Folder": "Instance"}
        source = probe.fixture_source(expected)
        self.assertEqual(source, probe.fixture_source(dict(reversed(list(expected.items())))))
        self.assertIn("new GameProject()", source)
        self.assertIn("pcall(constructor,name)", source)
        self.assertIn('rawget(value,"ClassName")', source)
        self.assertIn('pcall(isA,value,"Instance")', source)
        self.assertIn('pcall(isA,value,base)', source)
        self.assertIn('rawget(value,"Parent")==nil', source)
        self.assertIn('if not occupied[value] and not occupiedIds[id]', source)
        self.assertIn('rawget(value,"Destroy")', source)
        self.assertIn('before.SequenceEqual', source)
        self.assertNotIn('pcall(constructor,name,', source)
        self.assertNotIn('SaveProject', source)
        for invalid in ({}, {"Bad;Name": "Instance"}, {"Part": "Bad;Name"}):
            with self.assertRaises(ValueError):
                probe.fixture_source(invalid)

    def test_records_and_summary_distinguish_presence_from_identity_and_registration(self):
        expected = {"A": "Instance", "B": "BasePart", "C": "BasePart", "D": "Instance"}
        log = ("INSTANCE_CONSTRUCTOR:A:table:match:detached:match:called\n"
               "INSTANCE_CONSTRUCTOR:B:table:match:detached:mismatch:called\n"
               "INSTANCE_CONSTRUCTOR:C:nil:not_tested:not_tested:not_tested:not_applicable\n"
               "INSTANCE_CONSTRUCTOR:D:table:class_mismatch:detached:not_tested:skipped_unsafe\n"
               "Script finished.\nINSTANCE_CONSTRUCTOR_SCENE_UNCHANGED\n")
        records = probe.parse_records(log, expected)
        report = probe.summarize(expected, records, {"A", "C", "D", "Extra"})
        self.assertEqual(report["count"], 4)
        self.assertEqual(report["registered_count"], 3)
        self.assertEqual(report["returned_table_count"], 3)
        self.assertEqual(report["observed_count"], 2)
        self.assertEqual(report["superclass_isa_count"], 1)
        self.assertEqual(report["registered_not_observed"], ["C", "D"])
        self.assertEqual(report["observed_not_registered"], ["B"])
        for invalid in (log.replace("INSTANCE_CONSTRUCTOR_SCENE_UNCHANGED", ""),
                        log.replace("Script finished.\n", ""), log.replace("C:nil", "ZZ:nil"),
                        log.replace("C:nil:not_tested", "C:nil:match"), log.replace("D:table", "D:unknown"),
                        log + "INSTANCE_CONSTRUCTOR:A:table:match:detached:match:called\n"):
            with self.assertRaises(ValueError):
                probe.parse_records(invalid, expected)


if __name__ == "__main__":
    unittest.main()
