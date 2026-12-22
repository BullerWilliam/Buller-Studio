from hashlib import sha256
from pathlib import Path
from tempfile import TemporaryDirectory
import unittest
from unittest.mock import patch
from zipfile import ZipFile

import notices


class PrivateInterpreterNoticeTest(unittest.TestCase):
    def test_tracked_package_notice_and_provenance(self):
        name = "WattleScript.Interpreter.BullerStudio"
        version = "1.0.0-buller.e3229a9.21bc8ef9"
        key = f"{name.lower()}/{version}"
        root = Path(__file__).resolve().parents[2]
        nupkg = root / "third_party" / "wattle" / f"{name}.{version}.nupkg"
        with TemporaryDirectory() as work, ZipFile(nupkg) as source:
            cache = Path(work)
            restored = cache / key
            restored.mkdir(parents=True)
            for entry in ("LICENSE", "NOTICE", f"{name}.nuspec"):
                (restored / entry.lower() if entry.endswith(".nuspec") else restored / entry).write_bytes(source.read(entry))
            output = cache / "Third-Party-Notices.zip"
            with patch.object(notices, "collect", return_value=({str(cache)}, {key})):
                notices.main(None, None, output)
            with ZipFile(output) as archive:
                license = archive.read(f"packages/{key}/LICENSE")
                self.assertEqual(sha256(license).hexdigest(),
                                 "6a6fa388444b04f9cde109d3dc9adff6852e276b28a8ac5d279e8649b50d79c5")
                self.assertEqual(archive.read(f"packages/{key}/NOTICE"), source.read("NOTICE"))
                index = archive.read("INDEX.txt").decode()
                self.assertIn("https://github.com/WattleScript/wattlescript/tree/e3229a9fd05f91fe73c442b3f1c5796c6c5e4ac7", index)
                self.assertNotIn(f"https://www.nuget.org/packages/{key}", index)
