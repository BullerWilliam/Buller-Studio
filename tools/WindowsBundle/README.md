# Build the Windows bundle

From a Linux checkout, install .NET 8 SDK, Python 3.11+ and standard Git, Bash and tar tools. Then run:

```bash
bash tools/WindowsBundle/build.sh /path/to/BullerStudio-win-x64.zip
```

Set `DOTNET` to an absolute SDK executable path if needed. The builder uses the committed `HEAD` tree, not working-tree edits. It restores dependencies and cross-publishes matching editor and player executables in separate temporary source directories. The ZIP includes the player beside the editor, matching source, the license and launch/export instructions. It verifies both Windows x64 executable headers, file-backed section extents and executable entry points, source and bundle CRCs, and byte equality of each archived member. The destination must be a new regular file path (not a symbolic link, including a dangling link) on a filesystem that supports hard links. The adjacent `.zip.json` and `.zip.build.json` paths must also be unused before building, even if optional metadata is disabled, so leftover receipts cannot be mistaken for this build. Choose a new output name rather than overwriting old evidence. This does not launch either EXE on Windows.

The bundle includes `Third-Party-Notices.zip`. Its index records the official metadata of the exact restored Windows runtime packs and runtime dependencies. Packaged notice and license files are copied verbatim. Missing package files are explicitly marked in the inventory; the inventory does not establish redistribution compliance.

## Produce a verified release receipt

On a checkout that contains the release commit, set `zip_path` to an existing ZIP and set `commit`, `tree` and `archive_sha256` to independently trusted values. Then run:

```bash
python3 tools/WindowsBundle/receipt.py "$zip_path" \
    --commit "$commit" --tree "$tree" --archive-sha256 "$archive_sha256"
```

This checks the archive against the trusted digest, verifies the source archive against a new Git archive from the specified commit, verifies source revision metadata and the outer license against the trusted source, checks the notice archive layout and required runtime notices when present (older bundles may omit it), requires the private interpreter version and its exact tracked license and notice bytes whenever that package is in the source, validates both EXE members’ Windows x64 PE headers, section extents and file-backed executable entry points, and records their lengths and SHA-256 values. The receipt is written beside the ZIP as `.zip.json`. It never rewrites the ZIP or overwrites a previous receipt. PE validation is structural only; it does not verify the embedded .NET bundle or establish that either executable launches. Receipt hashes are evidence of identity, not proof of authenticity unless the input digest and commit are independently trusted.

## Choose staging storage

Set `BULLER_BUNDLE_TMPDIR` to an existing writable absolute directory if `/tmp` is small. If unset, the builder uses `TMPDIR` or `/tmp`. For example:

```bash
BULLER_BUNDLE_TMPDIR=/path/to/workspace/tmp bash tools/WindowsBundle/build.sh /path/to/BullerStudio-win-x64.zip
```

The staging path is resolved to its actual directory before use and must not contain percent signs, commas or semicolons. MSBuild can misinterpret these characters; a literal percent escape in a staging directory can silently omit source or resource items. Spaces remain supported, and the final ZIP filename is not subject to this SDK staging restriction. The staging directory is removed on exit. The ZIP is staged in its destination directory for atomic, no-overwrite publication. Before writing the ZIP, the builder checks the free space in that directory against the actual stored payload bytes, a lower bound before ZIP overhead. This does not predict SDK restore space or protect against concurrent writes, quotas, or space changing during the build.

The outer ZIP and notice ZIP use fixed timestamps, fixed entry permissions and sorted paths. Identical inputs produce identical container bytes under the same ZIP tooling. This does not guarantee that separate SDK restores or compilations produce identical inputs; toolchain or compression implementation changes can also alter bytes.

For a new build, set `new_zip` to a ZIP path that does not exist. To also write adjacent toolchain metadata, run:

```bash
BULLER_BUNDLE_BUILD_METADATA=1 bash tools/WindowsBundle/build.sh "$new_zip"
```

The `.zip.build.json` records the selected .NET SDK, Roslyn version, source commit/tree, and the resolved Windows runtime packs and packages with runtime assets. It contains only version/ID fields, not package cache paths or NuGet source configuration. The default ZIP and its receipt format are unchanged. Metadata assembly errors stop the build before ZIP creation. If a separate metadata publication error occurs after the ZIP succeeds, the valid ZIP is left in place rather than overwriting either output.
