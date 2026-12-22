import io
import os
import struct
from pathlib import Path
import tempfile
import unittest
from zipfile import ZipFile, ZIP_DEFLATED, ZIP_STORED

import package
from zip_metadata import write_bytes, write_file


class ZipMetadataTest(unittest.TestCase):
    def test_identical_payloads_ignoring_source_file_metadata(self):
        for compression in (ZIP_STORED, ZIP_DEFLATED):
            with self.subTest(compression=compression), tempfile.TemporaryDirectory() as work:
                root = Path(work)
                source = root / "payload"
                source.write_bytes(b"identical executable fixture bytes")
                outputs = []
                for i, (stamp, mode) in enumerate(((1700000000, 0o600), (1710000000, 0o755))):
                    os.utime(source, (stamp, stamp))
                    source.chmod(mode)
                    output = root / f"{i}.zip"
                    with ZipFile(output, "w", compression=compression) as archive:
                        write_file(archive, source, "Player.exe", 0o755)
                        write_bytes(archive, b"notice index fixture", "INDEX.txt")
                    with ZipFile(output) as archive:
                        self.assertIsNone(archive.testzip())
                        self.assertEqual(archive.getinfo("Player.exe").date_time, (1980, 1, 1, 0, 0, 0))
                        self.assertEqual((archive.getinfo("Player.exe").external_attr >> 16) & 0o777, 0o755)
                        self.assertEqual(archive.getinfo("INDEX.txt").compress_type, compression)
                        self.assertEqual(archive.read("Player.exe"), source.read_bytes())
                    outputs.append(output.read_bytes())
                self.assertEqual(*outputs)

    def test_outer_bundle_order_is_independent_of_directory_creation_order(self):
        image = bytearray(96)
        image[:2] = b"MZ"
        struct.pack_into("<I", image, 60, 64)
        image[64:70] = b"PE\0\0\x64\x86"
        struct.pack_into("<H", image, 86, 0x22)
        image[88:90] = b"\x0b\x02"
        source = io.BytesIO()
        with ZipFile(source, "w") as archive:
            archive.writestr("Buller-Studio-source/BullerStudio.csproj", "<Project/>")
        notices = io.BytesIO()
        with ZipFile(notices, "w") as archive:
            index = []
            for name, files in sorted(package.RUNTIME_PACKS.items()):
                versioned = f"{name}/8.0.23"
                index.append(versioned)
                for file in sorted(files):
                    member = f"packages/{versioned}/{file}"
                    archive.writestr(member, "fixture notice")
                    index.append(f"  Included: {member}")
            archive.writestr("INDEX.txt", "\n".join(index))
        payloads = {
            "BullerStudio.exe": image,
            "PlayerTemplate/BullerStudioPlayer.exe": image,
            "Source.zip": source.getvalue(),
            "LICENSE.txt": b"fixture license",
            "Start here.txt": b"fixture instructions",
            "Third-Party-Notices.zip": notices.getvalue(),
        }
        with tempfile.TemporaryDirectory() as work:
            folder = Path(work)
            outputs = []
            for index, paths in enumerate((list(payloads), list(reversed(payloads)))):
                root = folder / f"payload-{index}"
                for path in paths:
                    target = root / path
                    target.parent.mkdir(parents=True, exist_ok=True)
                    target.write_bytes(payloads[path])
                    os.utime(target, (1700000000 + index * 10000000,) * 2)
                output = folder / f"bundle-{index}.zip"
                package.main(root, output)
                with ZipFile(output) as archive:
                    self.assertEqual(archive.namelist(), [f"BullerStudio/{path}" for path in sorted(payloads)])
                outputs.append(output.read_bytes())
            self.assertEqual(*outputs)
