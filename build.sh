#!/usr/bin/env bash
# Builds GameData/StrutAll/Plugins/StrutAll.dll with Mono's mcs.
# Usage: KSP_MANAGED=/path/to/KSP_x64_Data/Managed ./build.sh
set -euo pipefail
cd "$(dirname "$0")"

: "${KSP_MANAGED:?Set KSP_MANAGED to your KSP_x64_Data/Managed folder (or the unzipped KSPLibs one)}"

refs=()
for f in "$KSP_MANAGED"/*.dll; do refs+=("-r:$f"); done

mkdir -p GameData/StrutAll/Plugins
mcs -target:library -langversion:7 -optimize+ -nostdlib -noconfig \
    "${refs[@]}" \
    -out:GameData/StrutAll/Plugins/StrutAll.dll \
    Source/StrutAll/*.cs

echo "Built GameData/StrutAll/Plugins/StrutAll.dll"
