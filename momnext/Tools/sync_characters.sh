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
# their base colour pictures as files of their own (CharacterImport.cs puts them on the materials; the embedded copy
# inside the FBX did not reach the material on a fresh CI import and the characters came out white)
mkdir -p "$HERE/NextUnity/Assets/MomNext/Cast/Tex"
n=0; for f in "$HERE"/Meshy/out/*.fbx; do [ -f "$f" ] || continue; id=$(basename "$f" .fbx)
  [ -n "$(python3 "$HERE/Tools/fbx_texture.py" "$f" "$HERE/NextUnity/Assets/MomNext/Cast/Tex/$id")" ] && n=$((n+1)) || echo "no picture inside $id.fbx"; done
echo "wrote $n Meshy base colour pictures"
# Meshy mom, boy and girl also replace the scene characters (Characters/*.fbx) that HaraSceneBuilder builds the chase with
for k in boy girl mom; do [ -f "$HERE/Meshy/out/$k.fbx" ] && cp "$HERE/Meshy/out/$k.fbx" "$HERE/NextUnity/Assets/MomNext/Characters/" && echo "Meshy $k.fbx is the scene $k"; done; true
