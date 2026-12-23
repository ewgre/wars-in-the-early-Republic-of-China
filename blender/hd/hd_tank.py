# 高畫質日本中戰車。blender -b -P hd_tank.py -- 工作資料夾 輸出資料夾。不放任何旗幟標誌。
import sys, os; W, OUT = sys.argv[-2:]; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); os.makedirs(W, exist_ok=True); os.makedirs(OUT, exist_ok=True)
from kit import *
PT = mat('Paint', (.17, .135, .062), .62, 0, .8, .8, 'paint', low=.75, camo=((.075, .095, .04), (.115, .058, .028), (.36, .25, .06)))
TR = mat('Track', (.085, .068, .054), .55, .75, .9, .75, sc=.8, low=.3, under=(.42, .40, .37)); RB = mat('Rubber', (.022, .021, .02), .85, 0, 0, .9, low=.6)
GM = mat('Gun', (.045, .047, .05), .42, .8, .7, .35, under=(.3, .3, .3)); WD = mat('Wood', (.23, .12, .055), .7, 0, .3, .5, 'wood', under=(.32, .2, .11)); CV = mat('Canvas', (.21, .18, .10), .95, 0, 0, .5, 'cloth', bump=.8); DK = mat('Dark', (.006, .006, .006), .9, 0, 0, .1); GL = mat('Glass', (.35, .36, .33), .12, .3, 0, .3)
ROPE = mat('Cable', (.09, .085, .08), .55, .7, .4, .6, bump=1)
part('Body')
# 下車身
low = [(-2.30, .66), (-2.22, .56), (-1.98, .42), (2.02, .42), (2.22, .66), (2.22, 1.14), (-1.16, 1.14), (-2.16, 1.0), (-2.27, .95), (-2.33, .86), (-2.34, .76)]
bevel(prism(low, -.83, .83, PT), .03)
# 前方傳動艙蓋與車首
for x in (-.42, .42): box((x, -1.66, 1.078), (.62, .6, .03), PT, (8, 0, 0), bev=.008); [cyl((x + s * .2, -1.95, 1.045), (x + s * .1, -1.95, 1.045), .018, PT, seg=8, fine=True) for s in (-1, 1)]; tube([(x - .08, -1.62, 1.12), (x - .08, -1.62, 1.16), (x + .08, -1.62, 1.16), (x + .08, -1.62, 1.12)], .009, GM, 6, 3, fine=True)
rivets((-.78, -1.27, 1.127), (.78, -1.27, 1.127), 15, (0, -.2, 1), PT); rivets((-.78, -2.10, 1.01), (.78, -2.10, 1.01), 15, (0, -.15, 1), PT); rivets((-.78, -2.337, .81), (.78, -2.337, .81), 13, (0, -1, 0), PT, .022); rivets((-.78, -2.10, .49), (.78, -2.10, .49), 13, (0, -.5, -.86), PT, .022)
for s in (-1, 1):      # 拖鉤
    box((s * .55, -2.38, .72), (.05, .16, .13), PT, bev=.012); lathe([(-.05, .03), (.05, .03)], (s * .55, -2.43, .72), (1, 0, 0), GM, 10, fine=True); tube([(s * .55 - .055, -2.43, .72), (s * .55 - .06, -2.51, .66), (s * .55, -2.56, .60), (s * .55 + .06, -2.51, .66), (s * .55 + .055, -2.43, .72)], .017, GM, 8, 4)
    box((s * .55, 2.26, .74), (.05, .14, .13), PT, bev=.012); rivets((s * .835, -1.9, 1.08), (s * .835, 2.1, 1.08), 26, (s, 0, 0), PT)
# 上車身
bevel(frustum((-1.04, 1.04, -1.22, 1.14), (-.87, .87, -.98, 1.06), 1.15, 1.60, PT), .022)
fy = lambda z: -1.22 + (z - 1.15) / .45 * .24; fx = lambda z: 1.04 - (z - 1.15) / .45 * .17; fn = (0, -.9, .44)
rivets((-.95, fy(1.19) - .002, 1.19), (.95, fy(1.19) - .002, 1.19), 20, fn, PT); rivets((-.83, fy(1.565), 1.565), (.83, fy(1.565), 1.565), 18, fn, PT)
for s in (-1, 1):
    rivets((s * fx(1.19), -1.12, 1.19), (s * fx(1.19), 1.08, 1.19), 26, (s, 0, .38), PT); rivets((s * fx(1.565), -.93, 1.565), (s * fx(1.565), 1.02, 1.565), 22, (s, 0, .38), PT); rivets((s * fx(1.24), -.35, 1.24), (s * fx(1.52), -.35, 1.52), 6, (s, 0, .38), PT)
    rivets((s * .81, -.9, 1.601), (s * .81, .98, 1.601), 18, (0, 0, 1), PT); box((s * fx(1.41) + s * .008, -.68, 1.41), (.03, .3, .15), PT, (0, -s * 20.7, 0), bev=.008); box((s * fx(1.41) + s * .024, -.68, 1.415), (.012, .2, .016), DK, (0, -s * 20.7, 0), fine=True)
# 駕駛窗（右）與機槍（左）
box((.48, fy(1.40) - .05, 1.40), (.52, .1, .29), PT, (26, 0, 0), bev=.02); box((.48, fy(1.42) - .105, 1.42), (.34, .03, .13), PT, (26, 0, 0), bev=.008); box((.48, fy(1.42) - .123, 1.427), (.24, .012, .017), DK, (26, 0, 0)); [cyl((.48 + s * .17, fy(1.49) - .10, 1.49), (.48 + s * .08, fy(1.49) - .10, 1.49), .014, GM, seg=8, fine=True) for s in (-1, 1)]
for a in range(8): w = a * math.pi / 4; rivet((.48 + .235 * math.cos(w), fy(1.40 + .115 * math.sin(w)) - .10, 1.40 + .115 * math.sin(w)), fn, PT, .013)
g0 = Vector((-.50, fy(1.39), 1.39)); lathe([(-.06, .2), (.02, .2), (.045, .17), (.05, .13)], g0, fn, PT, 24); lathe([(0, .135), (.05, .125), (.09, .095), (.115, .05), (.12, 0)], g0, (0, -1, .05), PT, 20); lathe([(.08, .034), (.12, .036), (.14, .03), (.4, .03), (.41, .022), (.52, .022), (.53, .018), (.53, .009), (.45, .007), (.45, 0)], g0, (0, -1, .05), GM, 12)
for i in range(8): w = 2 * math.pi * i / 8; rivet(g0 + Vector((.185 * math.cos(w), -.02 - .185 * math.sin(w) * -.44 * 0 - .012 + .09 * math.sin(w), .165 * math.sin(w))), fn, PT, .013)
# 引擎室與百葉窗
bevel(frustum((-.92, .92, 1.10, 2.22), (-.80, .80, 1.05, 2.10), 1.15, 1.46, PT), .02)
for x in (-.42, .42):
    box((x, 1.58, 1.462), (.58, .8, .018), DK, fine=False)
    for i in range(11): box((x, 1.22 + i * .072, 1.485), (.56, .058, .008), PT, (-32, 0, 0), fine=i % 2 == 1)
    for q in (-.3, .3): box((x + q, 1.58, 1.48), (.03, .84, .045), PT, bev=.006)
    for q in (1.17, 1.99): box((x, q, 1.48), (.62, .03, .045), PT, bev=.006)
rivets((-.75, 2.06, 1.461), (.75, 2.06, 1.461), 14, (0, 0, 1), PT); rivets((-.8, 2.224, 1.2), (.8, 2.224, 1.2), 14, (0, 1, .3), PT); rivets((-.78, 2.225, .7), (.78, 2.225, .7), 14, (0, 1, 0), PT)
box((0, 2.235, .93), (.62, .03, .36), PT, bev=.01); tube([(-.1, 2.25, .95), (-.1, 2.29, .95), (.1, 2.29, .95), (.1, 2.25, .95)], .01, GM, 6, 3, fine=True); lathe([(0, .045), (.05, .045), (.06, .03)], (-.62, 2.21, 1.3), (0, 1, 0), GM, 12, fine=True)
# 履帶與輪子的路線
p_ = .1122; WY = [-1.45 + .58 * i for i in range(6)]; rw, zs, rs, zi, ri = 15 * p_ / math.tau, .74, 18 * p_ / math.tau, .69, 16 * p_ / math.tau; th = .026; cen = [((y, .06 + th + rw), rw) for y in WY] + [((2.02, zi), ri), ((-2.06, zs), rs)]
pts = [(c[0] + (r + th) * math.cos(a), c[1] + (r + th) * math.sin(a)) for c, r in cen for a in [k * math.tau / 180 for k in range(180)]]
from mathutils.geometry import convex_hull_2d
hull = [Vector(pts[i]) for i in convex_hull_2d([Vector(q) for q in pts])]; den = []
for a, b in zip(hull, hull[1:] + hull[:1]):
    k = max(1, int((b - a).length / .02))
    for i in range(k): q = a.lerp(b, i / k); den.append(q)
for q in den:      # 上緣在托輪之間微微下垂
    if q.y > .95 and abs(q.x) < 1.95: q.y -= .035 * math.sin((q.x + 1.95) / 3.9 * math.pi * 4) ** 2 + .012
ln = [0]
for a, b in zip(den, den[1:] + den[:1]): ln.append(ln[-1] + (b - a).length)
NL = round(ln[-1] / p_); pit = ln[-1] / NL; print('LINKS', NL, pit)
import bisect
def at(d): d %= ln[-1]; i = min(bisect.bisect_right(ln, d) - 1, len(den) - 1); return den[i].lerp(den[(i + 1) % len(den)], (d - ln[i]) / max(1e-6, ln[i + 1] - ln[i]))
area = sum(a.x * b.y - b.x * a.y for a, b in zip(den, den[1:] + den[:1])); sgn = 1 if area > 0 else -1
part('Track')
lk = [box((0, 0, 0), (.34, pit * .84, .02), TR), box((0, -pit * .2, .017), (.33, .018, .02), TR, top=(1, .6)), box((0, pit * .2, .017), (.33, .018, .02), TR, top=(1, .6)), box((0, 0, -.045), (.04, .05, .07), TR, top=(1, 1.5), fine=True), cyl((-.175, pit * .5, 0), (.175, pit * .5, 0), .014, TR, seg=6)]
def lm(k, ph): d = (k + ph) * pit; a, c, b = at(d - pit / 2), at(d), at(d + pit / 2); t = (b - a).normalized() * sgn; y = Vector((0, t.x, t.y)); z = Vector((0, -t.y, t.x)) * -1; x = y.cross(z); return Matrix.Translation((0, c.x, c.y)) @ Matrix((x, y, z)).transposed().to_4x4()
X = Vector((1, 0, 0))
def spin(o, y, z, a): return Matrix.Translation((o, y, z)) @ Matrix.Rotation(a, 4, 'X')
rd = [lathe([(-.115, .16), (-.11, .222), (-.108, rw - .012), (-.098, rw), (-.045, rw), (-.035, rw - .012), (-.033, .215), (.033, .215), (.035, rw - .012), (.045, rw), (.098, rw), (.108, rw - .012), (.11, .222), (.115, .16)], (0, 0, 0), X, RB, 30), lathe([(-.15, 0), (-.15, .035), (-.14, .045), (-.125, .05), (-.12, .085), (-.1, .1), (-.095, .16), (-.118, .185), (-.118, .223), (.118, .223), (.118, .185), (.095, .16), (.1, .1), (.12, .085), (.125, .05), (.14, .045), (.15, .035), (.15, 0)], (0, 0, 0), X, PT, 30)]
tooth = [box((s * .1, 0, rs + .01), (.02, .045, .06), TR, top=(1, .45)) for s in (-1, 1)]; bolt = box((0, 0, 0), (.02, .018, .018), PT, fine=True, dens=1.3)
sp = [lathe([(-.13, 0), (-.13, .06), (-.1, .08), (-.09, .2), (-.112, .21), (-.112, rs - .02), (-.09, rs - .02), (-.085, .23), (.085, .23), (.09, rs - .02), (.112, rs - .02), (.112, .21), (.09, .2), (.1, .08), (.13, .06), (.13, 0)], (0, 0, 0), X, PT, 36)]
idl = [lathe([(-.13, 0), (-.13, .05), (-.1, .07), (-.095, ri - .06), (-.112, ri - .05), (-.112, ri), (-.035, ri), (-.033, ri - .05), (.033, ri - .05), (.035, ri), (.112, ri), (.112, ri - .05), (.095, ri - .06), (.1, .07), (.13, .05), (.13, 0)], (0, 0, 0), X, PT, 32)]
rr = 6 * p_ / math.tau; rol = [lathe([(-.11, .03), (-.1, rr - .01), (-.09, rr), (-.04, rr), (-.03, rr * .7), (.03, rr * .7), (.04, rr), (.09, rr), (.1, rr - .01), (.11, .03)], (0, 0, 0), X, RB, 12)]
TOP = [(y, min(q.y for q in den if abs(q.x - y) < .03 and q.y > .8) - th - rr) for y in (-1.0, 0., 1.0)]
def side(ph):
    """一側的履帶和所有輪子在第 ph 步的樣子"""
    out = [(o, lm(k, ph)) for k in range(NL) for o in lk]; tw = -sgn * 0
    q = ph * sgn
    for y in WY: out += [(o, spin(0, y, .06 + th + rw, q * math.tau / 15 * DIR)) for o in rd] + [(bolt, spin(s * .118, y, .06 + th + rw, q * math.tau / 15 * DIR + i * math.tau / 15) @ Matrix.Translation((0, 0, .19))) for i in range(15) for s in (-1, 1)]
    out += [(o, spin(0, -2.06, zs, q * math.tau / 18 * DIR)) for o in sp] + [(o, spin(0, -2.06, zs, (q * DIR + i) * math.tau / 18)) for o in tooth for i in range(18)] + [(bolt, spin(s * .112, -2.06, zs, (q * DIR + i * 2) * math.tau / 18) @ Matrix.Translation((0, 0, .15))) for i in range(9) for s in (-1, 1)]
    out += [(o, spin(0, 2.02, zi, q * math.tau / 16 * DIR)) for o in idl] + [(bolt, spin(s * .105, 2.02, zi, (q * DIR + i) * math.tau / 16) @ Matrix.Translation((0, 0, .14))) for i in range(16) for s in (-1, 1)]; return out + [(o, spin(0, y, z, q * math.tau / 6 * DIR)) for y, z in TOP for o in rol]
DIR = -1; src = lk + rd + tooth + [bolt] + sp + idl + rol
seen = set(); base = []      # 第 0 步放進場景，讓遮蔽和灰塵正確
for o, mx in side(0):
    for s in (-1, 1):
        q = Matrix.Translation((s * 1.05, 0, 0)) @ mx
        if o.name not in seen: seen.add(o.name); o.matrix_world = q; o['part'] = 'Track'
        else: inst(o, q)['part'] = 'Skip'
part('Body')
for s in (-1, 1):
    # 懸吊：曲臂、彈簧筒、托輪軸
    cyl((s * .87, -.95, .73), (s * .87, .95, .73), .065, PT, seg=14, ch=.012); [cyl((s * .87, y, .73), (s * .87, y + .05, .73), .078, PT, seg=14) for y in (-.98, -.32, .27, .93)]
    for y in (-1.16, 0, 1.16):
        bevel(prism([(y - .29, .29), (y - .24, .25), (y, .52), (y + .24, .25), (y + .29, .29), (y + .06, .66), (y - .06, .66)], s * .85, s * .885, PT), .008); cyl((s * .83, y, .60), (s * .91, y, .60), .05, PT, seg=12, ch=.008)
    for y, z in TOP: cyl((s * .83, y, z), (s * .95, y, z), .025, PT, seg=8)
    for y, z, r in ((-2.06, zs, .2), (2.02, zi, .1)): cyl((s * .80, y, z), (s * .93, y, z), r, PT, seg=16, ch=.02)
    # 擋泥板
    fp = [(-2.44, .99), (-2.38, 1.08), (-2.26, 1.145), (2.34, 1.145), (2.48, 1.10), (2.55, 1.0), (2.545, .995), (2.47, 1.09), (2.335, 1.133), (-2.265, 1.133), (-2.37, 1.07), (-2.43, .985)]; prism(fp, s * .82, s * 1.27, PT, dens=.8); box((s * 1.268, 0, 1.128), (.008, 4.6, .04), PT)
    for y in (-1.75, -.6, .6, 1.75): prism([(s * .83, 1.0), (s * .83, 1.13), (s * 1.2, 1.13)], y - .006, y + .006, PT, 'y', fine=True)
    rivets((s * 1.22, -2.2, 1.146), (s * 1.22, 2.25, 1.146), 20, (0, 0, 1), PT, .012)
    # 消音器與防護網
    lathe([(0, .04), (.02, .09), (.05, .1), (.75, .1), (.78, .09), (.8, .04)], (s * 1.10, 1.32, 1.30), (0, 1, 0), TR, 18); tube([(s * .86, 1.24, 1.36), (s * .98, 1.24, 1.38), (s * 1.09, 1.27, 1.33), (s * 1.10, 1.34, 1.30)], .035, TR, 10); tube([(s * 1.10, 2.1, 1.30), (s * 1.10, 2.2, 1.31), (s * 1.11, 2.3, 1.36)], .03, TR, 10)
    for i in range(9): y = 1.38 + i * .08; tube([(s * 1.22, y, 1.16), (s * 1.235, y, 1.3), (s * 1.2, y, 1.40), (s * 1.10, y, 1.43), (s * .99, y, 1.40)], .006, GM, 5, 2, fine=True)
    for x, z in ((1.235, 1.3), (1.10, 1.432)): cyl((s * x, 1.36, z), (s * x, 2.04, z), .006, GM, seg=5, fine=True)
# 隨車工具
box((1.09, -.35, 1.235), (.27, .72, .17), PT, bev=.012); box((1.09, -.35, 1.325), (.285, .735, .02), PT, bev=.005); [box((1.235, y, 1.28), (.012, .05, .09), GM, fine=True) for y in (-.56, -.14)]
cyl((-1.10, -1.35, 1.185), (-1.10, -.05, 1.185), .019, WD, seg=10); obj([(-1.21, -1.35, 1.17), (-.99, -1.35, 1.17), (-.985, -1.58, 1.175), (-1.10, -1.68, 1.18), (-1.215, -1.58, 1.175), (-1.10, -1.35, 1.215), (-1.10, -1.58, 1.20)], [(0, 5, 1), (0, 4, 6, 5), (5, 6, 2, 1), (4, 3, 6), (6, 3, 2), (0, 1, 2, 3, 4)], GM)
cyl((-1.20, .25, 1.19), (-1.20, 1.15, 1.19), .02, WD, seg=10); tube([(-1.20 - .0, .30, 1.2), (-1.06, .33, 1.21), (-.95, .42, 1.2)], .017, GM, 8); [box((x, y, 1.19), (.07, .025, .075), GM, fine=True) for x, y in ((-1.10, -1.1), (-1.10, -.3), (-1.20, .55), (-1.20, 1.0))]
cyl((-1.02, .55, 1.23), (-1.02, 1.0, 1.23), .065, GM, seg=14, ch=.012); cyl((-1.02, 1.0, 1.23), (-1.02, 1.12, 1.23), .03, GM, seg=10); box((-1.02, .52, 1.23), (.17, .05, .15), GM, bev=.008)
cab = [(-.98 - .015, 1.0, 1.30), (-1.0, .4, 1.33), (-1.015, -.2, 1.30), (-1.0, -.7, 1.335), (-.97, -.95, 1.34)]; tube(cab, .016, ROPE, 8, 6); [lathe([(-.012, .045), (.012, .045)], Vector(c), (1, 0, .4), GM, 10, fine=True) for c in (cab[0], cab[-1])]
# 車頭燈、備用履帶片
for s, x in ((1, 0),): cyl((x, -1.98, 1.02), (x, -2.03, 1.14), .016, PT, seg=8); lathe([(0, 0), (.0, .05), (.05, .085), (.11, .095), (.12, .095), (.12, .085)], (x, -1.98, 1.2), (0, -1, .03), PT, 20); lathe([(.105, .084), (.125, .06), (.132, 0)], (x, -1.98, 1.2), (0, -1, .03), GL, 20)
# 帆布捲
for x, y0 in ((0, 2.29),): lathe([(-.55, .02), (-.55, .075), (-.52, .095), (-.3, .1), (-.27, .088), (-.24, .1), (.05, .102), (.24, .1), (.27, .088), (.3, .1), (.52, .095), (.55, .075), (.55, .02)], (x, y0, 1.245), (1, .02, .01), CV, 18); [lathe([(-.018, .104), (.018, .104)], (x + q, y0, 1.245), (1, 0, 0), WD, 18, fine=True) for q in (-.27, .27)]
# ── 砲塔 ──
part('Turret', (0, -.1, 1.6)); c0 = Vector((0, -.1, 0))
lathe([(1.585, .84), (1.63, .84), (1.64, .80), (1.66, .795), (2.12, .70), (2.16, .675), (2.185, .63), (2.20, .56), (2.205, 0)], c0, (0, 0, 1), PT, 48)
def tr(z): return .795 - (z - 1.66) / .46 * .095
for z, k in ((1.70, 40), (2.09, 36)):
    for i in range(k):
        a = math.tau * i / k
        if abs((a - 1.5 * math.pi)) > .42: rivet(c0 + Vector((tr(z) * math.cos(a), tr(z) * math.sin(a), z)), (math.cos(a), math.sin(a), .2), PT, .015)
for a in (.35, math.pi - .35, 1.9):      # 射擊孔、觀察縫
    d = Vector((math.cos(a), math.sin(a), 0)); lathe([(-.03, .06), (.02, .06), (.03, .05), (.03, .02), (.045, .015), (.045, 0)], c0 + d * tr(1.92) + Vector((0, 0, 1.92)), d + Vector((0, 0, .2)), PT, 14)
for a in (-.35, math.pi + .35): d = Vector((math.cos(a), math.sin(a), 0)); q = c0 + d * (tr(1.97) + .003) + Vector((0, 0, 1.97)); box(q, (.03, .24, .1), PT, (0, -11 if math.cos(a) > 0 else 11, math.degrees(a) if math.cos(a) > 0 else math.degrees(a) - 180), bev=.007); box(q + d * .016 + Vector((0, 0, .005)), (.012, .15, .014), DK, (0, 0, math.degrees(a)), fine=True)
# 車長塔
cc = Vector((.24, .14, 0)); lathe([(2.19, .31), (2.21, .31), (2.22, .285), (2.36, .275), (2.375, .25), (2.375, .235)], cc, (0, 0, 1), PT, 28); lathe([(2.37, .245), (2.395, .245), (2.41, .225), (2.415, 0)], cc, (0, 0, 1), PT, 28)
for i in range(6): a = i * math.tau / 6 + .3; d = Vector((math.cos(a), math.sin(a), 0)); box(cc + d * .283 + Vector((0, 0, 2.30)), (.014, .13, .018), DK, (0, 0, math.degrees(a)), fine=True); box(cc + d * .285 + Vector((0, 0, 2.325)), (.02, .16, .014), PT, (0, 0, math.degrees(a)), fine=True)
for i in range(16): a = i * math.tau / 16; rivet(cc + Vector((.297 * math.cos(a), .297 * math.sin(a), 2.212)), (0, 0, 1), PT, .011)
box(cc + Vector((0, .25, 2.40)), (.2, .05, .035), PT, bev=.008); tube([cc + Vector((-.07, -.1, 2.41)), cc + Vector((-.07, -.1, 2.45)), cc + Vector((.07, -.1, 2.45)), cc + Vector((.07, -.1, 2.41))], .009, GM, 6, 3); cyl((-.26, -.32, 2.2), (-.26, -.32, 2.30), .045, PT, seg=12, ch=.01); lathe([(0, .11), (.025, .11), (.035, .09), (.035, 0)], (-.3, .25, 2.2), (0, 0, 1), PT, 20)
# 砲塔後方機槍座
bevel(frustum((-.27, .27, .5, .82), (-.24, .24, .48, .74), 1.72, 2.13, PT), .035); lathe([(0, .11), (.03, .1), (.06, .06), (.07, 0)], (0, .79, 1.93), (0, 1, .1), PT, 18); lathe([(.04, .03), (.3, .027), (.31, .018), (.42, .018), (.42, .008), (.36, .006), (.36, 0)], (0, .79, 1.93), (0, 1, .1), GM, 12)
# 砲盾
bevel(frustum((-.25, .25, -.96, -.6), (-.22, .22, -.93, -.6), 1.72, 2.15, PT), .03); cyl((-.17, -.94, 1.94), (.17, -.94, 1.94), .125, PT, seg=24, ch=.02); rivets((-.21, -.965, 1.76), (.21, -.965, 1.76), 5, (0, -1, 0), PT, .014); box((-.15, -.965, 2.09), (.07, .02, .03), DK, fine=True)
# 馬蹄形天線
an = [(.93 * math.cos(math.radians(a)), -.06 + .93 * math.sin(math.radians(a)), 2.36) for a in range(-52, 233, 19)]; tube(an, .016, PT, 8, 2)
for a in (-52, -14, 33, 90, 147, 194, 232):
    a = math.radians(a); d = Vector((math.cos(a), math.sin(a), 0)); tube([c0 + d * .70 + Vector((0, 0, 2.13)), c0 + d * .80 + Vector((0, 0, 2.17)), Vector((0, -.06, 0)) + d * .93 + Vector((0, 0, 2.36))], .010, PT, 6, 3)
part('Barrel', (0, -.95, 1.94))
lathe([(0, .10), (.10, .10), (.12, .085), (.18, .085), (.2, .064), (.5, .058), (.52, .052), (1.0, .046), (1.005, .053), (1.06, .053), (1.07, .048), (1.07, .030), (.8, .027), (.8, 0)], (0, -1.0, 1.94), (0, -1, 0), GM, 24)
print('BUILT', len(P)); bake('Tank', OUT)
# ── 組合 ──
obs = []; by = lambda n, f=True: [o for o in P if o['part'] == n and (f or not o.get('fine'))]
for n in ('Body', 'Turret', 'Barrel'): obs.append(join(by(n), n, ORIG[n]))
for n, r in (('Body', .5), ('Turret', .5), ('Barrel', .6)): obs.append(join(by(n, False), n + '_L1', ORIG[n], r))
class T: pass
def mesh_side(lst): r = []; [r.append(type('q', (), {'data': o.data, 'matrix_world': m})) for o, m in lst]; return r
for i in range(4): obs.append(join(mesh_side(side(i / 4)), 'Track%d' % i, (0, 0, 0)))
slim = [(o, m) for o, m in side(0) if not o.get('fine') and o not in (lk[1], lk[4]) + tuple(tooth)]; obs.append(join(mesh_side([(o, Matrix.Translation((s * 1.05, 0, 0)) @ m) for s in (-1, 1) for o, m in slim]), 'Track_L1', (0, 0, 0), .45))
part('W')
for n, x, y in (('WheelFL', .85, -1.6), ('WheelFR', -.85, -1.6), ('WheelBL', .85, 1.6), ('WheelBR', -.85, 1.6)):
    q = cyl((x - .04, y, .5), (x + .04, y, .5), .2, PT, seg=6); q.data.uv_layers.new(name='UV'); o = join([q], n, (x, y, .2)); o.data.transform(Matrix.Translation((0, 0, 0))); obs.append(o); bpy.data.objects.remove(q); P.pop()
export(OUT + r'\Tank.fbx', obs)
show = [o for o in obs if o.name in ('Body', 'Turret', 'Barrel')]
for o in obs: o.hide_render = o not in show
for s in (-1, 1): t = next(o for o in obs if o.name == 'Track0').copy(); S.collection.objects.link(t); t.location.x = s * 1.05; t.hide_render = False; show.append(t)
preview(OUT + r'\Tank', W, show, (('t1', (-4.2, -5.2, 2.3), (0, -.1, 1.15), 42), ('t2', (4.6, 4.4, 2.9), (0, .1, 1.1), 42), ('t3', (-2.6, -3.2, 1.75), (-.2, -1.3, 1.2), 50)))