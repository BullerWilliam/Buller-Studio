"""Generate and execute deterministic, offline LuaX presence probes from local snapshots."""
import argparse
import hashlib
import json
import os
from pathlib import Path
import re
import subprocess
import tarfile
import tempfile
from collections import Counter

from runtime_surface import documented_names, inventory, IDENT, QUALIFIED, EXCLUDED_MEMBER_TAGS
from instance_coverage import load_registry
import instance_constructor_probe
import instance_member_probe


MEMBER_COMMON_STATUSES = {
    "service_lookup_error", "service_nil", "service_not_table", "service_class_mismatch",
    "service_tag_mismatch", "member_lookup_error", "nil_raw",
}
MEMBER_KIND_STATUSES = {
    "Function": {"function", "wrong_type"},
    "Event": {"event_signal", "event_shape_only", "event_tag_without_connect", "wrong_type"},
}


def service_member_inventory(api_bytes):
    inventory(api_bytes)
    classes = json.loads(api_bytes)["Classes"]
    result = {}
    for service in classes:
        tags = service.get("Tags", [])
        if "Service" not in tags or "Deprecated" in tags:
            continue
        for member in service.get("Members", []):
            kind = member.get("MemberType")
            if kind not in MEMBER_KIND_STATUSES or member.get("Security") != "None" or (
                EXCLUDED_MEMBER_TAGS.intersection(member.get("Tags", []))
            ):
                continue
            owner, name = service["Name"], member["Name"]
            key = f"{owner}.{name}"
            if not re.fullmatch(IDENT, owner) or not re.fullmatch(IDENT, name) or key in result:
                raise ValueError(f"invalid or duplicate service member: {key}")
            result[key] = kind
    return dict(sorted(result.items()))


def service_member_fixture_source(expected):
    grouped = {}
    for key, kind in sorted(expected.items()):
        if not re.fullmatch(rf"{IDENT}\.{IDENT}", key) or kind not in MEMBER_KIND_STATUSES:
            raise ValueError(f"invalid service member probe inventory: {key}")
        owner, member = key.split(".")
        grouped.setdefault(owner, []).append("{" + json.dumps(member) + "," + json.dumps(kind) + "}")
    if not grouped:
        raise ValueError("empty service member probe inventory")
    groups = ",\n".join("{" + json.dumps(owner) + ",{" + ",".join(members) + "}}" for owner, members in grouped.items())
    body = "local groups={\n" + groups + "\n}\n" + '''
local getService=rawget(game,"GetService")
assert(type(getService)=="function","direct service lookup missing")
for _,group in ipairs(groups) do
    local owner=group[1]
    local ok,service=pcall(getService,game,owner)
    local reason
    if not ok then reason="service_lookup_error"
    elseif service==nil then reason="service_nil"
    elseif type(service)~="table" then reason="service_not_table"
    elseif rawget(service,"ClassName")~=owner then reason="service_class_mismatch"
    elseif typeof(service)~=owner then reason="service_tag_mismatch"
    end
    for _,entry in ipairs(group[2]) do
        local member,kind=entry[1],entry[2]
        local status=reason
        if not status then
            local access,result=pcall(function()
                local value=rawget(service,member)
                if value==nil then return "nil_raw" end
                if kind=="Function" then
                    return type(value)=="function" and "function" or "wrong_type"
                end
                local tagged=typeof(value)=="RBXScriptSignal"
                local shaped=type(value)=="table" and type(rawget(value,"Connect"))=="function"
                if tagged then return shaped and "event_signal" or "event_tag_without_connect" end
                return shaped and "event_shape_only" or "wrong_type"
            end)
            status=access and result or "member_lookup_error"
        end
        print("SERVICE_MEMBER:"..kind..":"..owner.."."..member..":"..status)
    end
end
'''
    return (
        'using BullerStudio.Models;\nusing BullerStudio.Services;\n'
        'var scene=new GameProject();\nvar lua=new GameScript {Source="""\n'
        + body + '\n"""};\nscene.Scripts.Add(lua);\n'
        'new LuaXRuntime(scene, output:Console.WriteLine).Run(lua.Id);\n'
    )


def parse_service_member_records(log, expected):
    records = {}
    finished = 0
    for line in log.splitlines():
        if line == "Script finished.":
            finished += 1
        if not line.startswith("SERVICE_MEMBER:"):
            continue
        match = re.fullmatch(rf"SERVICE_MEMBER:(Function|Event):({IDENT}\.{IDENT}):({IDENT})", line)
        if not match:
            raise ValueError("malformed service member record")
        kind, key, status = match.groups()
        if key in records or expected.get(key) != kind or status not in MEMBER_COMMON_STATUSES | MEMBER_KIND_STATUSES[kind]:
            raise ValueError(f"invalid, duplicate or unexpected service member record: {key} {kind} {status}")
        records[key] = status
    if finished != 1 or set(records) != set(expected):
        raise ValueError(f"incomplete service member probe: {len(records)}/{len(expected)} records, {finished} completion markers")
    return dict(sorted(records.items()))


def summarize_service_member_records(expected, records):
    summary = {}
    for kind, affirmative in (("Function", "function"), ("Event", "event_signal")):
        statuses = Counter(records[key] for key, member_kind in expected.items() if member_kind == kind)
        summary[kind] = {"count": sum(statuses.values()), "observed_count": statuses[affirmative],
                         "status_counts": dict(sorted(statuses.items()))}
    return summary


def fixture_source(names, kind):
    names = sorted(names)
    pattern = IDENT if kind == "service" else QUALIFIED
    if not names or len(set(names)) != len(names) or any(
        not re.fullmatch(pattern, name) for name in names
    ):
        raise ValueError(f"invalid {kind} inventory")
    if kind == "service":
        lines = [
            "local names = {" + ",".join(json.dumps(name) for name in names) + "}",
            'for _,name in ipairs(names) do',
            '    local ok,svc=pcall(function() return game:GetService(name) end)',
            '    if ok and svc then print("SERVICE:" .. name) else print("SERVICE_MISSING:" .. name) end',
            'end',
        ]
    else:
        lines = ["local ok,value"]
        for name in names:
            parts = name.split(".")
            prefixes = [".".join(parts[:i]) for i in range(1, len(parts) + 1)]
            expression = " and ".join(prefixes)
            lines.extend([
                f'ok,value=pcall(function() return type({expression}) end)',
                f'print("PROBE:{name}:" .. (ok and value or "error"))',
            ])
    body = "\n".join(lines)
    return (
        'using BullerStudio.Models;\nusing BullerStudio.Services;\n'
        'var scene=new GameProject();\nvar lua=new GameScript {Source="""\n'
        + body + '\n"""};\nscene.Scripts.Add(lua);\n'
        'new LuaXRuntime(scene, output:Console.WriteLine).Run(lua.Id);\n'
    )


def parse_records(log, expected, kind):
    records = {}
    finished = 0
    for line in log.splitlines():
        if line == "Script finished.":
            finished += 1
        if kind == "service":
            match = re.fullmatch(rf"(SERVICE|SERVICE_MISSING):({IDENT})", line)
            if match:
                key, value = match[2], "present" if match[1] == "SERVICE" else "missing"
            elif line.startswith(("SERVICE:", "SERVICE_MISSING:")):
                raise ValueError("malformed service probe record")
            else:
                continue
        else:
            match = re.fullmatch(rf"PROBE:({QUALIFIED}):({IDENT})", line)
            if match:
                key, value = match[1], match[2]
            elif line.startswith("PROBE:"):
                raise ValueError("malformed function probe record")
            else:
                continue
        if key in records or key not in expected:
            raise ValueError(f"duplicate or unexpected probe record: {key}")
        records[key] = value
    if finished != 1 or set(records) != set(expected):
        raise ValueError(f"incomplete {kind} probe: {len(records)}/{len(expected)} records, {finished} completion markers")
    return dict(sorted(records.items()))


def run(cmd, cwd, env=None, timeout=300):
    result = subprocess.run(cmd, cwd=cwd, env=env, text=True, capture_output=True, timeout=timeout)
    if result.returncode:
        raise RuntimeError(f"{cmd[0]} exited {result.returncode}:\n{result.stdout}\n{result.stderr}")
    return result.stdout


def execute(repo, revision, dotnet, api_path, names_path, service_members=False, instance_construction=False, instance_members=False):
    api_bytes, names_bytes = api_path.read_bytes(), names_path.read_bytes()
    services, _, _ = inventory(api_bytes)
    functions = documented_names(names_bytes)
    commit = run(["git", "rev-parse", "--verify", "--end-of-options", revision+"^{commit}"], repo).strip()
    tree = run(["git", "rev-parse", "--verify", commit+"^{tree}"], repo).strip()
    if not re.fullmatch(r"[a-f0-9]{40,64}", commit) or not re.fullmatch(r"[a-f0-9]{40,64}", tree):
        raise ValueError("unexpected Git object id")
    with tempfile.TemporaryDirectory(prefix="buller-coverage-") as tmp:
        base = Path(tmp)
        stage = base / "source"
        stage.mkdir()
        archive = base / "source.tar"
        with archive.open("wb") as stream:
            subprocess.run(["git", "archive", commit], cwd=repo, stdout=stream, check=True, timeout=120)
        with tarfile.open(archive) as source:
            members = source.getmembers()
            if any(not (m.isfile() or m.isdir()) for m in members):
                raise ValueError("source archive contains non-regular entries")
            source.extractall(stage, members=members, filter="data")
        package_dir = stage / "third_party" / "wattle"
        if not package_dir.is_dir():
            raise ValueError("bundled offline package source missing")
        env = os.environ.copy()
        env.update({
            "DOTNET_ROOT": str(dotnet.parent),
            "DOTNET_CLI_HOME": str(base / "cli"),
            "NUGET_PACKAGES": str(base / "packages"),
            "NUGET_HTTP_CACHE_PATH": str(base / "cache"),
            "DOTNET_CLI_TELEMETRY_OPTOUT": "1",
            "DOTNET_NOLOGO": "1",
            "DOTNET_SKIP_FIRST_TIME_EXPERIENCE": "1",
            "DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE": "true",
        })
        result = {
            "schema_version": 1,
            "commit": commit, "tree": tree,
            "api_dump_sha256": hashlib.sha256(api_bytes).hexdigest(),
            "luau_names_sha256": hashlib.sha256(names_bytes).hexdigest(),
            "dotnet_version": run([str(dotnet), "--version"], stage, env).strip(),
            "limits": "Presence only; functions are not called and service functionality is not tested.",
        }
        project = stage / "SmokeTests" / "HeadlessRuntimeSmoke" / "HeadlessRuntimeSmoke.csproj"
        fixtures = [
            ("service", services, "CoverageServiceProbe"),
            ("function", functions, "CoverageFunctionProbe"),
        ]
        if service_members:
            fixtures.append(("service_member", service_member_inventory(api_bytes), "CoverageServiceMemberProbe"))
        if instance_construction:
            fixtures.append(("instance_construction", instance_constructor_probe.eligible_inventory(api_bytes), "CoverageInstanceConstructorProbe"))
        if instance_members:
            fixtures.append(("instance_member", instance_member_probe.eligible_members(api_bytes), "CoverageInstanceMemberProbe"))
        for kind, expected, fixture in fixtures:
            fixture_dir = stage / "SmokeTests" / fixture
            fixture_dir.mkdir()
            if kind == "instance_construction":
                source = instance_constructor_probe.fixture_source(expected).encode()
            elif kind == "instance_member":
                source = instance_member_probe.fixture_source(expected).encode()
            else:
                source = (service_member_fixture_source(expected) if kind == "service_member" else fixture_source(expected, kind)).encode()
            (fixture_dir / "Program.cs").write_bytes(source)
            target = base / fixture
            run([str(dotnet), "restore", str(project), "--source", str(package_dir),
                 "-p:NuGetAudit=false", "-p:Fixture="+fixture, "--verbosity", "quiet"], stage, env)
            run([str(dotnet), "build", str(project), "-c", "Release", "--no-restore",
                 "-p:Fixture="+fixture, "-p:NuGetAudit=false", "-v:q", "-o", str(target)], stage, env)
            log = run([str(dotnet), str(target / ("Headless"+fixture+".dll"))], stage, env)
            if kind == "instance_member":
                owners, records = instance_member_probe.parse_records(log, expected)
                registered = load_registry(stage / "Services" / "LuaXRuntime.cs")
                result[kind] = {
                    "scope": "Own public Function/Event Class.Member pairs on official eligible creatable classes. Only fresh detached disposable local objects with matching raw ClassName/type and guarded Destroy call measured. Raw slots only; no candidate member or Connect invoked. Persistent scene unchanged. Constructor failures and dynamic/inherited members unmeasured, not proven unsupported.",
                    "fixture_sha256": hashlib.sha256(source).hexdigest(),
                    "summary": instance_member_probe.summarize(expected, owners, records, registered),
                    "owners": owners,
                    "records": {key: {"kind": expected[key], "status": status} for key, status in records.items()},
                    "log": log,
                }
                continue
            if kind == "instance_construction":
                records = instance_constructor_probe.parse_records(log, expected)
                registered = load_registry(stage / "Services" / "LuaXRuntime.cs")
                result[kind] = {
                    "scope": "Official eligible creatable names, same tag filter as instance_coverage. Fresh local GameProject. Observable success requires a returned table, matching ClassName and LuaX type tag, IsA(self/Instance), detached state and guarded Destroy call. Immediate documented superclass IsA separately measured. Persisted scene and scripts unchanged; internal cleanup, general inheritance, properties, events, behavior, rendering and native execution untested.",
                    "fixture_sha256": hashlib.sha256(source).hexdigest(),
                    "summary": instance_constructor_probe.summarize(expected, records, registered),
                    "records": {name: {"documented_superclass": expected[name], "registered": name in registered, **record}
                                for name, record in records.items()},
                    "log": log,
                }
                continue
            if kind == "service_member":
                records = parse_service_member_records(log, expected)
                result[kind] = {
                    "scope": "Own public Function/Event Class.Member pairs on nondeprecated Service-tagged classes. Matching raw ClassName and LuaX typeof tag required. Direct raw slots only; no service members or signal connections invoked. Unavailable services and dynamic/metatable members are unmeasured, not proven unsupported.",
                    "fixture_sha256": hashlib.sha256(source).hexdigest(),
                    "summary": summarize_service_member_records(expected, records),
                    "records": {key: {"kind": expected[key], "status": status} for key, status in records.items()},
                    "log": log,
                }
                continue
            records = parse_records(log, expected, kind)
            affirmative = "present" if kind == "service" else "function"
            result[kind] = {
                "count": len(expected), "observed_count": sum(v == affirmative for v in records.values()),
                "fixture_sha256": hashlib.sha256(source).hexdigest(),
                "records": records, "log": log,
            }
        return result


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--repo", type=Path, default=Path(__file__).resolve().parents[1])
    parser.add_argument("--revision", default="HEAD")
    parser.add_argument("--dotnet", type=Path, required=True, help="Local dotnet executable or SDK directory")
    parser.add_argument("--api-dump", type=Path, required=True)
    parser.add_argument("--luau-names", type=Path, required=True)
    parser.add_argument("--service-members", action="store_true", help="Additionally probe own public service method/event raw slots without invoking them")
    parser.add_argument("--instance-construction", action="store_true", help="Additionally test detached Instance.new identity and direct superclass in a disposable local scene")
    parser.add_argument("--instance-members", action="store_true", help="Additionally probe own public method/event raw slots on disposable detached instances")
    args = parser.parse_args()
    dotnet = args.dotnet.resolve()
    if dotnet.is_dir():
        dotnet /= "dotnet.exe" if os.name == "nt" else "dotnet"
    try:
        report = execute(args.repo.resolve(), args.revision, dotnet, args.api_dump.resolve(), args.luau_names.resolve(),
                         args.service_members, args.instance_construction, args.instance_members)
    except (ValueError, RuntimeError, OSError, subprocess.SubprocessError) as error:
        parser.exit(1, f"Coverage probe failed: {error}\n")
    print(json.dumps(report, indent=2, sort_keys=True))


if __name__ == "__main__":
    main()
