# Original menu track ("Hara Stroll") for Run From Your Mom. Composed in code.
# Guitar = Meta Nylon Guitar samples, piano = Meta Piano samples (both CC0). Percussion/bass synthesized.
import numpy as np, subprocess, os, glob, re
from scipy.signal import butter, sosfilt, fftconvolve
SR = 44100; BPM = 104; ST = 60 / BPM / 4
rng = np.random.default_rng(11)
INS = '/home/claude/facebookincubator/meta-open-sound/systems/instruments/'
NAMES = ['C','Cs','D','Ds','E','F','Fs','G','Gs','A','As','B']
def load(path):
    raw = subprocess.run(['ffmpeg','-v','error','-i',path,'-f','f32le','-ac','1','-ar',str(SR),'-'], capture_output=True).stdout
    x = np.frombuffer(raw, np.float32).astype(float); x = x[np.argmax(np.abs(x) > .01 * np.abs(x).max()):]; return x / np.abs(x).max()
cache = {}
def samp(kind, midi, vel):
    k = (kind, midi, vel)
    if k not in cache:
        nm = NAMES[midi % 12] + str(midi // 12 - 1)
        pat = f'{INS}meta-nylon-guitar/ogg/*_Vel0{vel}*_{nm}_01.ogg' if kind == 'g' else f'{INS}meta-piano/ogg/INSPiano_Vel0{vel}_{nm}_01.ogg'
        fs = sorted(glob.glob(pat))
        if not fs: raise SystemExit('missing ' + kind + nm)
        cache[k] = load(fs[0])
    return cache[k]
def M(n):
    m = re.match(r'([A-G])(b|s)?(\d)', n); b = 'C D EF G A B'.index(m.group(1))
    return 12 * (int(m.group(3)) + 1) + b + (1 if m.group(2) == 's' else -1 if m.group(2) == 'b' else 0)
mf = lambda m: 440 * 2 ** ((m - 69) / 12)
BARS = 16; N = int(BARS * 16 * ST * SR); PAD = SR * 4
L = {k: np.zeros(N + PAD) for k in ['gl','gr','pl','pr','bass','perc','shk']}
def put(buf, t, x): i = int(t * SR); x = x[:len(buf) - i]; buf[i:i + len(x)] += x
def lp(x, f): return sosfilt(butter(2, f, 'low', fs=SR, output='sos'), x)
def hp(x, f, o=2): return sosfilt(butter(o, f, 'high', fs=SR, output='sos'), x)
def bp(x, lo, hi): return sosfilt(butter(2, [lo, hi], 'band', fs=SR, output='sos'), x)
noise = lambda d: rng.standard_normal(int(d * SR))
def note(kind, t0, n, dur, vel, g, pan=0):
    s = samp(kind, M(n), vel); x = s[:int(min(len(s), (dur + .25) * SR))].copy(); f = int(.12 * SR); x[-f:] *= np.linspace(1, 0, f)
    a, b = ('gl', 'gr') if kind == 'g' else ('pl', 'pr')
    put(L[a], t0, x * g * (1 - pan * .5)); put(L[b], t0 + (.009 if kind == 'g' else 0), x * g * (1 + pan * .5) * .9)
def doum():
    t = np.arange(int(.45 * SR)) / SR; f = 88 + 35 * np.exp(-t * 35)
    return np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t * 8) * .7 + .12 * bp(noise(.45), 150, 700) * np.exp(-t * 25)
def tek(v=1):
    t = np.arange(int(.1 * SR)) / SR
    return ((np.sin(2 * np.pi * 1300 * t) * np.exp(-t * 50) + .4 * np.sin(2 * np.pi * 2500 * t) * np.exp(-t * 70)) * .45 + bp(noise(.1), 2500, 8000) * np.exp(-t * 80)) * .35 * v
def shaker(v):
    t = np.arange(int(.07 * SR)) / SR; return hp(noise(.07), 6000, 4) * np.sin(np.pi * t / t[-1]) ** 2 * .18 * v
def snap():
    t = np.arange(int(.15 * SR)) / SR; return bp(noise(.15), 1200, 5000) * np.exp(-t * 45) * .55
def bassn(n, d):
    f = mf(M(n)); t = np.arange(int(d * SR)) / SR
    x = np.sin(2 * np.pi * f * t) + .25 * np.sin(4 * np.pi * f * t) + .1 * (2 * (t * f % 1) - 1)
    return lp(x, 700) * np.minimum(1, t / .006) * np.exp(-t * 2.5) * .55
_ = None
# melody (Hijaz on D, playful), 16 steps per bar
MEL = [
 ['D5',_,_,'Eb5', 'Fs5',_,'Eb5',_, 'D5',_,'C5',_, 'D5',_,_,_],
 ['A4',_,'Bb4',_, 'C5',_,'Bb4','A4', 'G4',_,_,_, _,_,'A4','Bb4'],
 ['C5',_,_,'Bb4', 'A4',_,'Bb4',_, 'C5',_,'D5',_, 'Eb5',_,'D5',_],
 ['D5',_,_,_, _,_,_,_, _,_,'A4','Bb4', 'C5','Bb4','A4','G4'],
 ['Fs4',_,_,'G4', 'A4',_,'Bb4',_, 'A4',_,'G4',_, 'Fs4',_,'G4',_],
 ['A4',_,_,_, 'D5',_,'C5','Bb4', 'A4',_,_,_, _,_,'G4','A4'],
 ['Bb4',_,'A4',_, 'G4',_,'Fs4',_, 'G4',_,'A4',_, 'Bb4',_,'C5',_],
 ['D5',_,_,_, _,_,_,_, 'A4',_,'Fs4',_, 'D4',_,_,_],
]
MEL = MEL + MEL[:6] + [MEL[6], ['D5',_,_,_, _,_,_,_, _,_,_,_, 'A4',_,_,_]]
ROOTS = ['D','D','C','D','G','D','C','D'] * 2
CH = {'D': ['D3','Fs3','A3','D4'], 'C': ['C3','Eb3','G3','C4'], 'G': ['G2','Bb2','D3','G3']}
BASS = {'D': 'D2', 'C': 'C2', 'G': 'G1'}
for b in range(BARS):
    t0 = b * 16 * ST; r = ROOTS[b]; second = b >= 8
    # piano: soft offbeat chord stabs (light swing feel)
    for st in (2, 6, 10, 14):
        sw = .018 if st % 4 == 2 else 0
        for i, n in enumerate(CH[r][1:]): note('p', t0 + st * ST + sw + i * .006, n, 1.3 * ST, 1 if st != 10 else 2, .16)
    note('p', t0, CH[r][0], 8 * ST, 2, .2)
    # bass: doum-pattern
    for st, ln in ((0, 3), (3, 3), (8, 4), (12, 2), (14, 2)):
        nn = BASS[r] if st != 12 else (BASS[r][0] + str(int(BASS[r][-1]) + 1))
        put(L['bass'], t0 + st * ST, bassn(nn, ln * ST))
    # percussion: maqsum (D T - T D - T -)
    for st in (0, 8): put(L['perc'], t0 + st * ST, doum())
    for st in (6,): put(L['perc'], t0 + st * ST, doum() * .6)
    for st in (2, 4, 10, 12, 14): put(L['perc'], t0 + st * ST, tek(.9 if st in (4, 12) else .55))
    if second:
        for st in (5, 13, 15): put(L['perc'], t0 + st * ST, tek(.3))
    for st in range(16): put(L['shk'], t0 + st * ST + (.012 if st % 2 else 0), shaker(1 if st % 4 == 2 else .55))
    if b % 2 == 1: put(L['perc'], t0 + 12 * ST, snap())
    # guitar melody (second half doubled an octave down softly)
    row = MEL[b]
    for st, n in enumerate(row):
        if n is None: continue
        d = 1; k = st + 1
        while k < 16 and row[k] is None: d += 1; k += 1
        note('g', t0 + st * ST + (.015 if st % 2 else 0), n, d * ST, 3 if st % 4 == 0 else 2, .5, -.3)
        if second and st % 4 == 0:
            low = re.sub(r'(\d)', lambda m: str(int(m.group(1)) - 1), n); note('g', t0 + st * ST + .02, low, d * ST, 1, .22, .4)
# fold tail into the start so the loop is seamless
for k in L: L[k][:PAD] += L[k][N:N + PAD]; L[k] = L[k][:N]
gl, gr = hp(L['gl'], 110) * .55, hp(L['gr'], 110) * .55
pl, pr = hp(L['pl'], 90) * .6, hp(L['pr'], 90) * .6
left = gl + pl * 1.05 + L['bass'] * .8 + L['perc'] * .55 + L['shk'] * .7
right = gr + pr * .95 + L['bass'] * .8 + L['perc'] * .5 + L['shk'] * .5
ir_t = np.arange(int(1.8 * SR)) / SR; ir = rng.standard_normal(len(ir_t)) * np.exp(-ir_t * 3.6); ir = lp(ir, 5000); ir /= np.abs(ir).sum() ** .5 * 4
wet = gl + gr + (pl + pr) * .7 + L['perc'] * .2
wl = fftconvolve(np.concatenate([wet, wet]), ir)[N:2 * N] * .55   # circular reverb: loop stays seamless
wr = fftconvolve(np.concatenate([wet, wet]), ir[::-1] * .1 + ir * .9)[N:2 * N] * .55
mix = np.stack([hp(left + wl, 30), hp(right + wr, 30)])
mix /= np.sqrt(np.mean(mix ** 2)); mix *= .17
mix = np.tanh(mix * 1.2) / np.tanh(1.2); mix *= .9 / np.abs(mix).max()
out = '/home/user/audio/out'; os.makedirs(out, exist_ok=True)
mix.T.astype(np.float32).tofile(out + '/m.f32')
subprocess.run(['ffmpeg','-v','error','-y','-f','f32le','-ar',str(SR),'-ac','2','-i',out + '/m.f32','-c:a','libmp3lame','-b:a','128k',out + '/menu-music.mp3'], check=True)
os.remove(out + '/m.f32'); print('dur', N / SR)
