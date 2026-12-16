#!/usr/bin/env bash
# Fetches the Cairo font (SIL Open Font License) for Arabic UI and street signs. Run on the build machine.
set -euo pipefail
HERE="$(cd "$(dirname "$0")/.." && pwd)"
curl -fsSL -o "$HERE/NextUnity/Assets/MomNext/Resources/MomNextArabic.ttf" "https://github.com/google/fonts/raw/main/ofl/cairo/Cairo%5Bslnt%2Cwght%5D.ttf"
echo "font ready"
