#!/usr/bin/env python3
"""Makes static weights from a variable font, for Unity's legacy Text (which draws only a variable font's default weight).
Usage: font_instances.py <variable.ttf> <out.ttf>:<wght>[:<family>] ...
Every axis other than wght is pinned to its default (Cairo's slnt to 0, upright). Prints what it wrote; exits 1 on failure
so the caller can keep the variable font."""
import sys
from fontTools.ttLib import TTFont
from fontTools.varLib import instancer


def make(src, out, wght, family):
    f = TTFont(src)
    if 'fvar' not in f:
        raise SystemExit(f"{src} is not a variable font")
    limits = {}
    for a in f['fvar'].axes:
        v = a.defaultValue
        if a.axisTag == 'wght':
            v = max(a.minValue, min(a.maxValue, float(wght)))
        limits[a.axisTag] = v
    static = instancer.instantiateVariableFont(f, limits, updateFontNames=False)
    if family:
        name = static['name']
        style = 'Regular'
        for rec in list(name.names):
            if rec.nameID in (16, 17, 25):
                name.removeNames(nameID=rec.nameID)
        for nid, text in ((1, family), (2, style), (3, f"{family}-{style}"), (4, family), (6, family.replace(' ', ''))):
            name.setName(text, nid, 3, 1, 0x409)
            name.setName(text, nid, 1, 0, 0)
    if 'OS/2' in static:
        static['OS/2'].usWeightClass = int(max(1, min(1000, round(float(wght)))))
    static.save(out)
    print(f"wrote {out} at wght {limits.get('wght')}")


if __name__ == '__main__':
    if len(sys.argv) < 3:
        print(__doc__); sys.exit(2)
    src = sys.argv[1]
    try:
        for spec in sys.argv[2:]:
            parts = spec.split(':')
            make(src, parts[0], parts[1], parts[2] if len(parts) > 2 else None)
    except Exception as e:
        print(f"font_instances: {e}"); sys.exit(1)
