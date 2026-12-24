# 街上與戲台的聲音：全部用算的（沒有用到任何錄音）。小販的響器、京胡加鑼鼓、遠處的砲聲。
# 用法：python tools/make_street.py      輸出到 Resources/Sfx
import os, sys, subprocess, site
sys.path.append(site.getusersitepackages())
import numpy as np
from scipy.signal import butter, sosfilt, fftconvolve
SR = 32000; OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'MinguoRider', 'Assets', 'Resources', 'Sfx'); R = np.random.default_rng(7)
def flt(x, f, t, n=2): return sosfilt(butter(n, np.array(f) / (SR / 2), t, output='sos'), x)
def T(d): return np.arange(int(d * SR)) / SR
def modes(d, fs, amps, dec, glide=0, gt=.2):
    """一片金屬或木頭：好幾個不成整數倍的頻率各自衰減；glide 讓音高往上或往下滑"""
    t = T(d); y = np.zeros(len(t))
    for f, a, k in zip(fs, amps, dec): ph = 2 * np.pi * np.cumsum(f * (1 + glide * (1 - np.exp(-t / gt)))) / SR; y += a * np.sin(ph + R.uniform(0, 6)) * np.exp(-t * k)
    return y
def tick(d, lp, k): t = T(d); return flt(R.normal(size=len(t)), lp, 'low') * np.exp(-t * k)
def room(x, d=.5, wet=.18):
    t = T(d); h = R.normal(size=len(t)) * np.exp(-t * 9 / d * .8); h = flt(h, 4200, 'low'); y = fftconvolve(x, h)[:len(x) + int(d * SR)]; x = np.pad(x, (0, len(y) - len(x))); return x + y / np.abs(y).max() * np.abs(x).max() * wet * 2
def small_gong(v=1): return v * (modes(.7, [620, 1010, 1490, 2230, 3120], [1, .6, .5, .3, .2], [6, 7, 9, 12, 16], .13, .09) + tick(.7, 6000, 90) * .4)      # 小鑼：音往上翹
def big_gong(v=1): return v * (modes(1.8, [235, 392, 548, 790, 1130, 1620], [1, .8, .7, .5, .35, .2], [2.4, 2.8, 3.2, 4, 5, 7], -.12, .25) + tick(1.8, 5000, 40) * .5)      # 大鑼：音往下沉
def cymbal(v=1): t = T(.5); return v * flt(R.normal(size=len(t)), [2600, 9500], 'band') * np.exp(-t * 11) * 1.6
def ban(v=1): return v * (modes(.12, [1180, 2090, 3350], [1, .7, .4], [70, 85, 110]) + tick(.12, 9000, 300) * .6)      # 板鼓
def clap(v=1): return v * (modes(.3, [840, 1410, 2300], [1, .5, .3], [32, 45, 70]) + tick(.3, 7000, 260) * .5)      # 梆子
def drum(v=1, f=330): t = T(.18); return v * (np.sin(2 * np.pi * np.cumsum(f * (1 + .5 * np.exp(-t * 60))) / SR) * np.exp(-t * 32) + tick(.18, 4000, 120) * .5)
def iron(v=1): return v * (modes(.55, [2150, 3420, 4870, 6630], [1, .8, .5, .3], [11, 14, 18, 25]) + tick(.55, 11000, 200) * .5)
def bell(v=1): return v * modes(.8, [1960, 3920, 5230, 7300], [1, .5, .4, .2], [6, 9, 12, 18])
def put(d, y, at): i = int(at * SR); n = min(len(y), len(d) - i); d[i:i + n] += y[:n]
def hu(notes, beat):
    """京胡：帶滑音和顫音的弓弦聲。notes＝(半音, 拍數)，None 是休止"""
    n = int(sum(b for _, b in notes) * beat * SR); f = np.zeros(n); g = np.zeros(n); i = 0; last = None
    for p, b in notes:
        m = int(b * beat * SR); t = np.arange(m) / SR
        if p is not None:
            hz = 587.3 * 2 ** (p / 12); start = last if last else hz * .94; f[i:i + m] = hz + (start - hz) * np.exp(-t * 38); f[i:i + m] *= 1 + .009 * np.sin(2 * np.pi * 5.8 * t) * np.clip((t - .12) * 6, 0, 1)
            e = np.minimum(1, t / .018) * np.minimum(1, (m / SR - t) / .03); g[i:i + m] = e * (.75 + .25 * np.exp(-t * 7)); last = hz
        i += m
    f[f == 0] = 587; ph = np.cumsum(f) / SR; y = np.zeros(n)
    for k in range(1, 13): y += np.sin(2 * np.pi * ph * k) / k ** .85 * (f * k < 14000)
    y = flt(y, [420, 7800], 'band'); y += .9 * flt(y, [1500, 2600], 'band') + .7 * flt(y, [3000, 4200], 'band'); y += flt(R.normal(size=n), [2500, 7000], 'band') * .16 * g; return y * g
def opera():
    beat = .36; d = np.zeros(int(26 * SR)); at = .1
    for k in range(16): put(d, ban(.35 + k * .035), at); at += .16 - k * .006      # 起板：板鼓由慢到快
    for _ in range(3): put(d, big_gong(.8), at); put(d, cymbal(.6), at); put(d, ban(.8), at); put(d, small_gong(.55), at + .2); put(d, cymbal(.35), at + .3); at += .44
    put(d, big_gong(1), at); put(d, cymbal(.8), at); at += .75; st = at
    # 西皮原板味道的一段，五聲音階（0 是 D）
    a = [(4, .5), (7, .5), (9, 1), (7, .5), (4, .5), (2, 1), (4, .5), (2, .5), (0, .5), (-3, .5), (0, 2)]; b = [(7, .5), (9, .5), (12, 1), (9, .5), (7, .5), (9, 1), (7, .5), (4, .5), (2, .5), (4, .5), (7, 2)]; c = [(12, .75), (14, .25), (12, .5), (9, .5), (7, .5), (9, .5), (7, .5), (4, .5), (2, 1), (4, .25), (2, .25), (0, .5), (2, 2)]; e = [(4, .5), (7, .5), (4, .5), (2, .5), (0, 1), (-3, .5), (0, .5), (2, .5), (4, .5), (2, .5), (0, .5), (0, 2)]
    tune = a + b + c + e; y = hu(tune, beat); put(d, y * .33, at); total = sum(q for _, q in tune); k = 0
    while k < total:
        put(d, clap(.5 if k % 2 == 0 else .0), at + k * beat); put(d, ban(.22), at + (k + .5) * beat)
        if k % 8 == 7: put(d, small_gong(.35), at + k * beat)
        k += 1
    at += total * beat + .1
    for q, (f, v) in enumerate([(small_gong, .5), (big_gong, .9), (cymbal, .5), (big_gong, 1)]): put(d, f(v), at + q * .3)
    n = int((at + 3) * SR); return room(d[:n], .7, .16)
def far(seed):
    r = np.random.default_rng(seed); t = T(2.6); y = np.sin(2 * np.pi * np.cumsum(34 + 30 * np.exp(-t * 7)) / SR) * np.exp(-t * 2.3) + flt(flt(r.normal(size=len(t)), 170, 'low'), 28, 'high') * 3.2 * (np.exp(-t * 2.6) + .5 * np.exp(-(t - .5 - r.uniform(0, .3)) ** 2 * 14)); return np.tanh(y * 1.2) * np.minimum(1, t / .03) * np.minimum(1, (2.6 - t) / .6)
def seq(d, items): x = np.zeros(int(d * SR)); [put(x, y, a) for a, y in items]; return room(x)
jobs = { 'opera0': opera,
    'hawkiron0': lambda: seq(2.2, [(.0, iron(.8)), (.13, iron(.6)), (.26, iron(.7)), (.39, iron(.6)), (.9, iron(.9)), (1.03, iron(.6)), (1.16, iron(.7))]), 'hawkdrum0': lambda: seq(2, [(i * .105, drum(.6 + .4 * (i % 4 == 0), 330 if i % 2 else 295)) for i in range(8)] + [(1.05 + i * .105, drum(.7, 330 if i % 2 else 295)) for i in range(5)]),
    'hawkclap0': lambda: seq(1.8, [(0, clap(1)), (.42, clap(.8)), (.63, clap(.9)), (1.05, clap(1))]), 'hawkbell0': lambda: seq(2.2, [(i * .17 + (i % 2) * .03, bell(.5 + .3 * (i % 3 == 0))) for i in range(9)]) }
for i in range(3): jobs['farboom%d' % i] = (lambda s: lambda: far(s))(20 + i)
for name, f in jobs.items():
    y = f(); y = y / np.abs(y).max() * (.62 if name.startswith('hawk') else .8); p = os.path.join(OUT, name + '.ogg'); subprocess.run(['ffmpeg', '-v', 'error', '-y', '-f', 'f32le', '-ar', str(SR), '-ac', '1', '-i', '-', '-c:a', 'libvorbis', '-q:a', '3', p], input=y.astype('f4').tobytes(), check=True); print('%-10s %.1fs %d KB rms %.3f' % (name, len(y) / SR, os.path.getsize(p) // 1024, np.sqrt((y ** 2).mean())))
