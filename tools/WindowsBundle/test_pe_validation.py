from io import BytesIO
from pathlib import Path
import struct
from types import SimpleNamespace
import tempfile
import unittest

import package


class PeValidationTest(unittest.TestCase):
    def test_truncated_dos_header_reports_which_executable_failed(self):
        with tempfile.TemporaryDirectory() as work:
            exe = Path(work) / "BullerStudioPlayer.exe"
            for length in (2, 60, 63):
                with self.subTest(length=length):
                    exe.write_bytes(b"MZ" + bytes(length - 2))
                    with self.assertRaisesRegex(ValueError, "Truncated DOS header: BullerStudioPlayer.exe"):
                        package.verify_pe(exe)


    def test_requires_executable_image_and_rejects_dll(self):
        image = bytearray(96)
        image[:2] = b"MZ"
        struct.pack_into("<I", image, 60, 64)
        image[64:70] = b"PE\0\0\x64\x86"
        image[88:90] = b"\x0b\x02"
        fixture = SimpleNamespace(name="BullerStudioPlayer.exe", open=lambda mode: BytesIO(image))
        struct.pack_into("<H", image, 86, 0x22)
        package.verify_pe(fixture)
        for flags in (0x0, 0x20, 0x2000, 0x2022):
            with self.subTest(flags=flags):
                struct.pack_into("<H", image, 86, flags)
                with self.assertRaisesRegex(ValueError, "Not a runnable Windows executable image: BullerStudioPlayer.exe"):
                    package.verify_pe(fixture)
