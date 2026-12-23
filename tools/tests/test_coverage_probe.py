import sys
import json
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from coverage_probe import fixture_source, parse_records
import coverage_probe as coverage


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

    def test_service_member_inventory_filters_and_preserves_ownership(self):
        def member(name, kind="Function", security="None", tags=None):
            return {"Name": name, "MemberType": kind, "Security": security, "Tags": tags or []}
        classes = [
            {"Name": "First", "Tags": ["Service"], "Members": [
                member("Common"), member("Alive", "Event"), member("Name", "Property"),
                member("Hidden", tags=["Hidden"]), member("Old", tags=["Deprecated"]),
                member("Blocked", tags=["NotScriptable"]), member("Private", security="RobloxSecurity"),
                member("Callback", "Callback")]},
            {"Name": "Second", "Tags": ["Service"], "Members": [member("Common")]},
            {"Name": "Legacy", "Tags": ["Service", "Deprecated"], "Members": [member("Old")]},
            {"Name": "Part", "Members": [member("DoThing")]},
        ]
        self.assertEqual(coverage.service_member_inventory(json.dumps({"Classes": classes}).encode()),
                         {"First.Alive": "Event", "First.Common": "Function", "Second.Common": "Function"})
        classes[0]["Members"].append(member("Common", "Event"))
        with self.assertRaises(ValueError):
            coverage.service_member_inventory(json.dumps({"Classes": classes}).encode())

    def test_member_fixture_uses_raw_lookups_and_no_member_invocation(self):
        expected = {"First.Get": "Function", "First.Changed": "Event", "Second.Get": "Function"}
        fixture = coverage.service_member_fixture_source(expected)
        self.assertEqual(fixture, coverage.service_member_fixture_source(dict(reversed(list(expected.items())))))
        self.assertIn('rawget(service,"ClassName")', fixture)
        self.assertIn('typeof(service)~=owner', fixture)
        self.assertIn('rawget(service,member)', fixture)
        self.assertIn('rawget(value,"Connect")', fixture)
        self.assertNotIn('service[member]', fixture)
        self.assertNotIn('value:Connect(', fixture)
        self.assertIn('pcall(getService,game,owner)', fixture)
        for invalid in ({}, {"Bad;Quote.Get": "Function"}, {"First.Value": "Property"}):
            with self.assertRaises(ValueError):
                coverage.service_member_fixture_source(invalid)

    def test_member_records_validate_status_kind_and_completeness(self):
        expected = {"First.Get": "Function", "First.Changed": "Event", "Second.Get": "Function"}
        prefix = ("SERVICE_MEMBER:Function:First.Get:function\n"
                  "SERVICE_MEMBER:Event:First.Changed:event_signal\n"
                  "SERVICE_MEMBER:Function:Second.Get:service_lookup_error\n")
        log = prefix + "Script finished.\n"
        records = coverage.parse_service_member_records(log, expected)
        self.assertEqual(records["First.Get"], "function")
        self.assertEqual(records["First.Changed"], "event_signal")
        self.assertEqual(records["Second.Get"], "service_lookup_error")
        for invalid in (prefix, log.replace("event_signal", "function"), log.replace("First.Get", "Other.Get"),
                        log.replace("event_signal", "unknown_status"), log.replace("Event:First.Changed", "Function:First.Changed"),
                        log + "SERVICE_MEMBER:Function:First.Get:function\n"):
            with self.assertRaises(ValueError):
                coverage.parse_service_member_records(invalid, expected)
        report = coverage.summarize_service_member_records(expected, records)
        self.assertEqual(report["Function"]["count"], 2)
        self.assertEqual(report["Function"]["observed_count"], 1)
        self.assertEqual(report["Event"]["observed_count"], 1)
        self.assertEqual(report["Function"]["status_counts"]["service_lookup_error"], 1)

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
