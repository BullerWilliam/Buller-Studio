#!/usr/bin/env bash
set -euo pipefail

if [[ $# != 1 ]]; then
    printf 'Usage: %s <new-output.zip>\n' "$0" >&2
    exit 2
fi

here=$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)
repo=$(git -C "$here" rev-parse --show-toplevel)
revision=$(git -C "$repo" rev-parse HEAD)
output="$(realpath -m -- "$(dirname -- "$1")")/$(basename -- "$1")"
if [[ "$1" == */ || -e "$output" || -L "$output" || "$output" != *.zip ]]; then
    printf '%s\n' 'Choose a new .zip file. Existing output will not be overwritten.' >&2
    exit 2
fi
for sidecar in "$output.json" "$output.build.json"; do
    if [[ -e "$sidecar" || -L "$sidecar" ]]; then
        printf 'Existing bundle sidecar will not be overwritten: %s\n' "$sidecar" >&2
        exit 2
    fi
done
build_info=${BULLER_BUNDLE_BUILD_METADATA:-0}
case "$build_info" in
    0|1) ;;
    *)
        printf '%s\n' 'BULLER_BUNDLE_BUILD_METADATA must be 0 or 1.' >&2
        exit 2
        ;;
esac
scratch=${BULLER_BUNDLE_TMPDIR:-${TMPDIR:-/tmp}}
if [[ "$scratch" != /* || ! -d "$scratch" || ! -w "$scratch" ]]; then
    printf 'Bundle staging requires an existing writable absolute directory: %s\n' "$scratch" >&2
    exit 2
fi
scratch=$(realpath -e -- "$scratch")
case "$scratch" in
    *%*|*,*|*";"*)
        printf 'Unsafe MSBuild staging path: %s. Choose a directory without %%, comma or semicolon.\n' "$scratch" >&2
        exit 2
        ;;
esac
dotnet_bin=$(realpath -- "$(command -v "${DOTNET:-dotnet}")")
root=$(mktemp -d -- "$scratch/buller-bundle.XXXXXX")
trap 'rm -rf -- "$root"' EXIT
bundle="$root/BullerStudio"
mkdir -p "$root/editor-src" "$root/player-src" "$bundle/PlayerTemplate"

git -C "$repo" archive --format=tar "$revision" > "$root/source.tar"
tar -xf "$root/source.tar" -C "$root/editor-src"
tar -xf "$root/source.tar" -C "$root/player-src"
git -C "$repo" archive --format=zip --prefix=Buller-Studio-source/ "$revision" > "$bundle/Source.zip"

args=(-c Release -r win-x64 --self-contained true
    -p:EnableWindowsTargeting=true -p:PublishSingleFile=true
    -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true
    -p:DebugType=none -p:DebugSymbols=false)
"$dotnet_bin" publish "$root/editor-src/BullerStudio.csproj" "${args[@]}" -o "$bundle"
"$dotnet_bin" publish "$root/player-src/BullerStudio.csproj" "${args[@]}" \
    -p:GamePlayerTemplate=true -p:AssemblyName=BullerStudioPlayer -o "$bundle/PlayerTemplate"
cp -- "$root/editor-src/LICENSE" "$bundle/LICENSE.txt"
python3 "$root/editor-src/tools/WindowsBundle/notices.py" "$root/editor-src/obj/project.assets.json" "$root/player-src/obj/project.assets.json" "$bundle/Third-Party-Notices.zip"

cat > "$bundle/Start here.txt" <<TXT
Buller Studio for Windows x64
Source revision: $revision

Extract the entire ZIP and run BullerStudio.exe. Leave PlayerTemplate beside it.

To export a game without the .NET SDK, select Excluded in the Build controls,
then click Build. Buller Studio creates a new Downloads folder with a game EXE,
game.buller.json and any assets. Keep those files together when moving or
sharing the exported game. Included mode still uses the SDK.

The corresponding source, license and third-party notice inventory are included.
TXT

if [[ "$build_info" == 1 ]]; then
    sdk=$("$dotnet_bin" --version)
    roslyn=$("$dotnet_bin" msbuild "$root/editor-src/BullerStudio.csproj" -nologo -getProperty:RoslynTargetsPath -p:EnableWindowsTargeting=true)
    compiler=$("$dotnet_bin" exec "$roslyn/bincore/csc.dll" -version)
    tree=$(git -C "$repo" rev-parse "$revision^{tree}")
    python3 "$root/editor-src/tools/WindowsBundle/build_metadata.py" collect \
        "$root/editor-src/obj/project.assets.json" "$root/player-src/obj/project.assets.json" \
        "$root/build.json" "$sdk" "$compiler" "$revision" "$tree"
fi

python3 "$root/editor-src/tools/WindowsBundle/package.py" "$bundle" "$output"
if [[ "$build_info" == 1 ]]; then
    python3 "$root/editor-src/tools/WindowsBundle/build_metadata.py" publish "$root/build.json" "$output.build.json"
fi
