import os
from pathlib import Path
import subprocess
import tempfile
from types import SimpleNamespace
import unittest
from unittest.mock import patch

import package


class BundleStorageTests(unittest.TestCase):
    def test_definitely_insufficient_stored_zip_space(self):
        from zipfile import ZipFile, ZIP_STORED
        from zip_metadata import write_file
        with tempfile.TemporaryDirectory() as work:
            root = Path(work)
            (root / "editor").write_bytes(b"editor")
            (root / "pläyer").write_bytes(b"player")
            names = ["editor", "pläyer"]
            with ZipFile(root / "expected.zip", "w", compression=ZIP_STORED) as archive:
                for name in names:
                    write_file(archive, root / name, f"BullerStudio/{name}")
            needed = (root / "expected.zip").stat().st_size
            self.assertGreater(needed, 12)
            for free in (0, 11, 12, needed - 1):
                with self.subTest(free=free):
                    with patch("package.shutil.disk_usage", return_value=SimpleNamespace(free=free)) as usage:
                        with self.assertRaisesRegex(ValueError, f"at least {needed} ZIP bytes"):
                            package.check_output_space(root, names, root)
                        usage.assert_called_once_with(root)
            with patch("package.shutil.disk_usage", return_value=SimpleNamespace(free=needed)):
                package.check_output_space(root, names, root)

    @unittest.skipUnless(os.name == "posix", "Bundle builder requires Bash and POSIX paths")
    def test_invalid_staging_stops_before_publishing(self):
        script = Path(__file__).with_name("build.sh").resolve()
        with tempfile.TemporaryDirectory() as work:
            root = Path(work)
            fake_sdk = root / "dotnet"
            fake_sdk.write_text("#!/bin/sh\nexit 99\n")
            fake_sdk.chmod(0o700)
            output = root / "output.zip"
            for value in ("relative", str(root / "missing")):
                with self.subTest(value=value):
                    env = os.environ | {"BULLER_BUNDLE_TMPDIR": value, "DOTNET": str(fake_sdk)}
                    result = subprocess.run(["bash", str(script), str(output)], env=env, capture_output=True, text=True)
                    self.assertEqual(result.returncode, 2)
                    self.assertIn("staging requires an existing writable absolute directory", result.stderr)
                    self.assertFalse(output.exists())

            output.write_bytes(b"previous")
            result = subprocess.run(["bash", str(script), str(output)], capture_output=True, text=True)
            self.assertEqual(result.returncode, 2)
            self.assertEqual(output.read_bytes(), b"previous")

    @unittest.skipUnless(os.name == "posix", "Bundle builder requires Bash and POSIX paths")
    def test_unsafe_msbuild_staging_is_rejected_before_sdk(self):
        script = Path(__file__).with_name("build.sh").resolve()
        with tempfile.TemporaryDirectory() as work:
            root = Path(work)
            fake_sdk = root / "dotnet"
            fake_sdk.write_text("#!/bin/sh\nexit 99\n")
            fake_sdk.chmod(0o700)
            output = root / "output.zip"
            for name in ("literal%3Bpercent", "literal,comma", "literal;semicolon"):
                scratch = root / name
                scratch.mkdir()
                alias = root / "safe-alias"
                alias.symlink_to(scratch, target_is_directory=True)
                for value in (scratch, alias):
                    with self.subTest(value=value):
                        env = os.environ | {"BULLER_BUNDLE_TMPDIR": str(value), "DOTNET": str(fake_sdk)}
                        result = subprocess.run(["bash", str(script), str(output)], env=env, capture_output=True, text=True)
                        self.assertEqual(result.returncode, 2, result.stderr)
                        self.assertIn("MSBuild staging path", result.stderr)
                        self.assertFalse(output.exists())
                        self.assertEqual(list(scratch.iterdir()), [])
                alias.unlink()

    @unittest.skipUnless(os.name == "posix", "Bundle builder requires Bash and POSIX paths")
    def test_dangling_output_link_is_rejected_before_publishing(self):
        script = Path(__file__).with_name("build.sh").resolve()
        with tempfile.TemporaryDirectory() as work:
            root = Path(work)
            fake_sdk = root / "dotnet"
            fake_sdk.write_text("#!/bin/sh\nexit 99\n")
            fake_sdk.chmod(0o700)
            target = root / "missing.zip"
            output = root / "output.zip"
            output.symlink_to(target)
            env = os.environ | {"BULLER_BUNDLE_TMPDIR": str(root), "DOTNET": str(fake_sdk)}
            result = subprocess.run(["bash", str(script), str(output)], env=env, capture_output=True, text=True)
            self.assertEqual(result.returncode, 2, result.stderr)
            self.assertIn("Existing output will not be overwritten", result.stderr)
            self.assertTrue(output.is_symlink())
            self.assertFalse(target.exists())

            target.write_bytes(b"previous")
            result = subprocess.run(["bash", str(script), str(output)], env=env, capture_output=True, text=True)
            self.assertEqual(result.returncode, 2, result.stderr)
            self.assertEqual(target.read_bytes(), b"previous")
            self.assertTrue(output.is_symlink())

            alias = root / "alias"
            alias.symlink_to(root, target_is_directory=True)
            result = subprocess.run(["bash", str(script), str(alias / "new.zip")], env=env, capture_output=True, text=True)
            self.assertEqual(result.returncode, 99, result.stderr)
            self.assertFalse((root / "new.zip").exists())

            result = subprocess.run(["bash", str(script), str(root / "new.zip") + "/"], env=env, capture_output=True, text=True)
            self.assertEqual(result.returncode, 2, result.stderr)
            self.assertFalse((root / "new.zip").exists())

    @unittest.skipUnless(os.name == "posix", "Bundle builder requires Bash and POSIX paths")
    def test_existing_sidecars_reject_fresh_output_even_without_build_metadata(self):
        script = Path(__file__).with_name("build.sh").resolve()
        with tempfile.TemporaryDirectory() as work:
            root = Path(work)
            fake_sdk = root / "dotnet"
            fake_sdk.write_text("#!/bin/sh\nexit 99\n")
            fake_sdk.chmod(0o700)
            target = root / "missing"
            output = root / "output.zip"
            for suffix in (".json", ".build.json"):
                sidecar = Path(str(output) + suffix)
                for dangling in (False, True):
                    if dangling:
                        sidecar.symlink_to(target)
                    else:
                        sidecar.write_bytes(b"previous")
                    for metadata in ("0", "1"):
                        with self.subTest(suffix=suffix, dangling=dangling, metadata=metadata):
                            env = os.environ | {"DOTNET": str(fake_sdk), "BULLER_BUNDLE_TMPDIR": str(root),
                                                "BULLER_BUNDLE_BUILD_METADATA": metadata}
                            result = subprocess.run(["bash", str(script), str(output)], env=env, capture_output=True, text=True)
                            self.assertEqual(result.returncode, 2, result.stderr)
                            self.assertIn("will not be overwritten", result.stderr)
                            self.assertFalse(output.exists())
                            if dangling:
                                self.assertTrue(sidecar.is_symlink())
                                self.assertFalse(target.exists())
                            else:
                                self.assertEqual(sidecar.read_bytes(), b"previous")
                    sidecar.unlink()

    @unittest.skipUnless(os.name == "posix", "Bundle builder requires Bash and POSIX paths")
    def test_workspace_staging_is_used_and_cleaned_on_failure(self):
        script = Path(__file__).with_name("build.sh").resolve()
        with tempfile.TemporaryDirectory() as work:
            root = Path(work)
            scratch = root / "workspace scratch"
            scratch.mkdir()
            fake_sdk = root / "dotnet"
            fake_sdk.write_text('#!/bin/sh\nprintf "%s\\n" "$2" > "$BULLER_TEST_TRACE"\nexit 42\n')
            fake_sdk.chmod(0o700)
            trace = root / "trace"
            output = root / "output.zip"
            env = os.environ | {"BULLER_BUNDLE_TMPDIR": str(scratch), "DOTNET": str(fake_sdk), "BULLER_TEST_TRACE": str(trace)}
            result = subprocess.run(["bash", str(script), str(output)], env=env, capture_output=True, text=True)
            self.assertEqual(result.returncode, 42, result.stderr)
            project = Path(trace.read_text().strip())
            self.assertTrue(project.is_relative_to(scratch))
            self.assertEqual(project.name, "BullerStudio.csproj")
            self.assertEqual(list(scratch.iterdir()), [])
            self.assertFalse(output.exists())
