import json
from pathlib import Path
import sys
import tempfile
import unittest

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from runtime_surface import make_report, documented_names, runtime_names, probe_records, LIBRARY_PROBE, project_roots
import runtime_surface


DUMP = json.dumps({"Classes": [
    {"Name": "Workspace", "Tags": ["Service"], "Members": [
        {"MemberType": "Function", "Name": "Run", "Security": "None"},
        {"MemberType": "Event", "Name": "Changed", "Security": "None"},
        {"MemberType": "Function", "Name": "Private", "Security": "RobloxScriptSecurity"},
        {"MemberType": "Function", "Name": "Blocked", "Security": "None", "Tags": ["NotScriptable"]},
        {"MemberType": "Function", "Name": "Old", "Security": "None", "Tags": ["Deprecated"]},
        {"MemberType": "Event", "Name": "HiddenEvent", "Security": "None", "Tags": ["Hidden"]},
        {"MemberType": "Function", "Name": "Changed", "Security": "None"},
    ]},
    {"Name": "Internal", "Tags": ["Service", "NotScriptable"], "Members": [
        {"MemberType": "Function", "Name": "Run", "Security": "None", "Tags": ["Deprecated"]},
    ]},
    {"Name": "ReadOnlyService", "Tags": ["Service"], "Members": [
        {"MemberType": "Property", "Name": "Label", "Security": {"Read": "None", "Write": "RobloxSecurity"}},
    ]},
    {"Name": "OldService", "Tags": ["Service", "Deprecated"], "Members": [
        {"MemberType": "Function", "Name": "Run", "Security": "None"},
    ]},
    {"Name": "Part", "Members": [{"MemberType": "Event", "Name": "Unbound", "Security": "None"}]},
]}).encode()

SOURCE = b'''
DynValue ResolveService(string? serviceName) => serviceName switch
{
    "Workspace" => DynValue.NewTable(workspace),
    "Gui" => DynValue.NewTable(gui),
    _ => DynValue.Nil
};
game.Set("Workspace", DynValue.NewTable(workspace));
game.Set("GetService", DynValue.NewCallback(x));
other.Set("Run", DynValue.NewCallback(x));
var eventName = "Changed";
'''


class SurfaceTests(unittest.TestCase):
    def test_exact_names_counts_and_class_independent_overlap(self):
        r = make_report(DUMP, SOURCE, b"assert\nmath.floor\n")
        self.assertEqual(r["services"]["resolve_service_tagged_overlap"]["names"], ["Workspace"])
        self.assertEqual(r["services"]["tagged"]["count"], 4)
        self.assertEqual(r["services"]["resolve_service_not_tagged"]["names"], ["Gui"])
        self.assertEqual(r["services"]["game_table_names"]["names"], ["Workspace"])
        self.assertEqual(r["services"]["nondeprecated_with_own_public_member"]["names"], ["ReadOnlyService", "Workspace"])
        self.assertEqual(r["services"]["resolve_service_public_overlap"]["names"], ["Workspace"])
        methods = r["members"]["Function"]
        self.assertEqual(methods["unique_public_names"]["names"], ["Changed", "Run"])
        self.assertEqual(methods["literal_set_overlap"]["names"], ["Run"])
        self.assertEqual(methods["quoted_literal_overlap"]["count"], 2)
        self.assertEqual(r["members"]["Function_or_Event"]["unique_public_names"]["count"], 3)
        self.assertNotIn("service_probe", r)
        self.assertNotIn("library_probe", r)
        self.assertEqual(len(r["input_sha256"]["api_dump"]), 64)

    def test_partial_source_union_preserves_main_and_deduplicates_names(self):
        partials = {
            "LuaXRuntime.Z.cs": b'public sealed partial class LuaXRuntime { x.Set("Changed", callback); x.Set("Run", callback); }',
            "LuaXRuntime.A.cs": b'public sealed partial class LuaXRuntime { x.Set("Unbound", signal); x.Set("Changed", signal); var unused = "Blocked"; }',
        }
        r = make_report(DUMP, SOURCE, b"assert", runtime_partials=partials)
        methods, events = r["members"]["Function"], r["members"]["Event"]
        self.assertEqual(methods["literal_set_overlap"]["names"], ["Run"])
        self.assertEqual(methods["runtime_partial_literal_set_overlap"]["names"], ["Changed", "Run"])
        self.assertEqual(methods["runtime_all_literal_set_overlap"]["names"], ["Changed", "Run"])
        self.assertEqual(methods["partial_only_literal_set_overlap"]["names"], ["Changed"])
        self.assertEqual(events["literal_set_overlap"]["names"], [])
        self.assertEqual(events["runtime_all_literal_set_overlap"]["names"], ["Changed", "Unbound"])
        self.assertEqual(events["partial_only_literal_set_overlap"]["count"], 2)
        self.assertEqual(events["partial_literal_set_overlap_by_file"]["LuaXRuntime.A.cs"]["names"], ["Changed", "Unbound"])
        self.assertEqual(list(r["input_sha256"]["runtime_partials"]), ["LuaXRuntime.A.cs", "LuaXRuntime.Z.cs"])
        self.assertEqual(len(r["input_sha256"]["runtime_partials"]["LuaXRuntime.Z.cs"]), 64)
        self.assertEqual(r["services"]["resolve_service"]["names"], ["Gui", "Workspace"])

    def test_no_partials_does_not_change_legacy_overlap(self):
        r = make_report(DUMP, SOURCE, b"assert")
        for item in r["members"].values():
            self.assertEqual(item["literal_set_overlap"], item["runtime_all_literal_set_overlap"])
            self.assertEqual(item["runtime_partial_literal_set_overlap"]["count"], 0)
        self.assertEqual(r["input_sha256"]["runtime_partials"], {})

    def test_partial_discovery_scoped_to_adjacent_named_sources(self):
        with tempfile.TemporaryDirectory() as directory:
            root = Path(directory)
            runtime = root / "LuaXRuntime.cs"
            runtime.write_bytes(SOURCE)
            partial = b'public sealed partial class LuaXRuntime { obj.Set("Changed", signal); }'
            (root / "LuaXRuntime.Stats.cs").write_bytes(partial)
            (root / "LuaXEncodingService.cs").write_bytes(partial)
            (root / "LuaXRuntime.Old.cs.bak").write_bytes(partial)
            (root / "nested").mkdir()
            (root / "nested" / "LuaXRuntime.Nested.cs").write_bytes(partial)
            self.assertEqual(runtime_surface.discover_runtime_partials(runtime), {"LuaXRuntime.Stats.cs": partial})
            (root / "LuaXRuntime.Invalid.cs").write_bytes(b'class Unrelated {}')
            with self.assertRaises(ValueError):
                runtime_surface.discover_runtime_partials(runtime)
            with self.assertRaises(ValueError):
                make_report(DUMP, SOURCE, b"assert", runtime_partials={"Unrelated.cs": partial})

    def test_observations_distinguish_absent_unmeasured_and_unknown(self):
        r = make_report(DUMP, SOURCE, b"assert\nmath.floor\nmath.ceil\n",
                        b"PROBE:assert:function\nPROBE:math.floor:nil\nPROBE:extra:function\nScript finished.\n",
                        b"SERVICE:Workspace\nSERVICE:Gui\n")
        l, s = r["library_probe"], r["service_probe"]
        self.assertTrue(l["script_finished_marker"])
        self.assertFalse(s["script_finished_marker"])
        self.assertEqual(l["documented_presence"]["matched"]["names"], ["assert"])
        self.assertEqual(l["documented_reported_nonfunction"], {"math.floor": "nil"})
        self.assertEqual(l["unmeasured_documented_names"]["names"], ["math.ceil"])
        self.assertEqual(l["observed_names_not_in_documented_snapshot"]["names"], ["extra"])
        self.assertEqual(s["tagged_unobserved"]["names"], ["Internal", "OldService", "ReadOnlyService"])
        self.assertEqual(s["observed_not_tagged"]["names"], ["Gui"])

    def test_malformed_and_conflicting_records(self):
        for log in (b"PROBE:assert\n", b"PROBE:assert:function\nPROBE:assert:nil\n"):
            with self.assertRaises(ValueError):
                probe_records(log, LIBRARY_PROBE, "PROBE:")
        for data in (b"assert\nassert\n", b"bad name\n", b""):
            with self.assertRaises(ValueError):
                documented_names(data)

    def test_persisted_roots_separate_from_game_table(self):
        project = b'public SceneNode Workspace { get; set; } = new() { Id = "w", Type = "Workspace", Children = [new SceneNode { Type = "Part" }] }; public SceneNode Gui { get; set; } = new() { Type = "StarterGui" };'
        r = make_report(DUMP, SOURCE, b"assert", project_bytes=project)
        self.assertEqual(r["persisted_roots"]["property_count"], 2)
        self.assertEqual(r["persisted_roots"]["property_types"], {"Workspace": "Workspace", "Gui": "StarterGui"})
        self.assertEqual(r["services"]["game_table_names"]["count"], 1)
        self.assertEqual(r["persisted_roots"]["tagged_types"]["names"], ["Workspace"])
        with self.assertRaises(ValueError):
            project_roots('public SceneNode Foo { get; set; } = new() { Children = [new SceneNode { Type = "Part" }] };')

    def test_unrecognized_resolve_shape_fails_closed(self):
        for source in (SOURCE.replace(b"_ => DynValue.Nil", b"_ => GetService()"),
                       SOURCE.replace(b'"Gui"', b'"Workspace"', 1), b"unrelated"):
            with self.assertRaises(ValueError):
                runtime_names(source.decode())


if __name__ == "__main__":
    unittest.main()
