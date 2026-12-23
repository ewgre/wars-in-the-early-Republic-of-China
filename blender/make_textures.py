"""產生寫實畫風用的材質貼圖（全部由程式運算，不需要外部素材）。
用法: blender --background --python make_textures.py -- <Resources/Textures 資料夾> <預覽圖資料夾>
surface.bytes: 16 層 512x512 RGBA。R=明暗(0.5 為原色) G,B=法線 xy A=光滑度
leaves.bytes:  1024x1024 RGBA 圖集。左下闊葉、右下松枝、左上柳條、右上草叢
"""
import numpy as np, os, sys, zlib, struct
OUT, PRE = sys.argv[sys.argv.index("--") + 1:][:2]
os.makedirs(OUT, exist_ok=True); os.makedirs(PRE, exist_ok=True)
N = 512
Y, X = np.mgrid[0:N, 0:N] / N          # X 向右、Y 向上，0..1，可無縫拼接


def fbm(seed, beta=1.8, ax=1.0, ay=1.0, lo=1, hi=256):
    """頻域濾波雜訊，天生可拼接。ax, ay 越大，該方向變化越慢（拉長）。"""
    r = np.random.default_rng(seed)
    k = np.fft.fftfreq(N) * N
    ky, kx = np.meshgrid(k, k, indexing="ij")
    f = np.sqrt((kx * ax) ** 2 + (ky * ay) ** 2)
    amp = np.where((f >= lo) & (f <= hi), np.maximum(f, 1e-6) ** (-beta), 0)
    v = np.real(np.fft.ifft2(np.fft.fft2(r.standard_normal((N, N))) * amp))
    v = (v - v.mean()) / (v.std() + 1e-9)
    return np.clip(.5 + v * .2, 0, 1)


def pack(a, h, bump, s):
    dx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * bump
    dy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * bump
    l = np.sqrt(dx * dx + dy * dy + 1)
    s = np.broadcast_to(np.asarray(s, float), (N, N))
    return np.stack([a, .5 - dx / l * .5, .5 - dy / l * .5, s], -1)


def blocks(rows, cols, gap, seed):
    """交錯砌塊：回傳 (高度, 每塊隨機值)"""
    r = np.random.default_rng(seed)
    v = Y * rows; row = np.floor(v).astype(int)
    u = X * cols + (row % 2) * .5; col = np.floor(u).astype(int) % cols
    fu, fv = u - np.floor(u), v - row
    d = np.minimum(np.minimum(fu, 1 - fu) / cols, np.minimum(fv, 1 - fv) / rows)
    return np.clip(d / gap, 0, 1) ** .6, r.random((rows, cols))[row % rows, col]


L = []
f1, f2, f3 = fbm(1), fbm(2, 1.2), fbm(3, 2.2)
L.append(pack(.5 + .16 * (f1 - .5) + .1 * (f2 - .5), f2, 1.2, .22))                                              # 0 素面
wv = np.sin(X * 2 * np.pi * 64) * np.sin(Y * 2 * np.pi * 64)
wr = fbm(4, 2.3, 1.0, .45, 2, 40)
L.append(pack(.49 + .06 * wv + .09 * (wr - .5) + .14 * (f1 - .5), wr * 1.0 + wv * .02, 8, .08))                # 1 布
L.append(pack(.5 + .1 * (f1 - .5) + .06 * (f2 - .5), fbm(5, .6, lo=30), .5, .32))                                # 2 皮膚
rid = 1 - np.abs(fbm(6, 1.1, lo=8) * 2 - 1)
L.append(pack(.5 + .3 * (f1 - .5) - .22 * np.clip(rid - .8, 0, 1), -rid * .25 + f1 * .3, 5, .3 + .25 * f1))      # 3 皮革
sc = fbm(7, .5, 12, .4, 4)
L.append(pack(.5 + .22 * (sc - .5) + .3 * (f1 - .5), sc, .8, .5 + .3 * (f1 - .5)))                               # 4 金屬
gr = fbm(8, 1.1, .35, 7, 2); pl = X * 5; pd = np.minimum(pl % 1, 1 - pl % 1)
seam = np.clip(pd / .035, 0, 1); tone = np.random.default_rng(9).random(5)[np.floor(pl).astype(int) % 5]
L.append(pack((.46 + .5 * (gr - .5) + .12 * (tone - .5) + .12 * (f1 - .5)) * (.35 + .65 * seam), seam * .5 + gr * .5, 5, .16))   # 5 木
rv = Y * 8; rr = np.floor(rv); rf = rv - rr; ru = X * 10 + (rr % 2) * .5; rc = np.abs((ru % 1) - .5) * 2
th = (1 - rf) * .6 + np.sqrt(np.clip(1 - rc ** 2, 0, 1)) * .5
rt = np.random.default_rng(10).random((8, 10))[rr.astype(int) % 8, np.floor(ru).astype(int) % 10]
L.append(pack((.5 + .2 * (rt - .5) + .3 * (f1 - .5)) * (.5 + .5 * np.clip((1 - rf) * 5, 0, 1)) * (.6 + .4 * np.sqrt(np.clip(1 - rc ** 4, 0, 1))), th, 7, .2))  # 6 瓦
bh, bt = blocks(16, 8, .006, 11)
L.append(pack((.5 + .26 * (bt - .5) + .3 * (f1 - .5) + .16 * (f2 - .5)) * (.72 + .28 * bh), bh * .6 + f2 * .35, 5, .1))          # 7 磚
drip = fbm(12, 1.6, .5, 5, 1, 60); cr = 1 - np.abs(fbm(13, 1.5, lo=3) * 2 - 1); crack = np.clip((cr - .975) * 40, 0, 1)
L.append(pack(.5 + .3 * (f3 - .5) + .24 * (drip - .5) + .1 * (f2 - .5) - .16 * crack, f2 * .5 + f1 * .5 - crack * .15, 3, .08))  # 8 灰泥
sh, st = blocks(6, 4, .012, 14)
L.append(pack((.5 + .2 * (st - .5) + .32 * (f1 - .5) + .18 * (f2 - .5)) * (.55 + .45 * sh), sh * .8 + f1 * .6 + f2 * .3, 6, .14))  # 9 石塊
sp = fbm(15, .7, lo=12)
L.append(pack(.5 + .8 * (sp - .5) + .3 * (f1 - .5), sp, 5, .1))                                                 # 10 葉叢
stw = fbm(16, .7, .3, 6, 6)
L.append(pack(.5 + .85 * (stw - .5) + .2 * (f1 - .5), stw, 6, .1))                                              # 11 稻草
fr = fbm(17, .7, .6, 3.5, 16)
L.append(pack(.5 + .3 * (fr - .5) + .2 * (f3 - .5), fr, 1.4, .3))                                               # 12 毛髮
ga, gb = fbm(18, .55, 1.6, .5, 14), fbm(19, .55, .5, 1.6, 14)
gg = np.maximum(ga, gb)
L.append(pack(.40 + .95 * (gg - .58) + .3 * (f1 - .5), gg, 5, .06))                                             # 13 草地
r = np.random.default_rng(20); peb = np.zeros((N, N)); pt = np.zeros((N, N))
for _ in range(420):
    cx, cy, q, t = r.random(), r.random(), r.uniform(.004, .014), r.uniform(-.14, .16)
    dx = np.abs(X - cx); dy = np.abs(Y - cy); d = np.hypot(np.minimum(dx, 1 - dx), np.minimum(dy, 1 - dy) * 1.3) / q
    m = np.clip(1 - d * d, 0, 1); pt = np.where(m > peb, t, pt); peb = np.maximum(peb, m)
L.append(pack(.5 + .36 * (f1 - .5) + .3 * (f2 - .5) + pt * (peb > .1), f1 * .7 + f2 * .4 + np.sqrt(peb) * .25, 7, .08))  # 14 泥土
rk = 1 - np.abs(fbm(21, 1.5, lo=2) * 2 - 1)
L.append(pack(.46 + .5 * (f1 - .5) + .3 * (.8 - rk) + .2 * (f2 - .5), f1 * 1.2 - rk * .5 + f2 * .3, 10, .1))     # 15 岩石

arr = (np.clip(np.stack(L), 0, 1) * 255 + .5).astype(np.uint8)
arr.tofile(os.path.join(OUT, "surface.bytes"))

# ---------------------------------------------------------------- 樹葉與草
M = 512
yy, xx = np.mgrid[0:M, 0:M] / M


class Card:
    def __init__(s, base):
        s.rgb = np.ones((M, M, 3)) * base; s.a = np.zeros((M, M))

    def leaf(s, x, y, ang, ln, wd, col):
        c, q = np.cos(ang), np.sin(ang)
        x0, x1 = int(max(0, (x - ln) * M)), int(min(M, (x + ln) * M + 1)); y0, y1 = int(max(0, (y - ln) * M)), int(min(M, (y + ln) * M + 1))
        if x1 <= x0 or y1 <= y0:
            return
        px, py = xx[y0:y1, x0:x1] - x, yy[y0:y1, x0:x1] - y
        u = (px * c + py * q) / ln; v = (-px * q + py * c) / wd
        w = np.clip(1 - np.abs(u * 2 - 1) ** 2.2, 0, 1)
        m = (u > 0) & (u < 1) & (np.abs(v) < w)
        sh = 1.05 - .28 * (v > 0) - .3 * (np.abs(v) < .1) + .12 * u
        for k in range(3):
            t = s.rgb[y0:y1, x0:x1, k]; t[m] = (col[k] * sh)[m]
        s.a[y0:y1, x0:x1][m] = 1

    def stem(s, x0, y0, x1, y1, w, col):
        d = np.array([x1 - x0, y1 - y0]); l2 = d @ d
        t = np.clip(((xx - x0) * d[0] + (yy - y0) * d[1]) / l2, 0, 1)
        m = np.hypot(xx - x0 - t * d[0], yy - y0 - t * d[1]) < w * (1.2 - t)
        s.rgb[m] = col; s.a[m] = 1

    def out(s):
        e = 6; s.a[:e] = s.a[-e:] = 0; s.a[:, :e] = s.a[:, -e:] = 0
        return np.dstack([s.rgb, s.a])


rn = np.random.default_rng(30)
g = lambda lo=.62, hi=1.1: np.array([.80, .86, .62]) * rn.uniform(lo, hi) * np.array([rn.uniform(.9, 1.1), 1, rn.uniform(.8, 1.1)])
br = np.array([.34, .27, .2])
A = Card([.56, .62, .42])                       # 闊葉：放射狀小枝加葉
for i in range(9):
    a = i * 2.4; A.stem(.5, .5, .5 + .36 * np.cos(a), .5 + .36 * np.sin(a), .006, br)
for i in range(330):
    a, d = rn.uniform(0, 6.28), .42 * np.sqrt(rn.random()); A.leaf(.5 + d * np.cos(a), .5 + d * np.sin(a), a + rn.normal(0, .9), rn.uniform(.055, .1), rn.uniform(.015, .025), g(.5 + .3 * d, 1.1))
B = Card([.46, .55, .42])                       # 松枝：左邊是枝幹，向右伸展
B.stem(.01, .5, .96, .5, .010, br)
for i in range(26):
    x = .04 + i * .034; ln = .44 * (1 - x * .8)
    for sg in (-1, 1):
        a = sg * rn.uniform(.75, 1.05); ex, ey = x + ln * np.cos(a), .5 + ln * np.sin(a); B.stem(x, .5, ex, ey, .004, br)
        for k in range(26):
            t = k / 26; B.leaf(x + (ex - x) * t, .5 + (ey - .5) * t, a + rn.choice([-1, 1]) * rn.uniform(.35, .8), rn.uniform(.035, .06), .0042, g(.5, 1.0))
D = Card([.6, .66, .42])                        # 柳條：由上往下垂
for i in range(9):
    x = .1 + i * .1; b = rn.uniform(.04, .3); x2 = x + rn.uniform(-.04, .04); D.stem(x, .98, x2, b, .003, br)
    for k in range(46):
        t = k / 46; D.leaf(x + (x2 - x) * t, .98 + (b - .98) * t, -1.57 + rn.choice([-1, 1]) * rn.uniform(.2, .7), rn.uniform(.05, .085), .0085, g(.65, 1.1))
E = Card([.62, .62, .4])                        # 草叢：由底部向上散開
for i in range(95):
    x = rn.uniform(.2, .8); lean = (x - .5) * 1.1 + rn.normal(0, .16); h = rn.uniform(.35, .93) * (1 - abs(x - .5) * .7); px, py = x, .0; col = g(.6, 1.1)
    if rn.random() < .25: col = np.array([.95, .85, .58]) * rn.uniform(.7, 1.05)
    for k in range(14):
        t = k / 14; nx, ny = x + lean * h * t * t, h * t; E.stem(px, py, nx, ny, .0075 * (1 - t) + .0012, col * (.5 + .55 * t)); px, py = nx, ny
ea = E.out(); ea[:8, :, 3] = E.a[8:9]
top = np.concatenate([D.out(), ea], 1); bot = np.concatenate([A.out(), B.out()], 1)
atlas = (np.clip(np.concatenate([bot, top], 0), 0, 1) * 255 + .5).astype(np.uint8)
atlas.tofile(os.path.join(OUT, "leaves.bytes"))


def png(path, im):
    h, w, c = im.shape; raw = b"".join(b"\0" + im[h - 1 - i].tobytes() for i in range(h))
    ch = lambda t, d: struct.pack(">I", len(d)) + t + d + struct.pack(">I", zlib.crc32(t + d))
    open(path, "wb").write(b"\x89PNG\r\n\x1a\n" + ch(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, {3: 2, 4: 6}[c], 0, 0, 0)) + ch(b"IDAT", zlib.compress(raw, 6)) + ch(b"IEND", b""))


sheet = np.concatenate([np.concatenate([np.repeat(arr[i * 8 + j][::2, ::2, :1], 3, 2) for j in range(8)], 1) for i in (1, 0)], 0)
png(os.path.join(PRE, "tex_surface.png"), sheet)
bg = atlas[..., :3] * (atlas[..., 3:] / 255.) + np.array([150, 170, 200]) * (1 - atlas[..., 3:] / 255.)
png(os.path.join(PRE, "tex_leaves.png"), bg.astype(np.uint8))
print("TEXTURES OK", arr.shape, atlas.shape)
