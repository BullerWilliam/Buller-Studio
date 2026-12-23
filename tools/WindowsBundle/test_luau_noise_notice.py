import io
from pathlib import Path
from tempfile import TemporaryDirectory
import unittest
from zipfile import ZipFile

import notices
import package
from pe_fixture import pe_fixture


class LuauNoiseNoticeTest(unittest.TestCase):
    def setUp(self):
        work = TemporaryDirectory()
        self.addCleanup(work.cleanup)
        self.root = Path(work.name)
        repository = Path(__file__).resolve().parents[2]
        self.documents = {
            name: (repository / notices.LUAU_NOISE_NOTICE_DIR / name).read_bytes()
            for name in notices.LUAU_NOISE_NOTICE_FILES}
        self.source = self.root / notices.LUAU_NOISE_SOURCE
        self.source.parent.mkdir()
        self.source.write_text("fixture", encoding="utf-8")
        self.directory = self.root / notices.LUAU_NOISE_NOTICE_DIR
        self.directory.mkdir(parents=True)
        for name, value in self.documents.items():
            (self.directory / name).write_bytes(value)

    def test_notice_generation_exact_bytes_and_index(self):
        data = io.BytesIO()
        index = []
        with ZipFile(data, "w") as archive:
            notices.write_luau_noise_notices(archive, index, self.root)
            archive.writestr("INDEX.txt", "\n".join(index))
        with ZipFile(data) as archive:
            for name, value in self.documents.items():
                member = f"{notices.LUAU_NOISE_NOTICE_KEY}/{name}"
                self.assertEqual(value, archive.read(member))
                self.assertIn(f"  Included: {member}", index)
            self.assertEqual(1, index.count(notices.LUAU_NOISE_NOTICE_KEY))

    def test_missing_source_documents_rejected(self):
        for name, value in self.documents.items():
            with self.subTest(name=name):
                (self.directory / name).unlink()
                with ZipFile(io.BytesIO(), "w") as archive:
                    with self.assertRaisesRegex(ValueError, f"Luau noise {name} missing"):
                        notices.write_luau_noise_notices(archive, [], self.root)
                (self.directory / name).write_bytes(value)

    def test_packaging_rejects_missing_or_wrong_notice(self):
        root = self.root / "payload"
        root.mkdir()
        (root / "PlayerTemplate").mkdir()
        for name in ("BullerStudio.exe", "PlayerTemplate/BullerStudioPlayer.exe"):
            (root / name).write_bytes(pe_fixture())
        (root / "LICENSE.txt").write_bytes(b"fixture")
        (root / "Start here.txt").write_bytes(b"fixture")
        prefix = "Buller-Studio-source/"
        with ZipFile(root / "Source.zip", "w") as archive:
            archive.writestr(prefix + "BullerStudio.csproj", "<Project/>")
            archive.write(self.source, prefix + notices.LUAU_NOISE_SOURCE)
            for name in self.documents:
                archive.write(self.directory / name, prefix + notices.LUAU_NOISE_NOTICE_DIR + "/" + name)

        output = self.root / "bundle.zip"
        for mode, affected in [("missing", name) for name in self.documents] + [
                ("changed", name) for name in self.documents] + [("correct", None)]:
            with self.subTest(mode=mode, affected=affected):
                index = [notices.LUAU_NOISE_NOTICE_KEY]
                with ZipFile(root / "Third-Party-Notices.zip", "w") as archive:
                    for pack, required in notices.RUNTIME_PACKS.items():
                        key = f"{pack}/8.0.23"
                        index.append(key)
                        for name in sorted(required):
                            member = f"packages/{key}/{name}"
                            archive.writestr(member, b"fixture")
                            index.append(f"  Included: {member}")
                    for name, value in self.documents.items():
                        if mode == "missing" and name == affected:
                            continue
                        member = f"{notices.LUAU_NOISE_NOTICE_KEY}/{name}"
                        archive.writestr(member, b"incorrect" if mode == "changed" and name == affected else value)
                        index.append(f"  Included: {member}")
                    archive.writestr("INDEX.txt", "\n".join(index))
                if mode == "correct":
                    package.main(root, output)
                    self.assertTrue(output.is_file())
                else:
                    with self.assertRaisesRegex(ValueError, f"Luau noise {affected}"):
                        package.main(root, output)
                    self.assertFalse(output.exists())
