#!/usr/bin/env python3
"""Unity's legacy Text draws Arabic Presentation Forms-B code points (ArabicText.Display) without OpenType shaping.
Cairo maps the joining forms (init/medi/fina) but leaves the isolated forms (U+FE8D alif, U+FE8F ba, ...) unmapped,
so those letters vanished on device. Map each missing isolated/plain presentation form to the base letter's glyph.
Usage: fix_arabic_font.py <font.ttf>   (rewrites the file in place; prints what it added)"""
import sys, unicodedata
from fontTools.ttLib import TTFont

path = sys.argv[1]
f = TTFont(path)
cmap = f.getBestCmap()
added = {}
for u in range(0xFE70, 0xFEFD):
    if u in cmap:
        continue
    d = unicodedata.decomposition(chr(u)).split()
    if len(d) == 2 and d[0] == '<isolated>':
        base = int(d[1], 16)
        if base in cmap:
            added[u] = cmap[base]
for t in f['cmap'].tables:
    if t.isUnicode():
        for u, g in added.items():
            t.cmap.setdefault(u, g)
f.save(path)
still = [hex(u) for u in range(0xFE80, 0xFEF5) if u not in TTFont(path).getBestCmap()]
print(f"added {len(added)} isolated forms; still missing in FE80-FEF4: {still}")
