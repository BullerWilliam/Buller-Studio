#!/usr/bin/env bash
set -euo pipefail
: "${DOTNET_ROOT:?Set DOTNET_ROOT to the cloud SDK}"
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"; cd "$ROOT"
export DOTNET_CLI_HOME="${DOTNET_CLI_HOME:-$ROOT/cli}" NUGET_PACKAGES="${NUGET_PACKAGES:-$ROOT/../nuget}"
"$DOTNET_ROOT/dotnet" build SmokeTests/NavigationLinkSmoke/NavigationLinkSmoke.csproj -c Release -p:EnableWindowsTargeting=true -p:NuGetAudit=false --nologo
"$DOTNET_ROOT/dotnet" build SmokeTests/HeadlessRuntimeSmoke -c Release -p:Fixture=NavigationLinkSmoke -p:NuGetAudit=false --nologo
"$DOTNET_ROOT/dotnet" SmokeTests/HeadlessRuntimeSmoke/bin/Release/net8.0/HeadlessNavigationLinkSmoke.dll
