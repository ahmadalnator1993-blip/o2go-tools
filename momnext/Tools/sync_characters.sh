#!/usr/bin/env bash
# Copies the Blender exports (momnext/Blender/out/*.fbx) into the Unity project. Usage: momnext/Tools/sync_characters.sh
set -euo pipefail
HERE="$(cd "$(dirname "$0")/.." && pwd)"
mkdir -p "$HERE/NextUnity/Assets/MomNext/Characters"
for k in boy girl mom; do [ -f "$HERE/Blender/out/$k.fbx" ] && cp "$HERE/Blender/out/$k.fbx" "$HERE/NextUnity/Assets/MomNext/Characters/" && echo "copied $k.fbx"; done
# the Blender street kit (momnext/Blender/out/env)
mkdir -p "$HERE/NextUnity/Assets/MomNext/Environment"
n=0; for f in "$HERE"/Blender/out/env/*.fbx; do [ -f "$f" ] && cp "$f" "$HERE/NextUnity/Assets/MomNext/Environment/" && n=$((n+1)); done; echo "copied $n kit models"
# the V3 cast (momnext/Blender/out/cast: 16 heroes, family, street people, pets, six rides, the slipper)
mkdir -p "$HERE/NextUnity/Assets/MomNext/Cast"
n=0; for f in "$HERE"/Blender/out/cast/*.fbx; do [ -f "$f" ] && cp "$f" "$HERE/NextUnity/Assets/MomNext/Cast/" && n=$((n+1)); done; echo "copied $n cast models"
# Meshy models (momnext/Meshy/out, from .github/workflows/momnext-meshy.yml) replace the Blender ones of the same id
n=0; for f in "$HERE"/Meshy/out/*.fbx; do [ -f "$f" ] && cp "$f" "$HERE/NextUnity/Assets/MomNext/Cast/" && n=$((n+1)); done; echo "copied $n Meshy models over the Blender cast"
