# 戰馬的付費外觀：銀飾、紅纓、錦緞三組馬飾。由 hd_horse.py 在 SETS=1 時載入，馬身只拿來對位置，不輸出。
# 用法：$env:SETS='1'; blender -b -P hd_horse.py -- 工作資料夾 輸出資料夾
for o in P: o.hide_render = True
P.clear(); SV = mat('SetSilver', (.66, .66, .68), .26, 1, .1, .15, sc=.4, bump=.3); GD = mat('SetGold', (.72, .46, .13), .30, 1, .1, .2, sc=.4, bump=.3); RD = mat('SetRed', (.42, .014, .012), .85, 0, 0, .15, 'hair', sc=.5, bump=1.); BR = mat('SetBrocade', (.30, .012, .022), .55, 0, 0, .15, 'cloth', sc=.5, bump=.8); NV = mat('SetNavy', (.018, .035, .11), .6, 0, 0, .15, 'cloth', sc=.5, bump=.8); WH = mat('SetWhite', (.62, .61, .58), .85, 0, 0, .15, 'hair', sc=.5, bump=1.); DK = mat('SetStrap', (.030, .016, .010), .45, 0, .2, .2, sc=.4, bump=.5)
NOW = 1
def own(o, s=None): o['set'] = s or NOW; return o
_keep = keep
def keep(o, bone=None, fine=False): return own(_keep(o, bone))
def disc(p, n_, r, m, bone=BODY, h=.007): return keep(lathe([(-.002, 0), (-.002, r), (h * .35, r), (h * .5, r * .84), (h * .4, r * .66), (h * .9, r * .44), (h * 1.1, r * .16), (h * 1.15, 0)], Vector(p), tuple(n_), m, 20), bone)
def tassel(p, L, r, m, cap_, bone=BODY, out=Vector((0, 0, 0)), n=16):
    """一個流蘇：金屬帽加一束線"""
    p = Vector(p); keep(lathe([(-r * 1.3, r * .80), (-r * .9, r * .98), (-r * .3, r * .9), (r * .3, r * .55), (r * .8, r * .28), (r * 1.2, r * .30), (r * 1.3, 0)], p, (0, 0, 1), cap_, 14), bone)
    for i in range(n + 1):
        a = i * 2.39996; q = math.sqrt((i + .4) / (n + 1)); d = Vector((math.cos(a), math.sin(a), 0)) * q; l_ = L * R.uniform(.88, 1.04); keep(tube([p + d * r * .6 + Vector((0, 0, -r)), p + d * r * 1.15 + out * .3 + Vector((0, 0, -r - l_ * .35)), p + d * r * 1.25 + out * .7 + Vector((0, 0, -r - l_ * .7)), p + d * r * 1.1 + out + Vector((0, 0, -r - l_))], r * .24, m, 5, 2), bone)
def bloom(p, n_, r, m, bone=None, k=6):
    """織錦上的金線花"""
    n_ = Vector(n_).normalized(); u = n_.orthogonal().normalized(); w = n_.cross(u); v = []; f = []; a0 = R.uniform(0, 1)
    for i in range(k):
        a = a0 + math.tau * i / k; d = u * math.cos(a) + w * math.sin(a); e = n_.cross(d); b0 = len(v); v += [p + d * r * .22, p + d * r * .62 + e * r * .25, p + d * r, p + d * r * .62 - e * r * .25, p + d * r * .6 + n_ * .0035]; f += [(b0, b0 + 1, b0 + 4), (b0 + 1, b0 + 2, b0 + 4), (b0 + 2, b0 + 3, b0 + 4), (b0 + 3, b0, b0 + 4)]
    keep(obj(v, f, m, ang=40), bone); keep(lathe([(0, r * .17), (.003, r * .13), (.0045, 0)], p, tuple(n_), m, 8), bone)
def chest(s, t):      # 胸帶上的一點
    q = [Vector(x) for x in ((s * .02, -.86, 1.04), (s * .13, -.80, 1.13), (s * .21, -.62, 1.21), (s * .25, -.36, 1.25))]; i = min(2, int(t * 3)); return near(q[i].lerp(q[i + 1], t * 3 - i), .016)
def rimline(y, o=.030): return [seat(y, a, .012) + Vector((0, 0, .004)) for a in rng(-58, 58, 24)]

# 一：白馬銀鞍
NOW = 1
for s in (-1, 1):
    for t in rng(.02, .97, 8): p, n_ = chest(s, t); disc(p, n_, .019, SV)
    for t in rng(.09, .90, 6): p, n_ = chest(s, t); keep(lathe([(-.016, 0), (-.014, .009), (-.006, .0135), (.004, .012), (.011, .005), (.016, 0)], p + Vector((0, 0, -.034)) + n_ * .006, (0, 0, 1), SV, 12), BODY)
    for q in ((s * .10, -1.12, 1.84), (s * .09, -1.055, 1.97), (s * .09, -1.24, 1.76), (s * .088, -1.335, 1.70)): p, n_ = near(q, .010); disc(p, n_, .013, SV, HEAD, .006)
    for y in rng(-.10, .16, 4): p = wrap(y, s * 74, .044); disc(p, wrap(y, s * 74, .09) - p, .017, SV)
    fl = [wrap(y, s * (38 + 50 * (1 - abs((y - .03) / .20) ** 3 * .30)), .043) for y in rng(-.15, .20, 14)]; keep(tube(fl, .0048, SV, 6, 3), BODY)
    tassel(wrap(.10, s * 97, .040), .10, .013, WH, SV); tassel(wrap(-.24, s * 97, .040), .10, .013, WH, SV)
for y in (-.225, .290): keep(tube(rimline(y), .0085, SV, 8, 2), BODY)
p, n_ = near((0, -1.10, 2.02), .012); disc(p, n_, .020, SV, HEAD)

# 二：黑馬紅纓
NOW = 2
p, n_ = near((0, -.875, 1.05), .03); disc(p, n_, .040, GD, BODY, .014); tassel(p + Vector((0, -.022, -.045)), .24, .034, RD, GD, BODY, n=30)
for s in (-1, 1):
    for t in rng(.20, .95, 5): p, n_ = chest(s, t); disc(p, n_, .017, GD); tassel(p + n_ * .012 + Vector((0, 0, -.030)), .125, .015, RD, GD)
    for q in ((s * .10, -1.12, 1.84), (s * .09, -1.055, 1.97), (s * .088, -1.335, 1.70)): p, n_ = near(q, .010); disc(p, n_, .013, GD, HEAD, .006)
    p, n_ = near((s * .095, -1.06, 1.95), .018); tassel(p + Vector((0, 0, -.02)), .12, .012, RD, GD, HEAD)
    strap([wrap(.44, s * 50, 0), wrap(.56, s * 52, 0), wrap(.68, s * 50, 0), wrap(.80, s * 40, 0)], .026, BODY, .010, DK)
    for y, a in ((.50, 51), (.60, 52), (.70, 49)): p = wrap(y, s * a, .020); disc(p, wrap(y, s * a, .07) - p, .016, GD); tassel(p + Vector((s * .012, 0, -.028)), .125, .015, RD, GD, BODY)
# 額頭的紅纓
p, n_ = near((0, -1.06, 2.05), .005); keep(lathe([(-.01, .018), (.01, .020), (.022, .012), (.045, .015), (.05, 0)], p, (0, -.25, 1), GD, 14), HEAD)
for i in range(34): a = i * 2.39996; q = math.sqrt((i + .5) / 34); d = Vector((math.cos(a), math.sin(a), 0)) * q; c = p + Vector((0, -.012, .045)); keep(tube([c + d * .008, c + d * .030 + Vector((0, 0, .055)), c + d * .058 + Vector((0, 0, .058)), c + d * .078 + Vector((0, 0, .010 + .02 * R.random())), c + d * .082 + Vector((0, 0, -.045))], .0045, RD, 5, 2), HEAD)
for y in (-.225, .290): keep(tube(rimline(y), .0070, GD, 8, 2), BODY)

# 三：錦緞馬衣
NOW = 3
def cover(ys, ths, m, off): up = [[wrap(y, a, off(y, a)) for a in ths] for y in ys]; dn = [[wrap(y, a, off(y, a) - .007) for a in ths[::-1]] for y in ys]; return keep(loft([u + d for u, d in zip(up, dn)], m, ang=60), None)
wv = lambda y, a: .024 + .005 * math.sin(a * .22 + y * 9) * min(1, abs(a) / 60); wb = lambda y, a: wv(y, a) + .007
ry = rng(.452, .80, 12); cover(ry, rng(-92, 92, 41), BR, wv)
for s in (-1, 1):
    for a0, a1, m in ((82, 92, NV), (80.5, 82.2, GD), (91.6, 93.2, GD)): cover(ry, rng(s * a0, s * a1, 3)[::s], m, wb)
    sy = rng(-.64, -.36, 10); th = rng(s * 40, s * 98, 15)[::s]; cover(sy, th, BR, wv)
    for a0, a1, m in ((88, 98, NV), (86.5, 88.2, GD), (97.6, 99.2, GD)): cover(sy, rng(s * a0, s * a1, 3)[::s], m, wb)
    for y in rng(.462, .79, 26): p = wrap(y, s * 92.5, .030); keep(tube([p, p + Vector((s * .004, 0, -.030)), p + Vector((s * .002, 0, -.062))], .0042, GD, 5, 2), None)
    for y in rng(-.632, -.368, 20): p = wrap(y, s * 98.5, .030); keep(tube([p, p + Vector((s * .004, 0, -.030)), p + Vector((s * .002, 0, -.062))], .0042, GD, 5, 2), None)
    for i, y in enumerate(rng(.50, .755, 4)):
        for a in rng(14 + 9 * (i % 2), 66 + 9 * (i % 2), 4): p = wrap(y, s * a, wv(y, s * a) + .002); bloom(p, wrap(y, s * a, .09) - p, .026, GD)
    for i, y in enumerate(rng(-.60, -.40, 3)):
        for a in rng(46 + 8 * (i % 2), 76 + 6 * (i % 2), 3): p = wrap(y, s * a, wv(y, s * a) + .002); bloom(p, wrap(y, s * a, .09) - p, .025, GD)
    for t in rng(.10, .46, 3): p, n_ = chest(s, t); disc(p, n_, .018, GD)
    for y in rng(.475, .775, 7): p = wrap(y, s * 87, .036); bloom(p, wrap(y, s * 87, .09) - p, .013, GD, None, 4)
for y0, y1 in ((.450, .462), (.79, .803)): cover(rng(y0, y1, 2), rng(-92, 92, 41), GD, wb)
p, n_ = near((0, -.875, 1.05), .03); disc(p, n_, .038, GD, BODY, .014); tassel(p + Vector((0, -.020, -.042)), .17, .026, RD, GD, BODY, n=24); p, n_ = near((0, -1.10, 2.02), .012); disc(p, n_, .022, GD, HEAD)
for y in (-.225, .290): keep(tube(rimline(y), .0070, GD, 8, 2), BODY)
print('SETS', {k: len([o for o in P if o['set'] == k]) for k in (1, 2, 3)})