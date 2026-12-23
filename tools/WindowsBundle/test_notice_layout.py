from pathlib import Path
import tempfile
import stat
import unittest
from zipfile import ZipFile, ZipInfo

import package


class NoticeLayoutTest(unittest.TestCase):
    def setUp(self):
        work = tempfile.TemporaryDirectory()
        self.addCleanup(work.cleanup)
        self.archive = Path(work.name) / "notices.zip"

    def make_archive(self, *, omit=None, mismatch=False, alias=False, extra_member=None):
        rows = []
        with ZipFile(self.archive, "w") as archive:
            for package_name, required in package.RUNTIME_PACKS.items():
                versioned = f"{package_name}/8.0.23"
                rows.append(versioned)
                for name in sorted(required):
                    member = f"packages/{versioned}/{name}"
                    if member == omit:
                        continue
                    rows.append(f"  Included: {member}")
                    archive.writestr(member, "fixture notice")
            if alias:
                member = "packages/microsoft.netcore.app.runtime.win-x64/8.0.23/LICENSE.TXT"
                rows.append(f"  Included: {member}")
                archive.writestr(member, "case alias")
            if extra_member is not None:
                rows.append(f"  Included: {extra_member}")
                archive.writestr(extra_member, "fixture notice")
            if mismatch:
                rows.append("  Included: packages/extra/1.0/NOTICES")
            archive.writestr("INDEX.txt", "\n".join(rows))

    def test_index_only_rejected(self):
        with ZipFile(self.archive, "w") as archive:
            archive.writestr("INDEX.txt", "inventory without any versioned runtime files")
        with self.assertRaisesRegex(ValueError, "Expected one runtime pack version"):
            package.verify_notices(self.archive)

    def test_missing_runtime_pair_rejected(self):
        self.make_archive(omit="packages/microsoft.netcore.app.runtime.win-x64/8.0.23/license.txt")
        with self.assertRaisesRegex(ValueError, "Missing required runtime notices"):
            package.verify_notices(self.archive)

    def test_mismatched_inventory_rejected(self):
        self.make_archive(mismatch=True)
        with self.assertRaisesRegex(ValueError, "inventory does not match"):
            package.verify_notices(self.archive)

    def test_case_insensitive_license_alias_rejected(self):
        self.make_archive(alias=True)
        with self.assertRaisesRegex(ValueError, "Case-insensitive member collision"):
            package.verify_notices(self.archive)

    def test_noncanonical_notice_member_rejected(self):
        for member in ("packages/extra/1.0/./NOTICE", "packages/extra/1.0//NOTICE"):
            with self.subTest(member=member):
                self.make_archive(extra_member=member)
                with self.assertRaisesRegex(ValueError, "Noncanonical notice member"):
                    package.verify_notices(self.archive)

    def test_windows_unsafe_notice_names_rejected(self):
        for suffix in ("NUL.txt", "aux/NOTICE", "COM1/LICENSE", "LPT².txt", "NOTI?CE.txt", "notice|bad", "bad<name>", "bad\x01name"):
            with self.subTest(suffix=suffix):
                self.make_archive(extra_member=f"packages/extra/1.0/{suffix}")
                with self.assertRaisesRegex(ValueError, "Noncanonical notice member"):
                    package.verify_notices(self.archive)

    def test_file_directory_conflict_rejected(self):
        self.make_archive(extra_member="packages/Microsoft.NETCore.App.Runtime.win-x64/8.0.23/LICENSE.txt/NOTICE")
        with self.assertRaisesRegex(ValueError, "File-directory collision"):
            package.verify_notices(self.archive)

    def test_nonregular_notice_members_rejected(self):
        for mode in (stat.S_IFLNK, stat.S_IFIFO, stat.S_IFDIR):
            with self.subTest(mode=mode):
                self.make_archive()
                with ZipFile(self.archive) as source:
                    entries = [(item.filename, source.read(item)) for item in source.infolist()]
                with ZipFile(self.archive, "w") as archive:
                    for name, data in entries:
                        if name == "INDEX.txt":
                            item = ZipInfo(name)
                            item.create_system = 3
                            item.external_attr = (mode | 0o644) << 16
                            archive.writestr(item, data)
                        else:
                            archive.writestr(name, data)
                with self.assertRaisesRegex(ValueError, "Nonregular ZIP member"):
                    package.verify_notices(self.archive)

    def test_complete_runtime_pairs_pass(self):
        self.make_archive()
        package.verify_notices(self.archive)
