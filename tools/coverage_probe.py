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

from runtime_surface import documented_names, inventory, IDENT, QUALIFIED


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


def execute(repo, revision, dotnet, api_path, names_path):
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
        for kind, expected, fixture in (
            ("service", services, "CoverageServiceProbe"),
            ("function", functions, "CoverageFunctionProbe"),
        ):
            fixture_dir = stage / "SmokeTests" / fixture
            fixture_dir.mkdir()
            source = fixture_source(expected, kind).encode()
            (fixture_dir / "Program.cs").write_bytes(source)
            target = base / fixture
            run([str(dotnet), "restore", str(project), "--source", str(package_dir),
                 "-p:NuGetAudit=false", "-p:Fixture="+fixture, "--verbosity", "quiet"], stage, env)
            run([str(dotnet), "build", str(project), "-c", "Release", "--no-restore",
                 "-p:Fixture="+fixture, "-p:NuGetAudit=false", "-v:q", "-o", str(target)], stage, env)
            log = run([str(dotnet), str(target / ("Headless"+fixture+".dll"))], stage, env)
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
    args = parser.parse_args()
    dotnet = args.dotnet.resolve()
    if dotnet.is_dir():
        dotnet /= "dotnet.exe" if os.name == "nt" else "dotnet"
    try:
        report = execute(args.repo.resolve(), args.revision, dotnet, args.api_dump.resolve(), args.luau_names.resolve())
    except (ValueError, RuntimeError, OSError, subprocess.SubprocessError) as error:
        parser.exit(1, f"Coverage probe failed: {error}\n")
    print(json.dumps(report, indent=2, sort_keys=True))


if __name__ == "__main__":
    main()
