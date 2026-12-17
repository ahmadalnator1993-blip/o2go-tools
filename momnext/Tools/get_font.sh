#!/usr/bin/env bash
# Fetches the Cairo font (SIL Open Font License) for Arabic UI and street signs. Run on the build machine.
# Unity's legacy Text draws a variable font at its default weight only, so two static weights are cut from it:
# MomNextArabic.ttf (bold, 700: body text) and MomNextArabicHeavy.ttf (black, 900: titles, buttons, numbers; UiKit.Heavy).
# If cutting fails the variable font stays as MomNextArabic.ttf and the heavy one is skipped (UiKit falls back to it).
set -euo pipefail
HERE="$(cd "$(dirname "$0")/.." && pwd)"
RES="$HERE/NextUnity/Assets/MomNext/Resources"
TMP="$(mktemp -d)"
trap 'rm -rf "$TMP"' EXIT
curl -fsSL -o "$TMP/cairo.ttf" "https://github.com/google/fonts/raw/main/ofl/cairo/Cairo%5Bslnt%2Cwght%5D.ttf"
python3 -c "import fontTools" 2>/dev/null || python3 -m pip install -q fonttools
if python3 "$HERE/Tools/font_instances.py" "$TMP/cairo.ttf" "$TMP/bold.ttf:700:MomNext Arabic" "$TMP/heavy.ttf:900:MomNext Arabic Heavy"; then
  cp "$TMP/bold.ttf" "$RES/MomNextArabic.ttf"
  cp "$TMP/heavy.ttf" "$RES/MomNextArabicHeavy.ttf"
  python3 "$HERE/Tools/fix_arabic_font.py" "$RES/MomNextArabicHeavy.ttf"
else
  echo "static weights failed; keeping the variable font"
  cp "$TMP/cairo.ttf" "$RES/MomNextArabic.ttf"
  rm -f "$RES/MomNextArabicHeavy.ttf"
fi
python3 "$HERE/Tools/fix_arabic_font.py" "$RES/MomNextArabic.ttf"
echo "font ready"
