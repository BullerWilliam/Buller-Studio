from io import BytesIO
from pathlib import Path
import struct
from types import SimpleNamespace
import tempfile
import unittest

import package
from pe_fixture import pe_fixture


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
        image = bytearray(pe_fixture())
        fixture = SimpleNamespace(name="BullerStudioPlayer.exe", open=lambda mode: BytesIO(image))
        struct.pack_into("<H", image, 86, 0x22)
        package.verify_pe(fixture)
        for flags in (0x0, 0x20, 0x2000, 0x2022):
            with self.subTest(flags=flags):
                struct.pack_into("<H", image, 86, flags)
                with self.assertRaisesRegex(ValueError, "Not a runnable Windows executable image: BullerStudioPlayer.exe"):
                    package.verify_pe(fixture)

    def test_rejects_truncated_headers_and_payload(self):
        image = pe_fixture()
        for data, reason in ((image[:90], "Truncated optional header"),
                             (image[:340], "Truncated section table"),
                             (image[:600], "Truncated section payload")):
            with self.subTest(reason=reason):
                with self.assertRaisesRegex(ValueError, reason):
                    package.verify_pe_stream(BytesIO(data), "Player.exe")

    def test_requires_backed_executable_entry_point(self):
        for offset, value, reason in (
            (70, 0, "Invalid PE section count"),
            (88 + 16, 0x3000, "Entry point"),
            (328 + 36, 0x40000040, "Entry point"),
        ):
            with self.subTest(reason=reason):
                image = bytearray(pe_fixture())
                struct.pack_into("<H" if offset == 70 else "<I", image, offset, value)
                with self.assertRaisesRegex(ValueError, reason):
                    package.verify_pe_stream(BytesIO(image), "Player.exe")


    def test_rejects_virtual_and_raw_section_overlaps(self):
        image = bytearray(pe_fixture()) + bytearray(512)
        struct.pack_into("<H", image, 70, 2)
        struct.pack_into("<I", image, 88 + 56, 12288)
        struct.pack_into("<8sIIIIIIHHI", image, 368, b".data", 512, 0x2000, 512, 1024, 0, 0, 0, 0, 0x40000040)
        package.verify_pe_stream(BytesIO(image), "Adjacent.exe")
        for offset, value, reason in ((368 + 12, 0x1000, "Overlapping PE virtual sections"),
                                      (368 + 20, 512, "Overlapping PE raw sections")):
            with self.subTest(reason=reason):
                invalid = bytearray(image)
                struct.pack_into("<I", invalid, offset, value)
                with self.assertRaisesRegex(ValueError, reason):
                    package.verify_pe_stream(BytesIO(invalid), "Player.exe")


    def test_requires_windows_desktop_subsystem_and_valid_image_extent(self):
        for offset, fmt, value, reason in (
            (88 + 68, "<H", 1, "Not a Windows desktop executable subsystem"),
            (88 + 68, "<H", 10, "Not a Windows desktop executable subsystem"),
            (88 + 32, "<I", 0, "Invalid PE section/file alignment"),
            (88 + 36, "<I", 513, "Invalid PE section/file alignment"),
            (88 + 56, "<I", 0, "Invalid PE image size"),
            (88 + 56, "<I", 8193, "Invalid PE image size"),
            (88 + 56, "<I", 4096, "Section extends outside PE image"),
        ):
            with self.subTest(offset=offset, value=value):
                image = bytearray(pe_fixture())
                struct.pack_into(fmt, image, offset, value)
                with self.assertRaisesRegex(ValueError, reason):
                    package.verify_pe_stream(BytesIO(image), "Player.exe")
        image = bytearray(pe_fixture())
        struct.pack_into("<H", image, 88 + 68, 3)
        package.verify_pe_stream(BytesIO(image), "Console.exe")

    def test_requires_file_and_section_address_alignment(self):
        for offset, value, reason in (
            (88 + 60, 400, "Invalid PE header alignment"),
            (328 + 16, 511, "Invalid section raw alignment"),
            (328 + 12, 0x1001, "Invalid section virtual alignment"),
            (328 + 20, 513, "Invalid section raw alignment"),
        ):
            with self.subTest(offset=offset):
                image = bytearray(pe_fixture()) + bytearray(512)
                struct.pack_into("<I", image, offset, value)
                if offset == 328 + 12:
                    struct.pack_into("<I", image, 88 + 16, value)
                with self.assertRaisesRegex(ValueError, reason):
                    package.verify_pe_stream(BytesIO(image), "Player.exe")
        image = bytearray(pe_fixture())
        struct.pack_into("<I", image, 328 + 8, 511)
        package.verify_pe_stream(BytesIO(image), "RawPadding.exe")

    def test_requires_data_directories_to_fit_in_optional_header(self):
        image = bytearray(pe_fixture())
        struct.pack_into("<I", image, 88 + 108, 16)
        package.verify_pe_stream(BytesIO(image), "Player.exe")
        for count in (17, 0xffffffff):
            with self.subTest(count=count):
                struct.pack_into("<I", image, 88 + 108, count)
                with self.assertRaisesRegex(ValueError, "PE data directory count"):
                    package.verify_pe_stream(BytesIO(image), "Player.exe")

    def test_requires_mapped_sections_not_to_overlap_image_headers(self):
        image = bytearray(pe_fixture())
        struct.pack_into("<I", image, 328 + 12, 0)
        struct.pack_into("<I", image, 88 + 16, 16)
        with self.assertRaisesRegex(ValueError, "PE section overlaps image headers"):
            package.verify_pe_stream(BytesIO(image), "Player.exe")
        struct.pack_into("<I", image, 88 + 32, 512)
        struct.pack_into("<I", image, 88 + 56, 1024)
        struct.pack_into("<I", image, 328 + 12, 512)
        struct.pack_into("<I", image, 88 + 16, 512)
        package.verify_pe_stream(BytesIO(image), "AdjacentToHeaders.exe")

    def test_requires_data_directory_extents_to_fit_image_or_file(self):
        for index, address, size, reason in (
            (1, 0x1ff0, 32, "PE data directory extends outside image"),
            (4, 1016, 16, "PE certificate directory extends outside file"),
        ):
            with self.subTest(index=index):
                image = bytearray(pe_fixture())
                struct.pack_into("<I", image, 88 + 108, 16)
                struct.pack_into("<II", image, 88 + 112 + index * 8, address, size)
                with self.assertRaisesRegex(ValueError, reason):
                    package.verify_pe_stream(BytesIO(image), "Player.exe")
        image = bytearray(pe_fixture()) + bytearray(8192)
        struct.pack_into("<I", image, 88 + 108, 16)
        struct.pack_into("<II", image, 88 + 112 + 8, 4096, 16)
        struct.pack_into("<II", image, 88 + 112 + 4 * 8, 8192, 16)
        package.verify_pe_stream(BytesIO(image), "FileOffsetCertificate.exe")
