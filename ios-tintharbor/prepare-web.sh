#!/bin/bash
# Copies the shared game page from the Android app into ios-tintharbor/Web and makes the iPhone wording changes
# (no Google Play wording on iPhone, the Play Games leaderboard button is left out).
set -euo pipefail
cd "$(dirname "$0")"
rm -rf Web && mkdir -p Web
cp -R ../android/tintharbor/app/src/main/assets/. Web/
python3 - <<'PY'
import re, pathlib
w = pathlib.Path('Web')
rep = [
  ("Your payment is pending. It will arrive once Google Play confirms it.", "Your payment is pending. It will arrive once the App Store confirms it."),
  ("الدفعة معلّقة. بتوصلك أول ما يأكدها Google Play.", "الدفعة معلّقة. بتوصلك أول ما يأكدها App Store."),
  ("'<button class=\"btn green\" data-a=\"pgs\">🎮 ' + T('Google Play leaderboard') + '</button>", "'"),
]
for f in w.glob('*.js'):
    s = f.read_text(encoding='utf-8'); o = s
    for a, b in rep: s = s.replace(a, b)
    if s != o: f.write_text(s, encoding='utf-8'); print('patched', f.name)
left = [f.name for f in w.glob('*') if f.suffix in ('.js', '.html') and re.search(r'Google Play|play\.google', f.read_text(encoding='utf-8').replace("'Google Play leaderboard'", '').replace("'The online leaderboard opens once the game is on Google Play.'", ''))]
print('Google Play wording left in:', left or 'none')
import subprocess
for f in w.glob('*.js'):
    subprocess.run(['node', '--check', str(f)], check=True)
print('all scripts parse')
PY
ls Web
