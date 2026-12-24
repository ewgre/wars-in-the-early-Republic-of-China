# 第二代樹木（只有電腦版）：先把實拍的單片葉子拼成一叢一叢的貼圖集，再長出樹枝、把葉叢掛上去。不需要 Blender。
# 用法: python hd2_tree.py <Poly Haven 植物資料夾> <HD2 輸出資料夾> [atlas|trees]
# 輸出 Leaf_A.png（4x4 圖集）與 Arch/*.bytes（格式同 hd2_arch.py，種類 5 是葉片，x.w 是隨風擺動的程度）
import sys, os, math, random, struct, zlib
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageChops
from scipy import ndimage
SRC, OUT = sys.argv[1], sys.argv[2]; ONLY = sys.argv[3] if len(sys.argv) > 3 else ''
C = 512; SS = 1024      # 每格大小；先畫兩倍再縮
rnd = random.Random(5)


# ------------------------------------------------------------ 貼圖集
def sheet(n, part=''):
    q = n + ('_' + part if part else ''); d = os.path.join(SRC, n, 'textures', q); f = d + '_diff_1k'
    a = Image.open(f + ('.png' if os.path.exists(f + '.png') else '.jpg')).convert('RGB'); return a, np.asarray(Image.open(d + '_alpha_1k.png').convert('L'))


def pieces(n, part='', box=(0, 0, 1024, 1024), lo=2500, hi=90000, open_=7):
    """切出單片葉子：先去掉貼圖邊緣拉長的雜線，再取一塊一塊相連的區域"""
    im, al = sheet(n, part); m = np.zeros(al.shape, bool); x0, y0, x1, y1 = box; m[y0:y1, x0:x1] = al[y0:y1, x0:x1] > 110
    core = ndimage.binary_opening(m, np.ones((open_, open_))) if open_ else m; lab, k = ndimage.label(core); out = []
    for i, s in enumerate(ndimage.find_objects(lab)):
        c = lab[s] == i + 1; a = c.sum()
        if not lo < a < hi or s[0].start <= y0 or s[1].start <= x0 or s[0].stop >= y1 or s[1].stop >= x1: continue
        h, w = c.shape
        if a < .3 * h * w and open_: continue
        g = im.crop((s[1].start, s[0].start, s[1].stop, s[0].stop)).convert('RGBA'); g.putalpha(Image.fromarray((c * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(.7))); out.append(g)
    return out


def upright(g):
    """把葉子的長軸轉成直的，葉柄（較窄的一端）朝下"""
    a = np.asarray(g)[..., 3] > 100; y, x = np.nonzero(a); q = np.cov(np.stack([x, y])); w, v = np.linalg.eigh(q); d = v[:, 1]; ang = math.degrees(math.atan2(d[0], d[1])); r = g.rotate(-ang, expand=True, resample=Image.BICUBIC); r = r.crop(r.getbbox()); a = np.asarray(r)[..., 3] > 100; h = a.shape[0]
    return r.rotate(180) if a[:h // 4].sum() < a[-h // 4:].sum() * .8 else r


def tone(g, mul, sat=1.0):
    a = np.asarray(g).astype(np.float32); l = a[..., :3].mean(2, keepdims=True); a[..., :3] = np.clip((l + (a[..., :3] - l) * sat) * np.float32(mul), 0, 255); return Image.fromarray(a.astype(np.uint8), 'RGBA')


def even(g, target, amt=.75):
    """讓每片葉子的平均色靠近目標色，紋理留著"""
    a = np.asarray(g).astype(np.float32); m = a[..., 3] > 100; avg = a[..., :3][m].mean(0); k = 1 + (np.float32(target) / np.maximum(avg, 4) - 1) * amt; a[..., :3] = np.clip(a[..., :3] * k, 0, 255); return Image.fromarray(a.astype(np.uint8), 'RGBA')


def put(cell, g, x, y, ang, ln):
    """把葉柄放在 (x, y)，葉尖朝 ang（0 是往上、順時針），長 ln 像素"""
    k = ln / g.height; s = g.resize((max(2, int(g.width * k)), max(2, int(ln))), Image.LANCZOS); R = int(math.hypot(s.width, s.height * 2)) + 4; b = Image.new('RGBA', (R, R)); b.paste(s, (R // 2 - s.width // 2, R // 2 - s.height)); b = b.rotate(-ang, resample=Image.BICUBIC); cell.alpha_composite(b.crop(b.getbbox()), (0, 0)) if False else over(cell, b, int(x - R / 2), int(y - R / 2))


def over(cell, b, x, y):
    x0, y0 = max(0, x), max(0, y); x1, y1 = min(cell.width, x + b.width), min(cell.height, y + b.height)
    if x1 > x0 and y1 > y0: cell.alpha_composite(b.crop((x0 - x, y0 - y, x1 - x, y1 - y)), (x0, y0))


def line(cell, pts, w0, w1, col):
    d = ImageDraw.Draw(cell); n = len(pts) - 1
    for i in range(n):
        w = w0 + (w1 - w0) * i / n; d.line([pts[i], pts[i + 1]], fill=col + (255,), width=max(1, int(w))); d.ellipse([pts[i + 1][0] - w / 2, pts[i + 1][1] - w / 2, pts[i + 1][0] + w / 2, pts[i + 1][1] + w / 2], fill=col + (255,))


def curve(x, y, a, ln, bend, n=10):
    p = [(x, y)]
    for i in range(n): x += math.sin(math.radians(a)) * ln / n; y -= math.cos(math.radians(a)) * ln / n; a += bend / n; p.append((x, y))
    return p, a


def cluster(leaves, size, dens, spread=38, target=None, twig=(82, 66, 46), stems=7, vary=.2):
    c = Image.new('RGBA', (SS, SS)); todo = []
    for s in range(stems):
        f = s / max(1, stems - 1) * 2 - 1; a = f * spread * 1.6 + rnd.uniform(-6, 6); L = SS * (.80 - .26 * abs(f)) * rnd.uniform(.9, 1.05); p, _ = curve(SS / 2, SS * .985, a * .55, L, a * .8); line(c, p, 11, 3, twig)
        for k in range(dens):
            t = .22 + .78 * (k + rnd.random()) / dens; i = min(len(p) - 2, int(t * (len(p) - 1))); x, y = p[i]; q, r = p[i + 1]; b = math.degrees(math.atan2(q - x, y - r)); todo.append((rnd.random(), x, y, b + rnd.choice([-1, 1]) * rnd.uniform(18, 74)))
        todo.append((1, p[-1][0], p[-1][1], a + rnd.uniform(-12, 12)))
    todo.sort()
    for z, x, y, a in todo:
        g = rnd.choice(leaves); v = (.62 + .5 * z) * rnd.uniform(1 - vary * .6, 1 + vary * .6); g = tone(even(g, target) if target else g, (v * rnd.uniform(.95, 1.08), v, v * rnd.uniform(.88, 1.04))); put(c, g, x, y, a, size * rnd.uniform(.75, 1.15))
    return c


def needles(c, pts, ln, step, ang, cols, w=3):
    d = ImageDraw.Draw(c)
    for (x, y), (q, r) in zip(pts, pts[1:]):
        b = math.degrees(math.atan2(q - x, y - r)); n = max(1, int(math.hypot(q - x, r - y) / step))
        for i in range(n):
            t = i / n; px, py = x + (q - x) * t, y + (r - y) * t
            for s in (-1, 1):
                a = math.radians(b + s * ang * rnd.uniform(.55, 1.25)); L = ln * rnd.uniform(.7, 1.1); k = rnd.choice(cols); v = rnd.uniform(.7, 1.2); d.line([(px, py), (px + math.sin(a) * L, py - math.cos(a) * L)], fill=tuple(int(min(255, e * v)) for e in k) + (255,), width=w)


def finish(cells):
    A = Image.new('RGBA', (C * 4, C * 4))
    for i, c in enumerate(cells):
        a = np.asarray(c).astype(np.float32) / 255; al = a[..., 3:]; pm = np.dstack([a[..., :3] * al, al]); pm = pm.reshape(C, SS // C, C, SS // C, 4).mean((1, 3)); al = pm[..., 3:]; rgb, wt = pm[..., :3].copy(), al.copy(); fill, k = np.zeros_like(rgb), np.zeros_like(wt)      # 空白處填上附近葉子的顏色，縮圖時才不會出現黑邊
        for s in (1, 3, 9, 30, 90):
            b, w = ndimage.gaussian_filter(rgb, (s, s, 0)), ndimage.gaussian_filter(wt, (s, s, 0)); m = np.clip(w * 60, 0, 1) * (1 - k); fill += b / np.maximum(w, 1e-5) * m; k += m
        o = np.where(al > .02, rgb / np.maximum(al, 1e-4), fill); al = np.clip(al * 1.12, 0, 1); al[:3] = al[-1:] = 0; al[:, :3] = al[:, -3:] = 0
        A.paste(Image.fromarray((np.clip(np.dstack([o, al]), 0, 1) * 255 + .5).astype(np.uint8), 'RGBA'), (i % 4 * C, i // 4 * C))
    return A


def atlas():
    U = lambda l: [upright(g) for g in l]
    big = U(pieces('island_tree_02', 'leaves', (0, 0, 900, 1010), 6000, 60000, 13)); oval = U(pieces('searsia_lucida', '', (0, 0, 610, 410), 2500, 40000, 9)); slim = U(pieces('shrub_02', '', (170, 0, 1024, 960), 4000, 60000, 17)); heart = U(pieces('shrub_03', '', (0, 0, 780, 960), 5000, 90000, 15)); fr = [upright(g) for g in pieces('jacaranda_tree', 'leaves', (0, 0, 1024, 1024), 9000, 900000, 0)]; fern = U(pieces('fern_02', '', (60, 0, 880, 1000), 8000, 200000, 9)); weed = U(pieces('weed_plant_02', '', (250, 0, 940, 1024), 12000, 300000, 25))
    print('sprites', len(big), len(oval), len(slim), len(heart), len(fr), len(fern), len(weed)); out = [None] * 16; BLANK = lambda: Image.new('RGBA', (SS, SS))
    out[0] = cluster(big, 190, 9, target=(84, 104, 48)); out[1] = cluster(oval, 128, 14, target=(98, 116, 62), stems=9)
    cols = [(62, 82, 48), (76, 94, 54), (52, 70, 44), (92, 104, 62)]
    c = BLANK()      # 2 松針：一枝分幾叉，每叉末端一團長針
    for f in (-1, -.62, -.3, 0, .3, .62, 1):
        p, _ = curve(SS / 2, SS * .98, f * 46, SS * (.72 - .2 * abs(f)), f * 34); line(c, p, 13, 6, (84, 66, 48)); needles(c, p[3:], 135, 3.2, 40, cols, 4); needles(c, curve(p[-1][0], p[-1][1], f * 70, 60, 0, 3)[0], 130, 2, 32, cols, 4)
    out[2] = c; c = BLANK()      # 3 杉樹的平展枝
    p, _ = curve(SS / 2, SS * .985, 0, SS * .92, 0); line(c, p, 14, 4, (78, 60, 44))
    for i in range(17):
        t = i / 17; y = SS * (.95 - .86 * t); L = SS * .47 * (1 - t) ** .75 * min(1, .55 + t * 3) + 26
        for s in (-1, 1): q, _ = curve(SS / 2, y + rnd.uniform(-8, 8), s * rnd.uniform(52, 64), L, -s * 20); line(c, q, 6, 2, (84, 68, 48)); needles(c, q, 30, 2.6, 52, cols, 4)
    needles(c, p, 34, 3, 48, cols, 4); out[3] = c; c = BLANK()      # 4 柳條（往下垂，貼圖上端是枝條根部）
    for i in range(9):
        x = SS * (.10 + .1 * i); p, _ = curve(x, 4, 180 + rnd.uniform(-5, 5), SS * rnd.uniform(.72, .97), rnd.uniform(-9, 9), 22); line(c, p, 6, 2, (112, 104, 58))
        for (x, y), (q, r) in list(zip(p, p[1:]))[1:]:
            for s in (-1, 1): put(c, tone(even(rnd.choice(slim), (112, 132, 66), .85), rnd.uniform(.75, 1.15)), x, y + rnd.uniform(-14, 14), 180 + s * rnd.uniform(14, 40), rnd.uniform(78, 118))
    out[4] = c; c = BLANK()      # 5 羽狀葉（槐樹、合歡）
    for k in range(13): a = (k * 53 % 13) / 12 * 150 - 75; put(c, tone(even(fr[k % len(fr)], (98, 116, 58), .6), .68 + .035 * k), SS / 2 + rnd.uniform(-30, 30), SS * (.99 - .02 * k), a, SS * rnd.uniform(.60, .74) * (1.12 - abs(a) / 190))
    out[5] = c; out[6] = cluster(heart, 118, 12, target=(170, 142, 52), stems=9, vary=.3); c = BLANK()      # 7 竹葉
    for f in (-1, -.5, 0, .5, 1):
        p, _ = curve(SS / 2, SS * .985, f * 40, SS * (.72 - .16 * abs(f)), f * 40); line(c, p, 7, 3, (124, 128, 66))
        for i in range(2, len(p)):
            for s in (-1, 1, 0): put(c, tone(even(rnd.choice(slim), (116, 134, 60), .9), rnd.uniform(.72, 1.18)), p[i][0], p[i][1], f * 50 + s * rnd.uniform(24, 60) + rnd.uniform(-14, 14), rnd.uniform(150, 230))
    out[7] = c; c = BLANK(); d = ImageDraw.Draw(c)      # 8 棕櫚葉
    for i in range(74):
        t = i / 74; y = SS * (.97 - .9 * t); L = SS * .46 * math.sin(math.pi * min(1, .22 + t * .80)) ** .7
        for s in (-1, 1): a = math.radians(s * (62 - 34 * t + rnd.uniform(-4, 4))); v = rnd.uniform(.72, 1.15); x1, y1 = SS / 2 + math.sin(a) * L, y - math.cos(a) * L; n = 9; d.polygon([(SS / 2, y - n), (SS / 2 + math.sin(a) * L * .5, y - math.cos(a) * L * .5 - n), (x1, y1 + 14), (SS / 2 + math.sin(a) * L * .5, y - math.cos(a) * L * .5 + n), (SS / 2, y + n)], fill=(int(98 * v), int(116 * v), int(54 * v), 255))
    line(c, [(SS / 2, SS), (SS / 2, SS * .06)], 16, 4, (138, 132, 78)); out[8] = c; c = BLANK()      # 9 芭蕉葉
    g = weed[int(np.argmax([w.height for w in weed]))]; put(c, tone(even(g, (98, 124, 54), .8), 1), SS / 2, SS * .99, 0, SS * .96); a = np.asarray(c).copy(); yy, xx = np.mgrid[0:SS, 0:SS]
    for i in range(34):
        t = rnd.uniform(.12, .85); s = rnd.choice([-1, 1]); w = rnd.uniform(1.5, 7); a[..., 3][(np.abs((yy - SS * t) + (xx - SS / 2) * s * .55) < w * np.clip(np.abs(xx - SS / 2) / 160 - .25, 0, 1.6)) & ((xx - SS / 2) * s > 24)] = 0
    out[9] = Image.fromarray(a, 'RGBA'); c = BLANK()      # 10 蕨叢
    for k in range(11): a = (k * 37 % 11) / 10 * 156 - 78; put(c, tone(even(fern[k % len(fern)], (72, 104, 42), .6), .62 + .045 * k), SS / 2 + a * 1.2, SS * .995, a, SS * (.92 - abs(a) / 260))
    out[10] = c; c = BLANK()      # 11 枯枝
    def fork(x, y, a, L, w, lv):
        p, e = curve(x, y, a, L, rnd.uniform(-28, 28), 6); line(c, p, w, w * .55, (108, 98, 86))
        if lv < 4:
            for k in range(3 if lv < 2 else 2): i = rnd.randint(2, 6); fork(p[i][0], p[i][1], a + rnd.choice([-1, 1]) * rnd.uniform(18, 52), L * rnd.uniform(.5, .72), w * .55, lv + 1)
    fork(SS / 2, SS * .99, 0, SS * .42, 17, 0); fork(SS / 2, SS * .99, -24, SS * .36, 11, 1); fork(SS / 2, SS * .99, 26, SS * .36, 11, 1); out[11] = c

    def blades(n, cols, h0, h1, w, droop, wide=.4):
        c = BLANK(); d = ImageDraw.Draw(c)
        for i in range(n):
            f = rnd.uniform(-1, 1); L = SS * rnd.uniform(h0, h1) * (1 - .25 * abs(f)); p, _ = curve(SS / 2 + f * SS * wide * .55, SS * .997, f * 24 + rnd.uniform(-8, 8), L, f * droop + rnd.uniform(-20, 20), 9); k = rnd.choice(cols); v = rnd.uniform(.62, 1.15); m = len(p); l, r = [], []
            for j, (x, y) in enumerate(p): e = w * (1 - (j / (m - 1)) ** 1.6) * .5 + .8; l.append((x - e, y)); r.append((x + e, y))
            d.polygon(l + r[::-1], fill=tuple(int(min(255, q * v)) for q in k) + (255,)); yield_ = p[-1]
            if h0 > .8 and rnd.random() < .55:      # 麥穗
                for j in range(9): x, y = p[-1][0] + rnd.uniform(-2, 2), p[-1][1] + j * 11; d.ellipse([x - 11, y - 11, x + 11, y + 9], fill=tuple(int(q * rnd.uniform(.85, 1.15)) for q in (186, 154, 82)) + (255,)); d.line([(x, y), (x + rnd.uniform(-34, 34), y - 62)], fill=(196, 168, 98, 255), width=2)
        return c
    out[12] = blades(135, [(104, 118, 62), (88, 106, 52), (126, 130, 74), (146, 138, 86)], .4, .93, 15, 60); out[13] = blades(110, [(176, 154, 102), (156, 132, 84), (196, 174, 122), (134, 118, 76)], .4, .95, 10, 70); out[14] = blades(64, [(172, 148, 78), (150, 134, 70), (188, 162, 92)], .82, .93, 13, 16)
    c = blades(46, [(92, 108, 56), (110, 118, 64)], .3, .62, 11, 60)      # 15 野花雜草
    for k in range(13): a = rnd.uniform(-70, 70); put(c, tone(even(rnd.choice(weed), (92, 112, 54), .6), rnd.uniform(.7, 1.1)), SS / 2 + a * 1.4, SS * .995, a, SS * rnd.uniform(.3, .52))
    d = ImageDraw.Draw(c)
    for k in range(16):
        p, _ = curve(SS / 2 + rnd.uniform(-90, 90), SS * .99, rnd.uniform(-34, 34), SS * rnd.uniform(.45, .85), rnd.uniform(-20, 20)); line(c, p, 5, 3, (104, 116, 62)); x, y = p[-1]; col = rnd.choice([(214, 204, 168), (196, 168, 74), (150, 124, 164)])
        for j in range(9): b = j * .698; d.ellipse([x + math.cos(b) * 15 - 9, y + math.sin(b) * 12 - 8, x + math.cos(b) * 15 + 9, y + math.sin(b) * 12 + 8], fill=col + (255,))
        d.ellipse([x - 8, y - 7, x + 8, y + 7], fill=(150, 112, 44, 255))
    out[15] = c; finish(out).save(os.path.join(OUT, 'Leaf_A.png'), optimize=True); print('ATLAS ok')


# ------------------------------------------------------------ 長樹（Unity 座標：y 往上）
V = lambda *a: np.array(a, np.float64)
def unit(a): return a / max(1e-9, np.linalg.norm(a))
def hx(h): return np.array([int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)])


class Mesh:
    def __init__(s): s.p, s.n, s.t, s.c, s.u, s.x, s.i = [], [], [], [], [], [], []
    def v(s, p, n, t, c, u, ao, kind, layer, wind): s.p.append(p); s.n.append(n); s.t.append(t); s.c.append(c); s.u.append(u); s.x.append((ao, kind, layer, wind)); return len(s.p) - 1

    def tube(s, pts, rad, col, sides, layer, su, wind0=0, wind1=0, ao=1, flare=0):
        """樹幹樹枝：pts 是路徑，rad 是每一點的粗細"""
        n = len(pts); prev = None; L = 0; ref = V(1, 0, 0) if abs(unit(pts[-1] - pts[0])[0]) < .8 else V(0, 0, 1)
        for i in range(n):
            d = unit(pts[min(n - 1, i + 1)] - pts[max(0, i - 1)]); a = unit(np.cross(d, ref)); b = np.cross(d, a); L += np.linalg.norm(pts[i] - pts[i - 1]) if i else 0; ring = []; reps = max(1, round(2 * math.pi * rad[0] * su))
            for k in range(sides + 1):
                f = k / sides * 2 * math.pi; nn = a * math.cos(f) + b * math.sin(f); r = rad[i] * (1 + (flare * max(0, 1 - L / 1.1) ** 2 * (.55 + .45 * math.cos(f * 5 + 1)) if flare else 0)); ring.append(s.v(pts[i] + nn * r, nn, np.append(d, 1), col, (k / sides * reps, L * su), ao * (.62 + .38 * min(1, L / 1.2) if flare else 1), 0, layer, wind0 + (wind1 - wind0) * i / (n - 1)))
            if prev:
                for k in range(sides): s.i += [prev[k], ring[k], prev[k + 1], prev[k + 1], ring[k], ring[k + 1]]
            prev = ring

    def card(s, base, up, side, cell, col, cen, ao=1, wind=1, bend=0, seg=1, down=False, round_=.75):
        """葉叢：base 是枝條接點，up 是長度方向，side 是半寬。cen 是樹冠中心，法線往外撥成圓的"""
        x0, y1 = cell % 4 / 4 + .002, 1 - cell // 4 / 4 - .002; w = .246; nn = unit(np.cross(side, up)); prev = None
        for i in range(seg + 1):
            t = i / seg; c = base + up * t + nn * (bend * t * t); row = []
            for q in (-1, 1): p = c + side * q; out = unit(p - cen); m = nn if np.dot(nn, out) > 0 else -nn; row.append(s.v(p, unit(out * round_ + m * (1 - round_) + V(0, .25, 0)), np.append(unit(side), 1), col, (x0 + (q + 1) / 2 * w, y1 - (1 - t if not down else t) * w), ao, 5, 0, wind * (.45 + .55 * t)))
            if prev: s.i += [prev[0], row[0], prev[1], prev[1], row[0], row[1]]
            prev = row

    def dump(s):
        n = len(s.p)
        if not n: return struct.pack('<ii', 0, 0), 0
        a = np.zeros(n, np.dtype([('p', '<f4', 3), ('n', 'i1', 4), ('t', 'i1', 4), ('c', 'u1', 4), ('u', '<f4', 2), ('x', 'u1', 4)])); sn = lambda q: np.clip(np.round(np.array(q) * 127), -127, 127).astype(np.int8); x = np.array(s.x)
        a['p'] = s.p; a['n'][:, :3] = sn(s.n); a['t'] = sn(s.t); a['c'][:, :3] = np.clip(np.array(s.c) * 255, 0, 255); a['c'][:, 3] = 255; a['u'] = s.u; a['x'] = np.stack([np.clip(x[:, 0] * 255, 0, 255), x[:, 1], x[:, 2], np.clip(x[:, 3] * 255, 0, 255)], 1); return struct.pack('<ii', n, len(s.i)) + a.tobytes() + np.array(s.i, '<i4').tobytes(), len(s.i) // 3


def path(r, a, d, ln, n, wob, sag=0):
    """彎曲的樹枝路徑"""
    p = [a]; d = unit(d)
    for i in range(n): d = unit(d + V(r.uniform(-wob, wob), r.uniform(-wob, wob) + sag, r.uniform(-wob, wob))); p.append(p[-1] + d * ln / n)
    return p


class Tree:
    """樹枝骨架只長一次，三級細節共用，換級時樹形不會變"""
    def __init__(s, bark, layer, su=.55): s.limbs, s.tips, s.bark, s.layer, s.su = [], [], hx(bark), layer, su
    def limb(s, pts, r0, r1, lv, flare=0): s.limbs.append((pts, [r0 + (r1 - r0) * (i / (len(pts) - 1)) ** .8 for i in range(len(pts))], lv, flare))

    def grow(s, r, a, d, ln, rad, lv, top, kids, split, up=.12, wob=.13):
        n = 5 if lv == 0 else 4; p = path(r, a, d, ln, n, wob * (.6 if lv == 0 else 1), up * .2 if lv else .02); s.limb(p, rad, rad * (.55 if lv < top else .3), lv, 1.0 if lv == 0 else 0)
        if lv >= top - 1:
            for t in (.45, .72, 1): i = t * (len(p) - 1); j = min(len(p) - 2, int(i)); s.tips.append((p[j] + (p[j + 1] - p[j]) * (i - j), unit(p[-1] - p[-2]), lv))
        if lv < top:
            for k in range(kids[lv]):
                t = (.42 if lv == 0 else .3) + (.58 if lv == 0 else .7) * (k + r.random() * .6) / kids[lv]; i = min(.999, t) * (len(p) - 1); j = int(i); b = p[j] + (p[j + 1] - p[j]) * (i - j); f = k * 2.4 + r.uniform(-.5, .5); q = unit(V(math.cos(f), 0, math.sin(f)) * split[lv] + unit(p[j + 1] - p[j]) * (1 - split[lv] * .55) + V(0, up, 0)); s.grow(r, b, q, ln * r.uniform(.52, .74) * (1.1 - .35 * t if lv == 0 else 1), rad * r.uniform(.42, .56), lv + 1, top, kids, split, up, wob)

    def wood(s, m, lod, wind=.35):
        for p, q, lv, fl in s.limbs:
            if lod == 1 and lv > 1 or lod == 2 and lv > 0: continue
            sides = ([12, 7, 5, 4] if lod == 0 else [7, 4, 3, 3] if lod == 1 else [4, 3, 3, 3])[min(lv, 3)]
            if lod: p, q = p[::2] + ([p[-1]] if len(p) % 2 == 0 else []), q[::2] + ([q[-1]] if len(q) % 2 == 0 else [])
            m.tube(p, q, s.bark, sides, s.layer, s.su, wind * .3 * lv, wind * .3 * (lv + 1), .9, fl if lod < 2 else 0)


def broad(seed, h, rad, spread, cells, cols, size, bark='8a7a66', layer=28, kids=(6, 4, 3), top=3, up=.12, split=(.9, .75, .7), lean=.06, cards=(2, .34), low=30):
    r = random.Random(seed); T = Tree(bark, layer); T.grow(r, V(0, -.3, 0), V(r.uniform(-lean, lean), 1, r.uniform(-lean, lean)), h, rad, 0, top, kids, split, up); P = np.array([t[0] for t in T.tips]); cen = P.mean(0) + V(0, -.12 * h, 0); far = np.linalg.norm(P - cen, axis=1).max()
    jobs = []
    for i, (p, d, lv) in enumerate(T.tips):
        for k in range(cards[0]):
            o = unit(p - cen); u = unit(d * .5 + o * .7 + V(r.uniform(-.7, .7), r.uniform(-.35, .5), r.uniform(-.7, .7))); sd = unit(np.cross(u, V(r.uniform(-1, 1), r.uniform(-1, 1), r.uniform(-1, 1)))); q = np.linalg.norm(p - cen) / far; jobs.append((r.random(), p - u * size * .12, u, sd, r.choice(cells), hx(r.choice(cols)) * (.70 + .42 * q) * r.uniform(.86, 1.14), .32 + .68 * q ** 1.3 * (.8 + .2 * max(0, o[1])), r.uniform(.85, 1.2)))
    jobs.sort(key=lambda j: j[0]); out = []
    for lod in range(3):
        m = Mesh(); T.wood(m, lod); n = [len(jobs), int(len(jobs) * cards[1]), low][lod]; g = [1, (1 / cards[1]) ** .36, min(3.1, (len(jobs) / low) ** .36)][lod]
        for z, p, u, sd, c, col, ao, k in jobs[:n]: L = size * k * g; m.card(p - u * L * (.1 * lod), u * L, sd * L * .5, c, col, cen, ao, 1, r.uniform(-.2, .2) * L if lod == 0 else 0, 2 if lod == 0 else 1)
        out.append(m)
    return out


def conifer(seed, h, rad, wide, cell, cols, bark='7d6a58', layer=27, start=.14, rows=19, droop=-.28, size=1.05, flat=.25):
    r = random.Random(seed); T = Tree(bark, layer); tp = path(r, V(0, -.3, 0), V(0, 1, 0), h + .3, 9, .025); T.limb(tp, rad, .03, 0, .9); jobs = []
    at = lambda t: tp[min(8, int(t * 9))] + (tp[min(9, int(t * 9) + 1)] - tp[min(8, int(t * 9))]) * (t * 9 - min(8, int(t * 9)))
    for i in range(rows):
        t = start + (1 - start) * (i / rows) ** .92; ln = wide * (1 - (t - start) / (1 - start)) ** .82 * (.75 + .25 * min(1, i / 3)) + .25; n = max(3, int(7 - 3 * t)); a0 = i * 1.17
        for k in range(n):
            a = a0 + k * 2 * math.pi / n + r.uniform(-.25, .25); q = ln * r.uniform(.78, 1.12); b = at(t); d = V(math.cos(a), droop + .85 * t + r.uniform(-.08, .08), math.sin(a)); p = path(r, b, d, q, 3, .06, .03); T.limb(p, .055 * (1.1 - t), .012, 1); side = V(-math.sin(a), 0, math.cos(a)); u = unit(p[-1] - p[0]); v = r.uniform(.84, 1.14) * (.72 + .36 * t); col = hx(r.choice(cols)) * v
            jobs.append((r.random() * .5, p[0] + u * q * .05, u * q * 1.12, unit(side + V(0, r.uniform(-flat, flat), 0)) * q * .46 * size, cell, col, .5 + .5 * t, 1, i, 1))
            if q > .9:
                for w in (-1, 1): e = unit(u * .75 + side * w * .7 + V(0, r.uniform(.0, .3), 0)); jobs.append((.5 + r.random() * .5, p[1], e * q * .72, unit(np.cross(e, V(r.uniform(-.4, .4), 1, r.uniform(-.4, .4)))) * q * .32 * size, cell, col * r.uniform(.85, 1.1), .42 + .5 * t, 1, i, 0))
    out = []
    for lod in range(3):
        m = Mesh(); T.wood(m, lod)
        for z, p, u, sd, c, col, ao, k, row, main in jobs:
            if lod == 1 and not main or lod == 2 and (not main or row % 2): continue
            g = [1, 1.12, 1.18][lod]; w = [1, 1.35, 1.75][lod]; m.card(p, u * g, sd * w, c, col, V(p[0] * .2, p[1] - 1.2, p[2] * .2), ao, .7, -.10 * np.linalg.norm(u) if lod == 0 else 0, 2 if lod == 0 else 1, round_=.6)
        m.card(tp[-1] - V(0, .9, 0), V(0, 1.3, 0), V(.34, 0, 0), cell, hx(cols[0]), V(0, h - 2, 0), 1, .8); m.card(tp[-1] - V(0, .9, 0), V(0, 1.3, 0), V(0, 0, .34), cell, hx(cols[0]), V(0, h - 2, 0), 1, .8); out.append(m)
    return out


def willow(seed):
    r = random.Random(seed); T = Tree('8c7f6c', 28); T.grow(r, V(0, -.3, 0), V(.08, 1, .04), 4.3, .34, 0, 2, (7, 4), (.95, .8), .35); P = np.array([t[0] for t in T.tips]); cen = V(P[:, 0].mean(), P[:, 1].mean() - 1.6, P[:, 2].mean()); jobs = []
    for p, d, lv in T.tips:
        for k in range(2):
            a = math.atan2(p[2] - cen[2], p[0] - cen[0]) + r.uniform(-.8, .8); ln = min(p[1] - .5, r.uniform(1.8, 3.4)); q = V(math.cos(a), 0, math.sin(a)); jobs.append((r.random(), p + q * r.uniform(0, .6) + V(0, .15, 0), V(q[0] * .22 * ln, -ln, q[2] * .22 * ln), V(-math.sin(a + r.uniform(-.7, .7)), 0, math.cos(a)) * r.uniform(.55, .8), r.uniform(.78, 1.15)))
    jobs.sort(key=lambda j: j[0]); out = []
    for lod in range(3):
        m = Mesh(); T.wood(m, lod)
        for z, p, u, sd, v in jobs[:[len(jobs), int(len(jobs) * .42), 26][lod]]: m.card(p, u, sd * [1, 1.6, 2.4][lod], 4, hx('e9ecd8') * v, cen, .6 + .4 * v * .8, 1.3, .25 if lod == 0 else 0, 3 if lod == 0 else 1, down=True)
        for z, p, u, sd, v in jobs[:[60, 22, 8][lod]]: m.card(p - V(0, .2, 0), V(u[0] * .5, .9, u[2] * .5) * [1, 1.3, 1.8][lod], sd * [1, 1.4, 2][lod], 1, hx('d8dcc0') * v, cen, .8, 1)
        out.append(m)
    return out


def palm(seed):
    r = random.Random(seed); out = []; H = r.uniform(6.6, 7.6); tp = [V(.9 * (i / 11) ** 2, -.3 + (H + .3) * i / 11, 0) for i in range(12)]; fr = [(i * 2.4 + r.uniform(-.2, .2), r.uniform(2.6, 3.4), [1.1, .55, .05, -.5][i % 4], r.uniform(.8, 1.12)) for i in range(24)]
    for lod in range(3):
        m = Mesh(); q = tp[::[1, 2, 4][lod]] + ([tp[-1]] if lod else []); m.tube(q, [.22 - .09 * i / (len(q) - 1) for i in range(len(q))], hx('94866f'), [11, 6, 4][lod], 17, .7, 0, .25, .95, .5 if lod < 2 else 0); top = tp[-1]
        for a, ln, el, v in fr[:[24, 15, 10][lod]]:
            d = V(math.cos(a), 0, math.sin(a)); s = V(-math.sin(a), 0, math.cos(a)); n = [6, 3, 2][lod]; x0, y1 = 0 + .002, 1 - 2 / 4 - .002; prev = None
            for i in range(n + 1):
                t = i / n; c = top + d * ln * (t - .12 * t * t) + V(0, el * ln * t * .75 - 1.35 * t * t * (1.2 + el * .3), 0); row = []
                for k in (-1, 0, 1): row.append(m.v(c + s * k * .62 * [1, 1.15, 1.3][lod] + V(0, -.22 * abs(k), 0), unit(V(0, 1, 0) + d * .35 + s * k * .4), np.append(s, 1), hx('d9dcbc') * v, (x0 + (k + 1) / 2 * .246, y1 - (1 - t) * .246), .55 + .45 * t, 5, 0, .3 + .8 * t))
                if prev:
                    for k in (0, 1): m.i += [prev[k], row[k], prev[k + 1], prev[k + 1], row[k], row[k + 1]]
                prev = row
        out.append(m)
    return out


def banana(seed):
    r = random.Random(seed); out = []; st = [(V(0, 0, 0), 2.0), (V(.75, 0, .3), 1.5), (V(-.5, 0, .6), 1.2)]; L = [(b + V(0, h, 0), i * 2.4 + k, r.uniform(1.6, 2.4), r.uniform(.5, 1.25), r.uniform(.8, 1.15)) for k, (b, h) in enumerate(st) for i in range(8 - k)]
    for lod in range(3):
        m = Mesh()
        for b, h in st: m.tube([b + V(0, -.2, 0), b + V(0, h * .6, 0), b + V(0, h, 0)], [.16, .12, .06], hx('a0a468'), [9, 5, 3][lod], 17, .8, 0, .2)
        for j, (b, a, ln, el, v) in enumerate(L):
            if lod == 2 and j % 2: continue
            d = V(math.cos(a), 0, math.sin(a)); s = V(-math.sin(a), 0, math.cos(a)); n = [5, 3, 1][lod]; prev = None; y1 = 1 - 2 / 4 - .002; x0 = .252
            for i in range(n + 1):
                t = i / n; c = b + d * ln * t * .8 + V(0, el * ln * t - 1.15 * ln * .5 * t * t * 1.4, 0); row = [m.v(c + s * k * .42 + V(0, .12 * abs(k), 0), unit(V(0, 1, 0) + d * .3 - s * k * .4), np.append(s, 1), hx('dfe6c0') * v, (x0 + (k + 1) / 2 * .246, y1 - (1 - t) * .246), .6 + .4 * t, 5, 0, .3 + .7 * t) for k in (-1, 0, 1)]
                if prev:
                    for k in (0, 1): m.i += [prev[k], row[k], prev[k + 1], prev[k + 1], row[k], row[k + 1]]
                prev = row
        out.append(m)
    return out


def bamboo(seed):
    r = random.Random(seed); out = []; st = []
    for i in range(17): a, d = i * 2.4, .30 * math.sqrt(i); h, ln = r.uniform(5.6, 8.6), r.uniform(.4, 1.7); st.append((a, V(math.cos(a) * d, 0, math.sin(a) * d), h, ln, r.uniform(.8, 1.12)))
    at = lambda q, t: q[1] + V(math.cos(q[0]) * q[3] * t * t, -.2 + q[2] * t, math.sin(q[0]) * q[3] * t * t); lv = [(r.random(), q, .34 + .66 * k / 8, r.uniform(0, 6.28), r.uniform(.8, 1.3), r.uniform(.8, 1.15)) for q in st for k in range(9)]; lv.sort(key=lambda j: j[0])
    for lod in range(3):
        m = Mesh()
        for q in st[:[17, 17, 9][lod]]: n = [14, 5, 2][lod]; m.tube([at(q, i / n) for i in range(n + 1)], [(.058 - .042 * i / n) * (1.14 if lod == 0 and i % 2 else 1) for i in range(n + 1)], hx('a3a866') * q[4], [7, 4, 3][lod], 31, .8, 0, .6, .85)
        for z, q, t, a, L, v in lv[:[len(lv), 74, 26][lod]]:
            g = [1, 1.35, 2][lod]; d = unit(V(math.cos(a), r.uniform(-.1, .5), math.sin(a))); m.card(at(q, t), d * L * g, unit(np.cross(d, V(r.uniform(-.6, .6), 1, r.uniform(-.6, .6)))) * L * .5 * g, 7, hx('e4e8c4') * v, V(0, 4.4, 0), .5 + .5 * t, 1.2, -.3 * L if lod == 0 else 0, 2 if lod == 0 else 1)
        out.append(m)
    return out


def dead(seed):
    r = random.Random(seed); T = Tree('a39a8c', 17, .5); T.grow(r, V(0, -.3, 0), V(.16, 1, .05), 4.0, .27, 0, 3, (4, 3, 2), (.8, .8, .75), .1, .22); out = []
    for lod in range(3):
        m = Mesh(); T.wood(m, lod, .1)
        for p, d, lv in T.tips[::[2, 4, 7][lod]]: L = r.uniform(.7, 1.1) * [1, 1.4, 1.9][lod]; m.card(p, d * L, unit(np.cross(d, V(r.uniform(-1, 1), .3, r.uniform(-1, 1)))) * L * .5, 11, hx('c9c0b2'), V(0, 2, 0), .9, .3)
        out.append(m)
    return out


def crop(seed):
    r = random.Random(seed); out = []; L = [(V(-1.75 + i * .5 + r.uniform(-.08, .08), -.04, -1.6 + k * .46 + r.uniform(-.1, .1)), r.uniform(0, 3.1), r.uniform(.85, 1.08), r.uniform(.8, 1.12)) for i in range(8) for k in range(8)]
    for lod in range(3):
        m = Mesh()
        for p, a, h, v in L[::[1, 2, 6][lod]]:
            for q in ((0, 1.57) if lod == 0 else (0,)): w = [.42, .62, 1.1][lod]; m.card(p, V(0, h, 0), V(math.cos(a + q), 0, math.sin(a + q)) * w, 14, hx('dcd6bc') * v, p - V(0, 3, 0), .85, .8)
        out.append(m)
    return out


def shrub(seed, cells, cols, size, n):
    r = random.Random(seed); out = []; J = [(i * 2.4, r.uniform(.25, 1.25), r.uniform(.75, 1.15), r.choice(cells), hx(r.choice(cols)) * r.uniform(.82, 1.12)) for i in range(n)]
    for lod in range(3):
        m = Mesh()
        for a, el, k, c, col in J[:[n, n // 2, n // 4][lod]]: L = size * k * [1, 1.25, 1.6][lod]; d = unit(V(math.cos(a), el, math.sin(a))); m.card(V(math.cos(a), 0, math.sin(a)) * size * .10 - V(0, .05, 0), d * L, V(-math.sin(a), r.uniform(-.2, .2), math.cos(a)) * L * .5, c, col, V(0, -size * .3, 0), .55 + .3 * el, .8, -.1 * L if lod == 0 else 0, 2 if lod == 0 else 1)
        out.append(m)
    return out


G = ['eef0dc', 'dfe6c8', 'f4efd6']; K = ['d9e0cc', 'c8d2bc', 'e6e6d2']
JOBS = {'Tree': lambda: broad(11, 5.0, .27, 1, [0, 0, 1], G, 1.25), 'Tree_1': lambda: broad(12, 5.4, .25, 1, [5], G, 1.45, kids=(6, 4, 2)), 'Tree_2': lambda: broad(17, 4.6, .29, 1, [1], K, 1.15, lean=.16),
        'TreeB': lambda: broad(23, 6.6, .33, 1, [0, 1], G, 1.35, kids=(7, 4, 3)), 'TreeB_1': lambda: broad(27, 7.2, .31, 1, [1], ['e2e0b8', 'efe2b4', 'd8dcb8'], 1.3, kids=(7, 4, 3), up=.3), 'TreeB_2': lambda: broad(31, 6.2, .36, 1, [5, 0], G, 1.5, kids=(7, 4, 2)),
        'Poplar': lambda: broad(47, 6.0, .34, 1, [6], ['fff2d2', 'f4e2bc', 'e6dcae'], 1.05, bark='a3947e', kids=(6, 4, 2), lean=.2), 'Poplar_1': lambda: broad(49, 5.4, .38, 1, [6], ['fff2d2', 'eedcae'], 1.05, bark='a3947e', kids=(5, 4, 2), lean=.3),
        'Banyan': lambda: broad(44, 6.4, .62, 1, [0], ['ccd8b4', 'dbe2c0'], 1.55, bark='8d8274', kids=(9, 4, 3), split=(1.15, .8, .7), up=.05, low=38),
        'Pine': lambda: conifer(5, 9.2, .24, 2.5, 3, K), 'Pine_1': lambda: conifer(6, 10.6, .27, 2.3, 3, K, rows=22), 'Pine_2': lambda: conifer(8, 8.4, .27, 2.7, 2, ['e8ead0', 'd8e0c4'], bark='9a7458', start=.42, rows=10, droop=.05, size=1.15, flat=.6),
        'Willow': lambda: willow(9), 'Willow_1': lambda: willow(10), 'Palm': lambda: palm(41), 'Palm_1': lambda: palm(43), 'Banana': lambda: banana(42), 'Bamboo': lambda: bamboo(43), 'Bamboo_1': lambda: bamboo(48), 'DeadTree': lambda: dead(46), 'DeadTree_1': lambda: dead(51),
        'Crop': lambda: crop(4), 'Shrub': lambda: shrub(61, [0, 1], G, 1.0, 22), 'Shrub_1': lambda: shrub(62, [10], G, .95, 14), 'Shrub_2': lambda: shrub(63, [15, 12], G, .85, 12), 'Shrub_3': lambda: shrub(64, [11, 13], ['d6cbb0'], .8, 14)}
if ONLY != 'trees': atlas()
if ONLY != 'atlas':
    os.makedirs(OUT + '/Arch', exist_ok=True)
    for n, f in JOBS.items():
        b, tr = b'', []
        for m in f(): d, t = m.dump(); b += d; tr.append(t)
        z = zlib.compressobj(9, zlib.DEFLATED, -15); d = z.compress(struct.pack('<i', 3) + b) + z.flush(); open(f'{OUT}/Arch/{n}.bytes', 'wb').write(d); print('TREE', n, tr, len(d) // 1024, 'KB', flush=True)
    open(OUT + '/Arch/flora.txt', 'w', newline='\n').write('\n'.join(JOBS))
