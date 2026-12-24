from pathlib import Path
import tempfile
import unittest

import notices


class DeclaredPackageLicenseTest(unittest.TestCase):
    def setUp(self):
        work = tempfile.TemporaryDirectory()
        self.addCleanup(work.cleanup)
        self.root = Path(work.name)
        self.base = self.root / "example" / "1.0.0"
        self.base.mkdir(parents=True)
        self.key = "example/1.0.0"

    def spec(self, license_path):
        (self.base / "example.nuspec").write_text(
            f'<package><metadata><license type="file">{license_path}</license></metadata></package>',
            encoding="utf-8")

    def test_declared_license_must_exist_inside_package(self):
        outside = self.base.parent / "elsewhere.txt"
        outside.write_text("outside")
        (self.base / "LICENSE.txt").write_text("different top-level license")
        for path, error in (("missing.txt", FileNotFoundError),
                            ("", FileNotFoundError),
                            ("../elsewhere.txt", ValueError),
                            (str(outside), ValueError)):
            with self.subTest(path=path):
                self.spec(path)
                with self.assertRaisesRegex(error, "Declared package license"):
                    notices.notices([self.root], self.key)

    def test_existing_nested_license_and_root_notices_are_preserved(self):
        nested = self.base / "docs" / "custom.txt"
        nested.parent.mkdir()
        nested.write_bytes(b"declared license")
        root_notice = self.base / "NOTICE"
        root_notice.write_bytes(b"root notice")
        self.spec(r"docs\custom.txt")
        base, docs, _ = notices.notices([self.root], self.key)
        self.assertEqual(base, self.base)
        self.assertEqual(set(docs), {nested, root_notice})
        self.assertEqual(nested.read_bytes(), b"declared license")
