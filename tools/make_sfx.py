# 把下載的 CC0 錄音剪成遊戲用的短音檔：python tools/make_sfx.py <下載資料夾>
# 來源與授權看 docs/素材來源.md；輸出到 Resources/Sfx/<名字><編號>.ogg（單聲道 44.1 kHz）
import os, sys, glob, subprocess, site
sys.path.append(site.getusersitepackages())
import numpy as np
from scipy.signal import butter, sosfilt
from concurrent.futures import ThreadPoolExecutor
S = os.path.abspath(sys.argv[1]); SR = 44100; OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'MinguoRider', 'Assets', 'Resources', 'Sfx'); os.makedirs(OUT, exist_ok=True)
def find(n):
    r = [f for f in glob.glob(os.path.join(S, '**', n), recursive=True) if '__MACOSX' not in f]; assert r, '找不到 ' + n; return r[0]
def load(n, sr=SR): return np.frombuffer(subprocess.run(['ffmpeg', '-v', 'error', '-i', find(n), '-ac', '1', '-ar', str(sr), '-f', 'f32le', '-'], capture_output=True).stdout, 'f4').astype('f8')
def flt(x, f, t): return sosfilt(butter(2, np.array(f) / (SR / 2), t, output='sos'), x)
def cut(x, at, d, pre=.004, fade=.35):
    """從 at 附近的真正起點剪 d 秒，頭 2 毫秒淡入、尾巴淡出"""
    a = int(max(0, at - .05) * SR); w = np.abs(x[a:a + int(.2 * SR)]); i = a + int(np.argmax(w > w.max() * .12)) - int(pre * SR); i = max(0, i); y = x[i:i + int(d * SR)].copy(); y = np.pad(y, (0, max(0, int(d * SR) - len(y))))
    k = int(.002 * SR); y[:k] *= np.linspace(0, 1, k); k = int(d * fade * SR); y[-k:] *= np.linspace(1, 0, k) ** 1.5; return y
def level(y, rms, win=.1, peak=.89):
    """前 win 秒調到同樣響度，尖峰用軟限幅壓住"""
    n = int(win * SR); y = y * rms / max(1e-6, np.sqrt((y[:n] ** 2).mean())); m = np.abs(y).max()
    return np.tanh(y / peak) * peak if m > peak * .7 else y
def save(name, y):
    if name in ('war', 'engine'):      # 會循環播放的存成原始取樣，壓縮檔的頭尾會有空隙
        z = np.interp(np.arange(0, len(y), 2), np.arange(len(y)), flt(np.concatenate([y, y]), 9500, 'low')[len(y):]); open(os.path.join(OUT, name + '.bytes'), 'wb').write((z.clip(-1, 1) * 32767).astype('<i2').tobytes()); print('%-9s %.2fs loop' % (name, len(y) / SR)); return
    f = os.path.join(OUT, name + '.ogg'); subprocess.run(['ffmpeg', '-v', 'error', '-y', '-f', 'f32le', '-ar', str(SR), '-ac', '1', '-i', '-', '-c:a', 'libvorbis', '-q:a', '4', f], input=y.astype('f4').tobytes(), check=True)
    print('%-9s %.2fs peak %.2f rms %.3f %d KB' % (name, len(y) / SR, np.abs(y).max(), np.sqrt((y ** 2).mean()), os.path.getsize(f) // 1024))
jobs = {}
# 槍聲：三種真的老步槍（莫辛納甘、有坂、溫徹斯特）、1917 左輪、M45 衝鋒槍
def gun(name, src, at, d, rms, lo=70): jobs[name] = lambda: level(cut(flt(load(src), lo, 'high'), at, d), rms, .1)
gun('rifle0', 'M_26P.wav', 1.14, .95, .30); gun('rifle1', 'E_18P.wav', .36, .95, .30); gun('rifle2', 'W_24P.wav', .76, .95, .30)
gun('pistol0', 'B_16P.wav', .60, .60, .25); gun('pistol1', 'A_42P.wav', .94, .55, .25); gun('pistol2', 'G_20P.wav', .34, .55, .25)
def far(name, src, at): jobs[name] = lambda: level(cut(flt(flt(load(src), 90, 'high'), 950, 'low'), at, 1.0, fade=.6), .15, .15)
far('far0', 'M_21P.wav', 5.03); far('far1', 'E_18P.wav', 4.50); far('far2', 'I_17P.wav', 6.86)
def war():
    r = np.random.default_rng(4); n = 6 * SR; d = np.zeros(n); src = [flt(flt(load(f), 110, 'high'), 1000, 'low') for f in ('M_21P.wav', 'E_18P.wav', 'I_17P.wav')]; sh = [level(cut(src[k], a, 1.1, fade=.7), .2, .15) for k, a in ((0, 5.03), (0, 9.18), (1, .36), (1, 4.5), (2, .6), (2, 6.86))]; bm = level(cut(load('*Muffled Distant Explosion.wav'), .1, 3, fade=.6), .2, .5)
    for _ in range(46): y = sh[r.integers(len(sh))] * r.uniform(.12, .5); i = r.integers(n); np.add.at(d, (i + np.arange(len(y))) % n, y)
    for _ in range(2): y = bm * r.uniform(.3, .5); i = r.integers(n); np.add.at(d, (i + np.arange(len(y))) % n, y)
    return np.tanh(d * .75)
jobs['war'] = war
def boom(name, src, at, d, extra=None):
    def f():
        x = cut(load(src), at, d, fade=.6)
        if extra: y = cut(load(extra[0]), extra[1], d, fade=.6); x = level(x, .3, .3) + level(y, .3, .3) * .8
        return level(x, .36, .3)
    jobs[name] = f
boom('boom0', 'cannon_fire_0.ogg', 0.05, 2.6); boom('boom1', 'Chunky Explosion.mp3', .46, 2.8, ('cannon_fire_0.ogg', .05)); boom('boom2', '*Muffled Distant Explosion.wav', .05, 2.6, ('explosion.ogg', .02))
def one(name, src, d, rms, at=None, hp=60, win=.1):
    def f(): x = flt(load(src), hp, 'high'); a = np.argmax(np.abs(x) > np.abs(x).max() * .2) / SR if at is None else at; return level(cut(x, a, d), rms, win)
    jobs[name] = f
for i, k in enumerate((1, 3, 8)): one('swing%d' % i, 'swish-%d.wav' % k, .22, .13)
for i, k in enumerate((1, 4, 8)): one('clang%d' % i, 'sword_clash.%d.ogg' % k, .75, .16)
for i, k in enumerate((3, 6)): one('parry%d' % i, 'sword_clash.%d.ogg' % k, .95, .20)
for i, k in enumerate((1, 3, 5)): one('hit%d' % i, 'qubodupPunch%02d.ogg' % k, .32, .22)
def slash(k, p):
    def f(): a = level(cut(load('sword.%d.ogg' % k), np.argmax(np.abs(load('sword.%d.ogg' % k)) > .3) / SR, .5), .12); b = level(cut(flt(load('qubodupPunch%02d.ogg' % p), 60, 'high'), .02, .5), .2); return level(a + b, .22)
    return f
for i, (k, p) in enumerate(((3, 2), (4, 4), (6, 5))): jobs['slash%d' % i] = slash(k, p)
for i, k in enumerate((1, 4)): one('thud%d' % i, 'slam_0%d.ogg' % k, .4, .22, hp=40)
for i, (k, t) in enumerate((('L1', 1), ('R1', 1), ('L2', 1), ('R2', 1))): one('step%d' % i, 'Fantozzi-Sand%s.ogg' % k, .26, .12, win=.06)
def hoof(i):
    def f(): x = flt(load('Trot.ogg'), 55, 'high'); return level(cut(x, (.49, 1.75, 2.12, 2.56)[i], .22, fade=.5), .2, .06)
    return f
for i in range(4): jobs['hoof%d' % i] = hoof(i)
one('gong', 'gong_01.ogg', 1.4, .16)
def engine():
    x = flt(load('engine_sound.mp3'), 45, 'high'); e = np.array([np.sqrt((x[int(t * SR):int((t + 3) * SR)] ** 2).mean()) for t in np.arange(3, 14, .5)]); a = int((3 + .5 * np.argmin(np.abs(e - np.median(e)))) * SR); n = 2 * SR; k = SR // 2; y = x[a:a + n + k].copy(); y[:k] = y[:k] * np.linspace(0, 1, k) ** .5 + y[n:n + k] * np.linspace(1, 0, k) ** .5; return level(y[:n], .16, 2)
jobs['engine'] = engine
def yell(at, d):
    def f(): x = flt(load('crowd_shouting_0.ogg'), 150, 'high'); y = x[int(at * SR):int((at + d) * SR)].copy(); k = int(.25 * SR); y[:k] *= np.linspace(0, 1, k); k = int(.9 * SR); y[-k:] *= np.linspace(1, 0, k); return level(y, .16, d)
    return f
jobs['shout0'] = yell(2, 3.2); jobs['shout1'] = yell(14, 3.2)
if __name__ == '__main__':
    with ThreadPoolExecutor(4) as ex:
        for n, y in ex.map(lambda k: (k, jobs[k]()), jobs): save(n, y)
