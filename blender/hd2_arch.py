# 第二代建築：沿用 build_models.py 的配置（門、柱、樓板位置不變，碰撞沿用舊模型），把每個零件換成高細節版本。
# 用法: blender -b --factory-startup --python hd2_arch.py -- <輸出資料夾> <中文字型> 名稱,名稱,...
# 每個模型三級細節，寫成自訂的壓縮格式（見 save），由 Arch.cs 讀取。
import bpy, sys, os, math, random, struct, zlib, time
import numpy as np
from mathutils import Vector, Matrix, Euler, geometry
from mathutils.bvhtree import BVHTree
_a = sys.argv[sys.argv.index('--') + 1:]; OUTD, FONT, NAMES = _a[0], _a[1], [n for n in _a[2].split(',') if n]
HERE = os.path.dirname(os.path.abspath(__file__)); os.makedirs(OUTD, exist_ok=True)
sys.argv = ['x', '--', OUTD, OUTD]; __file__ = os.path.join(HERE, 'build_models.py')
exec(open(__file__, encoding='utf-8-sig').read().split('# ---------------------------------------------------------------- 輸出')[0])
OldPart = Part
LOD, VAR = 0, 0
RND = random.Random(1)
# 每一層材質每公尺重複幾次
TS = [.5, 1.2, 1, 1, .7, .8, .42, .52, .4, .45, 1, .7, 1, .3, .35, .35, .3, .6, .33, .33, .33, .42, .3, .25, .2, .55, .35, .6, .5, .4, .4, .7]
WALL = [8]                    # 灰泥牆用哪一層，各建築自己換
PLAIN, CLOTH, LEATH, METAL, WOODL, TILEL, BRICKL, PLAST, BLOCK, THATCH = 0, 1, 3, 4, 5, 6, 7, 8, 9, 11
ROUGHW, MOSSY, BROKEN_P, DAMAGED, COBBLE, PLANK, JSTONE, CLAY, PAINTW = 17, 18, 19, 20, 21, 25, 29, 30, 31
PAPER, GLASSK, LAMPK, WAVE = 1, 2, 3, 4


def tone(c, k): return (min(1, c[0] * k), min(1, c[1] * k), min(1, c[2] * k), c[3] if len(c) > 3 else 1)
def mixc(a, b, t): return tuple(a[i] * (1 - t) + b[i] * t for i in range(3)) + (1,)


def layer_of(col, size=None):
    if len(col) > 4: return col[4]
    i = mat_id(col)
    if i == 8: return WALL[0]
    if i == 9: return 9 if size and sorted(size)[1] > .7 else 8
    if i == 5 and size and sorted(size)[1] > .75: return PLANK
    if i == 6: return 8
    return i


def L(col, layer): return tuple(col[:4]) + (layer,)


class HD(OldPart):
    def __init__(self, name, pivot=(0, 0, 0), parent=None):
        self.name, self.pivot, self.parent = name, Vector(pivot), parent
        self.v, self.f, self.c = [], [], []          # 相容舊程式
        self.P, self.N, self.U, self.K, self.T = [], [], [], [], []        # 位置、法線、貼圖座標、(色,層,種類)、三角形

    # ---- 底層
    def verts(self, ps, ns, us, col, layer, kind=0):
        o = len(self.P)
        self.P += [tuple(p) for p in ps]; self.N += [tuple(n) for n in ns]; self.U += [tuple(u) for u in us]
        if kind == 0:                                                              # 顏色壓低彩度，紅色再多壓一點
            l = col[0] * .3 + col[1] * .59 + col[2] * .11; red = max(0, col[0] - max(col[1], col[2]) * 1.25); q = min(.42, .14 + red * .5); d = 1 - min(.2, red * .32); col = [(x * (1 - q) + l * q) * d for x in col[:3]]
        k = (col[0], col[1], col[2], layer, kind); self.K += [k] * len(ps); return o

    def quad(self, ps, col, layer, kind=0, us=None, ns=None):
        a, b, c, d = [Vector(p) for p in ps]
        n = (c - a).cross(d - b)
        if n.length < 1e-9: return
        n.normalize()
        if us is None: us = self.planar(ps, n, layer)
        o = self.verts(ps, ns or [n] * 4, us, col, layer, kind); self.T += [(o, o + 1, o + 2), (o, o + 2, o + 3)]

    def planar(self, ps, n, layer, grain=None, off=(0, 0)):
        """水平牆面用 x/z，地面用 x/y；木頭的紋路順著 grain"""
        n = Vector(n); s = TS[layer]
        if grain is not None: v = Vector(grain); u = v.cross(n); u = u.normalized() if u.length > 1e-6 else Vector((1, 0, 0))
        elif abs(n.z) > .8: u, v = Vector((1, 0, 0)), Vector((0, 1, 0))
        else: u = Vector((0, 0, 1)).cross(n).normalized(); v = n.cross(u)
        return [(Vector(p).dot(u) * s + off[0], Vector(p).dot(v) * s + off[1]) for p in ps]

    def grid(self, a, b, c, d, n, col, layer, kind, grain, off, cell):
        """大面切成小格，才放得下明暗"""
        a, b, c, d = map(Vector, (a, b, c, d)); nu = max(1, min(14, round((b - a).length / cell))); nv = max(1, min(14, round((d - a).length / cell)))
        ps = [(a.lerp(b, i / nu)).lerp(d.lerp(c, i / nu), j / nv) for j in range(nv + 1) for i in range(nu + 1)]
        o = self.verts(ps, [n] * len(ps), self.planar(ps, n, layer, grain, off), col, layer, kind)
        for j in range(nv):
            for i in range(nu):
                q = o + j * (nu + 1) + i; self.T += [(q, q + 1, q + nu + 2), (q, q + nu + 2, q + nu + 1)]

    # ---- 零件
    def box(self, c, s, col, rot=(0, 0, 0), top=(1, 1), bev=None, layer=None, kind=None, grain=None):
        s = [abs(x) for x in s]; big = max(s)
        if LOD == 1 and big < .3 or LOD == 2 and (big < .9 or sorted(s)[1] < .2): return self
        if kind is None: kind = 0 if col[3] > .5 else (LAMPK if col[0] > .95 or col[0] > .85 and col[1] < .4 else GLASSK)
        ly = layer if layer is not None else (0 if kind else layer_of(col, s)); wood = ly in (WOODL, PLANK, ROUGHW, PAINTW)
        m = Euler([math.radians(a) for a in rot]).to_matrix(); c = Vector(c); h = [x / 2 for x in s]
        bev = min(.022, min(s) * .22) if bev is None else bev
        if LOD: bev = 0
        def P(x, y, z):
            t = (z / s[2] + .5) if s[2] else 0; return c + m @ Vector((x * (1 + (top[0] - 1) * t), y * (1 + (top[1] - 1) * t), z))
        ax = max(range(3), key=lambda i: s[i]); g = None
        if wood or grain is not None: g = Vector((0, 0, 0)); g[ax if grain is None else grain] = 1; g = m @ g
        off = (RND.random(), RND.random()) if wood or any(abs(a) > .01 for a in rot) else (0, 0)
        fn = {}
        for a in range(3):
            u, v = [(1, 2), (2, 0), (0, 1)][a]
            for q in (-1, 1):
                pts = []
                for i, j in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
                    p = [0, 0, 0]; p[a] = q * h[a]; p[u] = i * (h[u] - bev); p[v] = j * (h[v] - bev); pts.append(P(*p))
                if q < 0: pts = [pts[0], pts[3], pts[2], pts[1]]
                n = (pts[1] - pts[0]).cross(pts[3] - pts[0])
                if n.length < 1e-10: n = (pts[2] - pts[1]).cross(pts[3] - pts[1])
                n = n.normalized() if n.length > 1e-10 else Vector((0, 0, 1)); fn[a, q] = n
                gg = g
                if g is not None and abs(n.dot(g)) > .9: gg = m @ Vector([1 if i == (ax + 1) % 3 else 0 for i in range(3)])      # 木頭的端面
                self.grid(*pts, n, col, ly, kind, gg, off, .9 if LOD == 0 else 2.4)
        if bev > .002:
            for a in range(3):                                                     # 十二條倒角：法線取兩側的面，看起來是圓角
                u, v = (a + 1) % 3, (a + 2) % 3
                for i in (-1, 1):
                    for j in (-1, 1):
                        ps, ns = [], []
                        for e, w in ((-1, 0), (1, 0), (1, 1), (-1, 1)):
                            p = [0, 0, 0]; p[a] = e * (h[a] - bev); p[u] = i * (h[u] if w == 0 else h[u] - bev); p[v] = j * (h[v] - bev if w == 0 else h[v]); ps.append(P(*p)); ns.append(fn[u, i] if w == 0 else fn[v, j])
                        if (ps[1] - ps[0]).cross(ps[3] - ps[0]).dot(ns[0] + ns[2]) < 0: ps.reverse(); ns.reverse()
                        n = (ns[0] + ns[2]).normalized(); o = self.verts(ps, ns, self.planar(ps, n, ly, g if g is not None and abs(n.dot(g)) < .9 else None, off), col, ly, kind); self.T += [(o, o + 1, o + 2), (o, o + 2, o + 3)]
            for i in (-1, 1):
                for j in (-1, 1):
                    for k in (-1, 1):
                        ps = [P(i * h[0], j * (h[1] - bev), k * (h[2] - bev)), P(i * (h[0] - bev), j * h[1], k * (h[2] - bev)), P(i * (h[0] - bev), j * (h[1] - bev), k * h[2])]; ns = [fn[0, i], fn[1, j], fn[2, k]]
                        if (ps[1] - ps[0]).cross(ps[2] - ps[0]).dot(ns[0] + ns[1] + ns[2]) < 0: ps.reverse(); ns.reverse()
                        o = self.verts(ps, ns, self.planar(ps, ns[0], ly, None, off), col, ly, kind); self.T.append((o, o + 1, o + 2))
        return self

    def tube(self, path, col, seg=10, fn=None, layer=None, kind=None, caps=True, ang=46):
        n = len(path); rad = max(max(p[1], p[2]) for p in path); cs = [Vector(p[0]) for p in path]; ln = sum((b - a).length for a, b in zip(cs, cs[1:]))
        if LOD == 1 and (rad < .035 or max(rad, ln) < .16) or LOD == 2 and (rad < .14 or max(rad, ln) < .8): return self
        if kind is None: kind = 0 if col[3] > .5 else LAMPK
        ly = layer if layer is not None else (0 if kind else layer_of(col)); ly = WOODL if ly == PLANK else ly
        if not fn: seg = (max(seg, 8 if rad > .05 else seg) + (6 if rad > .1 else 0)) if LOD == 0 else max(5, seg // 2) if LOD == 1 else 5
        rings, prev = [], None
        for i in range(n):
            t = cs[min(i + 1, n - 1)] - cs[max(i - 1, 0)]
            t = t.normalized() if t.length > 1e-9 else Vector((0, 0, 1))
            ref = (Vector((1, 0, 0)) if abs(t.x) < .9 else Vector((0, 1, 0)))
            a = (ref - t * ref.dot(t)).normalized(); b = t.cross(a)
            rings.append([cs[i] + a * math.cos(w) * path[i][1] * (fn(w, i) if fn else 1) + b * math.sin(w) * path[i][2] * (fn(w, i) if fn else 1) for w in [2 * math.pi * k / seg for k in range(seg)]])
        sn = []                                                                    # 每一段的面法線
        for i in range(n - 1):
            row = []
            for k in range(seg):
                p, q, r, s = rings[i][k], rings[i][(k + 1) % seg], rings[i + 1][(k + 1) % seg], rings[i + 1][k]; f = (r - p).cross(s - q); row.append(f.normalized() if f.length > 1e-12 else Vector((0, 0, 0)))
            sn.append([(row[k - 1] + row[k]).normalized() if (row[k - 1] + row[k]).length > 1e-6 else (row[k] if row[k].length else Vector((0, 0, 1))) for k in range(seg)])
        s = TS[ly]; circ = 2 * math.pi * max(.02, sum(p[1] for p in path) / n); ut = max(1, round(circ * s * 2)) / 2; vv = RND.random() if ly in (WOODL, ROUGHW) else 0
        for i in range(n - 1):
            lo = [((sn[i][k] + sn[i - 1][k]).normalized() if i > 0 and sn[i][k].dot(sn[i - 1][k]) > math.cos(math.radians(ang)) else sn[i][k]) for k in range(seg)]
            hi = [((sn[i][k] + sn[i + 1][k]).normalized() if i < n - 2 and sn[i][k].dot(sn[i + 1][k]) > math.cos(math.radians(ang)) else sn[i][k]) for k in range(seg)]
            v2 = vv + max((cs[i + 1] - cs[i]).length, abs(path[i + 1][1] - path[i][1])) * s
            ix = list(range(seg)) + [0]
            o = self.verts([rings[i][k] for k in ix] + [rings[i + 1][k] for k in ix], [lo[k] for k in ix] + [hi[k] for k in ix], [(j / seg * ut, vv) for j in range(seg + 1)] + [(j / seg * ut, v2) for j in range(seg + 1)], col, ly, kind); vv = v2
            for k in range(seg): self.T += [(o + k, o + k + 1, o + seg + 1 + k + 1), (o + k, o + seg + 1 + k + 1, o + seg + 1 + k)]
        if caps:
            for i, q in ((0, -1), (n - 1, 1)):
                if max(path[i][1], path[i][2]) < .012: continue
                ps = rings[i] if q > 0 else list(reversed(rings[i])); t = (cs[1] - cs[0] if i == 0 else cs[-1] - cs[-2]); t = (t.normalized() if t.length > 1e-9 else Vector((0, 0, 1))) * q
                o = self.verts(ps, [t] * seg, self.planar(ps, t, ly), col, ly, kind); self.T += [(o, o + k, o + k + 1) for k in range(1, seg - 1)]
        return self

    def cyl(self, a, b, r, col, r2=None, seg=10, **k):
        r2 = r if r2 is None else r2; return self.tube([(a, r, r), (b, r2, r2)], col, seg, **k)

    def ball(self, c, r, col, seg=10, rings=6, **k):
        if not hasattr(r, '__len__'): r = (r, r, r)
        if LOD == 0: rings = max(rings, 8)
        c = Vector(c); path = []
        for i in range(rings + 1): w = math.pi * i / rings; s = max(math.sin(w), .02); path.append(((c.x, c.y, c.z - math.cos(w) * r[2]), r[0] * s, r[1] * s))
        return self.tube(path, col, seg, ang=80, **k)

    def poly(self, pts, axis_vec, col, layer=None, kind=None):
        d = Vector(axis_vec); ps = [Vector(p) for p in pts]; size = [max(p[i] for p in ps) - min(p[i] for p in ps) + abs(d[i]) for i in range(3)]
        if LOD == 1 and max(size) < .3 or LOD == 2 and (max(size) < 1 or sorted(size)[1] < .3): return self
        if kind is None: kind = 0 if col[3] > .5 else GLASSK
        ly = layer if layer is not None else (0 if kind else layer_of(col, size)); nn = Vector((0, 0, 0))
        for i in range(len(ps)): nn += (ps[i] - ps[0]).cross(ps[(i + 1) % len(ps)] - ps[0])
        if nn.length < 1e-9: return self
        nn.normalize(); fwd = nn.dot(d) < 0                                     # 第一面朝外
        tri = geometry.tessellate_polygon([ps])
        for q, n in ((ps, nn if fwd else -nn), ([p + d for p in ps], -nn if fwd else nn)):
            o = self.verts(q, [n] * len(q), self.planar(q, n, ly), col, ly, kind)
            for a, b, c in tri:
                f = (q[b] - q[a]).cross(q[c] - q[a]); self.T.append((o + a, o + b, o + c) if f.dot(n) > 0 else (o + a, o + c, o + b))
        m = len(ps); cen = sum(ps, Vector()) / m
        es = [(ps[i], ps[(i + 1) % m]) for i in range(m)]
        fn = []
        for a, b in es: f = (b - a).cross(d); f = f if not fwd else -f; fn.append(f.normalized() if f.length > 1e-9 else Vector((0, 0, 1)))
        sg = 1 if sum(fn[i].dot((es[i][0] + es[i][1]) / 2 - cen) * (es[i][1] - es[i][0]).length for i in range(m)) > 0 else -1
        for i in range(m):
            a, b = es[i]; n = fn[i] * sg; pa, nb = fn[i - 1] * sg, fn[(i + 1) % m] * sg
            na = (n + pa).normalized() if n.dot(pa) > .8 else n; nc = (n + nb).normalized() if n.dot(nb) > .8 else n
            q, k = [a, b, b + d, a + d], [na, nc, nc, na]
            if (q[1] - q[0]).cross(q[3] - q[0]).dot(n) < 0: q.reverse(); k.reverse()
            self.quad(q, col, ly, kind, None, k)
        return self

    def add(self, vs, fs, col, layer=None, kind=0):
        ly = layer if layer is not None else (0 if col[3] < .5 else layer_of(col, (2, 2, 2))); vs = [Vector(v) for v in vs]; cen = sum(vs, Vector()) / len(vs)
        for f in fs:
            q = [vs[i] for i in f]; n = Vector((0, 0, 0))
            for i in range(1, len(q) - 1): n += (q[i] - q[0]).cross(q[i + 1] - q[0])
            if n.length < 1e-9: continue
            n.normalize(); o = self.verts(q, [n] * len(q), self.planar(q, n, ly), col, ly, kind); self.T += [(o, o + i, o + i + 1) for i in range(1, len(q) - 1)]
        return self

    # ---- 屋頂
    def strip(self, pts, prof, col, layer, closed=False, up=(0, 0, 1)):
        """把截面 prof（側向, 向上）沿 pts 掃過去"""
        pts = [Vector(p) for p in pts]; n, m = len(pts), len(prof); rows = []; up = Vector(up)
        for i in range(n):
            t = (pts[min(i + 1, n - 1)] - pts[max(i - 1, 0)]).normalized(); s = t.cross(up).normalized(); w = s.cross(t).normalized(); rows.append([pts[i] + s * a + w * b for a, b in prof])
        acc = 0
        for i in range(n - 1):
            ln = (pts[i + 1] - pts[i]).length; pv = 0
            for k in range(m if closed else m - 1):
                k2 = (k + 1) % m; q = [rows[i][k], rows[i + 1][k], rows[i + 1][k2], rows[i][k2]]; wd = (rows[i][k2] - rows[i][k]).length; s = TS[layer]
                self.quad(q, col, layer, 0, [(pv * s, acc * s), (pv * s, (acc + ln) * s), ((pv + wd) * s, (acc + ln) * s), ((pv + wd) * s, acc * s)]); pv += wd
            acc += ln
        for row, rev in ((rows[0], False), (rows[-1], True)):
            q = row if not rev else list(reversed(row)); nn = (q[1] - q[0]).cross(q[2] - q[0])
            if nn.length > 1e-9: nn.normalize(); o = self.verts(q, [nn] * m, self.planar(q, nn, layer), col, layer); self.T += [(o, o + k, o + k + 1) for k in range(1, m - 1)]

    def slope(self, S, W0, W1, ncol, ln, col, eave=True):
        """一面瓦：S(u, t) 給位置，u 是橫向（-1..1）、t 從脊 0 到簷 1；瓦溝與瓦壟一片一片疊"""
        r = random.Random(round(ln * 97 + ncol)); steps = max(3, round(ln / .33)); base = tone(col, .92); wet = mixc(col, C('4b4f34'), .45)
        for i in range(ncol + 1):
            u = i / ncol * 2 - 1; du = 1 / ncol; jit = r.uniform(-.012, .012); half = 5
            for j in range(steps):
                t0, t1 = j / steps, (j + 1) / steps; a, b = S(u, t0), S(u, t1); d = (b - a).normalized(); sd = (S(min(1, u + .01), t0) - S(max(-1, u - .01), t0)).normalized(); up = sd.cross(d).normalized(); up = up if up.z > 0 else -up
                pitch = (S(1, t0) - S(-1, t0)).length / ncol; R = pitch * .27; k = r.uniform(.78, 1.16); cc = tone(wet if r.random() < .10 + .12 * t1 else base, k); s = .5; un = r.random()
                # 蓋瓦：下緣比較大、翹起來一點，壓在下一片上面
                r0, r1, w0, w1 = R * .84, R * 1.05, .030 + jit, .046 + jit + r.uniform(0, .006); ps, ns, us = [], [], []
                for e, (c0, rr, w) in enumerate(((a, r0, w0), (b + d * .03, r1, w1))):
                    for q in range(half):
                        x = math.pi * q / (half - 1); nn = sd * -math.cos(x) + up * math.sin(x); ps.append(c0 + up * w + nn * rr - up * (R * .15)); ns.append(nn); us.append((un + q * .07, un + e * .3))
                o = self.verts(ps, ns, us, cc, 8)
                for q in range(half - 1): self.T += [(o + q, o + half + q, o + half + q + 1), (o + q, o + half + q + 1, o + q + 1)]
                if j < steps - 1:
                    o = self.verts(ps[half:], [d] * half, us[half:], tone(cc, .7), 8); self.T += [(o, o + q + 1, o + q) if (ps[half + q + 1] - ps[half]).cross(ps[half + q] - ps[half]).dot(d) > 0 else (o, o + q, o + q + 1) for q in range(1, half - 1)]
                elif eave:                                                      # 瓦當
                    cen = b + d * .035 + up * (w1 - R * .15); m = 10; ring = [cen + sd * math.cos(2 * math.pi * q / m) * r1 * 1.08 + up * math.sin(2 * math.pi * q / m) * r1 * 1.08 for q in range(m)]; self.disc(ring, d, tone(cc, 1.1)); ring2 = [cen + d * .012 + (p - cen) * .62 for p in ring]; self.disc(ring2, d, tone(cc, .85))
                if i < ncol:                                                    # 仰瓦：兩片，中間凹下去
                    a2, am, b2, bm = S(u + 2 * du, t0), S(u + du, t0), S(u + 2 * du, t1), S(u + du, t1); k2 = tone(wet if r.random() < .22 else base, r.uniform(.62, .92)); lift = .026
                    L0, M0, R0, L1, M1, R1 = a + up * .028, am - up * .012, a2 + up * .028, b + up * (.028 + lift), bm - up * (.012 - lift), b2 + up * (.028 + lift); n1, n2 = (up + sd * .5).normalized(), (up - sd * .5).normalized(); un = r.random()
                    o = self.verts([L0, M0, R0, L1, M1, R1], [n1, up, n2, n1, up, n2], [(un, un), (un + .12, un), (un + .24, un), (un, un + .3), (un + .12, un + .3), (un + .24, un + .3)], k2, 8); fl = (L1 - L0).cross(M1 - L0).dot(up) > 0
                    for x in ((0, 3, 4), (0, 4, 1), (1, 4, 5), (1, 5, 2)): self.T.append(tuple(o + q for q in (x if fl else (x[0], x[2], x[1]))))
                    dn = up * -.03; q4 = [L1, M1, R1, R1 + dn, M1 + dn, L1 + dn]
                    if j == steps - 1 and eave: q4[4] = M1 + up * -.13                # 滴水
                    o = self.verts(q4, [d] * 6, [(0, 0), (.1, 0), (.2, 0), (.2, .1), (.1, .1), (0, .1)], tone(k2, .8), 8)
                    for x in ((0, 1, 4), (0, 4, 5), (1, 2, 3), (1, 3, 4)):
                        p0, p1, p2 = [Vector(self.P[o + q]) for q in x]; self.T.append(tuple(o + q for q in (x if (p1 - p0).cross(p2 - p0).dot(d) > 0 else (x[0], x[2], x[1]))))

    def disc(self, ring, n, col, layer=8):
        n = Vector(n).normalized(); m = len(ring); flip = (ring[1] - ring[0]).cross(ring[2] - ring[0]).dot(n) < 0; o = self.verts(ring, [n] * m, self.planar(ring, n, layer), col, layer); self.T += [(o, o + k + 1, o + k) if flip else (o, o + k, o + k + 1) for k in range(1, m - 1)]

    def sheet(self, S, nu, nt, col, layer, th, under):
        """平的屋面（遠處用）與底板"""
        for sg, off, ly, cl in ((1, 0, layer, col), (-1, -th, PLANK, under)):
            for i in range(nu):
                for j in range(nt):
                    u0, u1, t0, t1 = i / nu * 2 - 1, (i + 1) / nu * 2 - 1, j / nt, (j + 1) / nt; q = [S(u0, t0), S(u1, t0), S(u1, t1), S(u0, t1)]; q = [p + Vector((0, 0, off)) for p in q]; s = TS[ly]
                    us = [(q[0].x * s + q[0].y * s * 0, 0), (0, 0), (0, 0), (0, 0)]; a = (S(0, t0) - S(0, 0)).length * s; b = (S(0, t1) - S(0, 0)).length * s; wd = (S(1, .5) - S(-1, .5)).length / 2 * s; us = [(u0 * wd, a), (u1 * wd, a), (u1 * wd, b), (u0 * wd, b)]
                    if ly == PLANK: us = [(y, x) for x, y in us]
                    if (q[1] - q[0]).cross(q[3] - q[0]).z * sg < 0: q.reverse(); us.reverse()
                    self.quad(q, cl, ly, 0, us)
        for i in range(nu): u0, u1 = i / nu * 2 - 1, (i + 1) / nu * 2 - 1; self.quad([S(u0, 1) + Vector((0, 0, -th)), S(u1, 1) + Vector((0, 0, -th)), S(u1, 1), S(u0, 1)], tone(under, .8), PLANK)
        for sg in (-1, 1):
            for j in range(nt): self.quad([S(sg, j / nt) + Vector((0, 0, -th)), S(sg, (j + 1) / nt) + Vector((0, 0, -th)), S(sg, (j + 1) / nt), S(sg, j / nt)], tone(under, .8), PLANK)

    def roof(self, c, w, d, h, col=TILE, over=.8, lift=.35, ribs=True, gable_col=None):
        cx, cy, cz = c; W, D = w / 2 + over, d / 2 + over; under = C('5b4334'); wide = W * 2; sp = .29 if wide < 12 else .33 if wide < 17 else .38
        def zz(u, a): return cz + h * ((1 - a) ** 1.35) + lift * abs(u) ** 4 * a ** 2
        for s in (-1, 1):
            S = lambda u, t, s=s: Vector((cx + u * W, cy + s * t * D, zz(u, t) + .06)); ln = sum((S(0, (i + 1) / 8) - S(0, i / 8)).length for i in range(8))
            if LOD == 0:
                self.slope(S, W, W, round(wide / sp), ln, col); B = lambda u, t, S=S: S(u, t) + Vector((0, 0, -.045)); self.sheet(B, 8, 6, under, PLANK, .05, under)
                n = round(wide / .34)                                              # 椽子
                for i in range(n + 1):
                    u = (i / n * 2 - 1) * .985; a, b = S(u, .62), S(u, .975); m = (a + b) / 2 - Vector((0, 0, .145)); e = b - a; self.box(m, (.075, e.length, .085), C('6a4a35'), (math.degrees(math.atan2(e.z, math.hypot(e.x, e.y))) * (1 if s > 0 else -1), 0, 0), bev=.008, layer=WOODL)
                p = [S(u, .985) + Vector((0, 0, -.10)) for u in [k / 10 * 2 - 1 for k in range(11)]]; self.strip(p, [(-.03, -.05), (.03, -.05), (.03, .05), (-.03, .05)], C('5a3a2a'), WOODL, True)
            else: self.sheet(S, 8 if LOD == 1 else 2, 6 if LOD == 1 else 3, col, TILEL, .14, under)
            if LOD < 2:                                                            # 垂脊與博風板
                for e in (-1, 1):
                    p = [S(e * .985, t) + Vector((0, 0, .05)) for t in [k / 7 for k in range(8)]]; self.strip(p, [(-.10, -.04), (.10, -.04), (.10, .10), (.055, .17), (-.055, .17), (-.10, .10)], tone(col, .8), 8, True)
                    p = [S(e * .995, t) + Vector((0, 0, -.18)) for t in [k / 7 for k in range(8)]]; self.strip(p, [(-.025, -.16), (.025, -.16), (.025, .13), (-.025, .13)], C('5c2f24'), WOODL, True)
        top = lambda u: Vector((cx + u * W, cy, zz(u, 0) + .08 + .22 * abs(u) ** 4)); n = 14 if LOD == 0 else 6 if LOD == 1 else 2; p = [top(k / n * 2 - 1) for k in range(n + 1)]; dk = tone(col, .74)
        self.strip(p, [(-.19, -.06), (.19, -.06), (.19, .10), (-.19, .10)] if LOD else [(-.20, -.06), (.20, -.06), (.20, .06), (.13, .09), (.13, .26), (.18, .29), (.18, .35), (.08, .43), (-.08, .43), (-.18, .35), (-.18, .29), (-.13, .26), (-.13, .09), (-.20, .06)], dk, 8, True)
        if LOD == 0:
            for e in (-1, 1):                                                      # 脊端起翹的吻獸
                q = top(e); self.tube([((q.x - e * .42, cy, q.z + .22), .13, .17), ((q.x - e * .12, cy, q.z + .42), .12, .16), ((q.x + e * .08, cy, q.z + .68), .085, .10), ((q.x + e * .02, cy, q.z + .92), .06, .06), ((q.x - e * .16, cy, q.z + 1.0), .03, .03)], dk, 8); self.box((q.x - e * .02, cy, q.z + .2), (.2, .3, .34), dk)
            for q in range(3 if wide > 11 else 1): x = cx + (q - (1 if wide > 11 else 0)) * .5; self.box((x, cy, cz + h + .56), (.36, .16, .2 if q % 2 else .26), tone(col, .9), bev=.03)
        gc = gable_col or globals().get('GABLE') or BRICK
        for s in (-1, 1):                                                          # 山牆頂著屋面的曲線
            x = cx + s * (w / 2 - .12); k = 8 if LOD == 0 else 4; pr = [(x - .1, cy - d / 2, cz - .05)] + [(x - .1, cy + q * d / 2, zz(0, abs(q) * (d / 2) / D) - .1) for q in [i / k * 2 - 1 for i in range(k + 1)]] + [(x - .1, cy + d / 2, cz - .05)]; self.poly(pr, (.2, 0, 0), gc)

    # ---- 門窗
    def lattice(self, X, w, h, col, pat, d=.035):
        """窗格花樣。X(u, z, su, sz, sd) 放一根木條"""
        b = .026
        if pat == 0:                                                               # 步步錦
            for k in range(1, 4): f = k / 4; X(0, h / 2 * f, w * (1 - f * .25), b, d); X(0, -h / 2 * f, w * (1 - f * .25), b, d); X(w / 2 * f, 0, b, h * (1 - f * .25), d); X(-w / 2 * f, 0, b, h * (1 - f * .25), d)
            X(0, 0, w * .22, h * .2, d)
        elif pat == 1:                                                             # 豆腐格
            n, m = max(2, round(w / .15)), max(2, round(h / .15))
            for i in range(1, n): X(-w / 2 + w * i / n, 0, b, h, d)
            for i in range(1, m): X(0, -h / 2 + h * i / m, w, b, d)
        elif pat == 2:                                                             # 直櫺加橫腰
            n = max(3, round(w / .11))
            for i in range(1, n): X(-w / 2 + w * i / n, 0, b, h, d)
            for f in (-.3, -.24, .24, .3): X(0, h * f, w, b, d)
        else:                                                                      # 斜方格
            n = max(3, round((w + h) / .24)); a = 45
            for i in range(1, n):
                t = -(w + h) / 2 + (w + h) * i / n
                for q in (-1, 1):
                    lo, hi = max(-h / 2, (-w / 2 - t) if q > 0 else (t - w / 2)), min(h / 2, (w / 2 - t) if q > 0 else (t + w / 2))
                    if hi - lo > .05: zc = (lo + hi) / 2; X(q * zc + (t if q > 0 else t), zc, b, (hi - lo) * 1.414, d, q * 45)

    def window(self, c, w, h, frame=WOOD_D, face=-1, axis='y', pat=None, kind=None):
        x, y, z = c; west = mat_id(frame) == 8 or CUR.startswith(('Yang', 'Qilou', 'Yamen')); pat = (VAR + round(abs(x) * 3)) % 4 if pat is None else pat
        def bx(u, dd, zz, su, sd, sz, col, r=0, **k):
            if axis == 'y': self.box((x + u, y + face * dd, z + zz), (su, sd, sz), col, (0, r * -face, 0) if r else (0, 0, 0), **k)
            else: self.box((x + face * dd, y + u, z + zz), (sd, su, sz), col, (r * face, 0, 0) if r else (0, 0, 0), **k)
        t = .1 if not west else .13
        if LOD == 2: bx(0, .05, 0, w + .2, .1, h + .2, frame); bx(0, .11, 0, w, .02, h, GLASS, kind=GLASSK if west else PAPER); return
        for s in (-1, 1): bx(s * (w / 2 + t / 2), .05, 0, t, .2, h + 2 * t, frame); bx(0, .05, s * (h / 2 + t / 2), w, .2, t, frame)
        bx(0, .02, 0, w, .04, h, GLASS, kind=GLASSK if west else PAPER)
        if west:                                                                   # 洋式：中梃、橫檔、窗台、窗楣
            for u in (0,) if w < 1.1 else (-w / 6, w / 6): bx(u, .07, 0, .045, .05, h, WOOD_D, layer=WOODL)
            for q in (-.12, .2): bx(0, .07, h * q, w, .05, .04, WOOD_D, layer=WOODL)
            bx(0, .12, -h / 2 - t, w + .42, .26, .09, frame); bx(0, .10, h / 2 + t + .03, w + .36, .22, .12, frame); bx(0, .13, h / 2 + t + .12, w + .5, .28, .05, frame)
        else:
            if LOD == 0: self.lattice(lambda u, zz, su, sz, sd, r=0: bx(u, .075, zz, su, sd, sz, frame, r, bev=0, layer=WOODL), w, h, frame, pat)
            else: bx(0, .07, 0, .04, .03, h, frame); bx(0, .07, 0, w, .03, .04, frame)
            bx(0, .10, -h / 2 - t - .03, w + .32, .18, .07, frame)

    def lantern(self, c):
        x, y, z = c; red = C('d8402c', True)
        if LOD == 2: return
        self.cyl((x, y, z + .28), (x, y, z + .62), .012, BLACK, seg=4); n = 12
        self.tube([((x, y, z - .24 + .48 * i / 8), .13 + .13 * math.sin(math.pi * i / 8) ** .6, .13 + .13 * math.sin(math.pi * i / 8) ** .6) for i in range(9)], red, 16, lambda a, i: 1 + .035 * math.cos(a * n), kind=LAMPK, ang=60)
        for q in (1, -1): self.cyl((x, y, z + q * .23), (x, y, z + q * .30), .125, GOLD, seg=12)
        self.tube([((x, y, z - .30), .015, .015), ((x, y, z - .36), .035, .035), ((x, y, z - .40), .03, .03), ((x, y, z - .66), .05, .05)], C('b8322a'), 8, layer=CLOTH)


Part = HD
_arch0 = arch_pts
def arch_pts(x, y, z, hw, rise, n=10): return _arch0(x, y, z, hw, rise, n * 2 if LOD == 0 else n if LOD == 1 else 4)


# ---------------------------------------------------------------- 招牌字
_font = None; _glyph = {}; GS = [0]
def glyph(ch):
    global _font
    if ch not in _glyph:
        if _font is None: _font = bpy.data.fonts.load(FONT)
        cu = bpy.data.curves.new('t', 'FONT'); cu.body = ch; cu.font = _font; cu.size = 1; cu.resolution_u = 1; cu.fill_mode = 'FRONT'; ob = bpy.data.objects.new('t', cu); bpy.context.collection.objects.link(ob); me = ob.to_mesh(); vs = [tuple(v.co) for v in me.vertices]; fs = [tuple(p.vertices) for p in me.polygons]
        x0, x1, y0, y1 = min(v[0] for v in vs), max(v[0] for v in vs), min(v[1] for v in vs), max(v[1] for v in vs); q = GS[0] or 1; _glyph[ch] = ([((v[0] - (x0 + x1) / 2) * q, (v[1] - (y0 + y1) / 2) * q) for v in vs], fs); ob.to_mesh_clear(); bpy.data.objects.remove(ob)
    return _glyph[ch]


def text(p, s, c, size, col, face=(0, -1, 0), vertical=False, gap=1.08, layer=METAL):
    """把一串字貼在朝 face 的面上，c 是整串的中心"""
    if LOD: return
    if not GS[0]: v = glyph('國')[0]; GS[0] = .98 / (max(a[1] for a in v) - min(a[1] for a in v)); _glyph.clear()
    n = Vector(face).normalized(); u = Vector((0, 0, 1)).cross(n).normalized(); c = Vector(c); k = len(s)
    for i, ch in enumerate(s):
        q = (i - (k - 1) / 2) * size * gap; o = c + (Vector((0, 0, -q)) if vertical else u * q); vs, fs = glyph(ch); P = [o + u * (x * size * .92) + Vector((0, 0, y * size * .92)) for x, y in vs]; b = p.verts(P, [n] * len(P), p.planar(P, n, layer), col, layer)
        for f in fs:
            for j in range(1, len(f) - 1):
                t = (f[0], f[j], f[j + 1]); p.T.append(tuple(b + q for q in (t if (P[t[1]] - P[t[0]]).cross(P[t[2]] - P[t[0]]).dot(n) > 0 else (t[0], t[2], t[1]))))


NAMES_S = ['德昌布莊', '同福客棧', '濟生藥號', '永豐米行', '瑞祥茶莊', '福記酒樓', '大德當鋪', '新華書局']
SHORT = ['布', '宿', '藥', '米', '茶', '酒', '當', '書']
COUPLET = [('風調雨順', '國泰民安'), ('門迎百福', '戶納千祥'), ('平安如意', '財源廣進')]


def plaque(p, c, w, h, s, bg=BLACK, fg=GOLD, face=-1, vertical=False, axis='y'):
    x, y, z = c; sz = (w, .07, h) if axis == 'y' else (.07, w, h); f = (0, face, 0) if axis == 'y' else (face, 0, 0); k = Vector(f)
    p.box(c, sz, bg, layer=WOODL)
    if LOD == 0:
        t = .05
        for e in (-1, 1):
            for (q, s2) in (((0, 0, e * (h / 2 - t / 2)), (w, .1, t)), ((e * (w / 2 - t / 2), 0, 0), (t, .1, h))):
                q = Vector(q) if axis == 'y' else Vector((q[1], q[0], q[2])); s2 = s2 if axis == 'y' else (s2[1], s2[0], s2[2]); p.box(Vector(c) + q, s2, C('8a6a2e'), layer=METAL)
        n = len(s); m = min((h - .16) / n / 1.08, w - .14) if vertical else min(h - .14, (w - .16) / n / 1.12); text(p, s, Vector(c) + k * .042, m, fg, f, vertical, 1.08 if vertical else 1.12)


def bracket(p, x, y, z, s, sz, col, axis='x'):
    """雀替：柱頭兩邊的木托"""
    if LOD: return
    pts = [(0, 0), (sz, 0), (sz * .92, -.07 * sz / .5), (sz * .6, -.11 * sz / .5), (sz * .48, -.2 * sz / .5), (sz * .2, -.24 * sz / .5), (.02, -.44 * sz / .5), (0, -.44 * sz / .5)]
    if axis == 'x': p.poly([(x + s * a, y - .035, z + b) for a, b in pts], (0, .07, 0), col, layer=WOODL)
    else: p.poly([(x - .035, y + s * a, z + b) for a, b in pts], (.07, 0, 0), col, layer=WOODL)


def column(p, x, y, z, h, r, col, base=True):
    if LOD == 0 and base:
        p.box((x, y, z + .03), (r * 3.4, r * 3.4, .08), STONE, layer=8); p.tube([((x, y, z + .06), r * 1.25, r * 1.25), ((x, y, z + .13), r * 1.62, r * 1.62), ((x, y, z + .22), r * 1.62, r * 1.62), ((x, y, z + .28), r * 1.2, r * 1.2)], STONE, 14, layer=8)
    p.tube([((x, y, z + (.27 if LOD == 0 and base else 0)), r, r), ((x, y, z + h * .5), r * .98, r * .98), ((x, y, z + h), r * .88, r * .88)], col, 12, layer=WOODL)


def leaf_door(p, x, y, z, w, h, col, pat, face=-1):
    """格扇門：上半窗格、下半裙板"""
    t = .055
    if LOD == 2: p.box((x, y, z + h / 2), (w, .08, h), col); return
    for s in (-1, 1): p.box((x + s * (w / 2 - t / 2), y, z + h / 2), (t, .07, h), col, layer=WOODL)
    for q in (.03, .30, .40, .985): p.box((x, y, z + h * q), (w - 2 * t, .065, .07), col, layer=WOODL)
    p.box((x, y, z + h * .165), (w - 2 * t, .035, h * .24), tone(col, .88), layer=WOODL)
    if LOD == 0: p.box((x, y + face * .025, z + h * .165), (w * .55, .03, h * .15), tone(col, 1.15), bev=.012, layer=WOODL)
    gh, gz = h * .56, z + h * .69; p.box((x, y + .01, gz), (w - 2 * t, .02, gh), GLASS, kind=PAPER)
    if LOD == 0: p.lattice(lambda u, zz, su, sz, sd, r=0: p.box((x + u, y + face * .02, gz + zz), (su, sd, sz), col, (0, r * -face, 0), bev=0, layer=WOODL), w - 2 * t, gh, col, pat, .03)


def timber_front(p, w, y, z, h, bays, door=True):
    red = WOOD_R; bw = w / bays
    for i in range(bays + 1): column(p, -w / 2 + bw * i, y, z, h, .135, red)
    p.box((0, y, z + h - .15), (w + .3, .2, .3), red, layer=WOODL)
    if LOD == 0:                                                                   # 彩畫的額枋
        p.box((0, y - .012, z + h - .15), (w - .1, .2, .2), C('2f5a50') if VAR % 2 else C('38506a'), layer=WOODL); p.box((0, y, z + h - .42), (w, .1, .1), red, layer=WOODL)
        for i in range(bays * 2): p.box((-w / 2 + bw * (i + .5) / 2, y - .02, z + h - .15), (.26, .2, .12), GOLD if i % 2 else C('8c3a28'), layer=WOODL, bev=.02)
    for i in range(bays):
        x = -w / 2 + bw * (i + .5)
        for s in (-1, 1): bracket(p, x - s * (bw / 2 - .1), y, z + h - .47, s, .46, tone(red, 1.1))
        if door and i == bays // 2:
            iw = bw - .32; n = 4 if iw > 1.5 else 2; hh = h - .62
            for q in range(n): leaf_door(p, x - iw / 2 + iw * (q + .5) / n, y + .08, z + .02, iw / n - .012, hh, WOOD_D if VAR % 2 else red, VAR % 4)
            p.box((x, y - .05, z + .06), (iw + .1, .2, .12), WOOD_D, layer=WOODL)
            for s in (-1, 1): p.tube([((x + s * .09, y + .02, z + 1.08), .035, .035), ((x + s * .09, y, z + 1.08), .035, .035)], GOLD, 8)
            if LOD == 0 and CUR.startswith(('House', 'Shop')):                    # 春聯
                a, b = COUPLET[VAR % 3]
                for s, t in ((1, a), (-1, b)): X = x + s * (bw / 2); p.box((X, y - .142, z + 1.6), (.2, .012, 1.25), C('a8281e'), bev=0, layer=CLOTH); text(p, t, (X, y - .152, z + 1.6), .24, C('1a1412'), vertical=True, gap=1.18, layer=0)
        else:
            iw = bw - .3; p.box((x, y + .1, z + .48), (iw, .16, .92), tone(BRICK, .95) if CUR != 'Temple' else C('8e2f24'), layer=BRICKL if CUR != 'Temple' else 8); p.box((x, y + .07, z + .97), (iw, .26, .07), red, layer=WOODL)
            p.window((x, y + .1, z + 1.72), iw - .26, 1.18, red, pat=(VAR + 1) % 4)


def arch_window(p, x, y, z, w, h, trim, face=-1, axis='y'):
    def T(pts): return [(q[1], q[0], q[2]) for q in pts] if axis == 'x' else pts
    D = lambda t: (t * face, 0, 0) if axis == 'x' else (0, t * face, 0)
    def bx(u, dd, zz, su, sd, sz, col, **k):
        if axis == 'y': p.box((x + u, y + face * dd, z + zz), (su, sd, sz), col, **k)
        else: p.box((y + face * dd, x + u, z + zz), (sd, su, sz), col, **k)
    o = arch_pts(x, y, z + h / 2, w / 2 + .15, .46); i = arch_pts(x, y, z + h / 2, w / 2, .32)
    inner = [(x - w / 2, y, z - h / 2)] + i + [(x + w / 2, y, z - h / 2)]; p.poly(T(inner), D(.05), GLASS, kind=GLASSK)
    if LOD == 2: return
    p.poly(T(o + list(reversed(i))), D(.17), trim)                                # 窗楣一圈
    for s in (-1, 1): bx(s * (w / 2 + .075), .08, -.02, .15, .17, h + .06, trim)
    bx(0, .12, -h / 2 - .06, w + .5, .28, .11, trim); bx(0, .15, h / 2 + .4, .16, .2, .26, trim)
    bx(0, .08, .05, .05, .05, h + .1, WOOD_D, layer=WOODL)
    for q in (-.18, .12, .42): bx(0, .08, h * q, w, .045, .045, WOOD_D, layer=WOODL)
    if LOD == 0 and w > .8 and (round(x * 2) + VAR) % 3 == 0:                     # 百葉窗
        for s in (-1, 1):
            for k in range(9): bx(s * (w / 2 + .34), .12, -h / 2 + .08 + k * (h - .1) / 8, .36, .03, .1, C('3f5a4a'), layer=WOODL, bev=0)
            for e in (-1, 1): bx(s * (w / 2 + .34) + e * .18, .11, 0, .05, .05, h + .05, C('3f5a4a'), layer=WOODL)


_gable0 = gable
def gable(p, w, y, z, h, col, trim, th=.35):
    _gable0(p, w, y, z, h, col, trim, th)
    if LOD == 0:
        for s in (-1, 1):                                                          # 捲渦與層層線腳
            for k in range(14): a = k * .5; r = .30 * (1 - k / 15); q = lambda a, r: (s * (w * .30 - math.cos(a) * r), y - .06, z + h * .36 + math.sin(a) * r); p.cyl(q(a, r), q(a + .5, .30 * (1 - (k + 1) / 15)), .035, trim, seg=6)
        for k in range(5): p.box((0, y - .05 - .02 * k, z + .18 + .035 * k), (w * (.98 - .02 * k), .08, .035), trim)
        for k in range(7): a = math.pi * k / 6; p.box((math.cos(a) * w * .135, y - .12, z + h * .42 + math.sin(a) * h * .40), (.09, .08, .09), trim, bev=.02)


# ---------------------------------------------------------------- 街上的小東西
def jar(p, x, y, s=1., col=None, lid=True):
    c = col or C('6b4028'); z = getattr(p, 'z0', 0)
    p.tube([((x, y, z), .2 * s, .2 * s), ((x, y, z + .1 * s), .27 * s, .27 * s), ((x, y, z + .34 * s), .37 * s, .37 * s), ((x, y, z + .58 * s), .31 * s, .31 * s), ((x, y, z + .70 * s), .19 * s, .19 * s), ((x, y, z + .75 * s), .22 * s, .22 * s), ((x, y, z + .79 * s), .21 * s, .21 * s)], c, 14, layer=8, ang=60)
    if lid: p.tube([((x, y, z + .78 * s), .24 * s, .24 * s), ((x, y, z + .83 * s), .22 * s, .22 * s), ((x, y, z + .9 * s), .05 * s, .05 * s)], C('8a2f22'), 12, layer=CLOTH)
def crate(p, x, y, z, s=.6, a=0, col=None):
    c = col or C('8a6440'); m = Matrix.Rotation(math.radians(a), 3, 'Z')
    p.box((x, y, z + s / 2), (s * .94, s * .94, s * .96), tone(c, .8), (0, 0, a), layer=PLANK)
    for q in (.06, .5, .94):
        for e in (-1, 1):
            for ax in (0, 1): o = m @ Vector((0, e * s * .49, 0) if ax == 0 else (e * s * .49, 0, 0)); p.box((x + o.x, y + o.y, z + s * q), (s, .03, s * .13) if ax == 0 else (.03, s, s * .13), c, (0, 0, a), layer=WOODL)
def basket(p, x, y, z, r=.3, h=.28, fill=None, n=0):
    c = C('b08a52'); p.tube([((x, y, z), r * .72, r * .72), ((x, y, z + h * .5), r * .95, r * .95), ((x, y, z + h), r, r), ((x, y, z + h * 1.06), r * 1.05, r * 1.05), ((x, y, z + h * 1.08), r * .9, r * .9), ((x, y, z + h * .8), r * .84, r * .84)], c, 14, layer=THATCH, ang=70, caps=False); p.tube([((x, y, z + h * .7), r * .88, r * .88), ((x, y, z + h * .82), r * .86, r * .86), ((x, y, z + h * .95), r * .4, r * .4)], tone(fill or c, .8), 10, layer=THATCH if not fill else 0)
    if fill and LOD == 0:
        for i in range(n or 14): a = i * 2.4; q = r * .72 * math.sqrt((i + .5) / (n or 14)); p.ball((x + math.cos(a) * q, y + math.sin(a) * q, z + h * (1.05 - .25 * q / r)), r * .2, tone(fill, RND.uniform(.75, 1.15)), 7, 5, layer=0)
def barrel(p, x, y, z, r=.3, h=.8):
    c = C('7a5233'); p.tube([((x, y, z), r * .84, r * .84), ((x, y, z + h * .25), r * .97, r * .97), ((x, y, z + h * .5), r, r), ((x, y, z + h * .75), r * .97, r * .97), ((x, y, z + h), r * .84, r * .84)], c, 14, layer=PLANK, ang=60)
    for q in (.06, .3, .7, .94): rr = r * (1 - .16 * (2 * q - 1) ** 2) + .008; p.tube([((x, y, z + h * q - .025), rr, rr), ((x, y, z + h * q + .025), rr, rr)], IRON, 14, caps=False)
def stool(p, x, y, h=.45, s=.34, a=0):
    m = Matrix.Rotation(math.radians(a), 3, 'Z'); p.box((x, y, h), (s, s, .05), WOOD_R, (0, 0, a), layer=WOODL)
    for i in (-1, 1):
        for j in (-1, 1): o = m @ Vector((i * s * .4, j * s * .4, 0)); p.box((x + o.x, y + o.y, h / 2), (.04, .04, h), WOOD_R, (0, 0, a), layer=WOODL)
def table(p, x, y, h=.78, s=.95):
    p.box((x, y, h), (s, s, .06), WOOD_R, layer=WOODL); p.box((x, y, h - .1), (s * .9, s * .9, .12), tone(WOOD_R, .85), layer=WOODL)
    for i in (-1, 1):
        for j in (-1, 1): p.box((x + i * s * .42, y + j * s * .42, h / 2), (.065, .065, h), WOOD_R, layer=WOODL)
def cloth_roll(p, a, b, r, col): p.cyl(a, b, r, col, seg=12, layer=CLOTH)
def banner(p, x, y, z, w, h, col, s, axis='x', pole=True):
    """幌子：從牆上伸出來的布招"""
    fx = (0, 1, 0) if axis == 'x' else (1, 0, 0); n = 6
    if pole: p.cyl((x, y + .25, z + .06) if axis == 'x' else (x, y, z + .06), (x, y - w - .1, z + .06) if axis == 'x' else (x + w, y, z + .06), .022, WOOD_D, seg=6)
    for sd in (-1, 1):
        for i in range(n):
            z0, z1 = z - h * i / n, z - h * (i + 1) / n; o0, o1 = math.sin(i * .9) * .025, math.sin((i + 1) * .9) * .025; q = [(x + sd * .006 + o1, y - .05, z1), (x + sd * .006 + o1, y - w, z1), (x + sd * .006 + o0, y - w, z0), (x + sd * .006 + o0, y - .05, z0)]; q = q if sd < 0 else list(reversed(q)); p.quad(q, col, CLOTH, WAVE)
    if s:
        for sd in (-1, 1): text(p, s, (x + sd * .036, y - w / 2 - .02, z - h * .5), min(w * .74, h / len(s) * .82), C('f0e6cf') if col[0] + col[1] < 1.1 else C('2a1a14'), (sd, 0, 0), True, 1.1, layer=CLOTH)
def awning(p, x0, x1, y, z, out, drop, c1, c2, n=None):
    """條紋布棚"""
    n = n or max(4, round((x1 - x0) / .3))
    for i in range(n):
        a, b = x0 + (x1 - x0) * i / n, x0 + (x1 - x0) * (i + 1) / n; c = c1 if i % 2 else c2; m = 4 if LOD == 0 else 1
        for k in range(m):
            t0, t1 = k / m, (k + 1) / m; f = lambda t: (y - out * t, z - drop * t - .10 * math.sin(math.pi * t)); (ya, za), (yb, zb) = f(t0), f(t1)
            p.quad([(a, yb, zb), (b, yb, zb), (b, ya, za), (a, ya, za)], c, CLOTH, WAVE); p.quad([(a, ya, za - .01), (b, ya, za - .01), (b, yb, zb - .01), (a, yb, zb - .01)], tone(c, .7), CLOTH, WAVE)
        if LOD < 2: yb, zb = y - out, z - drop; p.quad([(a, yb - .02, zb - .2), (b, yb - .02, zb - .2), (b, yb, zb), (a, yb, zb)], c, CLOTH, WAVE); p.quad([(b, yb - .01, zb - .2), (a, yb - .01, zb - .2), (a, yb + .01, zb), (b, yb + .01, zb)], tone(c, .7), CLOTH, WAVE)


exec(open(os.path.join(HERE, 'hd2_town.py'), encoding='utf-8-sig').read())
if os.path.exists(os.path.join(HERE, 'hd2_bunker.py')): exec(open(os.path.join(HERE, 'hd2_bunker.py'), encoding='utf-8-sig').read())


# ---------------------------------------------------------------- 明暗與存檔
DIRS = []
for _i in range(22): _z = 1 - (_i + .5) / 22; _r = math.sqrt(1 - _z * _z); _p = _i * 2.39996; DIRS.append(Vector((math.cos(_p) * _r, math.sin(_p) * _r, _z)))


def occlude(P, N, T, ground=True):
    P2, T2 = [tuple(p) for p in P], list(T)
    if ground: o = len(P2); P2 += [(-60, -60, 0), (60, -60, 0), (60, 60, 0), (-60, 60, 0)]; T2 += [(o, o + 1, o + 2), (o, o + 2, o + 3)]
    bvh = BVHTree.FromPolygons(P2, T2, epsilon=0); memo = {}; out = np.ones(len(P), np.float32)
    for i, (p, n) in enumerate(zip(P, N)):
        k = (round(p[0], 2), round(p[1], 2), round(p[2], 2), round(n[0], 1), round(n[1], 1), round(n[2], 1))
        if k in memo: out[i] = memo[k]; continue
        nv = Vector(n); a = Vector((0, 0, 1)) if abs(nv.z) < .9 else Vector((1, 0, 0)); x = a.cross(nv).normalized(); y = nv.cross(x); o = Vector(p) + nv * .012; s = w = 0
        for d in DIRS:
            r = bvh.ray_cast(o, x * d.x + y * d.y + nv * d.z, 1.7); w += d.z
            s += d.z * (1 if r[3] is None else min(1, (r[3] / 1.7)) * .85)
        memo[k] = out[i] = s / w
    return out


def pack(parts, ground=True):
    P, N, U, K, T = [], [], [], [], []
    for p in parts:
        o = len(P); P += p.P; N += p.N; U += p.U; K += p.K; T += [(a + o, b + o, c + o) for a, b, c in p.T]
    if not P: return struct.pack('<ii', 0, 0), 0
    ao = occlude(P, N, T, ground); P, N, U, K, T = np.array(P, np.float32), np.array(N, np.float32), np.array(U, np.float32), np.array(K, np.float32), np.array(T, np.int32)
    e1, e2 = P[T[:, 1]] - P[T[:, 0]], P[T[:, 2]] - P[T[:, 0]]; d1, d2 = U[T[:, 1]] - U[T[:, 0]], U[T[:, 2]] - U[T[:, 0]]; det = d1[:, 0] * d2[:, 1] - d2[:, 0] * d1[:, 1]; r = np.where(np.abs(det) > 1e-12, 1 / np.where(det == 0, 1, det), 0)[:, None]
    tg, bt = (e1 * d2[:, 1:] - e2 * d1[:, 1:]) * r, (e2 * d1[:, :1] - e1 * d2[:, :1]) * r; Tn, Bn = np.zeros_like(P), np.zeros_like(P)
    for k in range(3): np.add.at(Tn, T[:, k], tg); np.add.at(Bn, T[:, k], bt)
    Tn = Tn - N * (N * Tn).sum(1, keepdims=True); ln = np.linalg.norm(Tn, axis=1, keepdims=True); alt = np.cross(N, [0, 0, 1.0]) + np.float32(1e-4); Tn = np.where(ln > 1e-6, Tn / np.maximum(ln, 1e-9), alt / np.linalg.norm(alt, axis=1, keepdims=True)); sg = np.where((np.cross(N, Tn) * Bn).sum(1) < 0, -1., 1.)
    # Blender (x, y, z) 正面 -Y → Unity (-x, z, -y) 正面 +Z；行列式是 -1，三角形要反向、切線符號也反
    F = lambda a: np.stack([-a[:, 0], a[:, 2], -a[:, 1]], 1); P, N, Tn = F(P), F(N), F(Tn); T = T[:, [0, 2, 1]]; sn = lambda a: np.clip(np.round(a * 127), -127, 127).astype(np.int8)
    v = np.zeros(len(P), np.dtype([('p', '<f4', 3), ('n', 'i1', 4), ('t', 'i1', 4), ('c', 'u1', 4), ('u', '<f4', 2), ('x', 'u1', 4)]))
    v['p'] = P; v['n'][:, :3] = sn(N); v['t'][:, :3] = sn(Tn); v['t'][:, 3] = np.where(sg > 0, -127, 127); v['c'][:, :3] = np.clip(K[:, :3] * 255 + .5, 0, 255); v['c'][:, 3] = 255; v['u'] = U; v['x'] = np.stack([np.clip(ao * 255, 0, 255), K[:, 4], K[:, 3], np.zeros(len(P))], 1).astype(np.uint8)
    b = v.tobytes(); u, ix = np.unique(v, return_inverse=True); ix = ix.reshape(-1)[T.reshape(-1)].astype('<i4')
    return struct.pack('<ii', len(u), len(ix)) + u.tobytes() + ix.tobytes(), len(T)


def save(name, fn, ground=True):
    global LOD, RND
    out, tr = b'', []
    for LOD in (0, 1, 2):
        RND = random.Random(77 + VAR); ps = fn(); b, n = pack(ps, ground); out += b; tr.append(n)
    LOD = 0; z = zlib.compressobj(9, zlib.DEFLATED, -15); d = z.compress(struct.pack('<i', 3) + out) + z.flush(); open(f'{OUTD}/{name}.bytes', 'wb').write(d); print('ARCH', name, tr, len(d) // 1024, 'KB', flush=True)


t0 = time.time()
for full in NAMES:
    CUR, _, q = full.partition('_'); VAR = int(q or 0); WALL[0] = 8; GABLE = None; random.seed(7)
    save(full, make(CUR), CUR not in NOGROUND)
print('DONE', round(time.time() - t0, 1), 's')
