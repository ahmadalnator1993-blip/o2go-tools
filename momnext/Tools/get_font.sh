#!/usr/bin/env bash
# Fetches the Cairo font (SIL Open Font License) for Arabic UI and street signs. Run on the build machine.
set -euo pipefail
HERE="$(cd "$(dirname "$0")/.." && pwd)"
curl -fsSL -o "$HERE/NextUnity/Assets/MomNext/Resources/MomNextArabic.ttf" "https://github.com/google/fonts/raw/main/ofl/cairo/Cairo%5Bslnt%2Cwght%5D.ttf"
python3 -c "import fontTools" 2>/dev/null || python3 -m pip install -q fonttools
python3 "$HERE/Tools/fix_arabic_font.py" "$HERE/NextUnity/Assets/MomNext/Resources/MomNextArabic.ttf"
echo "font ready"
