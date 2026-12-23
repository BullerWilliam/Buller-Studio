import json
from pathlib import Path
import sys
import unittest

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import instance_member_probe as probe


class InstanceMemberProbeTests(unittest.TestCase):
    def test_inventory_own_eligible_and_public_only(self):
        def member(name, kind="Function", security="None", tags=None):
            return {"Name": name, "MemberType": kind, "Security": security, "Tags": tags or []}
        classes = [
            {"Name": "Instance", "Superclass": "<<<ROOT>>>", "Tags": ["NotCreatable"], "Members": [member("Inherited")]},
            {"Name": "A", "Superclass": "Instance", "Members": [member("Common"), member("Alive", "Event"), member("Name", "Property"), member("Hidden", tags=["Hidden"]), member("Private", security="RobloxSecurity")]},
            {"Name": "B", "Superclass": "A", "Tags": ["Deprecated"], "Members": [member("Common")]},
            {"Name": "Service", "Superclass": "Instance", "Tags": ["Service"], "Members": [member("ServiceMethod")]},
        ]
        self.assertEqual(probe.eligible_members(json.dumps({"Classes": classes}).encode()), {"A.Alive": "Event", "A.Common": "Function", "B.Common": "Function"})
        classes[1]["Members"].append(member("Common", "Event"))
        with self.assertRaises(ValueError):
            probe.eligible_members(json.dumps({"Classes": classes}).encode())

    def test_fixture_raw_only_noninvoking_guarded_cleanup(self):
        expected = {"A.Read": "Function", "A.Changed": "Event"}
        source = probe.fixture_source(expected)
        self.assertIn("new GameProject()", source)
        self.assertIn("pcall(constructor,owner)", source)
        self.assertIn('rawget(value,"ClassName")', source)
        self.assertIn('rawget(value,"Parent")', source)
        self.assertIn("rawget(value,member)", source)
        self.assertIn('rawget(candidate,"Connect")', source)
        self.assertIn('rawget(value,"Destroy")', source)
        self.assertIn("before.SequenceEqual", source)
        self.assertNotIn("value[member]", source)
        self.assertNotIn("candidate:Connect(", source)
        self.assertEqual(source, probe.fixture_source(dict(reversed(list(expected.items())))))
        for invalid in ({}, {"Bad;Name.Method": "Function"}, {"A.Member": "Property"}):
            with self.assertRaises(ValueError):
                probe.fixture_source(invalid)

    def test_records_strict_owner_and_kind_status(self):
        expected = {"A.Read": "Function", "A.Changed": "Event", "B.Read": "Function"}
        log = ("INSTANCE_MEMBER_OWNER:A:observed\nINSTANCE_MEMBER:Function:A.Read:function\nINSTANCE_MEMBER:Event:A.Changed:event_signal\n"
               "INSTANCE_MEMBER_OWNER:B:constructor_nil\nINSTANCE_MEMBER:Function:B.Read:constructor_nil\n"
               "Script finished.\nINSTANCE_MEMBER_SCENE_UNCHANGED\n")
        owners, records = probe.parse_records(log, expected)
        r = probe.summarize(expected, owners, records, {"A"})
        self.assertEqual(r["Function"]["count"], 2)
        self.assertEqual(r["Function"]["observed_count"], 1)
        self.assertEqual(r["Event"]["observed_count"], 1)
        self.assertEqual(r["Function"]["measured_owner_count"], 1)
        for bad in (log.replace("INSTANCE_MEMBER_SCENE_UNCHANGED", ""), log.replace("B.Read:constructor_nil", "B.Read:function"), log.replace("Event:A.Changed", "Function:A.Changed"), log.replace("INSTANCE_MEMBER_OWNER:B:constructor_nil\n", ""), log+"INSTANCE_MEMBER:Function:A.Read:function\n"):
            with self.assertRaises(ValueError):
                probe.parse_records(bad, expected)


if __name__ == "__main__":
    unittest.main()
