#!/usr/bin/env bash
# Converts the owner's original game audio (Reference/assets/audio, AAC .m4a) to .ogg for Unity, which does not import .m4a on every editor platform.
# The originals stay untouched. Usage: momnext/Tools/import_audio.sh
set -euo pipefail
HERE="$(cd "$(dirname "$0")/.." && pwd)"
SRC="$HERE/Reference/assets/audio"; DST="$HERE/NextUnity/Assets/MomNext/Resources/Audio"
mkdir -p "$DST/sfx"
for f in "$SRC"/*.m4a; do ffmpeg -loglevel error -y -i "$f" -c:a libvorbis -q:a 5 "$DST/$(basename "${f%.m4a}").ogg"; done
for f in "$SRC"/sfx/*.m4a; do ffmpeg -loglevel error -y -i "$f" -c:a libvorbis -q:a 4 "$DST/sfx/$(basename "${f%.m4a}").ogg"; done
echo "converted $(ls "$DST"/*.ogg "$DST"/sfx/*.ogg | wc -l) files into $DST"
