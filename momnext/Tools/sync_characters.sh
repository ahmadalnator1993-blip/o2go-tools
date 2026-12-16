#!/usr/bin/env bash
# Copies the Blender exports (momnext/Blender/out/*.fbx) into the Unity project. Usage: momnext/Tools/sync_characters.sh
set -euo pipefail
HERE="$(cd "$(dirname "$0")/.." && pwd)"
mkdir -p "$HERE/NextUnity/Assets/MomNext/Characters"
for k in boy girl mom; do [ -f "$HERE/Blender/out/$k.fbx" ] && cp "$HERE/Blender/out/$k.fbx" "$HERE/NextUnity/Assets/MomNext/Characters/" && echo "copied $k.fbx"; done
