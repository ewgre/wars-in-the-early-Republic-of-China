# 高畫質的馬：肌肉與骨骼的形狀融合成一整張皮，四種毛色。blender -b -P hd_horse.py -- 工作資料夾 輸出資料夾
import sys, os; W, OUT = sys.argv[-2:]; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); os.makedirs(W, exist_ok=True); os.makedirs(OUT, exist_ok=True)
from kit import *
from mathutils.bvhtree import BVHTree
CO = mat('Coat', (.155, .056, .022), .52, 0, 0, .28, 'fur', sc=.7, low=.35, bump=.28, pts=(.018, .013, .011)); HR = mat('Hair', (.014, .011, .010), .5, 0, 0, .15, 'hair', sc=.6, bump=1.)
HF = mat('Hoof', (.05, .038, .028), .55, 0, .2, .8, sc=.5, low=.8, bump=.6); LE = mat('Leather', (.105, .042, .016), .45, 0, .55, .35, sc=.4, bump=.5, under=(.26, .15, .08)); BL = mat('Blanket', (.20, .032, .024), .95, 0, 0, .4, 'cloth', sc=.6, bump=.9); BT = mat('Border', (.42, .30, .12), .95, 0, 0, .4, 'cloth', sc=.6, bump=.9); IR = mat('Iron', (.30, .29, .27), .35, 1, .5, .4, sc=.4); EY = mat('Eye', (.012, .006, .004), .05, 0, 0, 0, bump=0); IN = mat('Inner', (.035, .02, .016), .8, 0, 0, .1, sc=.4); RL = mat('Roll', (.14, .13, .085), .95, 0, 0, .5, 'cloth', sc=.6, bump=.8)
# ── 形狀場 ──
h = .0115; lo = np.array([-.40, -1.72, -.03]); hi = np.array([.40, 1.05, 2.24]); n = np.ceil((hi - lo) / h).astype(int); gx, gy, gz = [lo[i] + np.arange(n[i]) * h for i in range(3)]
Xg = np.abs(gx)[:, None, None].astype('f'); Yg = gy[None, :, None].astype('f'); Zg = gz[None, None, :].astype('f'); FD = np.full(tuple(n), 9., 'f')
def smin(d, k):
    global FD
    t = np.clip(.5 + .5 * (FD - d) / k, 0, 1); FD = FD * (1 - t) + d * t - k * t * (1 - t)
def ell(c, r, a=0):
    """橢球；a 是在側面旋轉幾度"""
    ca, sa = math.cos(math.radians(a)), math.sin(math.radians(a)); y, z = Yg - c[1], Zg - c[2]; u, v, w = (Xg - c[0]), y * ca + z * sa, -y * sa + z * ca
    k0 = np.sqrt((u / r[0]) ** 2 + (v / r[1]) ** 2 + (w / r[2]) ** 2) + 1e-6; k1 = np.sqrt((u / r[0] ** 2) ** 2 + (v / r[1] ** 2) ** 2 + (w / r[2] ** 2) ** 2) + 1e-6; return k0 * (k0 - 1) / k1
def cap(a, b, ra, rb, sx=1.):
    """粗細不同的膠囊；sx 讓它左右變扁"""
    ab = [b[i] - a[i] for i in range(3)]; ab[0] /= sx; q = sum(v * v for v in ab); px, py, pz = (Xg - a[0]) / sx, Yg - a[1], Zg - a[2]; t = np.clip((px * ab[0] + py * ab[1] + pz * ab[2]) / q, 0, 1); return (np.sqrt((px - ab[0] * t) ** 2 + (py - ab[1] * t) ** 2 + (pz - ab[2] * t) ** 2) - (ra + (rb - ra) * t)) * min(1, sx + .15)
def chain(pts, k, sx=1.):
    for a, b in zip(pts, pts[1:]): smin(cap(a[0], b[0], a[1], b[1], sx), k)
# 軀幹
smin(ell((0, -.30, 1.19), (.235, .46, .335)), .05); smin(ell((0, .12, 1.165), (.262, .50, .30), -3), .10); smin(ell((0, .50, 1.27), (.225, .36, .235), 6), .10); smin(ell((.10, .62, 1.25), (.145, .25, .235), 14), .08)
chain([((0, -.46, 1.50), .06), ((0, -.24, 1.485), .062), ((0, .05, 1.42), .06), ((0, .40, 1.44), .075), ((0, .62, 1.44), .07), ((0, .80, 1.36), .055)], .09)
smin(ell((.055, .60, 1.40), (.10, .24, .10), 10), .06); smin(ell((.12, .82, 1.17), (.08, .10, .17), 8), .07)
# 胸、肩
smin(ell((0, -.58, 1.19), (.165, .185, .22), 24), .09); smin(ell((.062, -.70, 1.13), (.062, .055, .10), 12), .05); chain([((.115, -.36, 1.42), .08), ((.155, -.49, 1.25), .092), ((.158, -.60, 1.11), .066)], .06); smin(ell((.16, -.42, 1.12), (.068, .13, .15), 25), .05)
# 頸
chain([((0, -.54, 1.33), .235), ((0, -.70, 1.50), .185), ((0, -.86, 1.70), .145), ((0, -.99, 1.86), .118)], .09, .58); chain([((0, -.42, 1.52), .045), ((0, -.62, 1.70), .045), ((0, -.82, 1.90), .042), ((0, -.97, 2.0), .04)], .07); chain([((.055, -.98, 1.76), .032), ((.085, -.80, 1.50), .042), ((.10, -.68, 1.27), .045)], .035)
# 頭：頭骨、臉、頰、吻
smin(ell((0, -1.085, 1.925), (.086, .125, .105), 32), .05); chain([((0, -1.13, 1.905), .088), ((0, -1.28, 1.785), .072), ((0, -1.42, 1.675), .056)], .04, .86); smin(ell((.036, -1.135, 1.80), (.046, .105, .108), 25), .03); chain([((.018, -1.18, 1.735), .036), ((.012, -1.33, 1.635), .028), ((0, -1.43, 1.578), .030)], .035)
smin(ell((0, -1.468, 1.632), (.056, .066, .058), 38), .03); smin(ell((.030, -1.492, 1.640), (.026, .034, .034), 30), .015); smin(ell((0, -1.478, 1.572), (.034, .036, .022), 25), .015); smin(ell((0, -1.435, 1.548), (.028, .034, .024), 30), .015); smin(ell((.069, -1.155, 1.918), (.024, .046, .026), 35), .02); chain([((.058, -1.20, 1.845), .014), ((.052, -1.34, 1.735), .011)], .02)
d = ell((.046, -1.512, 1.648), (.020, .015, .027), 25); FD = -np.minimum(-FD, d) if False else np.maximum(FD, -d); d = ell((.09, -1.163, 1.893), (.020, .030, .021), 35); FD = np.maximum(FD, -d)
# 前腿
f = [((.168, -.47, 1.06), .098), ((.160, -.505, .90), .078), ((.152, -.515, .75), .055), ((.150, -.52, .65), .044)]; chain(f, .05); smin(ell((.165, -.565, .92), (.045, .045, .10), 6), .03); smin(ell((.150, -.527, .605), (.046, .046, .058)), .025); smin(cap((.150, -.485, .60), (.150, -.49, .62), .026, .022), .02)
chain([((.150, -.522, .57), .034), ((.150, -.52, .42), .0275), ((.150, -.52, .27), .030)], .02); chain([((.150, -.488, .55), .016), ((.150, -.487, .40), .0145), ((.150, -.490, .25), .018)], .012); smin(ell((.150, -.512, .205), (.040, .045, .040)), .02); chain([((.150, -.520, .19), .034), ((.150, -.555, .115), .034), ((.150, -.565, .085), .042)], .018)
# 後腿
chain([((.125, .52, 1.20), .15), ((.150, .47, 1.03), .125), ((.155, .53, .88), .085), ((.150, .64, .72), .050)], .06); smin(ell((.135, .70, 1.03), (.085, .10, .20), -8), .05); smin(ell((.155, .40, .99), (.07, .075, .085)), .05); smin(ell((.165, .60, .86), (.045, .06, .11), -30), .04)
chain([((.150, .735, .86), .018), ((.148, .738, .665), .023)], .03); smin(ell((.148, .690, .615), (.042, .052, .072), 10), .025); chain([((.148, .678, .57), .037), ((.148, .665, .42), .030), ((.148, .655, .27), .033)], .02); chain([((.148, .715, .58), .017), ((.148, .700, .42), .0155), ((.148, .690, .25), .019)], .012); smin(ell((.148, .662, .205), (.042, .047, .042)), .02); chain([((.148, .652, .19), .035), ((.148, .618, .115), .035), ((.148, .608, .085), .043)], .018)
def nets(F):
    s = F < 0; c = sum(s[i:n[0] - 1 + i, j:n[1] - 1 + j, k:n[2] - 1 + k].astype('i1') for i in (0, 1) for j in (0, 1) for k in (0, 1)); I = np.argwhere((c > 0) & (c < 8)); idx = np.full(tuple(n - 1), -1); idx[tuple(I.T)] = np.arange(len(I)); P_ = np.zeros((len(I), 3)); K = np.zeros(len(I))
    for ax in range(3):
        for u in (0, 1):
            for v in (0, 1):
                o = np.zeros(3, int); o[(ax + 1) % 3] = u; o[(ax + 2) % 3] = v; e = np.zeros(3, int); e[ax] = 1; a = F[tuple((I + o).T)]; b = F[tuple((I + o + e).T)]; m = (a < 0) != (b < 0); t = np.where(m, a / np.where(m, a - b, 1), 0); P_ += (o + e * t[:, None]) * m[:, None]; K += m
    P_ = (I + P_ / K[:, None]) * h + lo; Q = []
    for ax in range(3):
        e = np.zeros(3, int); e[ax] = 1; u, v = np.zeros(3, int), np.zeros(3, int); u[(ax + 1) % 3] = 1; v[(ax + 2) % 3] = 1; sl = tuple(slice(1, k - 1) for k in n); sh = tuple(slice(1 + e[i], n[i] - 1 + e[i]) for i in range(3)); E = np.argwhere(s[sl] != s[sh]) + 1; f0 = s[tuple(E.T)]; q = np.stack([idx[tuple((E - u - v).T)], idx[tuple((E - v).T)], idx[tuple(E.T)], idx[tuple((E - u).T)]], 1); q[~f0] = q[~f0][:, ::-1]; Q.append(q)
    return P_, np.concatenate(Q)
vs, qs = nets(FD); qs = qs[(qs >= 0).all(1)]; me = bpy.data.meshes.new('hi'); me.from_pydata(vs.tolist(), [], qs.tolist()); bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
for _ in range(4): bmesh.ops.smooth_vert(bm, verts=bm.verts, factor=.5, use_axis_x=True, use_axis_y=True, use_axis_z=True)
bv = BVHTree.FromBMesh(bm); bm.to_mesh(me); bm.free(); print('SKIN', len(me.polygons))
def keep(o, bone=None): o['bone'] = -1 if bone is None else bone; return o
ho = bpy.data.objects.new('hi', me); S.collection.objects.link(ho); only([ho]); dm = ho.modifiers.new('d', 'DECIMATE'); dm.ratio = 17000 / (2 * len(me.polygons)); dm.use_symmetry = True; bpy.ops.object.modifier_apply(modifier='d'); part('Skin'); coat = keep(obj([v.co for v in ho.data.vertices], [tuple(p.vertices) for p in ho.data.polygons], CO, ang=180, dens=1.)); bpy.data.objects.remove(ho)
def near(p, off=0): q, nr, _, _ = bv.find_nearest(Vector(p)); return q + nr * off, nr
def cast(o, d, off=0):
    """從身體裡往外，取最外面那層皮"""
    o, d = Vector(o), Vector(d).normalized(); q, nr, _, _ = bv.ray_cast(o + d * .9, -d); return (q + nr * off, nr) if q else (o, d)
BODY, NECK, HEAD, TAIL = 0, 1, 2, 3
# 眼、耳、蹄
for s in (-1, 1):
    keep(lathe([(-.022, 0), (-.018, .012), (-.008, .0205), (0, .0225), (.008, .0205), (.018, .012), (.022, 0)], (s * .069, -1.163, 1.893), (s, -.25, .1), EY, 14), HEAD)
    a, b_ = Vector((s * .050, -1.005, 1.985)), Vector((s * .066, -1.045, 2.135)); ax = (b_ - a).normalized(); fr = Vector((s * .45, -.89, 0)); fr = (fr - ax * fr.dot(ax)).normalized(); sd = ax.cross(fr); secs = []; ins = []
    for t, w in ((0, .030), (.12, .034), (.3, .036), (.5, .033), (.7, .025), (.87, .013), (1, .002)):
        c = a.lerp(b_, t) - fr * .012 * math.sin(t * math.pi); secs.append([c + sd * math.sin(q) * w - fr * math.cos(q) * w * .75 for q in [math.radians(k) for k in range(-135, 136, 27)]] + [c + sd * math.sin(q) * w * .82 - fr * math.cos(q) * w * .55 for q in [math.radians(k) for k in range(135, -136, -27)]]); ins.append([c + sd * math.sin(q) * w * .8 - fr * math.cos(q) * w * .5 for q in [math.radians(k) for k in range(-125, 126, 50)]])
    keep(loft(secs, CO, ang=60), HEAD); keep(loft(ins, IN, caps=False, closed=False, ang=180), HEAD)
    for x, y, bn in ((.150, -.565, 5), (.148, .608, 9)):
        c = [[(s * x + math.cos(q) * r * (1 if math.sin(q) < 0 else .92), y + dy + math.sin(q) * r * 1.12, z) for q in [k * math.tau / 20 for k in range(20)]] for z, r, dy in ((.0, .068, -.028), (.012, .068, -.027), (.05, .058, -.012), (.082, .050, .002), (.095, .047, .006))]; keep(loft(c, HF, ang=50), bn + (0 if s > 0 else 2))
# ── 鬃毛與尾巴：一束一束 ──
def lock(pts, w, th, bone, up, sub=3, fine=False):
    q = smooth(pts, sub); secs = []
    for i, p in enumerate(q):
        t = i / (len(q) - 1); d = (q[min(i + 1, len(q) - 1)] - q[max(i - 1, 0)]).normalized(); u = Vector(up(p) if callable(up) else up); u = (u - d * u.dot(d)).normalized(); sd = d.cross(u); k = (.55 + .45 * min(1, t * 4)) * (1 - t ** 2.2 * .93); secs.append([p + sd * a * w * k + u * b * th * k for a, b in ((-1, 0), (-.5, .8), (0, 1), (.5, .8), (1, 0), (0, -.6))])
    return keep(loft(secs, HR, ang=80, fine=fine), bone)
nd = Vector((0, .81, .58)); N_ = 46
for ly in range(2):
    for i in range(N_):
        t = (i + R.random() * .6) / N_; c = Vector((0, -.50, 1.42)).lerp(Vector((0, -.985, 1.86)), t); p, nr = cast(c, nd); L = R.uniform(.20, .30) * (1.1 - .35 * abs(t - .5)); sg = 1 if ly == 0 or R.random() < .75 else -1; pts = [p + Vector((-sg * .012, 0, -.012))]
        for j in range(1, 5): k = j / 4; g = p + Vector((sg * (.025 + .10 * min(1, k * 1.5)), -.02 * k + R.uniform(-.018, .018), -.02 - L * k)); q, nn = near(g, .020 + ly * .008 + .006 * R.random()); pts.append(q if j > 1 else p + Vector((sg * .03, 0, .024 + ly * .006)))
        lock(pts, R.uniform(.021, .030), .011, NECK, lambda x: near(x)[1], fine=ly == 1 and i % 2 == 0)
for i in range(9): x = R.uniform(-.028, .028); lock([(x * .4, -.985, 2.035), (x * .7, -1.04, 2.055), (x, -1.11, 2.02 + R.uniform(-.005, .01)), (x * 1.3, -1.175, 1.965), (x * 1.4 + .01, -1.235, 1.90 + R.uniform(-.03, .02))], .014, .006, HEAD, (0, -.6, .8))
for i in range(46):
    a = R.uniform(0, math.tau); q = R.uniform(.2, 1); x, y = math.cos(a) * q, math.sin(a) * q; L = R.uniform(.85, 1.0); lock([(x * .018, .80 + y * .01, 1.375 + y * .012), (x * .035, .90 + y * .022, 1.365 + y * .02), (x * .055, .985 + y * .04, 1.22), (x * .075, 1.01 + y * .055, 1.0), (x * .08, .995 + y * .055, .78), (x * .06, .97 + y * .04, 1.38 - L)], R.uniform(.016, .026), .010, TAIL, (x + .01, y + .3, 0), fine=i % 3 == 0)
# ── 鞍毯、馬鞍、肚帶 ──
def wrap(y, th, off): a = math.radians(th); return cast((0, y, 1.2), (math.sin(a), 0, math.cos(a)), off)[0]
def sheet(ys, ths, off, m, th=.008, **k):
    ys = list(ys); ths = list(ths); up = [[wrap(y, a, off(y, a) if callable(off) else off) for a in ths] for y in ys]; dn = [[wrap(y, a, (off(y, a) if callable(off) else off) - th) for a in ths[::-1]] for y in ys]; return keep(loft([u + d for u, d in zip(up, dn)], m, ang=50, **k), BODY)
rng = lambda a, b, n: [a + (b - a) * i / (n - 1) for i in range(n)]
sheet(rng(-.34, .44, 16), rng(-98, 98, 33), lambda y, a: .016 + .003 * math.sin(a * .35) * math.sin(y * 21), BL)
for y0, y1 in ((-.348, -.31), (.41, .448)): sheet(rng(y0, y1, 3), rng(-99, 99, 33), .022, BT, .01)
for s in (-1, 1): sheet(rng(-.348, .448, 16), rng(s * 91, s * 99, 3)[::s], .022, BT, .01)
hgt = lambda y: .018 + .085 * math.exp(-((y + .20) / .055) ** 2) + .075 * math.exp(-((y - .27) / .07) ** 2) + .012
def seat(y, a, o): p = wrap(y, a, .030); k = max(0, math.cos(math.radians(a * 1.35))) ** 1.6; return p + Vector((0, (.05 if y > .1 else -.03) * k * (hgt(y) - .03) / .08, hgt(y) * k + o))
ys = rng(-.255, .335, 24); A_ = rng(-62, 62, 23); keep(loft([[seat(y, a * (1 - .25 * abs((y - .04) / .3) ** 4), .012) for a in A_] + [seat(y, a * (1 - .25 * abs((y - .04) / .3) ** 4), -.012) for a in A_[::-1]] for y in ys], LE, ang=50), BODY)
for s in (-1, 1):
    fl = []      # 側片
    for y in rng(-.15, .20, 10): k = 1 - abs((y - .03) / .20) ** 3 * .30; fl.append([wrap(y, s * a, .040) for a in rng(38, 38 + 50 * k, 8)] + [wrap(y, s * a, .032) for a in rng(38 + 50 * k, 38, 8)])
    keep(loft(fl, LE, ang=50), BODY)
    p0, p1, p2 = wrap(-.02, s * 45, .046), wrap(-.02, s * 80, .05), Vector((s * .335, -.03, .88)); w = Vector((0, .016, 0)); keep(loft([[q - w, q + w, q + w + o, q - w + o] for q, o in ((p0, Vector((s * .005, 0, 0))), (p0.lerp(p1, .5) + Vector((s * .012, 0, 0)), Vector((s * .005, 0, 0))), (p1, Vector((s * .005, 0, 0))), (p2, Vector((s * .005, 0, 0))))], LE, ang=50), BODY)
    keep(tube([p2 + Vector((0, 0, .0)), p2 + Vector((-s * .045, 0, -.035)), p2 + Vector((-s * .062, 0, -.11)), p2 + Vector((-s * .055, 0, -.135)), p2 + Vector((s * .055, 0, -.135)), p2 + Vector((s * .062, 0, -.11)), p2 + Vector((s * .045, 0, -.035)), p2], .0065, IR, 8, 4), BODY); keep(box(p2 + Vector((0, 0, -.137)), (.115, .05, .008), IR, bev=.002), BODY)
    keep(lathe([(-.17, 0), (-.17, .05), (-.15, .062), (.15, .062), (.17, .05), (.17, 0)], wrap(.40, s * 0, .075) + Vector((s * .0, 0, 0)), (1, 0, 0), RL, 16), BODY) if s > 0 else None; keep(lathe([(-.008, .066), (.008, .066), (.008, .060), (-.008, .060), (-.008, .066)], wrap(.40, 0, .075) + Vector((s * .09, 0, 0)), (1, 0, 0), LE, 16), BODY)
    # 鞍袋
    q = wrap(.40, s * 72, .055); bg = keep(box((0, 0, 0), (.075, .20, .22), LE, bev=.022), BODY); fl2 = keep(box((0, 0, 0), (.088, .21, .10), LE, bev=.018), BODY); T_ = Matrix.Translation(q) @ Matrix.Rotation(s * math.radians(-14), 4, 'Y'); bg.data.transform(T_); fl2.data.transform(T_ @ Matrix.Translation((s * .002, 0, .065))); bk = keep(box((0, 0, 0), (.012, .028, .03), IR, fine=True), BODY); bk.data.transform(T_ @ Matrix.Translation((s * .046, 0, .012)))
gi = [[wrap(y, a, o) for y, o in ((-.115, .024), (-.045, .024), (-.045, .016), (-.115, .016))] for a in rng(60, 300, 40)]; keep(loft(gi, LE, ang=50), BODY)
# ── 韁轡 ──
def strap(pts, w, bone, off=.006, m=LE, th=.004, close=False, sub=4):
    q = smooth(pts, sub); secs = []
    for i, p in enumerate(q):
        a, nr = near(p, off); d = (q[min(i + 1, len(q) - 1)] - q[max(i - 1, 0)]).normalized(); sd = d.cross(nr).normalized() * w / 2; secs.append([a - sd, a - sd * .8 + nr * th, a + sd * .8 + nr * th, a + sd, a + sd * .8 - nr * .004, a - sd * .8 - nr * .004])
    return keep(loft(secs, m, ang=50), bone)
def hoop(c, ax, w, bone, off=.006):
    c = Vector(c); x, y, d = frame(ax); secs = []
    for i in range(29):
        a = i * math.tau / 28; dr = x * math.cos(a) + y * math.sin(a); s1 = [cast(c + d * e, dr, o)[0] for e, o in ((-w / 2, off), (w / 2, off), (w / 2, off - .006), (-w / 2, off - .006))]; secs.append(s1)
    return keep(loft(secs, LE, caps=False, ang=50), bone)
hx = Vector((0, -.80, -.60)); hoop((0, -1.335, 1.725), hx, .024, HEAD)
for s in (-1, 1):
    strap([(s * .02, -1.01, 2.06), (s * .085, -1.05, 1.98), (s * .10, -1.12, 1.84), (s * .09, -1.24, 1.76), (s * .08, -1.335, 1.70), (s * .06, -1.415, 1.625)], .018, HEAD); strap([(s * .09, -1.055, 1.97), (s * .075, -1.10, 2.0), (0, -1.125, 2.03)], .02, HEAD); strap([(s * .09, -1.03, 1.95), (s * .085, -1.01, 1.83), (s * .05, -1.05, 1.72), (0, -1.07, 1.69)], .015, HEAD)
    rg, nr = near((s * .07, -1.425, 1.615), .008); keep(tube([rg + Vector((0, math.cos(a) * .028, math.sin(a) * .028)) for a in [k * math.tau / 12 for k in range(13)]], .0042, IR, 6, 2), HEAD); keep(tube([rg, (s * .125, -1.24, 1.55), (s * .150, -1.0, 1.52), (s * .165, -.75, 1.54), (s * .11, -.45, 1.62), (s * .02, -.245, 1.655)], .007, LE, 6, 5))
    strap([(0, -1.535, 1.600), (s * .035, -1.510, 1.603), (s * .052, -1.455, 1.606)], .005, HEAD, .0015, IN, .001)
    strap([(s * .02, -.86, 1.04), (s * .13, -.80, 1.13), (s * .21, -.62, 1.21), (s * .25, -.36, 1.25)], .03, BODY, .008)      # 胸帶
SETS = os.environ.get('SETS', '')      # SETS=1：改做付費外觀的三組馬飾（見 hd_horse_sets.py）
if SETS: exec(compile(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'hd_horse_sets.py'), encoding='utf8').read(), 'hd_horse_sets.py', 'exec'))
print('BUILT', len(P))
def hue(c, p, hr, hf=None):
    def fn():
        n1 = MATS['Coat'][0].node_tree.nodes; n1['c1'].outputs[0].default_value = (*c, 1); n1['c2'].outputs[0].default_value = (*p, 1); MATS['Hair'][0].node_tree.nodes['c1'].outputs[0].default_value = (*hr, 1)
    return fn
bake('HorseSet', OUT) if SETS else bake('Horse', OUT, variants=(('Black', hue((.022, .017, .014), (.012, .010, .009), (.010, .009, .008))), ('Gold', hue((.40, .215, .075), (.30, .19, .09), (.62, .50, .32))), ('White', hue((.60, .565, .50), (.27, .245, .215), (.50, .47, .41)))))
# ── 權重：依位置決定跟著哪一節動；寫進第二、三組 UV（編號, 比重）──
S1 = lambda v: 0 if v <= 0 else 1 if v >= 1 else v * v * (3 - 2 * v)
def weigh(p):
    x, y, z = p; a = abs(x); w = {}
    ax = Vector((0, -.584, .812)); t = (y + .62) * ax.y + (z - 1.35) * ax.z; nk = S1((t + .10) / .30) if y < -.36 and z > 1.12 else 0; hd = S1(((y + 1.03) * -.95 + (z - 1.92) * -.30 + .09) / .14) if y < -.93 and z > 1.45 else 0
    if nk + hd > 0: w = {HEAD: hd, NECK: (1 - hd) * nk, BODY: (1 - hd) * (1 - nk)}
    else:
        if y < 0: g = S1((1.24 - z) / .34) * S1((a - .02) / .08) * S1((-.26 - y) / .10); k = 4
        else: g = S1((1.30 - z) / .38) * S1((a - .02) / .07) * S1((y - .20) / .16); k = 8
        if z < .84: g = 1
        k += 0 if x > 0 else 2; c = S1((.665 - z) / .13); w = {BODY: 1 - g, k: g * (1 - c), k + 1: g * c}
    w = sorted(w.items(), key=lambda q: -q[1])[:2]; T = sum(q[1] for q in w); return [(i, q / T) for i, q in w] + ([(0, 0)] if len(w) < 2 else [])
def skin(name, ratio, fine=True, pick=0):
    out = []
    for bn in sorted({o['bone'] for o in P if o.get('set', 0) == pick}):
        for iscoat in (True, False):
            g = [o for o in P if o.get('set', 0) == pick and o['bone'] == bn and (o is coat) == iscoat and (fine or not o.get('fine'))]
            if not g: continue
            o = join(g, 'q', (0, 0, 0), ratio); u1, u2 = [o.data.uv_layers.new(name=k) for k in ('W1', 'W2')]; u1, u2 = o.data.uv_layers['W1'], o.data.uv_layers['W2']; ws = [weigh(v.co) if bn < 0 else [(bn, 1), (0, 0)] for v in o.data.vertices]
            for l in o.data.loops: u1.data[l.index].uv = ws[l.vertex_index][0]; u2.data[l.index].uv = ws[l.vertex_index][1]
            out.append(o)
    r = join(out, name, (0, 0, 0)); print('LAYERS', [u.name for u in r.data.uv_layers]); [bpy.data.objects.remove(o) for o in out]; r.data.uv_layers.active_index = 0; return r
if SETS:
    obs = [skin('Set%d' % k, 1, True, k) for k in (1, 2, 3)]; export(OUT + r'\HorseSet.fbx', obs); print('SETS DONE')
    for k in range(3):
        for i, o in enumerate(obs): o.hide_render = i != k
        preview(OUT + r'\HorseSet', W, obs[k:k + 1], (('s%d' % (k + 1), (-3.0, -2.6, 1.9), (0, -.15, 1.2), 52),), (1000, 700))
    sys.exit(0)
obs = [skin('Skin0', 1), skin('Skin1', .34, False), skin('Skin2', .10, False)]; export(OUT + r'\Horse.fbx', obs)
for o in obs[1:]: o.hide_render = True
preview(OUT + r'\Horse', W, obs[:1], (('h1', (-3.6, -2.9, 1.75), (0, -.25, 1.08), 48), ('h2', (3.4, 2.3, 1.9), (0, -.1, 1.05), 48), ('h3', (-1.35, -2.35, 1.9), (0, -1.0, 1.70), 60)))