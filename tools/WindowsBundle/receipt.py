import argparse
import hashlib
import io
import json
import os
import re
import subprocess
import tempfile
from pathlib import Path
from zipfile import BadZipFile, ZipFile

from package import (verify_notices, verify_pe_stream, verify_regular_zip_members, verify_zip_member_headers,
                     verify_private_interpreter_notices, verify_luau_noise_notices)

EXECUTABLES = {
    "editor": "BullerStudio/BullerStudio.exe",
    "player": "BullerStudio/PlayerTemplate/BullerStudioPlayer.exe",
}
SOURCE = "BullerStudio/Source.zip"
START = "BullerStudio/Start here.txt"


def require(condition, message):
    if not condition:
        raise ValueError(message)


def digest(stream):
    return hashlib.file_digest(stream, "sha256").hexdigest()


def git(repo, *args):
    return subprocess.check_output(["git", "-C", str(repo), *args])


def verify(archive, repo, commit, tree, sha256):
    require(re.fullmatch(r"[a-f0-9]{40}", commit) is not None, "Expected a full lowercase Git commit SHA.")
    require(re.fullmatch(r"[a-f0-9]{40}", tree) is not None, "Expected a full lowercase Git tree SHA.")
    require(re.fullmatch(r"[a-f0-9]{64}", sha256) is not None, "Expected a lowercase archive SHA-256.")
    require(git(repo, "rev-parse", "--verify", commit + "^{commit}").decode().strip() == commit, "Commit does not match local Git.")
    require(git(repo, "rev-parse", "--verify", commit + "^{tree}").decode().strip() == tree, "Tree does not match local Git.")

    with archive.open("rb") as stream:
        actual = digest(stream)
        require(actual == sha256, "Archive SHA-256 mismatch.")
        size = stream.tell()
        stream.seek(0)
        with ZipFile(stream) as package:
            verify_regular_zip_members(package)
            paths = package.namelist()
            required = {SOURCE, START, "BullerStudio/LICENSE.txt", *EXECUTABLES.values()}
            optional = {"BullerStudio/Third-Party-Notices.zip"}
            require(len(paths) == len(set(paths)), "Duplicate bundle members.")
            require(required <= set(paths), "Bundle is missing required members.")
            require(set(paths) <= required | optional, "Unexpected bundle members.")
            require(package.testzip() is None, "Archive CRC verification failed.")
            if "BullerStudio/Third-Party-Notices.zip" in paths:
                verify_notices(io.BytesIO(package.read("BullerStudio/Third-Party-Notices.zip")))

            source = package.read(SOURCE)
            expected = git(repo, "archive", "--format=zip", "--prefix=Buller-Studio-source/", commit)
            with ZipFile(io.BytesIO(source)) as source_zip, ZipFile(io.BytesIO(expected)) as expected_zip:
                verify_zip_member_headers(source_zip)
                require(source_zip.comment == commit.encode(), "Source archive commit comment mismatch.")
                require(source_zip.testzip() is None, "Source archive CRC verification failed.")
                actual_names = source_zip.namelist()
                require(sorted(actual_names) == sorted(expected_zip.namelist()), "Source archive paths do not match the locally trusted commit.")
                for path in actual_names:
                    actual_info, expected_info = source_zip.getinfo(path), expected_zip.getinfo(path)
                    require(actual_info.create_system == expected_info.create_system
                            and (actual_info.external_attr & 0x18) == (expected_info.external_attr & 0x18),
                            f"Source archive platform metadata mismatch: {path}")
                    require((actual_info.external_attr >> 16) & 0o170111 == (expected_info.external_attr >> 16) & 0o170111,
                            f"Source archive mode mismatch: {path}")
                    with source_zip.open(path) as actual_file, expected_zip.open(path) as expected_file:
                        require(digest(actual_file) == digest(expected_file), f"Source archive bytes mismatch: {path}")
                notice_member = "BullerStudio/Third-Party-Notices.zip"
                verify_private_interpreter_notices(expected_zip, io.BytesIO(package.read(notice_member))
                                                   if notice_member in paths else None)
                verify_luau_noise_notices(expected_zip, io.BytesIO(package.read(notice_member))
                                          if notice_member in paths else None)
                license_path = "Buller-Studio-source/LICENSE"
                require(license_path in expected_zip.namelist(), "Trusted source license missing.")
                require(package.read("BullerStudio/LICENSE.txt") == expected_zip.read(license_path),
                        "Bundle license bytes mismatch.")
            lines = package.read(START).decode("utf-8").splitlines()
            rev_lines = [line for line in lines if line.startswith("Source revision: ")]
            require(rev_lines == [f"Source revision: {commit}"], "Start here source revision mismatch.")

            binaries = {}
            for name, member in EXECUTABLES.items():
                with package.open(member) as executable:
                    verify_pe_stream(executable, Path(member).name)
                    executable.seek(0)
                    binaries[name] = {"path": member, "size_bytes": package.getinfo(member).file_size, "sha256": digest(executable)}

    return {"schema_version": 1, "source": {"commit": commit, "tree": tree},
            "archive": {"name": archive.name, "size_bytes": size, "sha256": actual}, "binaries": binaries}


def write_receipt(archive, repo, commit, tree, sha256):
    result = verify(archive, repo, commit, tree, sha256)
    output = archive.with_suffix(archive.suffix + ".json")
    with tempfile.TemporaryDirectory(prefix=".buller-receipt-", dir=output.parent) as temp:
        stage = Path(temp) / "receipt.json"
        with stage.open("x", encoding="utf-8", newline="\n") as file:
            json.dump(result, file, indent=2, sort_keys=True)
            file.write("\n")
        os.link(stage, output)
    return output


def main():
    parser = argparse.ArgumentParser(description="Verify a trusted Buller Studio ZIP and write its adjacent release receipt.")
    parser.add_argument("archive", type=Path)
    parser.add_argument("--repo", type=Path, default=Path("."))
    parser.add_argument("--commit", required=True)
    parser.add_argument("--tree", required=True)
    parser.add_argument("--archive-sha256", required=True)
    args = parser.parse_args()
    try:
        print(write_receipt(args.archive, args.repo, args.commit, args.tree, args.archive_sha256))
    except (ValueError, OSError, BadZipFile, subprocess.SubprocessError) as error:
        parser.exit(1, f"{error}\n")


if __name__ == "__main__":
    main()
