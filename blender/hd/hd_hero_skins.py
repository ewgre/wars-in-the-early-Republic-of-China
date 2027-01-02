# 主角的付費外觀：四套整身衣服。由 hd_hero_parts.py 在 SKINS=1 時載入，共用它的變數和工具。
# 用法：$env:HERO='m'; $env:SKINS='1'; blender -b -P hd_soldier.py -- 工作資料夾 輸出資料夾　（SKINS=view 只拍預覽圖就停）
# K1 大帥禮服　K2 黑呢大衣　K3 江湖俠客　K4 西北皮襖；K1L…K4L 是褲子和鞋子
NAVY = mat('Navy', (.050, .072, .120), .88, bump=.3, bscale=240, var=.12); CRIM = mat('Crimson', (.33, .014, .018), .55, bump=.2, bscale=200, var=.12); WHITE = mat('White', (.62, .60, .56), .8, bump=.25, bscale=200, var=.08); LACE = mat('Lace', (.78, .52, .15), .30, metal=1, bump=.5, bscale=320, var=.22, vscale=40)
WOOL = mat('Wool', (.020, .020, .023), .95, bump=.6, bscale=260, var=.35, vscale=18); FUR = mat('Fur', (.085, .052, .032), .9, bump=1, bscale=170, var=.6, vscale=34); SLATE = mat('Slate', (.060, .060, .066), .9, bump=.3, bscale=220)
INDIGO = mat('Indigo', (.022, .038, .075), .9, bump=.5, bscale=200, var=.3, vscale=9); LINEN = mat('Linen', (.42, .37, .28), .92, bump=.5, bscale=230, var=.2); RUST = mat('Rust', (.24, .070, .028), .85, bump=.5, bscale=180, var=.3); CAPE = mat('Cape', (.075, .060, .044), .95, bump=.8, bscale=150, var=.4, vscale=10)
SHEEP = mat('Sheepskin', (.270, .150, .070), .62, bump=.55, bscale=70, var=.38, vscale=9); FLEECE = mat('Fleece', (.66, .57, .42), .97, bump=1, bscale=120, var=.3, vscale=60); WOOD = mat('Toggle', (.10, .045, .018), .45, bump=.4, bscale=60, var=.4); BROWN = mat('BrownPant', (.085, .060, .040), .93, bump=.4, bscale=200)
SILVER = mat('Silver', (.62, .62, .64), .28, metal=1, var=.15); ENAMEL = mat('Enamel', (.03, .07, .32), .2, var=.1)

def dup(src, name, m, infl=0):
    o = src.copy(); o.data = src.data.copy(); o.name = name; o.modifiers.clear(); S.collection.objects.link(o); o.data.materials.clear(); o.data.materials.append(m); [setattr(p, 'material_index', 0) for p in o.data.polygons]
    if infl: inflate(o, infl if callable(infl) else lambda c: infl)
    if src is tro: o['sm'] = 14
    smooth(o); return o
def grid(name, rows, m, thick=0, close=False):
    """一排一排的點接成面；thick 是往外長出的厚度"""
    n = len(rows[0]); v = [p for r in rows for p in r]; f = []
    for j in range(len(rows) - 1):
        for i in range(n if close else n - 1): q = j * n + i; w = j * n + (i + 1) % n; f.append((q, w, w + n, q + n))
    o = new(name, v, f, m); bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(o.data); bm.free()
    if thick: q = o.modifiers.new('s', 'SOLIDIFY'); q.thickness = thick; q.offset = 0; apply_mods(o)
    smooth(o); return o
def fluff(name, pts, r, m, amp=.3, n=26, flat=1):
    """一條毛茸茸的滾邊"""
    c = sum(pts, Vector()) / len(pts); L = sum((pts[i + 1] - pts[i]).length for i in range(len(pts) - 1)); K = max(8, int(L / (r * .22))); out = []; seg = [0]
    for i in range(len(pts) - 1): seg.append(seg[-1] + (pts[i + 1] - pts[i]).length)
    def at(d):
        i = 0
        while i < len(seg) - 2 and d > seg[i + 1]: i += 1
        return pts[i].lerp(pts[i + 1], min(1, (d - seg[i]) / max(1e-6, seg[i + 1] - seg[i])))
    cen = [at(L * k / K) for k in range(K + 1)]
    for k, p in enumerate(cen):
        t = (cen[min(K, k + 1)] - cen[max(0, k - 1)]).normalized(); u = (p - c).normalized(); u = (u - t * u.dot(t)).normalized(); w = t.cross(u); q_ = min(1, min(k, K - k) * .22 / .9) if (pts[0] - pts[-1]).length > r else 1; e = max(.02, math.sqrt(max(0, 1 - (1 - q_) ** 2))); row = []
        for i in range(n): a = 2 * math.pi * i / n; d = u * math.cos(a) * flat + w * math.sin(a); q = p + d * r; z_ = noise.noise(q * 90) * .6 + noise.noise(q * 210) * .5; row.append(p + d * r * e * (1 + amp * z_))
        out.append(row)
    o = grid(name, out, m, 0, True); o['sm'] = 5; return o
def round_(name, p, q, r, h, m, n=24):
    """一顆扣子或勳章：中間鼓起來的圓片"""
    M = q.to_track_quat('Z', 'Y').to_matrix().to_4x4(); pr = [(r, 0), (r, h * .5), (r * .86, h * .8), (r * .7, h * .7), (r * .45, h), (r * .12, h * 1.15)]; rows = [[p + (M @ Vector((math.cos(2 * math.pi * i / n) * a, math.sin(2 * math.pi * i / n) * a, b_))) for i in range(n)] for a, b_ in pr]; o = grid(name, rows, m, 0, True); return o
def star(name, p, q, r, k, m, h=.003):
    M = q.to_track_quat('Z', 'Y').to_matrix().to_4x4(); pt = [p + (M @ Vector((math.cos(math.pi * i / k) * (r if i % 2 == 0 else r * .5), math.sin(math.pi * i / k) * (r if i % 2 == 0 else r * .5), h * .3))) for i in range(2 * k)]; v = pt + [p + (M @ Vector((0, 0, h)))] + [x - q * h for x in pt]; n = 2 * k; return outward(new(name, v, [(i, (i + 1) % n, n) for i in range(n)] + [(i, n + 1 + i, n + 1 + (i + 1) % n, (i + 1) % n) for i in range(n)], m))
def wheat(line, m, L=.011, side=True):
    """麥穗金繡：沿著線排一對一對的小葉片。line 是（點，法線）"""
    v = []; f = []
    for i in range(1, len(line) - 1):
        p, q = line[i]; t = (line[i + 1][0] - line[i - 1][0]).normalized(); w = q.cross(t).normalized()
        for s in ((1, -1) if side else (0,)):
            d = (t * .75 + w * s * .8).normalized(); e = q.cross(d).normalized(); b0 = len(v); v += [p + w * s * .0012, p + d * L * .45 + e * L * .24 + q * .0006, p + d * L, p + d * L * .45 - e * L * .24 + q * .0006, p + d * L * .45 + q * .0034]; f += [(b0, b0 + 1, b0 + 4), (b0 + 1, b0 + 2, b0 + 4), (b0 + 2, b0 + 3, b0 + 4), (b0 + 3, b0, b0 + 4)]
    return outward(new('Wheat', v, f, m))
soft = jac.copy(); soft.data = jac.data.copy(); soft.name = 'Soft'; soft.modifiers.clear(); S.collection.objects.link(soft); q_ = soft.modifiers.new('m', 'SMOOTH'); q_.factor = .5; q_.iterations = 30; apply_mods(soft); inflate(soft, lambda c: .004); BS = BVHTree.FromObject(soft, bpy.context.evaluated_depsgraph_get()); EASY = False      # 皺褶抹平的上衣：披肩和衣襟貼這一件
def fpt(x, z, off=0): p, q = BS.ray_cast(Vector((x, -1, z)), Vector((0, 1, 0)))[:2] if EASY else hit(x, z); return (p + q * off, q) if p else (Vector((x, ctr.y - .12, z)), Vector((0, -1, 0)))
def densify(pts, k=1):      # [(x, z), …] → 照弧長均勻取點
    o = []
    for i in range(len(pts) - 1): L = math.hypot(pts[i + 1][0] - pts[i][0], pts[i + 1][1] - pts[i][1]); n = max(1, int(L / k)); o += [(pts[i][0] + (pts[i + 1][0] - pts[i][0]) * j / n, pts[i][1] + (pts[i + 1][1] - pts[i][1]) * j / n) for j in range(n)]
    return o + [pts[-1]]
def band(name, pts, w, m, off=.006, thick=.003):
    """貼在胸前的一條布：pts 是中線的（x, z）"""
    pts = densify(pts, .012); rows = []
    for i, (x, z) in enumerate(pts):
        a = pts[max(0, i - 1)]; b_ = pts[min(len(pts) - 1, i + 1)]; d = Vector((b_[0] - a[0], b_[1] - a[1])).normalized(); rows.append([fpt(x - d.y * w * k, z + d.x * w * k, off + .0015 * (1 - abs(k * 2)))[0] for k in (-.5, -.25, 0, .25, .5)])
    return grid(name, rows, m, thick)
AX = {s: (Vector((P('lowerarm_l').x * s, P('lowerarm_l').y, P('lowerarm_l').z)), Vector((fa.x * s, fa.y, fa.z))) for s in (1, -1)}
def sleeve(s, t, off, n=36):
    """袖子上一圈（點，法線）；t 是手肘到手腕的比例"""
    o, a = AX[s]; c = o + a * t; d0 = a.normalized(); u = d0.cross(Vector((0, 1, 0))).normalized(); w = d0.cross(u); r = []
    for i in range(n): d = u * math.cos(2 * math.pi * i / n) + w * math.sin(2 * math.pi * i / n); h = bvh.ray_cast(c + d * .16, -d); r.append((h[0] + d * off, d) if h[0] and (h[0] - c).length < .11 else (c + d * (.048 + off), d))
    return r
lw = slice_loop(jac, (0, 0, waist), (0, 0, 1), off=.0)[0]; lh = slice_loop(jac, (0, 0, hem - .09), (0, 0, 1), lim=.30, off=.0)[0]; CY = ctr.y
def polar(l):
    q = sorted((math.atan2(p.x, -(p.y - CY)), math.hypot(p.x, p.y - CY)) for p in l); xs = np.array([a for a, _ in q]); ys = np.array([r for _, r in q]); return lambda a: float(np.interp(math.atan2(math.sin(a), math.cos(a)), xs, ys, period=2 * math.pi))
RW, RH_ = polar(lw), polar(lh)
def rad(a, z, flare, folds=0, amp=0):
    z9 = hem - .09; t = max(0, min(1, (waist - z) / (waist - z9))); k = max(0, (z9 - z) / (z9 - knee)); r = RW(a) * (1 - step(0, 1, t)) + RH_(a) * step(0, 1, t); return r + flare * (t * .35 + k) + amp * (t * .3 + k) * (math.sin(a * folds) + .5 * math.sin(a * folds * 1.7 + 1.1))
def skirt(name, z0, z1, m, off, flare, slit, folds=9, amp=.010, thick=.005, back=0):
    """大衣或長袍的下襬：前面從 slit[0] 的高度開始往下分開 slit[1] 弧度；back 是後衩"""
    rows = []; N = 150; K = 34
    for j in range(K + 1):
        z = z0 + (z1 - z0) * j / K; e = .004 + slit[1] * step(0, 1, max(0, (slit[0] - z) / max(.01, slit[0] - z1))); row = []
        for i in range(N + 1):
            a = e + (2 * math.pi - 2 * e) * i / N; r = rad(a, z, flare, folds, amp) + off; r += .006 * math.exp(-((a - e) / .06) ** 2) if i < N / 2 else 0; row.append(Vector((math.sin(a) * r, CY - math.cos(a) * r, z + .006 * math.sin(a * 5) * j / K)))
        rows.append(row)
    return grid(name, rows, m, thick)
def strip(name, a0, a1, z0, z1, m, off, flare, thick=.004):
    """腰帶垂下來的帶子，貼著下襬"""
    return grid(name, [[(lambda a, z: Vector((math.sin(a) * (rad(a, z, flare) + off + .004 * math.sin(j * .5 + i)), CY - math.cos(a) * (rad(a, z, flare) + off + .004 * math.sin(j * .5 + i)), z)))(a0 + (a1 - a0) * i / 6 + .05 * math.sin(j * .22) * j / 26, z0 + (z1 - z0) * j / 26) for i in range(7)] for j in range(27)], m, thick)
def buttons(xs, zs, r, m, off): return [round_('btn', *(lambda g: (g[0], g[1]))(fpt(x, z, off)), r, .006, m, 16) for x in xs for z in zs]
def neckline(off, up, a0, n=60): return [rimat(a) + Vector((math.sin(a), -math.cos(a), 0)) * off + Vector((0, 0, up)) for a in [a0 + (2 * math.pi - 2 * a0) * i / n for i in range(n + 1)]]
def girdle(z, w, off, m, thick=.006): l, n_, c_ = slice_loop(jac, (0, 0, z), (0, 0, 1), off=off); return ribbon('girdle', l, n_, c_, w, thick, m), l
def collar(m, off=.004): o = next(o for o in parts if o.name.startswith('Collar')); return dup(o, 'col', m, off)
def torso(name, m, infl, low_=-9): o = shell(jac, name, lambda c: c.z > low_ or abs(c.x) > .30, infl, m, 0); o['sm'] = 22; return o      # sm：低模先撫平幾次，皺褶只留在高模，烘進法線
tall = lambda c: .004 + .009 * step(ankle - .03, ankle + .06, c.z) + .011 * step(ankle + .05, knee, c.z)
ztop_ = necky - .03; K_ = {}

# ───── K1 大帥禮服 ─────
g = [torso('k1', NAVY, .006), collar(CRIM, .003)]; x_ = []
x_ += [wheat([(rimat(a) + Vector((math.sin(a), -math.cos(a), 0)) * .0095 + Vector((0, 0, z_)), Vector((math.sin(a), -math.cos(a), .1)).normalized()) for a in [s * (.10 + 1.25 * i / 15) for i in range(16)]], LACE, .012) for s in (1, -1) for z_ in (.016,)]
g += [tube('colt', neckline(.0115, .036, .10), .0022, LACE, 6)]
for s in (1, -1):
    g += [band('front', [(s * .040, ztop_ - .012), (s * .040, waist + .035)], .034, CRIM, .010)]; x_ += [wheat([fpt(s * .040, z, .0145) for z in np.linspace(waist + .04, ztop_ - .016, 30)], LACE, .014)]
    g += [grid('cuff', [[p for p, _ in sleeve(s, t, .014 + .002 * (t > .95))] for t in (.66, .70, .78, .86, .94, .985)], CRIM, .004, True)]
    for t in (.665, .975): g += [tube('cufft', (lambda l: l + l[:2])([p for p, _ in sleeve(s, t, .0175)]), .0026, LACE, 6)]
    x_ += [wheat((lambda l: l + l[:2])(sleeve(s, t, .0172, 30)), LACE, .016) for t in (.755, .88)]
    # 肩章：板子、月牙頭、金流蘇
    X0, X1 = .082, sx + .012; yc = P('upperarm_l').y; rows = []
    def topz(x, y): h = bvh.ray_cast(Vector((x, y, 3)), Vector((0, 0, -1))); return h[0].z if h[0] else P('upperarm_l').z
    for i in range(13): x = (X0 + (X1 - X0) * i / 12) * s; rows.append([Vector((x, yc + y * (.026 + .006 * i / 12), max(topz(x, yc + y * .02), topz(X1 * s * .93, yc)) * .55 + topz(x, yc) * .45 + .014 - .003 * y * y)) for y in (-1, -.6, 0, .6, 1)])
    g += [grid('board', rows, LACE, .006)]; zc = rows[-1][2].z - .006; cen = Vector((X1 * s * .97, yc, zc)); arc = [cen + Vector((math.cos(a) * .050 * s, math.sin(a) * .060, 0)) for a in np.linspace(-1.9, 1.9, 30)]
    g += [tube('moon', arc, .0085, LACE, 10)] + [tube('fr', [p + Vector((0, 0, -.002)), p + Vector((math.cos(a) * .004 * s, math.sin(a) * .004, -.030)), p + Vector((math.cos(a) * .005 * s, math.sin(a) * .005, -.056))], .0034, LACE, 5) for p, a in zip(arc, np.linspace(-1.9, 1.9, 30))]
g += buttons((-.012, .012), np.linspace(waist + .055, ztop_ - .03, 6), .0085, GOLD, .010)
co = Vector((0, CY, (waist + necky) / 2 - .02)); lp, n2, c2 = slice_loop(jac, co, Vector((.80, 0, .60)), lim=.19, off=.0165); g += [ribbon('sash', lp, n2, c2, .088, .004, CRIM)] + [ribbon('sashe', [p + n2 * d for p in lp], n2, c2 + n2 * d, .010, .0055, LACE) for d in (.036, -.036)]
for k, (x, z, r, m_) in enumerate(((.090, necky - .165, .024, GOLD), (.122, necky - .215, .018, SILVER), (.072, necky - .222, .020, SILVER))): p, q = fpt(x, z, .020); g += [star('med', p, q, r, 8, m_, .007), round_('medc', p + q * .004, q, r * .42, .005, ENAMEL if k != 1 else CRIM, 18)]
for k in range(5): p, q = fpt(.066 + k * .016, necky - .128, .012); g += [box('rib', (.0145, .003, .012), frame(p, q), (CRIM, NAVY, WHITE, LACE, ENAMEL)[k], .001)]
def cordage(x0, z0, x1, z1, sag, off):      # 兩股絞在一起的飾緒
    n = 46; out = []
    for h in (0, math.pi):
        pts = []
        for i in range(n): t = i / (n - 1); x = x0 + (x1 - x0) * t; z = z0 + (z1 - z0) * t - sag * math.sin(math.pi * t); p, q = fpt(x, z, off); pts.append(p + Vector((math.cos(t * 50 + h) * .0026, -abs(math.sin(t * 50 + h)) * .0026, math.sin(t * 50 + h) * .0026)))
        out.append(tube('cord', pts, .0030, LACE, 6))
    return out
g += cordage(-.150, necky - .050, -.022, necky - .120, .085, .016) + cordage(-.150, necky - .050, -.022, necky - .120, .135, .018)
gd, l_ = girdle(waist, .050, .011, LACE); g += [gd]; f_ = min(l_, key=lambda p: p.y); g += [round_('bk', f_ + Vector((0, -.006, 0)), Vector((0, -1, 0)), .030, .008, GOLD, 28)]; x_ += [star('bks', f_ + Vector((0, -.013, 0)), Vector((0, -1, 0)), .018, 9, SILVER, .003)]
g += [shell(skin_full, 'k1g', lambda c: abs(c.x) > .3 and low(c) > .90, .0022, WHITE, 0)]; K_['K1'] = g; HX['K1'] = x_
side_ = lambda c: abs(math.atan2(c.y - P('calf_l').y, abs(c.x) - P('calf_l').x * .9)) < .30 and abs(c.x) > .09
K_['K1L'] = [dup(tro, 'k1t', NAVY, .002), shell(tro, 'k1s', side_, .0042, CRIM, .001), shoe('k1b', BLK), boot('k1bt', BLK, knee - .03, tall)]

# ───── K2 黑呢大衣 ─────
zl = knee - .03; slit = (crotch - .02, .16); g = [torso('k2', WOOL, lambda c: .013, waist - .03), skirt('k2s', waist + .012, zl, WOOL, .020, .045, slit)]
path = [fpt(-.026, waist + .15, .030)[0]] + [fpt(-.030 - .055 * t, waist + .15 + (necky - .05 - waist - .15) * t, .030)[0] for t in (.25, .5, .75, 1)]; ring_ = neckline(.040, .010, .95, 40); g += [fluff('k2f', path + ring_[::-1] + [Vector((-p.x, p.y, p.z)) for p in path[::-1]], .034, FUR, .42, flat=.8)]
for s in (1, -1):
    g += [fluff('k2c', (lambda l: l + l[:1])([p for p, _ in sleeve(s, .93, .012, 24)]), .021, FUR, .40, 20)]; zc = waist - .125; rows = [[(lambda a: Vector((math.sin(a) * (rad(a, z, .045) + .030), CY - math.cos(a) * (rad(a, z, .045) + .030), z)))(s * (.72 + .46 * i / 8)) for i in range(9)] for z in np.linspace(zc + .025, zc - .030, 5)]; g += [grid('flap', rows, WOOL, .006)]
g += buttons((-.058, .058), np.linspace(waist + .05, waist + .20, 3), .0125, GOLD, .016); gd, l_ = girdle(waist, .052, .021, BLK); f_ = min(l_, key=lambda p: p.y); g += [gd, box('k2b', (.060, .008, .056), frame(f_ + Vector((0, -.010, 0)), Vector((0, -1, 0))), GOLD, .004)]
g += [tube('k2p', [fpt(-.004 + .0, z, .0155)[0] for z in np.linspace(waist + .03, waist + .17, 14)], .0022, WOOL, 6)]
g += [shell(skin_full, 'k2g', lambda c: abs(c.x) > .3 and low(c) > .93, .0022, BLK, 0)]; K_['K2'] = g; K_['K2L'] = [dup(tro, 'k2t', SLATE, .001), shoe('k2b', BLK), boot('k2bt', BLK, knee - .04, tall)]

# ───── K3 江湖俠客 ─────
zl = knee + .02; g = [torso('k3', INDIGO, .007, waist - .03), skirt('k3s', waist + .012, zl, INDIGO, .013, .055, (waist - .05, .24), 11, .012)]
NX, NZ = .052, ztop_ + .004; EASY = True
g += [band('v1', [(-NX - .004, NZ), (-.030, NZ - .08), (.045, waist + .10), (.085, waist + .03)], .040, LINEN, .010), band('v2', [(NX + .004, NZ), (.030, NZ - .08), (-.045, waist + .10), (-.085, waist + .03)], .040, LINEN, .015), band('v3', [(NX + .030, NZ - .012), (.056, NZ - .09), (-.020, waist + .10), (-.062, waist + .03)], .010, RUST, .0165)]
mant = shell(soft, 'k3m', lambda c: c.z > necky - .215 and arm(c) < .52 and BS.find_nearest(c)[1].z > -.30 and not (abs(c.x) < .050 and c.y < CY), lambda c: .024 + .010 * step(necky - .05, necky - .2, c.z) + .004 * math.sin(c.x * 60) * step(necky - .04, necky - .15, c.z), CAPE, .006); mant['sm'] = 10; g += [mant, fluff('k3h', neckline(.034, -.002, .42, 44), .026, CAPE, .10, 20, .8)]
g += [tube('k3t', [fpt(x, necky - .055 - .018 * math.cos(x * 28), .034)[0] for x in np.linspace(-.055, .055, 12)], .0045, RUST, 8), round_('k3b', *fpt(-.052, necky - .058, .036), .015, .008, GOLD, 20), round_('k3b', *fpt(.052, necky - .058, .036), .015, .008, GOLD, 20)]
EASY = False
for d, w in ((.028, .030), (0, .032), (-.028, .030)): g += [girdle(waist + d, w, .013 + .003 * (d == 0), RUST, .007)[0]]
k_ = [Vector((.055 + math.cos(a) * .020, CY - rad(.28, waist, 0) - .030, waist + math.sin(a) * .024)) for a in np.linspace(0, 2 * math.pi, 16)]; g += [fluff('knot', k_, .015, RUST, .12, 14), strip('tl', .24, .44, waist - .01, knee + .13, RUST, .030, .055), strip('tl2', .42, .58, waist - .01, knee + .20, RUST, .024, .055)]
for s in (1, -1):
    g += [grid('brace', [[p for p, _ in sleeve(s, t, .010 + .003 * (t < .45))] for t in (.34, .40, .55, .70, .85, .95)], HIDE, .005, True)] + [tube('lace', (lambda l: l + l[:2])([p for p, _ in sleeve(s, t, .0155)]), .0028, LINEN, 6) for t in (.42, .53, .64, .75, .86)]
K_['K3'] = g; HX['K3'] = []; K_['K3L'] = [dup(tro, 'k3t', SLATE, .001), dup(wr, 'k3w', LINEN, .001), shoe('k3b', BLK)]

# ───── K4 西北皮襖 ─────
zl = crotch - .10; g = [torso('k4', SHEEP, .012, waist - .03), skirt('k4s', waist + .012, zl, SHEEP, .019, .050, (crotch + .02, .10), 7, .008, .006)]
g += [fluff('k4h', [Vector((math.sin(a) * (rad(a, zl, .050, 7, .008) + .019), CY - math.cos(a) * (rad(a, zl, .050, 7, .008) + .019), zl)) for a in np.linspace(.13, 2 * math.pi - .13, 110)], .024, FLEECE, .38, 20), fluff('k4c', neckline(.040, .012, .36, 44), .036, FLEECE, .38, flat=.8), fluff('k4f', [fpt(.012, z, .024)[0] for z in np.linspace(waist + .03, necky - .055, 24)], .019, FLEECE, .38, 20), fluff('k4f2', [Vector((math.sin(.05) * (rad(.05, z, .05) + .026), CY - math.cos(.05) * (rad(.05, z, .05) + .026), z)) for z in np.linspace(waist - .02, zl + .01, 20)], .018, FLEECE, .38, 20)]
for s in (1, -1): g += [fluff('k4s', (lambda l: l + l[:1])([p for p, _ in sleeve(s, .92, .012, 24)]), .024, FLEECE, .38, 20)]; g += [tube('seam', [fpt(s * (.10 + .01 * math.sin(t * 3)), waist + .04 + (necky - .09 - waist - .04) * t, .0135)[0] for t in np.linspace(0, 1, 24)], .0022, HIDE, 6)]
for z in np.linspace(waist + .06, necky - .10, 4):
    g += [tube('tog', [fpt(.046, z - .016, .026)[0], fpt(.046, z, .028)[0], fpt(.046, z + .016, .026)[0]], .0066, WOOD, 10), tube('loop', [fpt(x, z + .006 * math.sin((x + .05) * 30), .034 if abs(x - .012) < .03 else .018)[0] for x in np.linspace(-.050, .046, 14)], .0030, HIDE, 6)]
for d, w in ((.018, .034), (-.014, .034)): g += [girdle(waist + d, w, .019, RUST, .008)[0]]
g += [strip('k4t', -.95, -.72, waist - .01, zl - .02, RUST, .030, .05), strip('k4t2', -.72, -.55, waist - .01, zl + .05, RUST, .026, .05)]
def calfring(s, z):
    q = [v.co for v in skin_full.data.vertices if abs(v.co.z - z) < .016 and v.co.x * s > 0 and abs(v.co.x) < .3]; cx = sum(c.x for c in q) / len(q); cy = sum(c.y for c in q) / len(q); rr = [(math.atan2(c.y - cy, c.x - cx), math.hypot(c.x - cx, c.y - cy)) for c in q]; return [Vector((cx + math.cos(a) * r, cy + math.sin(a) * r, z)) for a in np.linspace(0, 2 * math.pi, 30) for r in [.017 + sorted((abs(math.atan2(math.sin(a - w), math.cos(a - w))), d) for w, d in rr)[0][1]]]
K_['K4'] = g; K_['K4L'] = [dup(tro, 'k4t', BROWN, .003), shoe('k4b', HIDE), boot('k4bt', HIDE, knee - .07, tall), *[fluff('k4bf', calfring(s, knee - .078), .019, FLEECE, .38, 20) for s in (1, -1)]]
HX = {k: v for k, v in HX.items() if v}; grp = K_; RTX = {'K1': .30, 'K2': .24, 'K3': .30, 'K4': .20, 'K1L': .18, 'K2L': .18, 'K3L': .18, 'K4L': .20}

def hang(c):
    """下襬跟著兩條大腿擺，中間慢慢混合，走路和騎馬才不會被扯開"""
    if c.name not in ('K1', 'K2', 'K3', 'K4'): return
    gs = {n_: c.vertex_groups.get(n_) or c.vertex_groups.new(name=n_) for n_ in ('pelvis', 'spine_01', 'thigh_l', 'thigh_r')}
    for v_ in c.data.vertices:
        x, y, z = v_.co
        if z > waist - .02 or abs(x) > .30: continue
        t = (waist - .02 - z) / (waist - .02 - knee); w_ = .92 * step(.05, .62, t); l_ = step(-.075, .075, x)
        for g_ in list(v_.groups): c.vertex_groups[g_.group].remove([v_.index])
        for n_, q in (('pelvis', 1 - w_), ('thigh_l', w_ * l_), ('thigh_r', w_ * (1 - l_))):
            if q > .001: gs[n_].add([v_.index], q, 'REPLACE')

if SKINS == 'view':
    S.render.engine = 'CYCLES'; pr = bpy.context.preferences.addons['cycles'].preferences; pr.compute_device_type = 'OPTIX'; pr.get_devices(); [setattr(d_, 'use', True) for d_ in pr.devices]; S.cycles.device = 'GPU'; S.cycles.samples = 40; S.cycles.use_denoising = True; S.render.resolution_x, S.render.resolution_y = 560, 900; S.view_settings.view_transform = 'AgX'
    w_ = bpy.data.worlds.new('w'); S.world = w_; w_.use_nodes = True; w_.node_tree.nodes['Background'].inputs[0].default_value = (.55, .6, .68, 1); w_.node_tree.nodes['Background'].inputs[1].default_value = .7; sun = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN')); sun.data.energy = 3.4; sun.data.angle = .1; sun.rotation_euler = (.9, .1, -.6); S.collection.objects.link(sun)
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); S.collection.objects.link(cam); S.camera = cam; cam.data.lens = 70; mine = {o for l in K_.values() for o in l} | {o for l in HX.values() for o in l}
    for o in bpy.data.objects:
        if o.type == 'MESH': o.hide_render = o not in (eyes, brow, skin_full)
    b.hide_render = True
    for k in (1, 2, 3, 4):
        now = K_['K%d' % k] + K_['K%dL' % k] + HX.get('K%d' % k, [])
        for o in mine: o.hide_render = o not in now
        for n_, a in (('f', -.45), ('b', math.pi - .5)): d = Vector((math.sin(a), -math.cos(a), .06)); cam.location = Vector((0, 0, top * .52)) + d * 5.0; cam.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler(); S.render.filepath = OUT + '\\view_%s_%d%s.png' % (HERO, k, n_); bpy.ops.render.render(write_still=True)
    print('VIEW DONE', {k: sum(len(o.data.polygons) for o in v) for k, v in K_.items()}); sys.exit(0)