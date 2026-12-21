import argparse
import json
import os
from pathlib import Path
import re
import tempfile

from notices import RUNTIME_PACKS, collect

VERSION = r"[0-9]+(?:\.[0-9]+){1,3}(?:[-+][A-Za-z0-9.-]+)*"


def build_info(editor, player, sdk, compiler, commit, tree):
    if re.fullmatch(VERSION, sdk) is None:
        raise ValueError("Invalid SDK version.")
    if re.fullmatch(VERSION + r"(?: \([a-f0-9]{7,40}\))?", compiler) is None:
        raise ValueError("Invalid compiler version.")
    if not all(re.fullmatch(r"[a-f0-9]{40}", value) for value in (commit, tree)):
        raise ValueError("Expected full lowercase Git commit and tree IDs.")
    _, editor_packages = collect(editor)
    _, player_packages = collect(player)
    if editor_packages != player_packages:
        raise ValueError("Editor and player resolved different Windows package sets.")
    packages, runtime_packs = {}, {}
    for item in sorted(editor_packages):
        if re.fullmatch(r"[a-z0-9][a-z0-9_.-]*/" + VERSION, item) is None:
            raise ValueError("Invalid restored package name or version.")
        name, version = item.split("/")
        target = runtime_packs if name in RUNTIME_PACKS else packages
        if name in target:
            raise ValueError("More than one version of a restored package.")
        target[name] = version
    return {
        "schema_version": 1,
        "source": {"commit": commit, "tree": tree},
        "target": "win-x64",
        "toolchain": {"dotnet_sdk": sdk, "roslyn_csharp": compiler},
        "runtime_packs": runtime_packs,
        "packages_with_runtime_assets": packages,
    }


def publish_adjacent(staged, output):
    with tempfile.TemporaryDirectory(prefix=".buller-build-info-", dir=output.parent) as temp:
        copy = Path(temp) / "build.json"
        copy.write_bytes(staged.read_bytes())
        os.link(copy, output)


def main():
    parser = argparse.ArgumentParser(description="Generate a public-field-only toolchain inventory for a Windows bundle.")
    actions = parser.add_subparsers(dest="action", required=True)
    collect_args = actions.add_parser("collect")
    for name in ("editor", "player", "staged"):
        collect_args.add_argument(name, type=Path)
    for name in ("sdk", "compiler", "commit", "tree"):
        collect_args.add_argument(name)
    publish_args = actions.add_parser("publish")
    publish_args.add_argument("staged", type=Path)
    publish_args.add_argument("output", type=Path)
    args = parser.parse_args()
    if args.action == "publish":
        publish_adjacent(args.staged, args.output)
        return
    info = build_info(args.editor, args.player, args.sdk, args.compiler, args.commit, args.tree)
    with args.staged.open("x", encoding="utf-8", newline="\n") as file:
        json.dump(info, file, indent=2, sort_keys=True)
        file.write("\n")


if __name__ == "__main__":
    main()
