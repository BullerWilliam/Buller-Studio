"""Audit LuaX Instance.new registrations against a local Roblox API dump."""

import argparse
import hashlib
import json
from pathlib import Path
import re
import sys


DEFAULT_RUNTIME = Path(__file__).resolve().parents[1] / "Services" / "LuaXRuntime.cs"
NON_CREATABLE_TAGS = {"NotCreatable", "Service", "NotScriptable", "Abstract"}
REGISTRY = re.compile(
    r"private\s+static\s+readonly\s+HashSet<string>\s+CreatableClasses\s*"
    r"=\s*new\s*\(\s*StringComparer\.Ordinal\s*\)\s*\{([^{}]*)\}\s*;",
    re.S,
)
NAMES = re.compile(r'"([A-Za-z][A-Za-z0-9_]*)"')


def load_registry(path):
    source = path.read_text(encoding="utf-8-sig")
    match = REGISTRY.search(source)
    names = NAMES.findall(match.group(1)) if match else []
    if not match or not names or re.search(r"[^\s,]", NAMES.sub("", match.group(1))):
        raise ValueError("could not read the literal LuaX CreatableClasses registry")
    if len(set(names)) != len(names):
        raise ValueError("duplicate class in the LuaX CreatableClasses registry")
    return set(names)


def subclasses_of(superclasses, ancestor):
    if ancestor not in superclasses:
        raise ValueError(f"unknown API superclass {ancestor!r}; names are case-sensitive")
    parent = ancestor
    visited = set()
    while parent in superclasses:
        if parent in visited:
            raise ValueError(f"API superclass chain contains a cycle at {parent}")
        visited.add(parent)
        parent = superclasses[parent]
    if parent not in (None, "<<<ROOT>>>"):
        raise ValueError(f"API superclass {parent!r} is missing from the snapshot")

    results = {ancestor: True}

    def belongs(name):
        chain = []
        visited = set()
        while name not in results and name in superclasses:
            if name in visited:
                raise ValueError(f"API superclass chain contains a cycle at {name}")
            visited.add(name)
            chain.append(name)
            name = superclasses[name]
        if name not in results and name not in (None, "<<<ROOT>>>"):
            raise ValueError(f"API superclass {name!r} is missing from the snapshot")
        result = results.get(name, False)
        for entry in chain:
            results[entry] = result
        return result

    return {name for name in superclasses if belongs(name)}


def make_report(dump_bytes, registered, ancestor=None):
    dump = json.loads(dump_bytes)
    classes = dump.get("Classes") if isinstance(dump, dict) else None
    if not isinstance(classes, list) or not classes:
        raise ValueError("API dump needs a non-empty Classes array")
    seen = set()
    superclasses = {}
    eligible = set()
    excluded = {}
    deprecated = set()
    for entry in classes:
        name = entry.get("Name") if isinstance(entry, dict) else None
        if not isinstance(name, str) or not name or name in seen:
            raise ValueError("API Classes entries must have unique non-empty Name strings")
        tags = entry.get("Tags", [])
        if not isinstance(tags, list):
            raise ValueError(f"{name}: Tags should be an array")
        string_tags = {tag for tag in tags if isinstance(tag, str)}
        seen.add(name)
        superclass = entry.get("Superclass")
        if ancestor is not None and superclass is not None and (
            not isinstance(superclass, str) or not superclass
        ):
            raise ValueError(f"{name}: Superclass should be a non-empty string")
        superclasses[name] = superclass
        reasons = sorted(string_tags & NON_CREATABLE_TAGS)
        if reasons:
            excluded[name] = reasons
        else:
            eligible.add(name)
            if "Deprecated" in string_tags:
                deprecated.add(name)
    scoped = seen if ancestor is None else subclasses_of(superclasses, ancestor)
    eligible &= scoped
    deprecated &= scoped
    report = {
        "snapshot_sha256": hashlib.sha256(dump_bytes).hexdigest(),
        "api_creatable_count": len(eligible),
        "registered_creatable_count": len(registered & eligible),
        "registered_creatable": sorted(registered & eligible),
        "missing_creatable": sorted(eligible - registered),
        "deprecated_creatable": sorted(deprecated),
        "excluded_api": {name: excluded[name] for name in sorted(excluded.keys() & scoped)},
        "registered_but_excluded_api": sorted(registered & excluded.keys() & scoped),
        "registered_not_in_snapshot": sorted(registered - seen) if ancestor is None else [],
    }
    if ancestor is not None:
        report["scope"] = {"base_class": ancestor, "includes_base_class": True}
    return report


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("api_dump", type=Path, help="Local, version-pinned Roblox API JSON")
    parser.add_argument("--runtime", type=Path, default=DEFAULT_RUNTIME)
    parser.add_argument("--under", metavar="CLASS", help="Audit only the named API class and its descendants")
    parser.add_argument("--json", action="store_true", help="Report all class lists as JSON")
    args = parser.parse_args()
    try:
        report = make_report(args.api_dump.read_bytes(), load_registry(args.runtime), args.under)
    except (OSError, ValueError) as err:
        print(f"Coverage audit failed: {err}", file=sys.stderr)
        return 2
    if args.json:
        print(json.dumps(report, indent=2))
    else:
        if args.under is not None:
            print(f"Scope: {args.under} and its descendants in this API snapshot.")
        print(f"LuaX registers {report['registered_creatable_count']} of "
              f"{report['api_creatable_count']} API-creatable class names.")
        print("Registration is not evidence of working properties, rendering, inheritance, or events.")
        print(f"Snapshot SHA-256: {report['snapshot_sha256']}")
        keys = ["missing_creatable", "registered_but_excluded_api"]
        if args.under is None:
            keys.append("registered_not_in_snapshot")
        for key in keys:
            values = report[key]
            print(f"{key} ({len(values)}): {', '.join(values) or 'none'}")
        print(f"Excluded API classes: {len(report['excluded_api'])}; use --json for the tag breakdown.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
