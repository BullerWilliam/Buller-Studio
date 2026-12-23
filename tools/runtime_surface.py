"""Measure runtime surface against local API and Luau snapshots, not compatibility parity."""

import argparse
import hashlib
import json
from pathlib import Path
import re
import sys


DEFAULT_RUNTIME = Path(__file__).resolve().parents[1] / "Services" / "LuaXRuntime.cs"
DEFAULT_PROJECT = Path(__file__).resolve().parents[1] / "Models" / "GameProject.cs"
EXCLUDED_MEMBER_TAGS = {"Hidden", "Deprecated", "NotScriptable"}
IDENT = r"[A-Za-z_][A-Za-z0-9_]*"
QUALIFIED = rf"{IDENT}(?:\.{IDENT})*"
RESOLVE = re.compile(
    r"DynValue\s+ResolveService\(string\?\s+serviceName\)\s*=>\s*serviceName\s+switch\s*\{([^{}]*)\}\s*;",
    re.S,
)
ARM = re.compile(rf'"({IDENT})"\s*=>\s*DynValue\.NewTable\(\s*{IDENT}\s*\)\s*,')
NIL_ARM = re.compile(r"_\s*=>\s*DynValue\.Nil\s*,?\s*$")
LITERAL = re.compile(rf'"({IDENT})"')
SET = re.compile(rf'\.Set\(\s*"({IDENT})"\s*,')
PARTIAL_FILENAME = re.compile(r"LuaXRuntime\.[A-Za-z0-9_.-]+\.cs")
PARTIAL_DECL = re.compile(r"\bpartial\s+class\s+LuaXRuntime\b")
GAME_ROOT = re.compile(rf'\bgame\.Set\(\s*"({IDENT})"\s*,\s*DynValue\.NewTable\(')
PROJECT_ROOT_DECL = re.compile(rf"\bpublic\s+SceneNode\s+({IDENT})\s*\{{")
PROJECT_ROOT = re.compile(
    rf'\bpublic\s+SceneNode\s+({IDENT})\s*\{{\s*get;\s*set;\s*\}}\s*=\s*new\s*\(\s*\)\s*\{{'
    rf'[^{{}};]*?\bType\s*=\s*"({IDENT})"'
)
LIBRARY_PROBE = re.compile(rf"PROBE:({QUALIFIED}):({IDENT})")
SERVICE_PROBE = re.compile(rf"SERVICE:({IDENT})")

LIMITS = [
    "Service tags cover the API snapshot, including restricted or internal service classes.",
    "Recognized switch arms and game table names are source measurements, not proof services work.",
    "Persisted roots are literal public SceneNode properties and their Type initializers in GameProject.cs, not all game.Set names.",
    "Public-member service classes are nondeprecated services declaring their own visible method/event/callback with Security=None or property with Read=None; inherited members are not counted.",
    "Member names are unique across classes; Security=None and no Hidden, Deprecated or NotScriptable member tags.",
    "Quoted-name and .Set-name matches are textual heuristics; class ownership, access, overloads, inheritance, signatures and behavior are not tested.",
    "The legacy literal_set_overlap measures LuaXRuntime.cs alone. runtime_all_literal_set_overlap includes matching LuaXRuntime.*.cs sibling files with a literal partial class declaration; registration in other helpers or generated/dynamic names is not measured.",
    "Literal matches may include comments, string contents or property/enum keys and need not be reachable executable registrations. Method/event names can overlap each other without proving either member type exists.",
    "Probe records measure observed names or Lua value types, not implementation behavior or official Roblox parity.",
    "A service not listed by the presence probe is unobserved, not proven unavailable; missing function probes are unmeasured.",
    "For creatable class registration counts use the separate tools/instance_coverage.py audit of the same API dump and runtime.",
]


def digest(value):
    return hashlib.sha256(value).hexdigest()


def inventory(dump_bytes):
    parsed = json.loads(dump_bytes)
    classes = parsed.get("Classes") if isinstance(parsed, dict) else None
    if not isinstance(classes, list) or not classes:
        raise ValueError("API dump needs a non-empty Classes array")
    names = set()
    services = set()
    public_services = set()
    members = {"Function": set(), "Event": set()}
    for cls in classes:
        name = cls.get("Name") if isinstance(cls, dict) else None
        if not isinstance(name, str) or not name or name in names:
            raise ValueError("API class names must be unique non-empty strings")
        names.add(name)
        tags = cls.get("Tags", [])
        if not isinstance(tags, list):
            raise ValueError(f"{name}: Tags must be an array")
        is_service = "Service" in tags
        is_nondeprecated_service = is_service and "Deprecated" not in tags
        if is_service:
            services.add(name)
        declared = cls.get("Members", [])
        if not isinstance(declared, list):
            raise ValueError(f"{name}: Members must be an array")
        for entry in declared:
            if not isinstance(entry, dict):
                raise ValueError(f"{name}: invalid member entry")
            kind = entry.get("MemberType")
            tags = entry.get("Tags", [])
            member_name = entry.get("Name")
            if not isinstance(tags, list) or not isinstance(member_name, str) or not member_name:
                raise ValueError(f"{name}: invalid member name or tags")
            if EXCLUDED_MEMBER_TAGS.intersection(tags):
                continue
            security = entry.get("Security")
            if kind in members and security == "None":
                members[kind].add(member_name)
            if is_nondeprecated_service and (
                (kind in {"Function", "Event", "Callback"} and security == "None")
                or (kind == "Property" and isinstance(security, dict) and security.get("Read") == "None")
            ):
                public_services.add(name)
    return services, public_services, members


def runtime_names(source):
    matches = RESOLVE.findall(source)
    if len(matches) != 1:
        raise ValueError("expected exactly one literal ResolveService switch")
    body = matches[0]
    services = ARM.findall(body)
    remainder = ARM.sub("", body)
    if not services or len(set(services)) != len(services) or NIL_ARM.sub("", remainder).strip():
        raise ValueError("ResolveService switch is not a unique table-name list plus nil default")
    return set(services), set(GAME_ROOT.findall(source)), set(LITERAL.findall(source)), set(SET.findall(source))


def partial_set_names(name, source_bytes):
    source = source_bytes.decode("utf-8-sig")
    if not PARTIAL_FILENAME.fullmatch(name) or not PARTIAL_DECL.search(source):
        raise ValueError(f"{name}: expected a named LuaXRuntime.*.cs partial declaration")
    return set(SET.findall(source))


def discover_runtime_partials(runtime_path):
    partials = {}
    for path in sorted(runtime_path.parent.glob("LuaXRuntime.*.cs")):
        if path.is_symlink() or not path.is_file():
            raise ValueError(f"{path.name}: expected a regular adjacent source file")
        source = path.read_bytes()
        partial_set_names(path.name, source)
        partials[path.name] = source
    return partials


def project_roots(source):
    declared = PROJECT_ROOT_DECL.findall(source)
    entries = PROJECT_ROOT.findall(source)
    if not declared or len(set(declared)) != len(declared) or sorted(declared) != sorted(name for name, _ in entries):
        raise ValueError("could not read all literal public SceneNode root property Type initializers")
    return dict(entries)


def documented_names(names_bytes):
    values = [line.strip() for line in names_bytes.decode("utf-8-sig").splitlines() if line.strip()]
    if not values or len(set(values)) != len(values) or any(not re.fullmatch(QUALIFIED, name) for name in values):
        raise ValueError("Luau names list must contain unique qualified identifiers, one per line")
    return set(values)


def probe_records(log_bytes, pattern, prefix):
    records = {}
    finished = False
    for line in log_bytes.decode("utf-8-sig").splitlines():
        if line.strip() == "Script finished.":
            finished = True
        if not line.startswith(prefix):
            continue
        match = pattern.fullmatch(line)
        if not match:
            raise ValueError(f"malformed {prefix} record")
        name, *fields = match.groups()
        value = fields[0] if fields else "observed"
        if name in records and records[name] != value:
            raise ValueError(f"conflicting {prefix} values for {name}")
        records[name] = value
    return records, finished


def listed(names):
    return {"count": len(names), "names": sorted(names)}


def name_overlap(expected, actual):
    return {"documented": listed(expected), "matched": listed(expected & actual),
            "unmatched": listed(expected - actual)}


def make_report(dump_bytes, runtime_bytes, names_bytes, library_log=None, service_log=None, project_bytes=None,
                runtime_partials=None):
    services, public_services, members = inventory(dump_bytes)
    recognized, roots, literals, set_names = runtime_names(runtime_bytes.decode("utf-8-sig"))
    partials = dict(sorted((runtime_partials or {}).items()))
    partial_names_by_file = {name: partial_set_names(name, data) for name, data in partials.items()}
    all_partial_names = set().union(*partial_names_by_file.values())
    documented = documented_names(names_bytes)
    member_report = {}
    for kind, names in {**members, "Function_or_Event": members["Function"] | members["Event"]}.items():
        member_report[kind] = {"unique_public_names": listed(names),
                               "quoted_literal_overlap": listed(names & literals),
                               "literal_set_overlap": listed(names & set_names),
                               "runtime_partial_literal_set_overlap": listed(names & all_partial_names),
                               "runtime_all_literal_set_overlap": listed(names & (set_names | all_partial_names)),
                               "partial_only_literal_set_overlap": listed(names & (all_partial_names - set_names)),
                               "partial_literal_set_overlap_by_file": {
                                   name: listed(names & partial_names) for name, partial_names in partial_names_by_file.items()
                               }}
    report = {
        "schema_version": 2,
        "input_sha256": {"api_dump": digest(dump_bytes), "runtime": digest(runtime_bytes), "luau_names": digest(names_bytes),
                         "runtime_partials": {name: digest(data) for name, data in partials.items()}},
        "services": {"tagged": listed(services), "resolve_service": listed(recognized),
                     "resolve_service_tagged_overlap": listed(recognized & services),
                     "nondeprecated_with_own_public_member": listed(public_services),
                     "resolve_service_public_overlap": listed(recognized & public_services),
                     "resolve_service_not_tagged": listed(recognized - services),
                     "tagged_not_in_resolve_service": listed(services - recognized),
                     "game_table_names": listed(roots), "game_table_names_tagged_overlap": listed(roots & services)},
        "members": member_report,
        "luau_documented_functions": listed(documented),
        "limitations": LIMITS,
    }
    if project_bytes is not None:
        persisted = project_roots(project_bytes.decode("utf-8-sig"))
        report["input_sha256"]["game_project"] = digest(project_bytes)
        report["persisted_roots"] = {"property_count": len(persisted), "property_types": dict(sorted(persisted.items())),
                                     "unique_types": listed(set(persisted.values())),
                                     "tagged_types": listed(set(persisted.values()) & services)}
    if library_log is not None:
        records, finished = probe_records(library_log, LIBRARY_PROBE, "PROBE:")
        observed = set(records)
        present = {name for name, kind in records.items() if kind == "function"}
        report["input_sha256"]["library_probe_log"] = digest(library_log)
        report["library_probe"] = {
            "script_finished_marker": finished,
            "documented_presence": name_overlap(documented, present),
            "documented_reported_nonfunction": {name: records[name] for name in sorted(documented & observed - present)},
            "unmeasured_documented_names": listed(documented - observed),
            "observed_names_not_in_documented_snapshot": listed(observed - documented),
        }
    if service_log is not None:
        records, finished = probe_records(service_log, SERVICE_PROBE, "SERVICE:")
        found = set(records)
        report["input_sha256"]["service_probe_log"] = digest(service_log)
        report["service_probe"] = {
            "script_finished_marker": finished, "observed": listed(found),
            "observed_tagged": listed(found & services), "tagged_unobserved": listed(services - found),
            "observed_public_services": listed(found & public_services),
            "observed_not_tagged": listed(found - services),
            "recognized_unobserved": listed(recognized - found),
        }
    return report


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("api_dump", type=Path, help="Local Roblox API dump JSON")
    parser.add_argument("luau_names", type=Path, help="Local documented function names, one per line")
    parser.add_argument("--runtime", type=Path, default=DEFAULT_RUNTIME)
    parser.add_argument("--main-only", action="store_true", help="Skip auto-discovery of adjacent LuaXRuntime.*.cs partial sources")
    parser.add_argument("--game-project", type=Path, default=DEFAULT_PROJECT)
    parser.add_argument("--library-probe", type=Path, help="Optional PROBE:name:type lines")
    parser.add_argument("--service-probe", type=Path, help="Optional SERVICE:name lines")
    args = parser.parse_args()
    try:
        report = make_report(args.api_dump.read_bytes(), args.runtime.read_bytes(), args.luau_names.read_bytes(),
                             args.library_probe.read_bytes() if args.library_probe else None,
                             args.service_probe.read_bytes() if args.service_probe else None,
                             args.game_project.read_bytes(),
                             {} if args.main_only else discover_runtime_partials(args.runtime))
    except (OSError, ValueError) as err:
        print(f"Runtime surface audit failed: {err}", file=sys.stderr)
        return 2
    print(json.dumps(report, indent=2))
    return 0


if __name__ == "__main__":
    sys.exit(main())
