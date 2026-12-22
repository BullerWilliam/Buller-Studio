import json
import os
from pathlib import Path
import shutil
import subprocess
import sys
import tempfile
import unittest
from zipfile import ZipFile

from notices import RUNTIME_PACKS


@unittest.skipUnless(sys.platform.startswith("linux"), "Bundle builder requires GNU realpath")
class BuildSidecarRecoveryTest(unittest.TestCase):
    def git(self, repo, *args):
        return subprocess.check_output(["git", "-C", str(repo), *args], text=True).strip()

    def test_post_archive_sidecar_collision_preserves_both_files(self):
        with tempfile.TemporaryDirectory() as work:
            root = Path(work)
            repo = root / "repo"
            tools = repo / "tools" / "WindowsBundle"
            tools.mkdir(parents=True)
            for name in ("build.sh", "build_metadata.py", "notices.py", "zip_metadata.py"):
                shutil.copyfile(Path(__file__).with_name(name), tools / name)
            shutil.copyfile(Path(__file__).with_name("package.py"), tools / "package_impl.py")
            (tools / "package.py").write_text(
                "import os, sys\n"
                "from pathlib import Path\n"
                "from package_impl import main\n"
                "payload, output = map(Path, sys.argv[1:])\n"
                "main(payload, output)\n"
                "if os.environ.get('BULLER_TEST_COLLISION') == '1':\n"
                "    with Path(str(output) + '.build.json').open('xb') as sidecar:\n"
                "        sidecar.write(b'occupied sidecar bytes')\n"
            )
            (repo / "BullerStudio.csproj").write_text("<Project/>\n")
            (repo / "LICENSE").write_text("fixture license\n")
            self.git(repo, "init", "-q", "--object-format=sha1")
            self.git(repo, "add", ".")
            self.git(repo, "-c", "user.name=Bundle Fixture", "-c", "user.email=fixture@example.invalid",
                     "-c", "commit.gpgsign=false", "-c", "core.hooksPath=/dev/null", "commit", "-qm", "Fixture")
            revision = self.git(repo, "rev-parse", "HEAD")
            tree = self.git(repo, "rev-parse", "HEAD^{tree}")

            cache = root / "mock cache"
            deps = []
            for name, files in RUNTIME_PACKS.items():
                deps.append({"name": name, "version": "[8.0.23, 8.0.23]"})
                pack = cache / name / "8.0.23"
                pack.mkdir(parents=True)
                (pack / f"{name}.nuspec").write_text("<package><metadata/></package>")
                for file in files:
                    (pack / file).write_text("fixture notice\n")
            assets = root / "fixture assets.json"
            assets.write_text(json.dumps({
                "packageFolders": {str(cache): {}},
                "targets": {"net8.0/win-x64": {}},
                "project": {"frameworks": {"net8.0": {"downloadDependencies": deps}}},
            }))
            fake_dotnet = root / "fake-dotnet"
            fake_dotnet.write_text(
                "#!/usr/bin/env python3\n"
                "import os, shutil, struct, sys\n"
                "from pathlib import Path\n"
                "answers = {'--version': '8.0.417', 'msbuild': '/fixture/roslyn', 'exec': '4.11.0'}\n"
                "if sys.argv[1] in answers:\n"
                "    print(answers[sys.argv[1]])\n"
                "    raise SystemExit(0)\n"
                "if sys.argv[1] != 'publish':\n"
                "    raise SystemExit(99)\n"
                "obj = Path(sys.argv[2]).parent / 'obj'\n"
                "obj.mkdir()\n"
                "shutil.copyfile(os.environ['BULLER_TEST_ASSETS'], obj / 'project.assets.json')\n"
                "image = bytearray(96)\n"
                "image[:2] = b'MZ'\n"
                "struct.pack_into('<I', image, 60, 64)\n"
                "image[64:70] = b'PE\\0\\0\\x64\\x86'\n"
                "struct.pack_into('<H', image, 86, 0x22)\n"
                "image[88:90] = b'\\x0b\\x02'\n"
                "name = 'BullerStudioPlayer.exe' if '-p:GamePlayerTemplate=true' in sys.argv else 'BullerStudio.exe'\n"
                "(Path(sys.argv[-1]) / name).write_bytes(image)\n"
            )
            fake_dotnet.chmod(0o700)
            scratch = root / "staging"
            scratch.mkdir()
            env = os.environ | {
                "DOTNET": str(fake_dotnet), "BULLER_BUNDLE_BUILD_METADATA": "1",
                "BULLER_BUNDLE_TMPDIR": str(scratch), "BULLER_TEST_ASSETS": str(assets),
            }
            clean = root / "clean.zip"
            occupied = root / "occupied.zip"
            for output, collision in ((clean, "0"), (occupied, "1")):
                run = subprocess.run(
                    ["bash", str(tools / "build.sh"), str(output)],
                    env=env | {"BULLER_TEST_COLLISION": collision},
                    text=True, capture_output=True, timeout=30,
                )
                if collision == "0":
                    self.assertEqual(run.returncode, 0, run.stderr)
                else:
                    self.assertNotEqual(run.returncode, 0)
                    self.assertIn("FileExistsError", run.stderr)
                    self.assertIn(str(output) + ".build.json", run.stderr)
                self.assertEqual(list(scratch.iterdir()), [])
                self.assertFalse(list(root.glob(".buller-*")))
            self.assertEqual(occupied.read_bytes(), clean.read_bytes())
            with ZipFile(occupied) as archive:
                self.assertIsNone(archive.testzip())
                self.assertIn(f"Source revision: {revision}", archive.read("BullerStudio/Start here.txt").decode())
            self.assertEqual((root / "occupied.zip.build.json").read_bytes(), b"occupied sidecar bytes")
            metadata = json.loads((root / "clean.zip.build.json").read_text())
            self.assertEqual(metadata["source"], {"commit": revision, "tree": tree})
