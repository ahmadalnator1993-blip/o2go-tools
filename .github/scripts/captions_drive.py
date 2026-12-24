"""Taps through Captions on the emulator by visible text (uiautomator), so it also works on the minified build."""
import re, subprocess, sys, time
out = sys.argv[1]
def sh(*a): return subprocess.run(['adb', 'shell', *a], capture_output=True, text=True, timeout=60).stdout
def log(*a):
    with open(out + '/steps.txt', 'a') as f: print(*a, file=f)
def shot(n):
    with open(f'{out}/{n}.png', 'wb') as f: f.write(subprocess.run(['adb', 'exec-out', 'screencap', '-p'], capture_output=True).stdout)
def nodes():
    sh('uiautomator', 'dump', '/sdcard/u.xml'); x = sh('cat', '/sdcard/u.xml')
    r = []
    for m in re.finditer(r'<node [^>]*>', x):
        g = lambda k: (re.search(k + r'="([^"]*)"', m[0]) or [0, ''])[1]
        b = list(map(int, re.findall(r'\d+', g('bounds'))))
        if len(b) == 4: r.append((g('text') or g('content-desc'), g('class'), b))
    return r
def tap(txt, tries=6):
    for i in range(tries):
        for t, c, b in nodes():
            if t.strip().lower() == txt.lower() and b[3] > b[1] and 100 < (b[1] + b[3]) // 2 < 2300:
                sh('input', 'tap', str((b[0] + b[2]) // 2), str((b[1] + b[3]) // 2)); log('tap', txt, b); time.sleep(1.5); return True
        if i > 0: sh('input', 'swipe', '540', '1700', '540', '1200', '300')
        time.sleep(1)
    log('NOT FOUND', txt, [n[0] for n in nodes() if n[0]][:40]); return False
shot('3-editor')
tap('Text'); tap('Type text manually')
sh('input', 'text', 'hello%smy%sdear%sfriends%stoday'); time.sleep(1); shot('4-typed'); tap('OK'); shot('5-captions')
tap('Save video')
for i in range(30):
    time.sleep(3); f = sh('ls', '-la', '/sdcard/Movies/TrustTalk/')
    if '.mp4' in f and '.pending' not in f: break
log(f); shot('6-saved')
