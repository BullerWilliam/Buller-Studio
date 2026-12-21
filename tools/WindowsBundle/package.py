import hashlib
import os
from pathlib import Path
import shutil
import struct
import sys
import tempfile
from zipfile import ZipFile, ZIP_STORED


def require(condition, message):
    if not condition:
        raise ValueError(message)


def digest(stream):
    return hashlib.file_digest(stream, "sha256").hexdigest()


def verify_pe(exe):
    with exe.open("rb") as stream:
        require(stream.read(2) == b"MZ", f"Missing MZ signature: {exe.name}")
        stream.seek(60)
        stream.seek(struct.unpack("<I", stream.read(4))[0])
        require(stream.read(6) == b"PE\0\0\x64\x86", f"Not a Windows x64 executable: {exe.name}")
        stream.seek(18, os.SEEK_CUR)
        require(stream.read(2) == b"\x0b\x02", f"Not PE32+: {exe.name}")


def check_output_space(root, names, directory):
    minimum = sum((root / name).stat().st_size for name in names)
    available = shutil.disk_usage(directory).free
    require(available >= minimum,
            f"Not enough space in {directory} to stage the ZIP: {available} bytes free, at least {minimum} payload bytes required before ZIP overhead.")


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
    with ZipFile(root / "Third-Party-Notices.zip") as notices:
        require(notices.testzip() is None, "Notice archive failed CRC verification")
        require("INDEX.txt" in notices.namelist(), "Notice index missing")
    output.parent.mkdir(parents=True, exist_ok=True)
    check_output_space(root, required, output.parent)
    with tempfile.TemporaryDirectory(prefix=".buller-bundle-", dir=output.parent) as temp:
        stage = Path(temp) / "bundle.zip"
        with ZipFile(stage, "w", compression=ZIP_STORED) as archive:
            for name in sorted(required):
                archive.write(root / name, f"BullerStudio/{name}")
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
