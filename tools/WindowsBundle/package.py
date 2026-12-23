import hashlib
import os
from pathlib import Path
import shutil
import struct
import sys
import tempfile
from zipfile import ZipFile, ZIP_STORED

from notices import RUNTIME_PACKS
from zip_metadata import write_file


def require(condition, message):
    if not condition:
        raise ValueError(message)


def digest(stream):
    return hashlib.file_digest(stream, "sha256").hexdigest()


def verify_pe_stream(stream, name):
    require(stream.read(2) == b"MZ", f"Missing MZ signature: {name}")
    stream.seek(60)
    offset = stream.read(4)
    require(len(offset) == 4, f"Truncated DOS header: {name}")
    stream.seek(struct.unpack("<I", offset)[0])
    require(stream.read(6) == b"PE\0\0\x64\x86", f"Not a Windows x64 executable: {name}")
    stream.seek(16, os.SEEK_CUR)
    flags = stream.read(2)
    require(len(flags) == 2, f"Truncated COFF header: {name}")
    characteristics = struct.unpack("<H", flags)[0]
    require(characteristics & 0x0002 and not characteristics & 0x2000,
            f"Not a runnable Windows executable image: {name}")
    require(stream.read(2) == b"\x0b\x02", f"Not PE32+: {name}")


def verify_pe(exe):
    with exe.open("rb") as stream:
        verify_pe_stream(stream, exe.name)

def check_output_space(root, names, directory):
    minimum = sum((root / name).stat().st_size for name in names)
    available = shutil.disk_usage(directory).free
    require(available >= minimum,
            f"Not enough space in {directory} to stage the ZIP: {available} bytes free, at least {minimum} payload bytes required before ZIP overhead.")


def verify_notices(path):
    with ZipFile(path) as archive:
        members = archive.namelist()
        require(len(members) == len(set(members)), "Duplicate member in notice archive")
        require(len(members) == len({name.casefold() for name in members}), "Case-insensitive member collision in notice archive")
        require(archive.testzip() is None, "Notice archive failed CRC verification")
        require("INDEX.txt" in members, "Notice index missing")
        for name in members:
            if name == "INDEX.txt":
                continue
            components = name.split("/")
            require(len(components) >= 4 and components[0] == "packages"
                    and all(part and not part.endswith((".", " ")) and "\\" not in part and ":" not in part
                            for part in components),
                    f"Noncanonical notice member: {name}")
        index = archive.read("INDEX.txt").decode("utf-8").splitlines()
        recorded = [line.removeprefix("  Included: ") for line in index if line.startswith("  Included: ")]
        require(len(recorded) == len(set(recorded)) and set(recorded) == set(members) - {"INDEX.txt"},
                "Notice inventory does not match archived files")
        for pack, required in RUNTIME_PACKS.items():
            versions = {line for line in index if line.startswith(f"{pack}/") and line.count("/") == 1}
            require(len(versions) == 1, f"Expected one runtime pack version in notice inventory: {pack}")
            versioned = f"packages/{versions.pop()}/"
            actual = {name.removeprefix(versioned).lower() for name in recorded
                      if name.startswith(versioned) and archive.getinfo(name).file_size > 0}
            require(required <= actual, f"Missing required runtime notices: {pack}")


def main(root, output):
    executables = {"BullerStudio.exe", "PlayerTemplate/BullerStudioPlayer.exe"}
    required = executables | {"Source.zip", "LICENSE.txt", "Start here.txt", "Third-Party-Notices.zip"}
    actual = {file.relative_to(root).as_posix() for file in root.rglob("*") if file.is_file()}
    require(actual == required, f"Unexpected package contents: {actual ^ required}")
    for name in executables:
        verify_pe(root / name)
    with ZipFile(root / "Source.zip") as source:
        require(source.testzip() is None, "Source archive failed CRC verification")
        require("Buller-Studio-source/BullerStudio.csproj" in source.namelist(), "Source project missing")
    verify_notices(root / "Third-Party-Notices.zip")
    output.parent.mkdir(parents=True, exist_ok=True)
    check_output_space(root, required, output.parent)
    with tempfile.TemporaryDirectory(prefix=".buller-bundle-", dir=output.parent) as temp:
        stage = Path(temp) / "bundle.zip"
        with ZipFile(stage, "w", compression=ZIP_STORED) as archive:
            for name in sorted(required):
                write_file(archive, root / name, f"BullerStudio/{name}", 0o755 if name in executables else 0o644)
        with ZipFile(stage) as archive:
            require(archive.testzip() is None, "Bundle failed CRC verification")
            for name in sorted(required):
                with archive.open(f"BullerStudio/{name}") as packaged, (root / name).open("rb") as source:
                    require(digest(packaged) == digest(source), f"Bundle bytes changed: {name}")
        os.link(stage, output)
    with output.open("rb") as file:
        print(f"{digest(file)}  {output} ({output.stat().st_size} bytes)")


if __name__ == "__main__":
    main(*(Path(value) for value in sys.argv[1:]))
