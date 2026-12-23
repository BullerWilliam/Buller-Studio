"""Map audited class registrations to traceable tests without claiming pass results."""

import argparse
import hashlib
import json
import re
from pathlib import Path
import sys

from instance_coverage import DEFAULT_RUNTIME, load_registry, make_report


ROOT = Path(__file__).resolve().parents[1]
DEFAULT_MANIFEST = Path(__file__).with_name("instance_test_evidence.json")


def repo_file(repo_root, name, suffix):
    if not isinstance(name, str) or not name or Path(name).is_absolute():
        raise ValueError(f"invalid repository-relative {suffix} path")
    path = (repo_root / name).resolve()
    if not path.is_relative_to(repo_root) or path.suffix != suffix or not path.is_file():
        raise ValueError(f"missing or invalid {suffix} path: {name}")
    return path


def test_index(manifest, repo_root, classes):
    if not isinstance(manifest, dict) or manifest.get("schema_version") != 1 or not isinstance(manifest.get("tests"), list):
        raise ValueError("evidence manifest needs schema_version 1 and a tests array")
    index = {name: [] for name in classes}
    seen_ids = set()
    for test in manifest["tests"]:
        if not isinstance(test, dict):
            raise ValueError("evidence test must be an object")
        test_id = test.get("id")
        if not isinstance(test_id, str) or not test_id.strip() or test_id in seen_ids:
            raise ValueError("evidence test IDs must be unique non-empty strings")
        seen_ids.add(test_id)
        platform = test.get("platform")
        if platform not in ("windows", "portable", "headless"):
            raise ValueError(f"{test_id}: invalid platform")
        project = repo_file(repo_root, test.get("project"), ".csproj")
        source = repo_file(repo_root, test.get("source"), ".cs")
        if source.parent != project.parent:
            raise ValueError(f"{test_id}: source must be in the test project directory")
        args = test.get("args", [])
        if not isinstance(args, list) or not all(isinstance(arg, str) and arg.strip() for arg in args):
            raise ValueError(f"{test_id}: args must be non-empty strings")
        coverage = test.get("coverage")
        if not isinstance(coverage, dict) or not coverage:
            raise ValueError(f"{test_id}: coverage must specify API class names and behaviors")
        headless = {}
        if platform == "headless":
            fixture = project.parent.name
            if (not re.fullmatch(r"[A-Za-z][A-Za-z0-9]*Smoke", fixture)
                or project.relative_to(repo_root).as_posix() != f"SmokeTests/{fixture}/{fixture}.csproj"
                or source.name != "Program.cs" or args):
                raise ValueError(f"{test_id}: invalid headless fixture path or arguments")
            base = "SmokeTests/HeadlessRuntimeSmoke"
            runner = repo_file(repo_root, f"{base}/run.sh", ".sh")
            harness = repo_file(repo_root, f"{base}/HeadlessRuntimeSmoke.csproj", ".csproj")
            adapters = repo_file(repo_root, f"{base}/PlatformAdapters.cs", ".cs")
            command = ["bash", runner.relative_to(repo_root).as_posix(), fixture]
            headless = {
                "harness_project": harness.relative_to(repo_root).as_posix(),
                "harness_project_sha256": hashlib.sha256(harness.read_bytes()).hexdigest(),
                "runner_sha256": hashlib.sha256(runner.read_bytes()).hexdigest(),
                "adapters_sha256": hashlib.sha256(adapters.read_bytes()).hexdigest(),
                "scope": "Production Lua runtime with headless platform adapters; not Windows UI or executable launch.",
            }
        else:
            command = ["dotnet", "run", "--project", project.relative_to(repo_root).as_posix(), "-c", "Release"]
            if args:
                command.extend(["--", *args])
        for name, behaviors in coverage.items():
            if name not in classes:
                raise ValueError(f"{test_id}: {name} is not registered and creatable in the audited snapshot")
            if not isinstance(behaviors, list) or not behaviors or not all(
                isinstance(behavior, str) and behavior.strip() for behavior in behaviors
            ) or len(set(behaviors)) != len(behaviors):
                raise ValueError(f"{test_id}: behaviors must be unique non-empty strings")
            index[name].append({
                "id": test_id,
                "platform": platform,
                "project": project.relative_to(repo_root).as_posix(),
                "source": source.relative_to(repo_root).as_posix(),
                "source_sha256": hashlib.sha256(source.read_bytes()).hexdigest(),
                "command": command,
                "behaviors": behaviors,
                **headless,
            })
    return index


def build_matrix(audit, tests, class_name=None):
    registered = set(audit["registered_creatable"])
    missing = set(audit["missing_creatable"])
    if class_name is not None and class_name not in registered | missing:
        raise ValueError(f"{class_name} is not a creatable API class in the audited snapshot")
    names = [class_name] if class_name is not None else sorted(registered | missing)
    rows = []
    for name in names:
        evidence = tests.get(name, [])
        rows.append({
            "class": name,
            "registration": "registered" if name in registered else "missing",
            "test_mapping": "mapped" if evidence else "unmapped",
            "execution": "not_run_by_this_tool",
            "tests": evidence,
        })
    return {
        "api_snapshot_sha256": audit["snapshot_sha256"],
        "note": "Mapped tests are not passing results or complete compatibility. Unmapped classes may have other tests.",
        "rows": rows,
    }


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("api_dump", type=Path)
    parser.add_argument("--manifest", type=Path, default=DEFAULT_MANIFEST)
    parser.add_argument("--class", dest="class_name", help="Show a single creatable API class")
    args = parser.parse_args()
    try:
        audit = make_report(args.api_dump.read_bytes(), load_registry(DEFAULT_RUNTIME))
        manifest = json.loads(args.manifest.read_text(encoding="utf-8"))
        tests = test_index(manifest, ROOT, set(audit["registered_creatable"]))
        matrix = build_matrix(audit, tests, args.class_name)
    except (OSError, ValueError) as error:
        print(f"Compatibility matrix failed: {error}", file=sys.stderr)
        return 2
    print(json.dumps(matrix, indent=2))
    return 0


if __name__ == "__main__":
    sys.exit(main())
