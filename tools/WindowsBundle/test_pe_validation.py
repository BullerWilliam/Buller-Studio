from pathlib import Path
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
