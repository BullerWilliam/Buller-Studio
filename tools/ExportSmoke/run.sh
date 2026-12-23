#!/usr/bin/env bash
set -euo pipefail

if [[ $(uname -s) != Linux ]]; then
    printf '%s\n' 'ExportSmoke/run.sh is the Linux harness.' >&2
    exit 1
fi

here=$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)
dotnet_bin=$(command -v "${DOTNET:-dotnet}")
dotnet_bin=$(realpath -- "$dotnet_bin")
root=$(mktemp -d)
trap 'rm -rf -- "$root"' EXIT

DOTNET_CLI_HOME="$root" DOTNET_SKIP_FIRST_TIME_EXPERIENCE=1 DOTNET_NOLOGO=1 \
    "$dotnet_bin" build "$here/ExportSmoke.csproj" -c Release -o "$root/app" --nologo -p:NuGetAudit=false
(
    cd -- "$root"
    HOME="$root" PATH="$root/no-tools" "$dotnet_bin" "$root/app/ExportSmoke.dll" "$root"
)

for punctuation in '%20' ';' ','; do
    unsafe="$root/sdk-path${punctuation}fixture"
    mkdir -p -- "$unsafe/app"
    cp -a -- "$root/app/." "$unsafe/app/"
    (
        cd -- "$unsafe"
        HOME="$unsafe" PATH="$unsafe/no-tools" "$dotnet_bin" "$unsafe/app/ExportSmoke.dll" "$unsafe"
    )
done
