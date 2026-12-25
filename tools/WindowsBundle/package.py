import hashlib
import re
import xml.etree.ElementTree as ET
import os
from pathlib import Path
import shutil
import struct
import stat
import sys
import tempfile
from zipfile import ZipFile, ZIP_STORED, ZIP_DEFLATED

from notices import (RUNTIME_PACKS, LUAU_NOISE_SOURCE, LUAU_NOISE_NOTICE_DIR,
                     LUAU_NOISE_NOTICE_KEY, LUAU_NOISE_NOTICE_FILES)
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
    pe_offset = struct.unpack("<I", offset)[0]
    require(pe_offset >= 64, f"Invalid PE header offset: {name}")
    stream.seek(pe_offset)
    require(stream.read(6) == b"PE\0\0\x64\x86", f"Not a Windows x64 executable: {name}")
    coff = stream.read(18)
    require(len(coff) == 18, f"Truncated COFF header: {name}")
    sections, _, _, _, optional_size, characteristics = struct.unpack("<HIIIHH", coff)
    require(characteristics & 0x0002 and not characteristics & 0x2000,
            f"Not a runnable Windows executable image: {name}")
    require(1 <= sections <= 96, f"Invalid PE section count: {name}")
    require(optional_size >= 112, f"Invalid PE32+ optional header size: {name}")
    optional = stream.read(optional_size)
    require(len(optional) == optional_size, f"Truncated optional header: {name}")
    require(optional[:2] == b"\x0b\x02", f"Not PE32+: {name}")
    directories = struct.unpack_from("<I", optional, 108)[0]
    require(directories <= (optional_size - 112) // 8, f"PE data directory count exceeds optional header: {name}")
    entry = struct.unpack_from("<I", optional, 16)[0]
    section_alignment, file_alignment = struct.unpack_from("<II", optional, 32)
    image_size, header_size = struct.unpack_from("<II", optional, 56)
    subsystem = struct.unpack_from("<H", optional, 68)[0]
    require(subsystem in (2, 3), f"Not a Windows desktop executable subsystem: {name}")
    require(512 <= file_alignment <= 65536 and not file_alignment & (file_alignment - 1)
            and section_alignment >= file_alignment
            and (section_alignment >= 4096 or section_alignment == file_alignment),
            f"Invalid PE section/file alignment: {name}")
    require(image_size >= header_size and image_size % section_alignment == 0,
            f"Invalid PE image size: {name}")
    table = stream.read(sections * 40)
    require(len(table) == sections * 40, f"Truncated section table: {name}")
    require(header_size >= stream.tell(), f"Invalid PE header size: {name}")
    require(header_size % file_alignment == 0, f"Invalid PE header alignment: {name}")
    stream.seek(0, os.SEEK_END)
    length = stream.tell()
    require(header_size <= length, f"Truncated PE headers: {name}")
    for index in range(min(directories, 15)):
        address, size = struct.unpack_from("<II", optional, 112 + index * 8)
        if size:
            if index == 4:
                require(address + size <= length, f"PE certificate directory extends outside file: {name}")
            else:
                require(address + size <= image_size, f"PE data directory extends outside image: {name}")
    entry_backed = False
    virtual_ranges = []
    raw_ranges = []
    for i in range(sections):
        _, virtual_size, virtual_address, raw_size, raw_offset, _, _, _, _, flags = struct.unpack_from(
            "<8sIIIIIIHHI", table, i * 40)
        require(virtual_address + max(virtual_size, raw_size) <= image_size,
                f"Section extends outside PE image: {name}")
        if max(virtual_size, raw_size):
            require(virtual_address % section_alignment == 0, f"Invalid section virtual alignment: {name}")
            require(virtual_address >= header_size, f"PE section overlaps image headers: {name}")
            virtual_ranges.append((virtual_address, virtual_address + max(virtual_size, raw_size)))
        if raw_size:
            require(raw_size % file_alignment == 0 and raw_offset % file_alignment == 0,
                    f"Invalid section raw alignment: {name}")
            raw_ranges.append((raw_offset, raw_offset + raw_size))
            require(raw_offset >= header_size, f"Invalid section payload offset: {name}")
            require(raw_offset + raw_size <= length, f"Truncated section payload: {name}")
        if (flags & 0x20000000 and entry
                and 0 <= entry - virtual_address < min(virtual_size or raw_size, raw_size)):
            entry_backed = True
    for ranges, kind in ((virtual_ranges, "virtual"), (raw_ranges, "raw")):
        ordered = sorted(ranges)
        require(all(start >= previous_end for (_, previous_end), (start, _) in zip(ordered, ordered[1:])),
                f"Overlapping PE {kind} sections: {name}")
    require(entry_backed, f"Entry point is not backed by executable section data: {name}")


def verify_pe(exe):
    with exe.open("rb") as stream:
        verify_pe_stream(stream, exe.name)

def check_output_space(root, names, directory):
    minimum = 22
    for name in names:
        encoded_name = f"BullerStudio/{name}".encode("utf-8")
        minimum += (root / name).stat().st_size + 30 + 46 + 2 * len(encoded_name)
    available = shutil.disk_usage(directory).free
    require(available >= minimum,
            f"Not enough space in {directory} to stage the ZIP: {available} bytes free, at least {minimum} ZIP bytes required.")


def local_zip_sizes(extra, uncompressed, compressed, name):
    sizes = [uncompressed, compressed]
    if 0xffffffff not in sizes:
        return sizes
    offset = 0
    zip64 = None
    while offset + 4 <= len(extra):
        kind, length = struct.unpack_from("<HH", extra, offset)
        offset += 4
        require(offset + length <= len(extra), f"Invalid ZIP local extra field: {name}")
        if kind == 1:
            require(zip64 is None, f"Duplicate ZIP local ZIP64 sizes: {name}")
            zip64 = extra[offset:offset + length]
        offset += length
    require(zip64 is not None, f"Missing ZIP local ZIP64 sizes: {name}")
    offset = 0
    for i, size in enumerate(sizes):
        if size == 0xffffffff:
            require(offset + 8 <= len(zip64), f"Truncated ZIP local ZIP64 sizes: {name}")
            sizes[i] = struct.unpack_from("<Q", zip64, offset)[0]
            offset += 8
    return sizes


def verify_zip_envelope(archive):
    members = archive.infolist()
    require(not members or min(member.header_offset for member in members) == 0,
            "Data outside ZIP envelope before first local header")
    position = archive.fp.tell()
    try:
        archive.fp.seek(-22 - len(archive.comment), os.SEEK_END)
        end = archive.fp.read(22)
        require(len(end) == 22 and end[:4] == b"PK\x05\x06"
                and struct.unpack_from("<H", end, 20)[0] == len(archive.comment),
                "Data outside ZIP envelope after end-of-central-directory")
    finally:
        archive.fp.seek(position)


def verify_zip_member_headers(archive):
    verify_zip_envelope(archive)
    for member in archive.infolist():
        require("\x00" not in member.orig_filename, f"NUL in ZIP member name: {member.orig_filename!r}")
        require(not member.flag_bits & 1, f"Encrypted ZIP member: {member.filename}")
        require(member.compress_type in (ZIP_STORED, ZIP_DEFLATED),
                f"Unsupported ZIP compression method {member.compress_type}: {member.filename}")
        position = archive.fp.tell()
        try:
            archive.fp.seek(member.header_offset)
            local = archive.fp.read(30)
            require(len(local) == 30 and local[:4] == b"PK\x03\x04",
                    f"Invalid ZIP local header: {member.filename}")
            flags, method = struct.unpack_from("<HH", local, 6)
            require(flags == member.flag_bits and method == member.compress_type,
                    f"ZIP local header disagrees with central directory: {member.filename}")
            name_length, extra_length = struct.unpack_from("<HH", local, 26)
            local_name = archive.fp.read(name_length)
            try:
                expected_name = member.orig_filename.encode("utf-8" if flags & 0x800 else "cp437")
            except UnicodeEncodeError:
                expected_name = None
            require(expected_name is not None and local_name == expected_name,
                    f"ZIP local header name disagrees with central directory: {member.filename}")
            if not flags & 8:
                crc, compressed, uncompressed = struct.unpack_from("<III", local, 14)
                extra = archive.fp.read(extra_length)
                require(len(extra) == extra_length, f"Truncated ZIP local extra field: {member.filename}")
                uncompressed, compressed = local_zip_sizes(extra, uncompressed, compressed, member.filename)
                require((crc, compressed, uncompressed) == (member.CRC, member.compress_size, member.file_size),
                        f"ZIP local CRC or size disagrees with central directory: {member.filename}")
        finally:
            archive.fp.seek(position)


def verify_regular_zip_members(archive):
    verify_zip_member_headers(archive)
    for member in archive.infolist():
        kind = stat.S_IFMT(member.external_attr >> 16)
        # Some ZIP writers omit Unix file type bits. Accept those regular-file
        # entries unless DOS directory or volume-label flags contradict them.
        require(kind in (0, stat.S_IFREG) and not member.is_dir()
                and not (member.external_attr & 0x18),
                f"Nonregular ZIP member: {member.filename}")


def windows_notice_component(part):
    stem = part.split(".", 1)[0].rstrip(" ").upper()
    devices = {"CON", "PRN", "AUX", "NUL", "CONIN$", "CONOUT$"}
    devices.update(prefix + digit for prefix in ("COM", "LPT") for digit in "123456789¹²³")
    return (bool(part) and not part.endswith((".", " "))
            and not any(ord(char) < 32 or char in '<>:"/\\|?*' for char in part)
            and stem not in devices)


def verify_notices(path):
    with ZipFile(path) as archive:
        verify_regular_zip_members(archive)
        members = archive.namelist()
        require(len(members) == len(set(members)), "Duplicate member in notice archive")
        require(len(members) == len({name.casefold() for name in members}), "Case-insensitive member collision in notice archive")
        require(archive.testzip() is None, "Notice archive failed CRC verification")
        require("INDEX.txt" in members, "Notice index missing")
        folded = {name.casefold() for name in members}
        for name in members:
            if name == "INDEX.txt":
                continue
            components = name.split("/")
            require(((len(components) >= 4 and components[0] == "packages")
                     or name in {f"{LUAU_NOISE_NOTICE_KEY}/{file}" for file in LUAU_NOISE_NOTICE_FILES})
                    and all(windows_notice_component(part) for part in components),
                    f"Noncanonical notice member: {name}")
            require(not any("/".join(components[:i]).casefold() in folded for i in range(1, len(components))),
                    f"File-directory collision in notice archive: {name}")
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


def verify_private_interpreter_notices(source, notice_path):
    prefix = "Buller-Studio-source/third_party/wattle/"
    spec_path = prefix + "package.nuspec"
    if spec_path not in source.namelist():
        return
    require(notice_path is not None, "Private interpreter requires a notice archive.")
    try:
        metadata = ET.fromstring(source.read(spec_path)).find("{*}metadata")
        package_id = metadata.findtext("{*}id").lower()
        version = metadata.findtext("{*}version").lower()
    except (ET.ParseError, AttributeError) as error:
        raise ValueError("Private interpreter package metadata is invalid.") from error
    require(package_id == "wattlescript.interpreter.bullerstudio"
            and re.fullmatch(r"[a-z0-9][a-z0-9.-]*", version) is not None,
            "Private interpreter package identity is invalid.")
    key = f"{package_id}/{version}"
    with ZipFile(notice_path) as archive:
        rows = archive.read("INDEX.txt").decode("utf-8").splitlines()
        require(rows.count(key) == 1, "Private interpreter version missing from notice inventory.")
        for name in ("LICENSE", "NOTICE"):
            tracked = prefix + name
            included = f"packages/{key}/{name}"
            require(tracked in source.namelist() and included in archive.namelist(),
                    f"Private interpreter {name} missing.")
            expected = source.read(tracked)
            require(bool(expected) and archive.read(included) == expected,
                    f"Private interpreter {name} differs from tracked source.")


def verify_luau_noise_notices(source, notice_path):
    base = "Buller-Studio-source/"
    prefix = base + LUAU_NOISE_NOTICE_DIR + "/"
    names = set(source.namelist())
    if base + LUAU_NOISE_SOURCE not in names and not any(name.startswith(prefix) for name in names):
        return
    require(base + LUAU_NOISE_SOURCE in names, "Luau noise source missing.")
    require(notice_path is not None, "Luau noise requires a notice archive.")
    with ZipFile(notice_path) as archive:
        rows = archive.read("INDEX.txt").decode("utf-8").splitlines()
        require(rows.count(LUAU_NOISE_NOTICE_KEY) == 1, "Luau noise entry missing from notice inventory.")
        for name in LUAU_NOISE_NOTICE_FILES:
            tracked = prefix + name
            included = f"{LUAU_NOISE_NOTICE_KEY}/{name}"
            require(tracked in names and included in archive.namelist(), f"Luau noise {name} missing.")
            expected = source.read(tracked)
            require(bool(expected) and archive.read(included) == expected,
                    f"Luau noise {name} differs from tracked source.")


def main(root, output):
    executables = {"BullerStudio.exe", "PlayerTemplate/BullerStudioPlayer.exe"}
    required = executables | {"Source.zip", "LICENSE.txt", "Start here.txt", "Third-Party-Notices.zip"}
    require(not root.is_symlink(), f"Symbolic link in bundle staging: {root}")
    actual = set()
    for file in root.rglob("*"):
        require(not file.is_symlink(), f"Symbolic link in bundle staging: {file}")
        if file.is_file():
            actual.add(file.relative_to(root).as_posix())
    require(actual == required, f"Unexpected package contents: {actual ^ required}")
    for name in executables:
        verify_pe(root / name)
    with ZipFile(root / "Source.zip") as source:
        verify_zip_member_headers(source)
        require(source.testzip() is None, "Source archive failed CRC verification")
        require("Buller-Studio-source/BullerStudio.csproj" in source.namelist(), "Source project missing")
    verify_notices(root / "Third-Party-Notices.zip")
    with ZipFile(root / "Source.zip") as source:
        verify_private_interpreter_notices(source, root / "Third-Party-Notices.zip")
        verify_luau_noise_notices(source, root / "Third-Party-Notices.zip")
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
