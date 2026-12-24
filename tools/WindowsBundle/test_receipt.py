import hashlib
import io
import json
from pathlib import Path
import subprocess
import struct
import stat
import shutil
import sys
import tempfile
import unittest
from unittest.mock import patch
import warnings
from zipfile import ZipFile, ZipInfo

import receipt
from pe_fixture import pe_fixture
from notices import RUNTIME_PACKS


class ReceiptTest(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.root = Path(self.temp.name)
        receipt.git(self.root, "init", "-q")
        (self.root / "fixture.txt").write_text("exact fixture", encoding="utf-8")
        (self.root / "LICENSE").write_text("fixture license", encoding="utf-8")
        receipt.git(self.root, "add", "fixture.txt", "LICENSE")
        receipt.git(self.root, "-c", "user.name=QA", "-c", "user.email=qa@users.noreply.github.com", "commit", "-qm", "Fixture")
        self.commit = receipt.git(self.root, "rev-parse", "HEAD").decode().strip()
        self.tree = receipt.git(self.root, "rev-parse", "HEAD^{tree}").decode().strip()
        self.archive = self.root / "fixture.zip"
        self.source = receipt.git(self.root, "archive", "--format=zip", "--prefix=Buller-Studio-source/", self.commit)
        self.make_package()

    @staticmethod
    def pe_fixture(name):
        return pe_fixture() + name.encode()

    def make_package(self, *, source=None, revision=None, duplicate=False, extra=None, notices=False, license_bytes=b"fixture license", bad_player=None):
        with ZipFile(self.archive, "w") as archive:
            archive.writestr(receipt.SOURCE, self.source if source is None else source)
            archive.writestr(receipt.START, f"Source revision: {revision or self.commit}\n")
            archive.writestr("BullerStudio/LICENSE.txt", license_bytes)
            if notices:
                archive.writestr("BullerStudio/Third-Party-Notices.zip", self.notice_zip() if notices is True else notices)
            if extra:
                archive.writestr(extra, "unexpected file")
            for name, path in receipt.EXECUTABLES.items():
                archive.writestr(path, bad_player if name == "player" and bad_player is not None else self.pe_fixture(name))
            if duplicate:
                archive.writestr(receipt.SOURCE, self.source)
        self.sha = hashlib.sha256(self.archive.read_bytes()).hexdigest()

    def notice_zip(self, *, omit_license=False):
        data = io.BytesIO()
        rows = []
        with ZipFile(data, "w") as archive:
            for name, required in RUNTIME_PACKS.items():
                versioned = f"{name}/8.0.23"
                rows.append(versioned)
                for file in sorted(required):
                    if omit_license and name == "microsoft.netcore.app.runtime.win-x64" and file == "license.txt":
                        continue
                    member = f"packages/{versioned}/{file}"
                    archive.writestr(member, "fixture notice")
                    rows.append(f"  Included: {member}")
            archive.writestr("INDEX.txt", "\n".join(rows))
        return data.getvalue()

    def test_private_interpreter_notices_match_tracked_source(self):
        tracked = Path(__file__).resolve().parents[2] / "third_party" / "wattle"
        target = self.root / "third_party" / "wattle"
        target.mkdir(parents=True)
        for name in ("package.nuspec", "LICENSE", "NOTICE"):
            shutil.copyfile(tracked / name, target / name)
        receipt.git(self.root, "add", "third_party")
        receipt.git(self.root, "-c", "user.name=QA", "-c", "user.email=qa@users.noreply.github.com", "commit", "-qm", "Private interpreter")
        self.commit = receipt.git(self.root, "rev-parse", "HEAD").decode().strip()
        self.tree = receipt.git(self.root, "rev-parse", "HEAD^{tree}").decode().strip()
        self.source = receipt.git(self.root, "archive", "--format=zip", "--prefix=Buller-Studio-source/", self.commit)
        for missing in (False, True):
            with self.subTest(missing=missing):
                self.make_package(notices=True if missing else False)
                with self.assertRaisesRegex(ValueError, "Private interpreter"):
                    receipt.verify(self.archive, self.root, self.commit, self.tree, self.sha)
                self.assertFalse(self.archive.with_suffix(".zip.json").exists())
        key = "wattlescript.interpreter.bullerstudio/1.0.0-buller.e3229a9.21bc8ef9"
        def private_notices(altered=None):
            data = io.BytesIO()
            with ZipFile(io.BytesIO(self.notice_zip())) as base, ZipFile(data, "w") as archive:
                rows = [base.read("INDEX.txt").decode(), key]
                for item in base.infolist():
                    if item.filename != "INDEX.txt":
                        archive.writestr(item, base.read(item))
                for name in ("LICENSE", "NOTICE"):
                    member = f"packages/{key}/{name}"
                    rows.append(f"  Included: {member}")
                    archive.writestr(member, b"altered" if altered == name else (target / name).read_bytes())
                archive.writestr("INDEX.txt", "\n".join(rows))
            return data.getvalue()
        for name in ("LICENSE", "NOTICE"):
            with self.subTest(altered=name):
                self.make_package(notices=private_notices(name))
                with self.assertRaisesRegex(ValueError, "Private interpreter"):
                    receipt.verify(self.archive, self.root, self.commit, self.tree, self.sha)
                self.assertFalse(self.archive.with_suffix(".zip.json").exists())
        self.make_package(notices=private_notices())
        self.assertTrue(self.write().is_file())

    def test_luau_noise_notices_match_tracked_source(self):
        from notices import LUAU_NOISE_SOURCE, LUAU_NOISE_NOTICE_DIR, LUAU_NOISE_NOTICE_KEY, LUAU_NOISE_NOTICE_FILES
        actual = Path(__file__).resolve().parents[2]
        for name in (LUAU_NOISE_SOURCE, *(f"{LUAU_NOISE_NOTICE_DIR}/{doc}" for doc in LUAU_NOISE_NOTICE_FILES)):
            target = self.root / name
            target.parent.mkdir(parents=True, exist_ok=True)
            shutil.copyfile(actual / name, target)
        receipt.git(self.root, "add", "Services", "third_party")
        receipt.git(self.root, "-c", "user.name=QA", "-c", "user.email=qa@users.noreply.github.com", "commit", "-qm", "Luau noise")
        self.commit = receipt.git(self.root, "rev-parse", "HEAD").decode().strip()
        self.tree = receipt.git(self.root, "rev-parse", "HEAD^{tree}").decode().strip()
        self.source = receipt.git(self.root, "archive", "--format=zip", "--prefix=Buller-Studio-source/", self.commit)
        for missing in (False, True):
            with self.subTest(missing=missing):
                self.make_package(notices=True if missing else False)
                with self.assertRaisesRegex(ValueError, "Luau noise"):
                    self.write()
                self.assertFalse(self.archive.with_suffix(".zip.json").exists())
        def adapted_notices(altered=None):
            data = io.BytesIO()
            with ZipFile(io.BytesIO(self.notice_zip())) as base, ZipFile(data, "w") as archive:
                rows = [base.read("INDEX.txt").decode(), LUAU_NOISE_NOTICE_KEY]
                for item in base.infolist():
                    if item.filename != "INDEX.txt":
                        archive.writestr(item, base.read(item))
                for name in LUAU_NOISE_NOTICE_FILES:
                    member = f"{LUAU_NOISE_NOTICE_KEY}/{name}"
                    rows.append(f"  Included: {member}")
                    archive.writestr(member, b"altered" if altered == name else (self.root / LUAU_NOISE_NOTICE_DIR / name).read_bytes())
                archive.writestr("INDEX.txt", "\n".join(rows))
            return data.getvalue()
        for name in LUAU_NOISE_NOTICE_FILES:
            with self.subTest(altered=name):
                self.make_package(notices=adapted_notices(name))
                with self.assertRaisesRegex(ValueError, f"Luau noise {name} differs"):
                    self.write()
                self.assertFalse(self.archive.with_suffix(".zip.json").exists())
        self.make_package(notices=adapted_notices())
        self.assertTrue(self.write().is_file())

    def test_notice_archive_is_verified_when_present(self):
        self.make_package(notices=self.notice_zip(omit_license=True))
        with self.assertRaisesRegex(ValueError, "Missing required runtime notices"):
            self.write()
        self.assertFalse(self.archive.with_suffix(".zip.json").exists())
        self.make_package(notices=True)
        self.assertTrue(self.write().is_file())

    def write(self, *, tree=None, sha=None):
        return receipt.write_receipt(self.archive, self.root, self.commit, tree or self.tree, sha or self.sha)

    def test_receipt_and_no_overwrite(self):
        output = self.write()
        first = output.read_bytes()
        value = json.loads(first)
        self.assertEqual(value["source"], {"commit": self.commit, "tree": self.tree})
        self.assertEqual(value["archive"]["sha256"], self.sha)
        self.assertEqual(value["binaries"]["player"]["sha256"], hashlib.sha256(self.pe_fixture("player")).hexdigest())
        self.assertEqual(value["binaries"]["editor"]["size_bytes"], len(self.pe_fixture("editor")))
        with self.assertRaises(FileExistsError):
            self.write()
        self.assertEqual(output.read_bytes(), first)
        self.assertEqual(hashlib.sha256(self.archive.read_bytes()).hexdigest(), self.sha)

    def test_receipt_rejects_non_executable_player(self):
        image = bytearray(self.pe_fixture("player"))
        struct.pack_into("<H", image, 86, 0x2022)
        for data, message in [(b"not an executable", "Missing MZ signature"), (bytes(image), "Not a runnable Windows executable image")]:
            with self.subTest(message=message):
                self.make_package(bad_player=data)
                with self.assertRaisesRegex(ValueError, message + ": BullerStudioPlayer.exe"):
                    receipt.verify(self.archive, self.root, self.commit, self.tree, self.sha)
                self.assertFalse(self.archive.with_suffix(".zip.json").exists())
        self.make_package()
        self.assertTrue(self.write().is_file())

    def test_interrupted_receipt_write_can_retry(self):
        def fail_after_partial_write(value, file, **kwargs):
            file.write('{"incomplete":')
            raise OSError("simulated full disk")

        output = self.archive.with_suffix(".zip.json")
        with patch.object(receipt.json, "dump", side_effect=fail_after_partial_write):
            with self.assertRaisesRegex(OSError, "simulated full disk"):
                self.write()
        self.assertFalse(output.exists())
        self.assertEqual(list(self.root.glob(".buller-receipt-*")), [])
        self.assertEqual(self.write(), output)
        self.assertEqual(json.loads(output.read_text())["archive"]["sha256"], self.sha)

    def test_mismatched_trusted_values(self):
        with self.assertRaisesRegex(ValueError, "SHA-256 mismatch"):
            self.write(sha="0" * 64)
        with self.assertRaisesRegex(ValueError, "Tree does not match"):
            self.write(tree="0" * 40)
        self.assertFalse(self.archive.with_suffix(".zip.json").exists())

    def test_outer_license_must_match_source(self):
        self.make_package(license_bytes=b"modified license")
        with self.assertRaisesRegex(ValueError, "Bundle license bytes mismatch"):
            self.write()
        self.assertFalse(self.archive.with_suffix(".zip.json").exists())
        self.make_package()
        self.assertTrue(self.write().is_file())

    def test_bad_revision_metadata(self):
        self.make_package(revision="0" * 40)
        with self.assertRaisesRegex(ValueError, "source revision mismatch"):
            self.write()

    def test_bad_source_even_with_matching_comment(self):
        altered = self.root / "altered.zip"
        with ZipFile(altered, "w") as source, ZipFile(io.BytesIO(self.source)) as expected:
            source.comment = self.commit.encode()
            for item in expected.infolist():
                source.writestr(item, b"modified" if not item.is_dir() else b"")
        self.make_package(source=altered.read_bytes())
        with self.assertRaisesRegex(ValueError, "Source archive bytes"):
            self.write()


    def test_cli_reports_malformed_zip_without_creating_receipt(self):
        for inner in (False, True):
            with self.subTest(inner=inner):
                if inner:
                    self.make_package(source=b"not a source ZIP")
                else:
                    self.archive.write_bytes(b"not a release ZIP")
                    self.sha = hashlib.sha256(self.archive.read_bytes()).hexdigest()
                result = subprocess.run(
                    [sys.executable, receipt.__file__, str(self.archive), "--repo", str(self.root),
                     "--commit", self.commit, "--tree", self.tree, "--archive-sha256", self.sha],
                    capture_output=True, text=True, check=False,
                )
                self.assertEqual(result.returncode, 1)
                self.assertEqual(result.stdout, "")
                self.assertIn("File is not a zip file", result.stderr)
                self.assertNotIn("Traceback", result.stderr)
                self.assertFalse(self.archive.with_suffix(".zip.json").exists())

    def test_nonregular_outer_members_rejected(self):
        for mode, dos in ((stat.S_IFLNK, 0), (stat.S_IFIFO, 0), (stat.S_IFDIR, 0), (stat.S_IFREG, 0x10)):
            with self.subTest(mode=mode, dos=dos):
                self.make_package()
                with ZipFile(self.archive) as source:
                    entries = [(item.filename, source.read(item)) for item in source.infolist()]
                with ZipFile(self.archive, "w") as archive:
                    for name, data in entries:
                        if name == receipt.EXECUTABLES["player"]:
                            item = ZipInfo(name)
                            item.create_system = 3
                            item.external_attr = ((mode | 0o755) << 16) | dos
                            archive.writestr(item, data)
                        else:
                            archive.writestr(name, data)
                self.sha = hashlib.sha256(self.archive.read_bytes()).hexdigest()
                with self.assertRaisesRegex(ValueError, "Nonregular ZIP member"):
                    receipt.verify(self.archive, self.root, self.commit, self.tree, self.sha)
                self.assertFalse(self.archive.with_suffix(".zip.json").exists())
        self.make_package()
        self.assertTrue(self.write().is_file())

    def test_source_metadata_matches_trusted_git_archive(self):
        for name, attr, system in (
            ("Buller-Studio-source/fixture.txt", 0x10, None),
            ("Buller-Studio-source/fixture.txt", 0x08, None),
            ("Buller-Studio-source/", 0, None),
            ("Buller-Studio-source/fixture.txt", None, 3),
        ):
            with self.subTest(name=name, attr=attr, system=system):
                data = io.BytesIO()
                with ZipFile(io.BytesIO(self.source)) as expected, ZipFile(data, "w") as source:
                    source.comment = expected.comment
                    for item in expected.infolist():
                        content = expected.read(item)
                        if item.filename == name:
                            if attr is not None:
                                item.external_attr = (item.external_attr & ~0x18) | attr
                            if system is not None:
                                item.create_system = system
                        source.writestr(item, content)
                self.make_package(source=data.getvalue())
                with self.assertRaisesRegex(ValueError, "Source archive platform metadata mismatch"):
                    receipt.verify(self.archive, self.root, self.commit, self.tree, self.sha)
                self.assertFalse(self.archive.with_suffix(".zip.json").exists())
        self.make_package()
        self.assertTrue(self.write().is_file())

    def test_exact_package_layout(self):
        for extra in ("BullerStudio/extra.dll", "../outside.exe", "BullerStudio/../extra.exe"):
            with self.subTest(extra=extra):
                self.make_package(extra=extra)
                with self.assertRaisesRegex(ValueError, "Unexpected bundle"):
                    self.write()
                self.assertFalse(self.archive.with_suffix(".zip.json").exists())
        with warnings.catch_warnings():
            warnings.simplefilter("ignore", UserWarning)
            self.make_package(duplicate=True)
        with self.assertRaisesRegex(ValueError, "Duplicate bundle"):
            self.write()
        self.make_package(notices=True)
        self.assertTrue(self.write().is_file())

    def test_rejects_local_crc_and_size_disagreement_without_data_descriptor(self):
        def modify(raw, offset):
            data = bytearray(raw)
            self.assertEqual(data[:4], b"PK\x03\x04")
            self.assertFalse(struct.unpack_from("<H", data, 6)[0] & 8)
            old = struct.unpack_from("<I", data, offset)[0]
            struct.pack_into("<I", data, offset, old ^ 1)
            return bytes(data)

        for layer in ("outer", "source", "notices"):
            for offset in (14, 18, 22):
                with self.subTest(layer=layer, offset=offset):
                    if layer == "outer":
                        self.make_package()
                        self.archive.write_bytes(modify(self.archive.read_bytes(), offset))
                        self.sha = hashlib.sha256(self.archive.read_bytes()).hexdigest()
                    elif layer == "source":
                        self.make_package(source=modify(self.source, offset))
                    else:
                        self.make_package(notices=modify(self.notice_zip(), offset))
                    with self.assertRaisesRegex(ValueError, "ZIP local CRC or size disagrees"):
                        receipt.verify(self.archive, self.root, self.commit, self.tree, self.sha)
                    self.assertFalse(self.archive.with_suffix(".zip.json").exists())
        self.make_package(notices=True)
        self.assertTrue(self.write().is_file())

    def test_rejects_data_outside_the_zip_envelope(self):
        def modify(raw, trailing):
            extra = b"untracked fixture bytes"
            return raw + extra if trailing else extra + raw

        for layer in ("outer", "source", "notices"):
            for trailing in (False, True):
                with self.subTest(layer=layer, trailing=trailing):
                    if layer == "outer":
                        self.make_package()
                        self.archive.write_bytes(modify(self.archive.read_bytes(), trailing))
                        self.sha = hashlib.sha256(self.archive.read_bytes()).hexdigest()
                    elif layer == "source":
                        self.make_package(source=modify(self.source, trailing))
                    else:
                        self.make_package(notices=modify(self.notice_zip(), trailing))
                    with self.assertRaisesRegex(ValueError, "Data outside ZIP envelope"):
                        receipt.verify(self.archive, self.root, self.commit, self.tree, self.sha)
                    self.assertFalse(self.archive.with_suffix(".zip.json").exists())
        self.make_package(notices=True)
        self.assertTrue(self.write().is_file())

    def test_accepts_correct_zip64_local_sizes_and_descriptor_streams(self):
        data = io.BytesIO()
        with ZipFile(data, "w") as archive:
            with archive.open("member.txt", "w", force_zip64=True) as member:
                member.write(b"fixture")
        with ZipFile(io.BytesIO(data.getvalue())) as archive:
            receipt.verify_zip_member_headers(archive)
            self.assertEqual(archive.read("member.txt"), b"fixture")
        class NonSeekable(io.BytesIO):
            def seek(self, *args):
                raise OSError("non-seekable")
        data = NonSeekable()
        with ZipFile(data, "w") as archive:
            archive.writestr("member.txt", b"fixture")
        with ZipFile(io.BytesIO(data.getvalue())) as archive:
            self.assertTrue(archive.getinfo("member.txt").flag_bits & 8)
            receipt.verify_zip_member_headers(archive)
            self.assertEqual(archive.read("member.txt"), b"fixture")

    def test_rejects_local_header_disagreeing_with_central_directory(self):
        def modify(raw, flags):
            data = bytearray(raw)
            self.assertEqual(data[:4], b"PK\x03\x04")
            offset = 6 if flags else 8
            old = struct.unpack_from("<H", data, offset)[0]
            struct.pack_into("<H", data, offset, old | 1 if flags else 99)
            return bytes(data)

        for layer in ("outer", "source", "notices"):
            for flags in (False, True):
                with self.subTest(layer=layer, flags=flags):
                    if layer == "outer":
                        self.make_package()
                        self.archive.write_bytes(modify(self.archive.read_bytes(), flags))
                        self.sha = hashlib.sha256(self.archive.read_bytes()).hexdigest()
                    elif layer == "source":
                        self.make_package(source=modify(self.source, flags))
                    else:
                        self.make_package(notices=modify(self.notice_zip(), flags))
                    with self.assertRaisesRegex(ValueError, "ZIP local header disagrees"):
                        receipt.verify(self.archive, self.root, self.commit, self.tree, self.sha)
                    self.assertFalse(self.archive.with_suffix(".zip.json").exists())
        self.make_package(notices=True)
        self.assertTrue(self.write().is_file())

    def test_cli_rejects_encrypted_or_unsupported_compression_in_all_layers(self):
        def modify(raw, encrypted):
            data = bytearray(raw)
            eocd = data.rfind(b"PK\x05\x06")
            central = struct.unpack_from("<I", data, eocd + 16)[0]
            self.assertEqual(data[:4], b"PK\x03\x04")
            self.assertEqual(data[central:central + 4], b"PK\x01\x02")
            for offset in (6, central + 8) if encrypted else (8, central + 10):
                value = struct.unpack_from("<H", data, offset)[0] | 1 if encrypted else 99
                struct.pack_into("<H", data, offset, value)
            return bytes(data)

        for layer in ("outer", "source", "notices"):
            for encrypted in (False, True):
                with self.subTest(layer=layer, encrypted=encrypted):
                    if layer == "outer":
                        self.make_package()
                        self.archive.write_bytes(modify(self.archive.read_bytes(), encrypted))
                        self.sha = hashlib.sha256(self.archive.read_bytes()).hexdigest()
                    elif layer == "source":
                        self.make_package(source=modify(self.source, encrypted))
                    else:
                        self.make_package(notices=modify(self.notice_zip(), encrypted))
                    result = subprocess.run(
                        [sys.executable, receipt.__file__, str(self.archive), "--repo", str(self.root),
                         "--commit", self.commit, "--tree", self.tree, "--archive-sha256", self.sha],
                        capture_output=True, text=True, check=False,
                    )
                    self.assertEqual(result.returncode, 1)
                    self.assertEqual(result.stdout, "")
                    expected = "Encrypted ZIP member" if encrypted else "Unsupported ZIP compression method"
                    self.assertIn(expected, result.stderr)
                    self.assertNotIn("Traceback", result.stderr)
                    self.assertFalse(self.archive.with_suffix(".zip.json").exists())

    def test_receipt_rejects_embedded_nul_names_in_all_archive_layers(self):
        def replace_name(raw, name):
            placeholder = (name + "!hidden").encode()
            self.assertEqual(raw.count(placeholder), 2)
            return raw.replace(placeholder, (name + "\x00hidden").encode())

        def rename_member(raw, name):
            modified = io.BytesIO()
            with ZipFile(io.BytesIO(raw)) as original, ZipFile(modified, "w") as archive:
                archive.comment = original.comment
                for item in original.infolist():
                    data = original.read(item)
                    if item.filename == name:
                        item.filename += "!hidden"
                    archive.writestr(item, data)
            return replace_name(modified.getvalue(), name)

        for layer in ("outer", "source", "notices"):
            with self.subTest(layer=layer):
                if layer == "outer":
                    self.make_package()
                    self.archive.write_bytes(rename_member(self.archive.read_bytes(), receipt.EXECUTABLES["player"]))
                    self.sha = hashlib.sha256(self.archive.read_bytes()).hexdigest()
                elif layer == "source":
                    self.make_package(source=rename_member(self.source, "Buller-Studio-source/fixture.txt"))
                else:
                    self.make_package(notices=rename_member(self.notice_zip(), "INDEX.txt"))
                with self.assertRaisesRegex(ValueError, "NUL in ZIP member name"):
                    receipt.verify(self.archive, self.root, self.commit, self.tree, self.sha)
                self.assertFalse(self.archive.with_suffix(".zip.json").exists())
        self.make_package(notices=True)
        self.assertTrue(self.write().is_file())


if __name__ == "__main__":
    unittest.main()
