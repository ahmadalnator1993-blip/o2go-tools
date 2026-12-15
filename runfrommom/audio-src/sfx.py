import numpy as np, subprocess, os, json
from scipy.signal import butter, sosfilt
SR = 22050; D = '/home/claude/facebookincubator/meta-open-sound/corpora/oculus-audio-pack/ogg/'
OUT = '/home/user/audio/out/sfx'; os.makedirs(OUT, exist_ok=True)
rng = np.random.default_rng(3)
def load(n):
    raw = subprocess.run(['ffmpeg','-v','error','-i',D + n + '.ogg','-f','f32le','-ac','1','-ar',str(SR),'-'], capture_output=True, check=True).stdout
    x = np.frombuffer(raw, np.float32).astype(float); i = np.argmax(np.abs(x) > .02 * np.abs(x).max()); return x[max(0, i - 20):]
def cut(x, d, fade=.06):
    x = x[:int(d * SR)].copy(); f = min(len(x), int(fade * SR)); x[-f:] *= np.linspace(1, 0, f); return x
def mix(*parts):
    n = max(len(p) + int(o * SR) for p, o, g in parts); y = np.zeros(n)
    for p, o, g in parts: i = int(o * SR); y[i:i + len(p)] += p * g
    return y
def crack(d=.035, f=2500):
    t = np.arange(int(d * SR)) / SR; x = sosfilt(butter(2, f, 'high', fs=SR, output='sos'), rng.standard_normal(len(t)))
    return x * np.exp(-t * 140)
def boom(d=.35):
    t = np.arange(int(d * SR)) / SR; f = 45 + 70 * np.exp(-t * 25); return np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t * 9)
def norm(x, peak): x = x - np.mean(x); return x / np.abs(x).max() * peak
S = {}
S['slap']  = norm(mix((cut(load('FGHTImpt_PunchRegular_OS_03'), .45), 0, 1), (crack(), 0, .9)), .9)
S['smack'] = norm(mix((cut(load('FGHTImpt_PunchHardest_OS_01'), .8), 0, 1), (crack(.05, 2000), 0, 1.1), (boom(), 0, .5)), .98)
S['kick']  = norm(cut(load('FGHTImpt_Kick_OS_01'), .5), .85)
S['hit']   = norm(mix((cut(load('FGHTImpt_PunchHarder_OS_02'), .45), 0, 1), (cut(load('WOODImpt_LargeWoodDrop_OS_01'), .45), .01, .6)), .9)
S['thump'] = norm(cut(load('WOODImpt_LargeWoodDrop_OS_01'), .5), .8)
S['ring']  = norm(cut(load('METLImpt_MetalHitSurface_OS_01'), .9, .3), .7)
S['jump']  = norm(mix((cut(load('WHSH_WhooshSmall_OS_03'), .25), 0, 1), (cut(load('CLOTHMvmt_ClothingMovement_OS_01'), .25), 0, .35)), .75)
S['slide'] = norm(mix((cut(load('WHSH_WhooshMedium_OS_02'), .3), 0, 1), (cut(load('CLOTHMvmt_ClothingMovement_OS_01'), .45), 0, .6)), .7)
S['swipe'] = norm(cut(load('WHSH_WhooshSmall_OS_02'), .15), .4)
S['warn']  = norm(cut(load('SWSH_Swoosh_OS_03'), .55), .7)
S['pick']  = norm(cut(load('UIClick_CasualPopsConfirm_OS_01'), .27), .55)
S['yay']   = norm(cut(load('UIAlert_Notification_OS_02'), 1.0, .25), .6)
S['near']  = norm(cut(load('UIMisc_Powerup_OS_02'), .8, .25), .55)
S['ride']  = norm(cut(load('UIMisc_Powerup_OS_01'), 1.0, .3), .6)
S['dad']   = norm(cut(load('MUSCStngr_ElectricGuitarPositive_OS_01'), 1.6, .4), .6)
S['hide']  = norm(cut(load('OBJBag_KnapsackNylonClose_OS_01'), .6), .6)
S['crunch']= norm(cut(load('PAPRHndl_PaperCrumple_OS_01'), .5), .6)
S['lose']  = norm(cut(load('MUSCStngr_LossMallet_OS_01'), 2.2, .5), .55)
tot = 0
for k, x in S.items():
    p = f'{OUT}/{k}.wav'
    (np.clip(x, -1, 1) * 32767).astype('<i2').tofile(p + '.raw')
    subprocess.run(['ffmpeg','-v','error','-y','-f','s16le','-ar',str(SR),'-ac','1','-i',p + '.raw',p], check=True); os.remove(p + '.raw')
    tot += os.path.getsize(p)
print(len(S), 'files', tot // 1024, 'KB')
