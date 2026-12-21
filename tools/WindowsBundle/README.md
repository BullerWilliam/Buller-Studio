# Build the Windows bundle

From a Linux checkout, install .NET 8 SDK, Python 3.11+ and standard Git, Bash and tar tools. Then run:

```bash
bash tools/WindowsBundle/build.sh /path/to/BullerStudio-win-x64.zip
```

Set `DOTNET` to an absolute SDK executable path if needed. The builder uses the committed `HEAD` tree, not working-tree edits. It restores dependencies and cross-publishes matching editor and player executables in separate temporary source directories. The ZIP includes the player beside the editor, matching source, the license and launch/export instructions. It verifies both Windows x64 executable headers, source and bundle CRCs, and byte equality of each archived member. The destination must be new and on a filesystem that supports hard links. This does not launch either EXE on Windows.

The bundle includes `Third-Party-Notices.zip`. Its index records the official metadata of the exact restored Windows runtime packs and runtime dependencies. Packaged notice and license files are copied verbatim. Missing package files are explicitly marked in the inventory; the inventory does not establish redistribution compliance.
