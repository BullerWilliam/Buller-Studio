import json
from pathlib import Path
import re
import sys
import xml.etree.ElementTree as ET
from zipfile import ZipFile, ZIP_DEFLATED

from zip_metadata import write_bytes, write_file


RUNTIME_PACKS = {
    "microsoft.netcore.app.host.win-x64": {"license.txt", "third-party-notices.txt"},
    "microsoft.netcore.app.runtime.win-x64": {"license.txt", "third-party-notices.txt"},
    "microsoft.windowsdesktop.app.runtime.win-x64": {"license"},
}


LUAU_NOISE_SOURCE = "Services/LuaXMathNoise.cs"
LUAU_NOISE_NOTICE_DIR = "third_party/luau-noise"
LUAU_NOISE_NOTICE_KEY = "source/luau-noise"
LUAU_NOISE_NOTICE_FILES = ("LICENSE", "NOTICE")


def write_luau_noise_notices(archive, index, root):
    directory = root / LUAU_NOISE_NOTICE_DIR
    if not ((root / LUAU_NOISE_SOURCE).exists() or directory.exists()):
        return
    if directory.is_symlink() or not (root / LUAU_NOISE_SOURCE).is_file():
        raise ValueError("Luau noise source or notice directory is invalid.")
    documents = [directory / name for name in LUAU_NOISE_NOTICE_FILES]
    for document in documents:
        if document.is_symlink() or not document.is_file() or document.stat().st_size == 0:
            raise ValueError(f"Luau noise {document.name} missing or invalid.")
    index.extend((LUAU_NOISE_NOTICE_KEY, "  Source adaptation: Luau VM (MIT)."))
    for document in documents:
        path = f"{LUAU_NOISE_NOTICE_KEY}/{document.name}"
        write_file(archive, document, path)
        index.append(f"  Included: {path}")
    index.append("")


def local_name(element):
    return element.tag.rsplit("}", 1)[-1]


def collect(assets):
    data = json.loads(assets.read_text(encoding="utf-8-sig"))
    resolved = set()
    for target, libraries in data["targets"].items():
        if target.endswith("/win-x64"):
            for key, entry in libraries.items():
                if entry.get("type") == "package" and any(entry.get(k) for k in ("runtime", "native", "runtimeTargets")):
                    resolved.add(key.lower())
    selected_runtime = set()
    for framework in data["project"]["frameworks"].values():
        for dep in framework.get("downloadDependencies", []):
            name = dep["name"].lower()
            if name in RUNTIME_PACKS:
                exact = re.fullmatch(r"\[([^,]+),\s*\1\]", dep["version"])
                if not exact:
                    raise ValueError(f"Expected exact runtime pack version: {dep}")
                resolved.add(f"{name}/{exact[1]}")
                selected_runtime.add(name)
    if selected_runtime != RUNTIME_PACKS.keys():
        raise ValueError(f"Missing Windows runtime packs in restore metadata: {RUNTIME_PACKS.keys() - selected_runtime}")
    return data["packageFolders"], resolved


def notices(root, key):
    package, version = key.split("/")
    bases = [Path(folder) / package / version for folder in root]
    base = next((path for path in bases if (path / f"{package}.nuspec").is_file()), None)
    if base is None:
        raise FileNotFoundError(f"Restored package metadata not found for {key}")
    spec = base / f"{package}.nuspec"
    metadata = next(child for child in ET.parse(spec).getroot() if local_name(child) == "metadata")
    fields = {local_name(child): child for child in metadata}
    docs = {p for p in base.iterdir() if p.is_file() and re.match(r"^(licen[sc]e|copying|notice|third[ _-]*party|dotnet_library_license)", p.name, re.I)}
    license_field = fields.get("license")
    if license_field is not None and license_field.get("type") == "file":
        path = (base / (license_field.text or "").replace("\\", "/")).resolve()
        if path.is_file() and path.is_relative_to(base.resolve()):
            docs.add(path)
    if not RUNTIME_PACKS.get(package, set()) <= {d.name.lower() for d in docs}:
        raise FileNotFoundError(f"Expected runtime license/notice files not found in {key}")
    description = []
    for name in ("license", "licenseUrl", "projectUrl", "repository"):
        if (field := fields.get(name)) is not None:
            value = " ".join((field.text or "").split())
            attrs = ", ".join(f"{attr}={val}" for attr, val in sorted(field.attrib.items()))
            description.append(f"{name}: {value}{' (' + attrs + ')' if attrs else ''}".rstrip())
    return base, sorted(docs), description


def main(editor, player, output):
    editor_folders, editor_packages = collect(editor)
    player_folders, player_packages = collect(player)
    if editor_packages != player_packages:
        raise ValueError("Editor and player dependency sets differ; inspect both before packaging.")
    index = [
        "Buller Studio dependency license and notice inventory",
        "",
        "This lists restored Windows runtime packs, packages with runtime assets and source adaptations.",
        "Files are copied verbatim from matching NuGet package versions or tracked source notices, not synthesized.",
        "Metadata is also listed when a package did not include a matching notice file.",
        "The inventory is not a legal compliance determination or a manifest of every bundled binary.",
        "",
    ]
    with ZipFile(output, "x", compression=ZIP_DEFLATED) as archive:
        for key in sorted(editor_packages):
            base, docs, description = notices(editor_folders | player_folders, key)
            if key == "wattlescript.interpreter.bullerstudio/1.0.0-buller.e3229a9.21bc8ef9":
                index.extend((key, "  Private local package; not published on NuGet.org.",
                              "  Upstream source: https://github.com/WattleScript/wattlescript/tree/e3229a9fd05f91fe73c442b3f1c5796c6c5e4ac7"))
            else:
                index.extend((key, f"  NuGet package: https://www.nuget.org/packages/{key}"))
            index.extend(f"  {line}" for line in description)
            copied = []
            for doc in docs:
                relative = doc.relative_to(base.resolve() if doc.is_absolute() else base)
                write_file(archive, doc, filename := f"packages/{key}/{relative.as_posix()}")
                copied.append(filename)
            index.extend(f"  Included: {path}" for path in copied)
            if not copied:
                index.append("  No matching license or notice file shipped by this package.")
            index.append("")
        write_luau_noise_notices(archive, index, Path(__file__).resolve().parents[2])
        write_bytes(archive, "\n".join(index).encode("utf-8"), "INDEX.txt")


if __name__ == "__main__":
    main(*(Path(value) for value in sys.argv[1:]))
