#!/usr/bin/env bash
set -euo pipefail
here=$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)
dotnet_bin=$(command -v "${DOTNET:-dotnet}")
if (( $# == 0 )); then
    set -- CFrameMultiplySmoke PivotToSmoke WorldPivotSmoke LightingClockSmoke CharacterQuerySmoke ModelTranslateSmoke ObjectValueSmoke ObjectValueCloneReloadSmoke UDimArithmeticSmoke AttributeComponentsSmoke
elif (( $# == 1 )) && [[ "$1" == "--extended" ]]; then
    set -- InstanceHierarchySmoke ServiceLookupSmoke Region3Smoke RaySmoke ModelBoundingBoxSmoke InstancePivotSmoke CanvasGroupSmoke SunRaysSmoke NumberPoseSmoke AnimationHierarchySmoke AnimationTrackQuerySmoke HumanoidAccessoriesSmoke Color3EqualitySmoke
fi
for fixture in "$@"; do
    case "$fixture" in
        CFrameMultiplySmoke|PivotToSmoke|WorldPivotSmoke|LightingClockSmoke|CharacterQuerySmoke|ModelTranslateSmoke|ObjectValueSmoke|ObjectValueCloneReloadSmoke|UDimArithmeticSmoke|AttributeComponentsSmoke|InstanceHierarchySmoke|ServiceLookupSmoke|Region3Smoke|RaySmoke|ModelBoundingBoxSmoke|InstancePivotSmoke|CanvasGroupSmoke|SunRaysSmoke|NumberPoseSmoke|AnimationHierarchySmoke|AnimationTrackQuerySmoke|HumanoidAccessoriesSmoke|Color3EqualitySmoke) ;;
        *) printf 'Unsupported headless fixture: %s\n' "$fixture" >&2; exit 2 ;;
    esac
    if [[ ! -f "$here/../$fixture/Program.cs" ]]; then
        printf 'Missing fixture: %s\n' "$fixture" >&2
        exit 2
    fi
    output="$here/bin/headless/$fixture"
    printf '\n== %s (headless runtime) ==\n' "$fixture"
    "$dotnet_bin" build "$here/HeadlessRuntimeSmoke.csproj" -c Release -p:Fixture="$fixture" -p:NuGetAudit=false --ignore-failed-sources -v:q -o "$output"
    "$dotnet_bin" "$output/Headless$fixture.dll"
    printf 'PASS: %s\n' "$fixture"
done
