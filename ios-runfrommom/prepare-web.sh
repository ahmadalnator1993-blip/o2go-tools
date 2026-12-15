#!/bin/bash
# Copies the game page from the Android app into ios-runfrommom/Web and makes the iPhone wording changes
# (App Store in place of Google Play; the online leaderboard is Android only for now).
set -euo pipefail
cd "$(dirname "$0")"
rm -rf Web && mkdir -p Web
cp -R ../android/runfrommom/app/src/main/assets/. Web/
python3 - <<'PY'
import re, pathlib, subprocess
f = pathlib.Path('Web/index.html'); s = f.read_text(encoding='utf-8')
rep = [
  ("buyNA: 'الشراء يعمل في تطبيق Google Play فقط'", "buyNA: 'المتجر يجهز، حاول بعد لحظة'"),
  ("buyNA: 'Purchases work in the Google Play app only'", "buyNA: 'The store is getting ready, try again in a moment'"),
  ("priceNote: 'السعر يظهر من Google Play بعملة بلدك'", "priceNote: 'السعر يظهر من App Store بعملة بلدك'"),
  ("priceNote: 'Prices come from Google Play in your currency'", "priceNote: 'Prices come from the App Store in your currency'"),
  ("gp: 'Google Play'", "gp: 'App Store'"),
  ("lbNA: 'لوحة الترتيب تعمل في تطبيق اهرب من أمك على Google Play'", "lbNA: 'لوحة الترتيب العالمية قادمة قريباً على آيفون'"),
  ("lbNA: 'The leaderboard works in the Run from Mom app on Google Play'", "lbNA: 'The online leaderboard is coming soon on iPhone'"),
  ("psNA: 'الباس المميز يعمل في نسخة اللعبة على جوجل بلاي'", "psNA: 'المتجر يجهز، حاول بعد لحظة'"),
  ("psNA: 'The premium pass works in the Google Play version of the game'", "psNA: 'The store is getting ready, try again in a moment'"),
]
for a, b in rep:
    n = s.count(a)
    if n == 0: print('not found (ok if already changed):', a[:50])
    s = s.replace(a, b)
f.write_text(s, encoding='utf-8')
left = re.findall(r".{30}(?:Google Play|جوجل بلاي|play\.google).{30}", s)
print('Google Play wording left:', left or 'none')
js = '\n'.join(re.findall(r'<script>([\s\S]*?)</script>', s))
pathlib.Path('/tmp/rfm_all.js').write_text(js, encoding='utf-8')
subprocess.run(['node', '--check', '/tmp/rfm_all.js'], check=True)
print('game script parses')
PY
ls Web
