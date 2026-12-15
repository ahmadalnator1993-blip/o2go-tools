# Original track "Hijaz Chase" for Run From Your Mom. Composed in code; guitar = Meta Nylon Guitar samples (CC0).
import numpy as np, subprocess, os, glob
from scipy.signal import butter, sosfilt, fftconvolve
SR = 44100; BPM = 160; ST = 60 / BPM / 4  # 16th
rng = np.random.default_rng(7)
GDIR = '/home/claude/facebookincubator/meta-open-sound/systems/instruments/meta-nylon-guitar/ogg'
NAMES = ['C','Cs','D','Ds','E','F','Fs','G','Gs','A','As','B']
def load(path):
    raw = subprocess.run(['ffmpeg','-v','error','-i',path,'-f','f32le','-ac','1','-ar',str(SR),'-'], capture_output=True).stdout
    return np.frombuffer(raw, np.float32).astype(np.float64)
gcache = {}
def gsamp(midi, vel):
    key = (midi, vel)
    if key not in gcache:
        nm = NAMES[midi % 12] + str(midi // 12 - 1)
        fs = sorted(glob.glob(f'{GDIR}/*_Vel0{vel}*_{nm}_01.ogg'))
        if not fs: raise SystemExit('missing ' + nm)
        s = load(fs[0]); s = s[np.argmax(np.abs(s) > .01 * np.abs(s).max()):]; gcache[key] = s / np.abs(s).max()
    return gcache[key]
def M(n):  # 'D4' -> midi
    import re; m = re.match(r'([A-G])(b|s)?(\d)', n); b = 'C D EF G A B'.index(m.group(1))
    return 12 * (int(m.group(3)) + 1) + b + (1 if m.group(2) == 's' else -1 if m.group(2) == 'b' else 0)
mf = lambda m: 440 * 2 ** ((m - 69) / 12)
BARS = 26; N = int(BARS * 16 * ST * SR) + SR * 3
L = {k: np.zeros(N) for k in ['kick','snare','hat','darb','bass','gtrL','gtrR','pad','fx']}
def put(buf, t, x):
    i = int(t * SR); x = x[:max(0, N - i)]; buf[i:i + len(x)] += x
env = lambda n, a, d: np.minimum(1, np.arange(n) / max(1, a * SR)) * np.exp(-np.arange(n) / (d * SR))
def lp(x, f, o=2): return sosfilt(butter(o, f, 'low', fs=SR, output='sos'), x)
def hp(x, f, o=2): return sosfilt(butter(o, f, 'high', fs=SR, output='sos'), x)
def bp(x, lo, hi): return sosfilt(butter(2, [lo, hi], 'band', fs=SR, output='sos'), x)
noise = lambda d: rng.standard_normal(int(d * SR))
def kick():
    n = int(.35 * SR); t = np.arange(n) / SR; f = 48 + 110 * np.exp(-t * 28)
    ph = 2 * np.pi * np.cumsum(f) / SR; x = np.sin(ph) * np.exp(-t * 7.5)
    x += .5 * hp(noise(.35), 3000) * np.exp(-t * 180); return np.tanh(x * 1.6) * .9
def snare():
    n = int(.25 * SR); t = np.arange(n) / SR
    body = np.sin(2 * np.pi * 190 * t) * np.exp(-t * 30)
    nz = bp(noise(.25), 1500, 9000) * np.exp(-t * 18); return .5 * body + .9 * nz
def clap():
    x = np.zeros(int(.3 * SR))
    for k, o in enumerate([0, .011, .022, .034]):
        b = bp(noise(.3), 900, 4000) * np.exp(-np.arange(len(x)) / SR * (60 if k < 3 else 14)); i = int(o * SR); x[i:] += b[:len(x) - i] * (.6 if k < 3 else 1)
    return x * .7
def hat(open_=False):
    d = .22 if open_ else .05; t = np.arange(int(d * SR)) / SR
    return hp(noise(d), 7000, 4) * np.exp(-t * (14 if open_ else 90)) * (.5 if open_ else .35)
def doum():
    t = np.arange(int(.4 * SR)) / SR; f = 95 + 40 * np.exp(-t * 40)
    return np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t * 9) * .8 + .15 * bp(noise(.4), 200, 800) * np.exp(-t * 30)
def tek(v=1):
    t = np.arange(int(.12 * SR)) / SR
    ring = np.sin(2 * np.pi * 1350 * t) * np.exp(-t * 45) + .5 * np.sin(2 * np.pi * 2620 * t) * np.exp(-t * 60)
    return (ring * .5 + bp(noise(.12), 2500, 9000) * np.exp(-t * 70)) * .45 * v
def crash():
    t = np.arange(int(2.2 * SR)) / SR; return hp(noise(2.2), 4500, 2) * np.exp(-t * 2.2) * .35
def riser(d):
    n = int(d * SR); t = np.arange(n) / n; x = noise(d); out = np.zeros(n); seg = n // 16
    for k in range(16):
        out[k * seg:(k + 1) * seg] = bp(x[k * seg:(k + 1) * seg], 400 + 500 * k, 1200 + 900 * k)
    return out * t ** 2 * .5
def saw(f, d):
    t = np.arange(int(d * SR)) / SR; x = 0
    for det in (-.12, 0, .11):
        ff = f * 2 ** (det / 12); x = x + 2 * (t * ff % 1) - 1
    return x / 3
def bass_note(m, d):
    f = mf(m); t = np.arange(int(d * SR)) / SR
    x = .6 * (2 * (t * f % 1) - 1) + .7 * np.sin(2 * np.pi * f * t)
    x = lp(x, 900) * env(len(t), .004, d * .9) ; return np.tanh(x * 1.5) * .6
def gtr(t0, note, dur, vel=2, gain=1.):
    s = gsamp(M(note), vel); n = int(min(len(s), (dur + .12) * SR)); x = s[:n].copy()
    fade = int(.06 * SR); x[-fade:] *= np.linspace(1, 0, fade)
    put(L['gtrL'], t0, x * gain); put(L['gtrR'], t0 + .013, x * gain * .85)
# ---------- score ----------
_ = None
R1 = ['D5','C5','Bb4','A4', 'Bb4','A4','G4','Fs4', 'G4','Fs4','Eb4','D4', 'Eb4','Fs4','G4','A4']
R2 = ['A4',_,'A4','Bb4', 'A4','G4','Fs4','G4', 'A4',_,_,'Bb4', 'C5','Bb4','A4','G4']
R3 = ['D5','C5','Bb4','A4', 'Bb4','A4','G4','Fs4', 'D4','Eb4','Fs4','G4', 'A4','Bb4','C5','D5']
R4 = ['D5',_,'C5','D5', 'Eb5','D5','C5','Bb4', 'A4',_,'Bb4','A4', 'G4','Fs4','Eb4','D4']
B1 = ['G4',_,_,'A4', 'Bb4',_,'A4','G4', 'Fs4',_,'G4',_, 'A4',_,_,_]
B2 = ['C5',_,_,'Bb4', 'A4',_,'G4','A4', 'Bb4',_,'C5',_, 'D5',_,_,_]
B3 = ['Eb5','D5','C5','D5', 'Eb5','D5','C5','Bb4', 'A4','Bb4','C5','Bb4', 'A4','G4','Fs4','G4']
B4 = ['A4',_,'Fs4',_, 'A4',_,'C5',_, 'D5',_,_,_, 'D5','Eb5','Fs5','G5']
A = [R1, R2, R3, R4, R1, R2, R3, R4]
B = [B1, B2, B3, B4, B1, B2, B3, R4]
ROOT_A = ['D2','D2','C2','D2'] * 2; ROOT_B = ['G2','C2','D2','D2', 'G2','C2','Eb2','D2']
CH = {'D2': ['D3','Fs3','A3'], 'C2': ['C3','Eb3','G3'], 'G2': ['G3','Bb3','D4'], 'Eb2': ['Eb3','G3','Bb3']}
sections = [('intro', 2, None, ['D2','D2']), ('A', 8, A, ROOT_A), ('B', 8, B, ROOT_B), ('A2', 8, A, ROOT_A)]
K, S, C, H, HO, DO = kick(), snare(), clap(), hat(), hat(True), doum()
bar = 0
for name, nb, mel, roots in sections:
    for b in range(nb):
        t0 = (bar + b) * 16 * ST; last = b == nb - 1
        for st in range(16):
            t = t0 + st * ST
            if st % 4 == 0: put(L['kick'], t, K)
            if name != 'intro' and st in (4, 12): put(L['snare'], t, S); put(L['snare'], t, C * .8)
            if st % 2 == 1: put(L['hat'], t, H * (1.1 if st % 4 == 2 else .9))
            if st in (6, 14) and name != 'intro': put(L['hat'], t, HO * .7)
            if st in (0, 8): put(L['darb'], t, DO)
            if st in (2, 6, 12): put(L['darb'], t, tek())
            if name in ('B','A2') and st in (3, 9, 10, 15): put(L['darb'], t, tek(.45))
            if last and name != 'A2' and st >= 12: put(L['snare'], t, S * (.4 + .15 * (st - 12)))
        r = roots[b]; rm = M(r)
        for e in range(8):  # driving 8th bass, octave on offbeats
            put(L['bass'], t0 + e * 2 * ST, bass_note(rm + (12 if e % 2 else 0), 2 * ST * .9))
        if name != 'intro':
            for n_ in CH[r]:
                x = lp(saw(mf(M(n_)), 16 * ST), 1800 if name == 'B' else 1200) * env(int(16 * ST * SR), .08, 3) * .1
                put(L['pad'], t0, x)
        if mel:
            row = mel[b]
            for st, nt in enumerate(row):
                if nt is None: continue
                d = 1; k = st + 1
                while k < 16 and row[k] is None: d += 1; k += 1
                vel = 3 if st % 4 == 0 else 2
                gtr(t0 + st * ST, nt, d * ST, vel, 1. if name != 'B' else .95)
                if name == 'B' and st % 4 == 0: gtr(t0 + st * ST, nt.replace('4', '3').replace('5', '4'), d * ST, 1, .45)
    if name != 'intro' or True:
        pass
    bar += nb
# crashes and risers at section starts
for sb in (2, 10, 18):
    put(L['fx'], sb * 16 * ST, crash())
    put(L['fx'], (sb - 2) * 16 * ST if sb > 2 else 0, riser(2 * 16 * ST) if sb > 2 else np.zeros(1))
# ---------- mix ----------
Tlen = BARS * 16 * ST; dk = np.ones(N)  # sidechain envelope from kick hits
for bb in range(BARS * 4):
    i = int(bb * 4 * ST * SR); n = int(.22 * SR); dk[i:i + n] = np.minimum(dk[i:i + n], .45 + .55 * (np.arange(n) / n) ** .6)
gtr_l = hp(L['gtrL'], 120) * .55; gtr_r = hp(L['gtrR'], 120) * .55
mono = L['kick'] * .95 + L['snare'] * .55 + L['darb'] * .5 + L['bass'] * dk * .8
pad = L['pad'] * dk
left = mono + L['hat'] * .55 + gtr_l + pad * 1.1 + L['fx'] + L['darb'] * .1
right = mono + L['hat'] * .45 + gtr_r + pad * .9 + L['fx'] * .9
ir_t = np.arange(int(1.4 * SR)) / SR; ir = rng.standard_normal(len(ir_t)) * np.exp(-ir_t * 4.5); ir = lp(ir, 6000); ir /= np.abs(ir).sum() ** .5 * 4
wetsrc = gtr_l + gtr_r + L['snare'] * .3 + pad * .5
wl = fftconvolve(wetsrc, ir)[:N] * .5; wr = fftconvolve(wetsrc, ir[::-1] * .95 + ir * .05)[:N] * .5
left += wl; right += wr
mix = np.stack([hp(left, 28), hp(right, 28)])
# loop: fold tail after end into the loop start (bar 2)
ls = int(2 * 16 * ST * SR); le = int(Tlen * SR); tail = mix[:, le:]; mix = mix[:, :le].copy(); mix[:, ls:ls + tail.shape[1]] += tail
mix /= np.sqrt(np.mean(mix ** 2)); mix *= .22            # ~ -13 dB rms
mix = np.tanh(mix * 1.3) / np.tanh(1.3); mix *= .95 / np.abs(mix).max()
out = '/home/user/audio/out'; os.makedirs(out, exist_ok=True)
(mix.T.astype(np.float32)).tofile(out + '/music.f32')
subprocess.run(['ffmpeg','-v','error','-y','-f','f32le','-ar',str(SR),'-ac','2','-i',out + '/music.f32','-c:a','libmp3lame','-b:a','128k',out + '/run-music.mp3'], check=True)
os.remove(out + '/music.f32')
print('loopStart', ls / SR, 'loopEnd', le / SR, 'dur', le / SR)
