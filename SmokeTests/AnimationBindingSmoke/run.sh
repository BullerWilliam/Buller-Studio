#!/usr/bin/env bash
set -euo pipefail
here=$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)
root=$(cd "$here/../.." && pwd)
dotnet_bin=${DOTNET:-dotnet}
"$dotnet_bin" build "$root/SmokeTests/HeadlessRuntimeSmoke/HeadlessRuntimeSmoke.csproj" -c Release -p:Fixture=AnimationBindingSmoke -p:NuGetAudit=false --ignore-failed-sources -o "$here/bin/headless"
"$dotnet_bin" "$here/bin/headless/HeadlessAnimationBindingSmoke.dll"
"$dotnet_bin" build "$here/AnimationBindingSmoke.csproj" -c Release -p:EnableWindowsTargeting=true -p:NuGetAudit=false --ignore-failed-sources
