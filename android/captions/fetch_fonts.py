"""Download the caption fonts from github.com/google/fonts into app/src/main/assets/fonts and write fonts.json.
Runs in CI (needs network). For each family it prefers a static Bold/ExtraBold/Black file, else the variable font."""
import json, os, re, sys, urllib.request

OUT = 'app/src/main/assets/fonts'
# id, google/fonts dir, label, scripts, pro, preferred weight (for variable fonts)
FONTS = [
    ('montserrat', 'ofl/montserrat', 'Montserrat', 'latin', False, 800),
    ('poppins', 'ofl/poppins', 'Poppins', 'latin', False, 800),
    ('cairo', 'ofl/cairo', 'Cairo', 'arabic latin', False, 800),
    ('notodeva', 'ofl/notosansdevanagari', 'Noto Devanagari', 'devanagari', False, 700),
    ('anton', 'ofl/anton', 'Anton', 'latin', True, 400),
    ('bebas', 'ofl/bebasneue', 'Bebas Neue', 'latin', True, 400),
    ('archivo', 'ofl/archivoblack', 'Archivo Black', 'latin', True, 400),
    ('bangers', 'ofl/bangers', 'Bangers', 'latin', True, 400),
    ('pacifico', 'ofl/pacifico', 'Pacifico', 'latin', True, 400),
    ('oswald', 'ofl/oswald', 'Oswald', 'latin', True, 700),
    ('lalezar', 'ofl/lalezar', 'Lalezar', 'arabic', True, 400),
    ('tajawal', 'ofl/tajawal', 'Tajawal', 'arabic', True, 800),
    ('rakkas', 'ofl/rakkas', 'Rakkas', 'arabic', True, 400),
    ('reemkufi', 'ofl/reemkufi', 'Reem Kufi', 'arabic', True, 700),
    ('changa', 'ofl/changa', 'Changa', 'arabic latin', True, 800),
    ('marhey', 'ofl/marhey', 'Marhey', 'arabic', True, 700),
]
PREF = ['-Black.ttf', '-ExtraBold.ttf', '-Bold.ttf', '-Regular.ttf']
tok = os.environ.get('GITHUB_TOKEN', '')

def get(url):
    r = urllib.request.Request(url, headers={'User-Agent': 'tt-captions', **({'Authorization': 'Bearer ' + tok} if tok and 'api.github.com' in url else {})})
    return urllib.request.urlopen(r, timeout=60).read()

os.makedirs(OUT, exist_ok=True)
out = []
for fid, d, label, scripts, pro, wght in FONTS:
    try:
        files = [f for f in json.loads(get('https://api.github.com/repos/google/fonts/contents/' + d)) if f['name'].endswith('.ttf')]
    except Exception as e:
        print('skip', fid, e); continue
    pick = None
    for suf in PREF:
        pick = next((f for f in files if f['name'].endswith(suf) and 'Italic' not in f['name']), None)
        if pick: break
    if not pick:
        pick = next((f for f in files if 'Italic' not in f['name']), None)
    if not pick:
        print('skip', fid, 'no ttf'); continue
    data = get(pick['download_url'])
    open(os.path.join(OUT, fid + '.ttf'), 'wb').write(data)
    variable = '[' in pick['name']
    out.append({'id': fid, 'label': label, 'scripts': scripts, 'pro': pro, 'variable': variable, 'weight': wght if variable else 400})
    print('ok', fid, pick['name'], len(data))
json.dump(out, open(os.path.join(OUT, 'fonts.json'), 'w'), indent=1)
if len(out) < 6:
    sys.exit('too few fonts downloaded')
