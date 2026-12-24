# 各建築的細部與街上的擺設。由 hd2_arch.py 載入；正面朝 -Y。
NOGROUND = {'Bridge', 'Pier', 'Junk'}
VEG = [C('6d8a3c'), C('c4622c'), C('b8a13a'), C('a8322a'), C('7a4a6a'), C('d8cfb0')]
CLOTHS = [C('2f4a63'), C('7c2f26'), C('4a5a3c'), C('8a6a3a'), C('5a3a52'), C('b8a888')]
AWN = [(C('9a3a2a'), C('cfc0a0')), (C('3a5068'), C('cfc0a0')), (C('4c6044'), C('c8b88e')), (C('8a6a34'), C('b8a27a'))]


def sack(p, x, y, z, a=0, s=1., col=None):
    c = col or C('a8946a'); m = Matrix.Rotation(math.radians(a), 3, 'Z'); q = lambda t: Vector((x, y, z + .13 * s)) + m @ Vector((t * s, 0, 0))
    p.tube([(q(-.40), .05 * s, .05 * s), (q(-.34), .14 * s, .10 * s), (q(-.15), .22 * s, .14 * s), (q(.15), .22 * s, .14 * s), (q(.34), .14 * s, .10 * s), (q(.40), .05 * s, .05 * s)], c, 12, layer=CLOTH, ang=80)
def sacks(p, x, y, z=0, a=0):
    m = Matrix.Rotation(math.radians(a), 3, 'Z')
    for dx, dy, h in ((-.24, 0, 0), (.24, .03, 0), (-.02, .02, .22), (-.26, .5, 0), (.22, .52, 0)): o = m @ Vector((dy, dx, 0)); sack(p, x + o.x, y + o.y, z + h, a + RND.uniform(-8, 8), .85)
def firewood(p, x, y, w=1.6, h=1.0, axis='x'):
    if LOD == 2: return
    n = int(w / .15)
    for j in range(int(h / .135)):
        for i in range(n):
            r = RND.uniform(.055, .075); u = -w / 2 + (i + .5 + (j % 2) * .5) * w / n; z = .07 + j * .13; L_ = RND.uniform(.26, .34); a, b = ((x + u, y - L_, z), (x + u, y + L_, z)) if axis == 'x' else ((x - L_, y + u, z), (x + L_, y + u, z)); p.cyl(a, b, r, tone(C('7a6248'), RND.uniform(.8, 1.2)), seg=6, layer=ROUGHW)
def plant(p, x, y, z, s=1., col=None):
    """盆栽"""
    p.tube([((x, y, z), .13 * s, .13 * s), ((x, y, z + .24 * s), .19 * s, .19 * s), ((x, y, z + .28 * s), .21 * s, .21 * s), ((x, y, z + .28 * s), .17 * s, .17 * s)], C('8a4a32'), 12, layer=8)
    if LOD: return
    for i in range(16):
        a, t = i * 2.4, .35 + .65 * ((i * 7) % 16) / 16; d = Vector((math.cos(a), math.sin(a), 0)); u = Vector((-math.sin(a), math.cos(a), 0)); b = Vector((x, y, z + .27 * s)); ln = .42 * s; w = .05 * s; c = tone(col or C('4f6a34'), RND.uniform(.7, 1.2)); q0, q1, q2 = b, b + d * ln * .45 * t + Vector((0, 0, ln * (1.15 - .5 * t))), b + d * ln * t + Vector((0, 0, ln * (1.1 - .9 * t)))
        for sd in (1, -1):
            f = [q0 - u * w * .4, q1 - u * w, q1 + u * w, q0 + u * w * .4]; g = [q1 - u * w, q2 - u * .005, q2 + u * .005, q1 + u * w]
            for q in (f, g): p.quad(q if sd > 0 else list(reversed(q)), c, 0, WAVE)
def bench(p, x, y, w=1.3, a=0):
    m = Matrix.Rotation(math.radians(a), 3, 'Z'); p.box((x, y, .45), (w, .26, .055), WOOD, (0, 0, a), layer=ROUGHW)
    for e in (-1, 1):
        for q in (-1, 1): o = m @ Vector((e * w * .4, q * .09, 0)); p.box((x + o.x, y + o.y, .22), (.05, .05, .44), WOOD_D, (0, 0, a), layer=WOODL)
def hang(p, x, y, z, kind):
    """屋簷下掛的玉米、辣椒、乾貨"""
    if LOD: return
    c = [C('c89a34'), C('9a2a1e'), C('b89a68')][kind]; p.cyl((x, y, z + .1), (x, y, z - .75), .008, C('8a7348'), seg=4)
    for i in range(16): a = i * 2.4; q = z - .03 - i * .045; p.tube([((x, y, q), .02, .02), ((x + math.cos(a) * .09, y + math.sin(a) * .09, q - .03), .028, .028), ((x + math.cos(a) * .15, y + math.sin(a) * .15, q - .12), .008, .008)], tone(c, RND.uniform(.8, 1.2)), 6, layer=0, ang=80)
def poster(p, x, y, z, w, h, col, s=None, face=(0, -1, 0)):
    if LOD: return
    n = Vector(face); u = Vector((0, 0, 1)).cross(n); c = Vector((x, y, z)); a = RND.uniform(-.03, .03); q = [c - u * w / 2 + Vector((0, 0, -h / 2 + a)), c + u * w / 2 + Vector((0, 0, -h / 2 - a)), c + u * w / 2 + Vector((0, 0, h / 2 - a)), c - u * w / 2 + Vector((0, 0, h / 2 + a))]; p.quad(q, col, CLOTH)
    if s: text(p, s, c + n * .006, min(w * .7, h / len(s) * .85), C('1a1412') if col[0] + col[1] > .9 else C('e8dcc0'), face, True, 1.1, layer=0)


# ---------------------------------------------------------------- 既有建築加細部
def x_House(p):
    for s in (-1, 1): hang(p, s * 1.0 + .35, -3.05, 3.2, 0 if s > 0 else 1)
    if VAR != 1: firewood(p, 4.42, 1.2, 2.0, 1.1, 'y')
    jar(p, -3.7, -3.75, .95); jar(p, -2.95, -3.85, .7, C('5a4a3a'))
    bench(p, 2.7, -3.12, 1.4)
    if VAR == 1: basket(p, 3.9, -3.8, 0, .34, .3, VEG[0]); basket(p, 3.2, -3.95, 0, .3, .26, VEG[2])
    if VAR == 2: sacks(p, 3.7, -3.95, 0, 0); plant(p, -1.6, -3.2, .5)
    p.box((0, -3.02, 2.95), (1.3, .05, .34), C('8a2a1e'), layer=CLOTH, bev=0); text(p, ['吉祥如意', '五福臨門', '出入平安'][VAR % 3], (0, -3.05, 2.95), .27, C('1a1412'), layer=0)
    for y in (-1.6, 2.2):                                                          # 側牆的木柱與鐵扒釘
        for s in (-1, 1): p.box((s * 4.03, y, 1.95), (.08, .2, 2.7), WOOD_D, layer=ROUGHW)
def x_Hut(p):
    firewood(p, -3.35, .3, 2.2, 1.2, 'y'); jar(p, 2.75, -2.75, .9); basket(p, 1.7, -2.7, 0, .33, .28, VEG[2]); hang(p, .95, -2.45, 2.3, 0); hang(p, -1.0, -2.45, 2.3, 1); bench(p, -1.9, -2.75, 1.2)
    for s in (-1, 1): p.box((s * .62, -2.36, 1.02), (.12, .14, 2.1), WOOD, layer=ROUGHW)
    p.box((0, -2.36, 2.1), (1.5, .16, .14), WOOD, layer=ROUGHW)
    for i in range(4): p.box((-.4 + i * .27, -2.4, 1.0), (.25, .05, 1.95), tone(WOOD_D, RND.uniform(.9, 1.2)), layer=ROUGHW)
    for i in range(6):                                                             # 露出來的樑頭
        for s in (-1, 1): p.cyl((s * 2.9, -1.9 + i * .76, 2.32), (s * 3.45, -1.9 + i * .76, 2.32), .07, WOOD, seg=8, layer=ROUGHW)
    if LOD < 2:                                                                    # 屋頂壓草的竹竿與草繩
        for s in (-1, 1):
            for k in range(3): y = s * (2.55 - k * .75); z = 2.62 + k * .48; p.cyl((-3.4 + k * .1, y, z), (3.4 - k * .1, y, z), .04, C('9a8450'), seg=6, layer=WOODL)
        p.tube([((-3.3, 0, 4.12), .2, .16), ((0, 0, 4.18), .22, .18), ((3.3, 0, 4.12), .2, .16)], C('8f7848'), 10, layer=THATCH)
        if LOD == 0:
            for s in (-1, 1):                                                      # 簷口參差的茅草
                for i in range(70): x = -3.5 + 7 * i / 69; ln = RND.uniform(.16, .36); y = s * 2.86; q = [(x - .07, y - s * .02, 2.2), (x + .07, y - s * .02, 2.2), (x + .05 + RND.uniform(-.04, .04), y + s * .05, 2.2 - ln), (x - .05, y + s * .05, 2.2 - ln)]; c = tone(C('a68d52'), RND.uniform(.7, 1.15)); p.quad(q, c, THATCH); p.quad(list(reversed(q)), c, THATCH)


def shop(sign, wall):
    p = Part('Shop'); red = WOOD_R; v = VAR + (3 if CUR == 'ShopB' else 0)
    p.box((0, 0, .1), (7.2, 8.4, .5), STONE, layer=BLOCK); p.box((0, .3, 3.3), (6.8, 7.4, 6.2), wall)
    timber_front(p, 6.8, -3.5, .3, 2.9, 3); p.box((0, -4.0, 3.35), (7.4, 1.6, .16), WOOD_D, layer=PLANK)
    for i in range(12): p.box((-3.5 + 7 * i / 11, -4.0, 3.22), (.09, 1.5, .12), WOOD_D, layer=WOODL)
    for i in range(4):
        x = -3.4 + 6.8 * i / 3; column(p, x, -4.65, .2, 5.9, .115, red)
        for s in (-1, 1):
            if -3.3 < x + s * .3 < 3.3: bracket(p, x + s * .1, -4.65, 6.0, s, .5, tone(red, 1.1)); bracket(p, x + s * .1, -4.65, 3.24, s, .42, tone(red, 1.1))
    p.box((0, -4.65, 6.1), (7.1, .16, .24), red, layer=WOODL); p.box((0, -4.65, 4.32), (7, .09, .09), red, layer=WOODL); p.box((0, -4.65, 3.52), (7, .08, .08), red, layer=WOODL)
    for i in range(3):                                                             # 欄杆花格
        x = -2.27 + 2.27 * i; p.box((x, -4.65, 3.92), (.55, .05, .42), tone(red, .8), layer=WOODL)
        if LOD < 2:
            for k in range(11): u = x - 1.05 + 2.1 * k / 10; (abs(u - x) > .3) and p.box((u, -4.65, 3.92), (.045, .045, .76), red, layer=WOODL)
            for q in (3.75, 4.1): p.box((x, -4.65, q), (2.2, .04, .04), red, layer=WOODL)
    timber_front(p, 6.6, -3.45, 3.4, 2.8, 3, door=False)
    plaque(p, (0, -4.84, 3.02), 2.9, .74, NAMES_S[v % 8]); plaque(p, (3.05, -5.05, 4.55), .56, 1.9, NAMES_S[v % 8], sign, GOLD, 1, True, 'x') if LOD else (p.box((3.05, -5.1, 4.55), (.09, .62, 2.1), sign, layer=WOODL), [text(p, NAMES_S[v % 8], (3.05 + s * .052, -5.1, 4.55), .43, GOLD, (s, 0, 0), True) for s in (-1, 1)])
    p.box((3.05, -4.95, 5.68), (.05, .95, .05), IRON)
    for s in (-1, 1): p.lantern((s * 2.2, -4.8, 2.6))
    if LOD < 2: banner(p, -3.15, -4.72, 5.6, .72, 1.7, CLOTHS[v % 6], SHORT[v % 8])
    p.roof((0, 0, 6.35), 6.9, 8.0, 2.1, over=.7)
    goods(p, v % 8); return [p]
def goods(p, k):
    """店門口的貨"""
    y = -4.05
    if k == 0: [cloth_roll(p, (-3.0 + i * .18, y - .25, .62 + (i % 2) * .16), (-3.0 + i * .18, y + .5, .62 + (i % 2) * .16), .085, CLOTHS[i % 6]) for i in range(7)]; p.box((-2.45, y + .1, .45), (1.4, .8, .1), WOOD, layer=ROUGHW); [cloth_roll(p, (2.2 + i * .24, y, .3), (2.2 + i * .24, y + .12, 1.5), .1, CLOTHS[(i + 2) % 6]) for i in range(5)]
    elif k in (1, 5): table(p, -2.3, y + .1); [stool(p, -2.3 + dx, y + .1 + dy, .47, .32, 10) for dx, dy in ((-.75, 0), (.75, 0))]; [jar(p, 2.0 + i * .52, y + .1, .72, C('5a3322')) for i in range(3)]
    elif k in (2, 4): p.box((-2.3, y + .25, .95), (1.5, .4, 1.3), WOOD_R, layer=WOODL); [p.box((-2.88 + (i % 6) * .23, y + .03, .5 + (i // 6) * .26), (.2, .04, .22), tone(WOOD, 1.1), layer=WOODL) for i in range(24)]; [jar(p, 1.9 + i * .45, y + .1, .55, [C('4a5a5a'), C('7a5a3a')][i % 2]) for i in range(4)]
    elif k == 3: sacks(p, -2.6, y - .1, .3, 90); sacks(p, 2.2, y - .1, .3, 85); basket(p, -1.75, y - .1, .3, .3, .25, C('d8cfb0'), 30)
    else: crate(p, -2.7, y, .3, .62, 8); crate(p, -2.05, y + .1, .3, .55, -6); crate(p, -2.45, y + .05, .92, .5, 20); barrel(p, 2.4, y, .3); barrel(p, 3.0, y + .1, .3, .27, .7)


_town0 = townhouse
def townhouse(name, w, d, bays, floors, wall, trim, gh, sign=None, shutter=WOOD_D):
    p = _town0(name, w, d, bays, floors, wall, trim, gh, None, shutter); f = -d / 2; bw = w / bays; v = VAR + {'QilouA': 1, 'QilouB': 4, 'QilouC': 6}.get(CUR, 0)
    for i in range(bays):                                                          # 騎樓裡的店面：木排門或玻璃櫥窗
        x = -w / 2 + bw * (i + .5)
        if LOD < 2:
            for k in range(6): p.box((x - bw * .31 + bw * .62 * k / 5, f + 2.28, 1.42), (bw * .105, .06, 2.3), tone(shutter, RND.uniform(.85, 1.2)), layer=PAINTW if VAR % 2 else ROUGHW)
            p.box((x, f + 2.24, 2.68), (bw * .76, .1, .16), tone(shutter, .8), layer=WOODL)
        if LOD == 0 and i != bays // 2: poster(p, x + bw * .18, f + 2.23, 1.7, .42, .62, [C('b8a888'), C('a8482e'), C('c8b468')][(i + v) % 3], ['開業大吉', '香煙洋火', '貨真價實'][(i + v) % 3])
    if sign or CUR == 'QilouC':
        s = NAMES_S[v % 8]; c = sign or C('3a3a44')
        for q in (0, 1) if LOD == 0 else (0,): X = w / 2 - .5 - q * (w - 1); t = NAMES_S[(v + q * 3) % 8]; p.box((X, f - .55, 4.75), (.1, .74, 2.6), c if q == 0 else CLOTHS[(v + 1) % 6], layer=WOODL); [text(p, t, (X + e * .056, f - .55, 4.75), .52, GOLD, (e, 0, 0), True) for e in (-1, 1)]; p.box((X, f - .4, 6.1), (.05, 1.0, .05), IRON)
        if floors < 3 or VAR: plaque(p, (0, f + .02, 3.28), min(3.4, w * .4), .6, s, C('1f1c1a') if VAR % 2 else C('5c241c'))
    if CUR != 'Yamen' and LOD < 2:
        a, b = AWN[v % 4]; x = -w / 2 + bw * .5
        if VAR % 2 == 0: awning(p, x - bw / 2 + .25, x + bw / 2 - .25, f + .1, 3.05, 1.3, .55, a, b)
        crate(p, w / 2 - 1.1, f + 1.4, .28, .55, 12); basket(p, -w / 2 + 1.2, f + 1.6, .28, .34, .3, VEG[v % 6]); basket(p, -w / 2 + 1.9, f + 1.75, .28, .3, .26, VEG[(v + 2) % 6]); jar(p, w / 2 - 1.8, f + 1.75, .7); p.lantern((0, f + .75, 2.75)); [plant(p, -bw * .4 + bw * .4 * k, f - .62, 6.63, .8) for k in range(3) if floors > 2]
        if floors > 2 and LOD == 0:                                                # 晾衣竿
            y = f - .95; p.cyl((-w / 2 + .3, y, 8.1), (-bw * .6, y, 8.1), .02, C('9a8450'), seg=5); [banner(p, 0, 0, 0, 0, 0, CLOTHS[0], None, pole=False) if 0 else [p.quad(q, CLOTHS[(k + v) % 6], CLOTH, WAVE) for q in ([(-w / 2 + .5 + k * .55, y, 7.4), (-w / 2 + .95 + k * .55, y, 7.4), (-w / 2 + .95 + k * .55, y, 8.08), (-w / 2 + .5 + k * .55, y, 8.08)], [(-w / 2 + .5 + k * .55, y + .01, 8.08), (-w / 2 + .95 + k * .55, y + .01, 8.08), (-w / 2 + .95 + k * .55, y + .01, 7.4), (-w / 2 + .5 + k * .55, y + .01, 7.4)])] for k in range(3)]
        for lv in range(1, floors):                                                # 齒狀線腳
            z = 3.5 + (lv - 1) * 3.0 - .16
            if LOD == 0: [p.box((-w / 2 + .15 + (w - .3) * k / 30, f - .1, z), (.12, .16, .12), trim, bev=0) for k in range(31)]
    return p


def dougong(p, x, y, z, s, axis=1):
    """斗拱"""
    if LOD == 2: return
    c, g = C('2f5a50'), C('3a5a78')
    p.box((x, y, z + .08), (.30 * s, .30 * s, .16 * s), c, top=(1.25, 1.25), layer=WOODL)
    for k in range(3 if LOD == 0 else 2):
        q = z + (.24 + k * .20) * s; ln = (.62 + k * .34) * s; p.box((x, y, q), (ln if k % 2 == 0 else .13 * s, .13 * s if k % 2 == 0 else ln, .11 * s), g if k % 2 else c, layer=WOODL)
        if LOD == 0: [p.box((x + (e * ln * .43 if k % 2 == 0 else 0), y + (0 if k % 2 == 0 else e * ln * .43), q + .1 * s), (.15 * s, .15 * s, .09 * s), GOLD if k == 2 else g, top=(1.2, 1.2), layer=WOODL) for e in (-1, 1)]


def x_Temple(p):
    for i in range(16):
        for y in (-5.35, 5.35): dougong(p, -6.8 + 13.6 * i / 15, y, 4.98, .62)
    for i in range(6): [bracket(p, -6.5 + 2.6 * i + s * .15, -5.0, 4.68, s, .75, C('38506a')) for s in (-1, 1) if -6.4 < -6.5 + 2.6 * i + s < 6.6]
    if LOD == 0: text(p, '關帝廟', (0, -5.30, 4.3), .56, GOLD)
    for s in (-1, 1):
        for y in (-6.0,):                                                          # 石欄杆
            for k in range(6): x = s * (2.6 + k * 1.05); p.box((x, y, 1.42), (.2, .2, .95), STONE, layer=8); p.ball((x, y, 1.98), .12, STONE, 10, 6, layer=8)
            for k in range(5): x = s * (3.12 + k * 1.05); p.box((x, y, 1.72), (.86, .12, .1), STONE, layer=8); p.box((x, y, 1.3), (.86, .08, .5), tone(STONE, .95), layer=8)
    for i in range(3): p.cyl((-.2 + i * .2, -8.9, .8), (-.2 + i * .2, -8.9, 1.35), .012, C('8a3a22'), seg=5)
    if LOD < 2: p.poly([(-1.5, -7.9, 1.0), (1.5, -7.9, 1.0), (1.5, -7.9, 1.06), (-1.5, -7.9, 1.06)], (0, .5, 0), WOOD_R)
    for s in (-1, 1): banner(p, s * 5.2, -5.2, 4.6, .6, 2.6, C('b88a2a'), '神威顯赫' if s < 0 else '義薄雲天', pole=True)
def x_Barracks(p):
    for x in (-2.0, 2.0): poster(p, x, -3.03, 1.7, .6, 1.5, C('b8a888'), '保國衛民' if x < 0 else '服從命令')
    plaque(p, (0, -3.12, 2.85), 2.2, .5, '營房重地'); crate(p, -6.6, -3.55, 0, .62, 5, C('5a6048')); crate(p, -5.9, -3.6, 0, .62, -4, C('5a6048')); crate(p, -6.3, -3.55, .62, .55, 14, C('5a6048')); barrel(p, 6.5, -3.6, 0); barrel(p, 5.85, -3.7, 0)
    for i in range(6): p.cyl((3.9 + i * .16, -3.5, .02), (3.9 + i * .16, -3.25, 1.35), .02, WOOD, seg=6); p.cyl((3.9 + i * .16, -3.27, 1.25), (3.9 + i * .16, -3.2, 1.6), .012, IRON, seg=6)
    p.box((4.3, -3.25, .9), (1.3, .06, .08), WOOD_D, layer=ROUGHW)
def x_Mansion(p):
    for s in (-1, 1):
        p.box((s * 2.6, -9.3, .45), (.8, .9, .9), STONE, layer=8); p.ball((s * 2.6, -9.35, 1.2), (.32, .38, .4), STONE, 12, 8, layer=8); p.ball((s * 2.6, -9.5, 1.68), (.3, .3, .3), STONE, 12, 8, layer=8); [p.ball((s * 2.6 + .24 * math.cos(k * .9), -9.42 + .1, 1.68 + .26 * math.sin(k * .9)), .1, STONE, 7, 5, layer=8) for k in range(7)]
        plant(p, s * 4.6, -8.9, 0, 1.5); plant(p, s * 9.5, -8.9, 0, 1.6)
    if LOD == 0:
        text(p, '積善堂', (0, -8.66, 7.25), .52, GOLD); [p.box((-10.8 + 21.6 * k / 60, -8.62, 6.42), (.16, .2, .14), GREY_L, bev=0) for k in range(61)]
    for i in range(3): [bracket(p, 0, 0, 0, 1, .01, GREY_L) for _ in ()]
def x_Yamen(p):
    if LOD == 0: text(p, '督軍公署', (0, -4.81, 5.9), .52, GOLD)
    for s in (-1, 1):
        p.box((s * 2.2, -5.1, .4), (.8, .8, .8), STONE, layer=8); p.ball((s * 2.2, -5.1, 1.1), (.3, .36, .38), STONE, 12, 8, layer=8); p.ball((s * 2.2, -5.25, 1.55), .28, STONE, 12, 8, layer=8); banner(p, s * 6.6, -4.6, 6.2, .9, 2.4, C('8a2a1e'), '保境安民' if s < 0 else '軍民一家')
        [p.box((s * (3.3 + k * .9), -5.0, .55), (.8, .3, .3), C('9a8860'), (0, 0, RND.uniform(-3, 3)), layer=CLOTH, bev=.1) for k in range(3)]
def x_Yanglou(p):
    if LOD == 0:
        v = VAR; text(p, ['萬國洋行', '中華銀行', '大光飯店'][v % 3], (0, -4.52, 9.75), .56, C('3a2a1a')); [p.box((-4.4 + 8.8 * k / 40, -4.82, z - .2), (.1, .14, .12), C('d6c9a8'), bev=0) for z in (3.5, 6.6) for k in range(41)]
        a, b = AWN[v % 4]; [awning(p, x - 1.1, x + 1.1, -4.6, 3.0, 1.0, .4, a, b) for x in (-2.77, 2.77)]
        for x in (-3.2, 3.2): plant(p, x, -4.55, .3, 1.2)
        for i in range(5): p.lantern((-3.2 + 1.6 * i, -4.9, 6.1)) if v % 3 == 2 else None
    for s in (-1, 1): p.box((s * 1.0, -3.12, 1.35), (.08, .1, 2.3), C('8a6a2e'), layer=METAL)
def x_Diaolou(p):
    p.box((0, -3.78, 1.75), (1.25, .14, 2.3), IRON, layer=METAL)
    if LOD == 0:
        for i in range(5):
            for j in range(7): p.ball((-.48 + i * .24, -3.86, .8 + j * .3), .028, IRON, 6, 4)
        plaque(p, (0, -3.86, 3.62), 1.7, .5, ['居安樓', '振聲樓', '瑞石樓'][VAR % 3], C('cfc6b2'), C('3a2a20'))
        for lv in range(4):
            for q in (-1.9, 0, 1.9):
                if lv or q: z = 3.6 + lv * 2.6; o = 3.58 - z * .014 + .15; [p.cyl((q - .24 + k * .16, -o, z - .5), (q - .24 + k * .16, -o, z + .5), .014, IRON, seg=5) for k in range(4)]
def x_Stage(p):
    if LOD == 0: text(p, '出將入相', (0, 2.9, 4.6), .8, C('d8b04a')); text(p, '梨園春', (0, -3.45, 6.05), .5, GOLD)
    p.box((0, -3.36, 6.05), (2.3, .08, .62), BLACK, layer=WOODL)
    for x in (-6.2, -2.4, 2.4, 6.2): [bracket(p, x + s * .15, -2.9, 5.5, s, .7, C('8c3a28')) for s in (-1, 1)]
    p.tube([((-4.6, .6, 1.55), .42, .42), ((-4.6, .6, 1.75), .48, .48), ((-4.6, .6, 2.0), .48, .48), ((-4.6, .6, 2.2), .42, .42)], C('9a2a1e'), 16, layer=WOODL); stool(p, 4.2, .8, 1.68, .34)
    p.roof((0, 0, 5.95), 13, 6.6, 1.6, C('4c5358'), .5, .5)
def x_Tent(p):
    for s in (-1, 1): [p.box((s * 2.7, y * 1.15, .1), (.05, .05, .3), WOOD, (0, s * 20, 0), layer=WOODL) for y in (-2.4, 2.4)]
    crate(p, 1.5, -2.9, 0, .5, 10, C('5a6048')); sacks(p, -1.6, -2.95, 0, 90)
def x_Bunker(p):
    for i in range(9): a = -math.pi / 2 + (i - 4) * .3; sack(p, 4.2 * math.cos(a), 4.2 * math.sin(a), 0, math.degrees(a) + 90, 1.1, C('8f8358')); sack(p, 4.2 * math.cos(a + .15), 4.2 * math.sin(a + .15), .24, math.degrees(a) + 95, 1.1, C('8f8358'))
def x_Hay(p):
    if LOD == 0: [p.quad(q if e else list(reversed(q)), c, THATCH) for i in range(150) for e in (0, 1) for a, h, ln, c in [(i * 2.4, (i * 37 % 150) / 150 * 2.0, .26, tone(C('b89a50'), .75 + (i % 5) * .1))] for r in [1.28 * (1 - max(0, h - .9) / 1.45) + .02] for q in [[(math.cos(a) * r - math.sin(a) * .06, math.sin(a) * r + math.cos(a) * .06, h), (math.cos(a) * r + math.sin(a) * .06, math.sin(a) * r - math.cos(a) * .06, h), (math.cos(a) * (r + .1), math.sin(a) * (r + .1), h - ln), (math.cos(a) * (r + .1) - .02, math.sin(a) * (r + .1), h - ln)]]]
    p.cyl((0, 0, 1.9), (0, 0, 2.7), .05, WOOD, seg=6)
def x_Lamp(p): p.box((0, 0, 4.36), (.08, .08, .12), IRON); [p.box((sx * .15, sy * .15, 3.86), (.025, .025, .46), IRON, bev=0) for sx in (-1, 1) for sy in (-1, 1)]; p.tube([((0, 0, 2.9), .07, .07), ((0, 0, 3.0), .09, .09), ((0, 0, 3.06), .055, .055)], IRON, 10); p.cyl((-.35, 0, 3.2), (.35, 0, 3.2), .02, IRON, seg=6)
def x_JHouse(p): jar(p, 3.3, -3.6, .7); plant(p, -3.4, -3.7, 0, 1.4); banner(p, 2.0, -2.9, 3.0, .5, 1.0, C('2f3f5a'), '御休處'[:2]) if VAR else None


# ---------------------------------------------------------------- 街上的擺設（新模型）
PROPS = {}
def prop(fn): PROPS[fn.__name__] = fn; return fn
def stall_frame(p, w, d, h, a, b, front=.75):
    for x in (-w / 2, w / 2):
        for y in (-d / 2, d / 2): p.cyl((x, y, 0), (x, y, h + (0 if y < 0 else .35)), .035, C('8a7348'), seg=8, layer=ROUGHW)
    awning(p, -w / 2 - .2, w / 2 + .2, d / 2 + .15, h + .42, d + front, .42, a, b)
def board(p, w, d, z, y=0): p.box((0, y, z), (w, d, .07), WOOD, layer=ROUGHW); [p.box((x, y + e * d * .4, z / 2), (.07, .07, z), WOOD_D, layer=ROUGHW) for x in (-w * .45, w * .45) for e in (-1, 1)]; p.box((0, y - d / 2 + .02, z - .16), (w, .03, .24), tone(WOOD, .9), layer=ROUGHW)
@prop
def VegStall(p):
    stall_frame(p, 2.8, 1.5, 2.1, *AWN[VAR % 4]); board(p, 2.7, 1.1, .72)
    for i in range(8): basket(p, -1.02 + (i % 4) * .68, -.25 + (i // 4) * .5, .76, .29, .16 + .1 * (i // 4), VEG[(i * 5 + VAR) % 6], 16)
    basket(p, -1.9, -.6, 0, .36, .34, VEG[0]); basket(p, 1.95, -.5, 0, .34, .3, VEG[1]); stool(p, .5, 1.1, .4, .3); sacks(p, -1.9, .5, 0, 80)
@prop
def ClothStall(p):
    stall_frame(p, 3.0, 1.4, 2.2, *AWN[(VAR + 1) % 4]); board(p, 2.9, 1.0, .74)
    for i in range(13): cloth_roll(p, (-1.2 + (i % 7) * .4 - (i // 7) * -.2, -.4, .87 + (i // 7) * .17), (-1.2 + (i % 7) * .4 + (i // 7) * .2, .4, .87 + (i // 7) * .17), .09, tone(CLOTHS[(i + VAR) % 6], RND.uniform(.85, 1.2)))
    for i in range(5): x = -1.2 + i * .6; c = CLOTHS[(i * 2 + VAR) % 6]; [p.quad(q, c, CLOTH, WAVE) for q in ([(x - .25, .72, 1.0), (x + .25, .72, 1.0), (x + .25, .7, 2.25), (x - .25, .7, 2.25)], [(x - .25, .71, 2.25), (x + .25, .71, 2.25), (x + .25, .73, 1.0), (x - .25, .73, 1.0)])]
@prop
def FoodStall(p):
    """小吃攤：灶、蒸籠、條凳"""
    stall_frame(p, 2.6, 1.6, 2.2, *AWN[(VAR + 2) % 4]); board(p, 1.5, .8, .78, 0); p.tube([((-1.0, 0, 0), .38, .38), ((-1.0, 0, .7), .42, .42), ((-1.0, 0, .72), .34, .34)], C('8a5a44'), 14, layer=BRICKL); p.tube([((-1.0, 0, .68), .36, .36), ((-1.0, 0, .84), .44, .44), ((-1.0, 0, .85), .40, .40), ((-1.0, 0, .76), .3, .3)], IRON, 16)
    for k in range(4): z = .82 + k * .13; p.tube([((-.05, 0, z), .27, .27), ((-.05, 0, z + .12), .27, .27)], tone(C('b89a62'), 1 - .06 * (k % 2)), 16, layer=THATCH)
    p.tube([((-.05, 0, 1.34), .28, .28), ((-.05, 0, 1.42), .2, .2), ((-.05, 0, 1.46), .05, .05)], C('a88a52'), 16, layer=THATCH)
    for i in range(6): p.tube([((.4 + (i % 3) * .16, -.2 + (i // 3) * .2, .82), .035, .035), ((.4 + (i % 3) * .16, -.2 + (i // 3) * .2, .88), .07, .07)], C('c8ccd0'), 10, layer=8)
    table(p, .4, -1.9, .72, .85); [bench(p, .4, -1.9 + e * .7, 1.0) for e in (-1, 1)]; [p.tube([((.2 + k * .4, -1.9, .75), .04, .04), ((.2 + k * .4, -1.9, .82), .08, .08)], C('c8ccd0'), 10, layer=8) for k in range(2)]; banner(p, 1.35, -.8, 2.1, .5, 1.1, CLOTHS[1], '麵' if VAR % 2 else '粥')
@prop
def MeatStall(p):
    stall_frame(p, 2.4, 1.3, 2.1, *AWN[(VAR + 3) % 4]); board(p, 2.3, .9, .78); p.cyl((.6, 0, .8), (.6, 0, .96), .26, WOOD, seg=14, layer=ROUGHW); p.cyl((-1.1, -.55, 1.9), (1.1, -.55, 1.9), .025, IRON, seg=6)
    for i in range(6): x = -.95 + i * .38; p.cyl((x, -.55, 1.9), (x, -.55, 1.78), .008, IRON, seg=4); p.tube([((x, -.55, 1.78), .04, .03), ((x, -.55, 1.6), .1, .06), ((x + .02, -.55, 1.35), .12, .07), ((x, -.55, 1.2), .05, .04)], C('8a3a2e') if i % 2 else C('b88a72'), 10, layer=0, ang=80)
    for i in range(4): p.ball((-.8 + i * .32, -.05, .87), (.13, .19, .07), C('9a4a3a'), 9, 6, layer=0)
@prop
def PotStall(p):
    """瓷器攤，直接擺在地上"""
    p.box((0, 0, .03), (2.6, 1.8, .03), CLOTHS[(VAR + 3) % 6], layer=CLOTH, bev=0)
    for i in range(16): x, y = -1.05 + (i % 6) * .42 + RND.uniform(-.05, .05), -.6 + (i // 6) * .6; k = i % 4; c = [C('c8ccd0'), C('5a7488'), C('6b4028'), C('7a8a6a')][(i + VAR) % 4]; s = RND.uniform(.8, 1.15); p.tube([((x, y, .05), .06 * s, .06 * s), ((x, y, .05 + .1 * s), .13 * s, .13 * s), ((x, y, .05 + .22 * s), (.15 if k else .19) * s, (.15 if k else .19) * s), ((x, y, .05 + .32 * s), .07 * s if k else .2 * s, .07 * s if k else .2 * s), ((x, y, .05 + .38 * s), .09 * s if k else .19 * s, .09 * s if k else .19 * s)], c, 12, layer=8, ang=70)
    stool(p, .2, 1.3, .38, .3); basket(p, 1.7, .5, 0, .34, .4)
@prop
def TeaSet(p):
    for x, y in ((0, 0), (2.0, .5)):
        table(p, x, y); [stool(p, x + math.cos(a) * .82, y + math.sin(a) * .82, .47, .33, math.degrees(a)) for a in (0, 1.57, 3.14, 4.71)]; p.tube([((x, y, .81), .06, .06), ((x, y, .88), .1, .1), ((x, y, .95), .06, .06), ((x, y, .98), .02, .02)], C('6b4028'), 10, layer=8); [p.tube([((x + dx, y + dy, .81), .025, .025), ((x + dx, y + dy, .86), .04, .04)], C('c8ccd0'), 8, layer=8) for dx, dy in ((.28, 0), (-.28, .1), (0, -.3))]
@prop
def HandCart(p):
    """獨輪或雙輪板車，載貨"""
    p.box((0, 0, .72), (1.2, 2.2, .07), WOOD, layer=ROUGHW)
    for s in (-1, 1):
        p.box((s * .6, .35, .74), (.08, 3.2, .1), WOOD_D, layer=ROUGHW); p.box((s * .58, -.1, .92), (.05, 1.9, .3), WOOD, layer=ROUGHW); n = 16; x = s * .76; R = .52
        p.tube([((x - .035, -.2, R), R, R), ((x + .035, -.2, R), R, R)], WOOD_D, 20, layer=WOODL, caps=False); p.tube([((x + .035, -.2, R), R * .86, R * .86), ((x - .035, -.2, R), R * .86, R * .86)], WOOD, 20, layer=WOODL, caps=False)
        for e in (-1, 1): q = [(x + e * .035, -.2 + math.cos(2 * math.pi * k / 20) * r, R + math.sin(2 * math.pi * k / 20) * r) for r in (R, R * .86) for k in range(20)]; [p.quad([q[k], q[(k + 1) % 20], q[20 + (k + 1) % 20], q[20 + k]] if e > 0 else [q[20 + k], q[20 + (k + 1) % 20], q[(k + 1) % 20], q[k]], WOOD_D, WOODL) for k in range(20)]
        for k in range(4): p.box((x, -.2, R), (.045, .05, R * 1.75), WOOD, (k * 45 + 10, 0, 0), layer=WOODL)
        p.cyl((x - .07, -.2, R), (x + .07, -.2, R), .08, IRON, seg=10)
    p.cyl((-.8, -.2, .52), (.8, -.2, .52), .035, IRON, seg=8)
    if VAR % 3 == 0: [sacks(p, -.2 + e * .02, y, .76, 0) for e, y in ((0, -.7), (1, .2))]
    elif VAR % 3 == 1: [crate(p, -.28 + (k % 2) * .56, -.75 + (k // 2) * .6, .76, .52, RND.uniform(-6, 6)) for k in range(5)]; crate(p, 0, -.5, 1.28, .5, 12)
    else: [barrel(p, -.28 + (k % 2) * .56, -.6 + (k // 2) * .6, .76, .26, .7) for k in range(4)]
@prop
def Well(p):
    n = 14
    for j in range(3):
        for i in range(n): a = 2 * math.pi * (i + (j % 2) * .5) / n; p.box((math.cos(a) * .72, math.sin(a) * .72, .14 + j * .25), (.3, .33, .245), tone(STONE, RND.uniform(.85, 1.1)), (0, 0, math.degrees(a)), layer=8, bev=.03)
    p.disc([Vector((math.cos(2 * math.pi * k / 16) * .56, math.sin(2 * math.pi * k / 16) * .56, .3)) for k in range(16)], (0, 0, 1), C('1a2224'), 0)
    for s in (-1, 1): p.box((s * .95, 0, 1.05), (.12, .14, 2.1), WOOD_D, layer=ROUGHW)
    p.cyl((-1.15, 0, 1.55), (1.2, 0, 1.55), .08, WOOD, seg=10, layer=ROUGHW); p.cyl((0, 0, 1.5), (0, 0, .9), .015, C('8a7348'), seg=5); p.tube([((0, 0, .62), .13, .13), ((0, 0, .9), .17, .17)], WOOD, 12, layer=WOODL); p.box((1.25, .15, 1.55), (.05, .4, .05), WOOD_D, layer=WOODL)
    if VAR == 0: p.roof((0, 0, 2.1), 2.0, 1.5, .6, over=.25, lift=.12)
@prop
def NoticeBoard(p):
    for s in (-1, 1): p.box((s * 1.15, 0, 1.25), (.12, .12, 2.5), WOOD_D, layer=ROUGHW)
    p.box((0, .02, 1.55), (2.2, .06, 1.4), WOOD, layer=PLANK); p.roof((0, 0, 2.5), 2.5, .5, .32, over=.18, lift=.06)
    for i, (x, z, w, h) in enumerate(((-.75, 1.6, .5, .9), (-.15, 1.75, .45, .6), (.4, 1.5, .42, .8), (.85, 1.8, .36, .5), (-.2, 1.15, .5, .4))): poster(p, x, -.02 - i * .002, z, w, h, [C('c8b88e'), C('b8a888'), C('a8482e')][(i + VAR) % 3], ['懸賞緝拿', '告示', '招兵買馬', '尋人', '安民'][i])
@prop
def Paifang(p):
    """牌坊：跨在大街上"""
    c = STONE
    for s in (-1, 1):
        for x, h in ((s * 3.6, 6.2), (s * 6.0, 4.6)): p.box((x, 0, h / 2), (.55, .55, h), c, layer=8, bev=.05); p.box((x, 0, .35), (1.0, 1.5, .7), c, layer=8, bev=.06); p.tube([((x - .15, 0, 1.0), .42, .42), ((x + .15, 0, 1.0), .42, .42)], c, 14, layer=8)
        p.box((s * 4.8, 0, 3.8), (2.2, .36, .42), c, layer=8); p.box((s * 4.8, 0, 4.4), (2.2, .24, .5), tone(c, .92), layer=8); p.roof((s * 4.8, 0, 4.75), 2.6, .9, .55, over=.3, lift=.2)
    p.box((0, 0, 4.7), (7.0, .4, .5), c, layer=8); p.box((0, 0, 5.9), (7.4, .4, .45), c, layer=8)
    for f in (-1, 1): p.box((0, f * .06, 5.3), (3.4, .2, .72), C('2a2622'), layer=8); text(p, ['忠義千秋', '太平街', '物阜民豐', '南天鎖鑰'][VAR % 4], (0, f * .17, 5.3), .58, GOLD, (0, f, 0))
    for i in range(7): dougong(p, -3.3 + 1.1 * i, 0, 6.12, .5)
    p.roof((0, 0, 6.55), 7.6, 1.2, .9, over=.55, lift=.4); [p.lantern((s * 2.6, 0, 4.0)) for s in (-1, 1)]
@prop
def Laundry(p):
    for s in (-1, 1): p.cyl((s * 2.0, 0, 0), (s * 2.0, 0, 2.1), .04, C('8a7348'), seg=6, layer=ROUGHW)
    p.cyl((-2.1, 0, 2.05), (2.1, 0, 2.05), .025, C('9a8450'), seg=6, layer=WOODL)
    for i in range(6): x = -1.6 + i * .64; h = [1.0, .8, 1.25, .7, 1.1, .9][i]; c = tone(CLOTHS[(i + VAR) % 6], 1.1); [p.quad(q, c, CLOTH, WAVE) for q in ([(x - .24, -.02, 2.04 - h), (x + .24, -.02, 2.04 - h), (x + .27, 0, 2.05), (x - .27, 0, 2.05)], [(x - .27, .01, 2.05), (x + .27, .01, 2.05), (x + .24, -.01, 2.04 - h), (x - .24, -.01, 2.04 - h)])]
@prop
def Woodpile(p): firewood(p, 0, 0, 2.2, 1.1); p.cyl((1.7, -.1, 0), (1.7, -.1, .42), .24, WOOD, seg=12, layer=ROUGHW); p.cyl((1.72, -.1, .55), (2.1, -.35, .95), .018, WOOD, seg=6); p.box((1.74, -.1, .5), (.05, .2, .1), IRON)
@prop
def JarRow(p): [jar(p, -1.2 + (i % 4) * .8 + (i // 4) * .4, (i // 4) * .72, RND.uniform(.85, 1.1), [C('6b4028'), C('5a3322'), C('7a5a3a')][i % 3]) for i in range(7)]
@prop
def Barrels(p): barrel(p, 0, 0, 0); barrel(p, .68, .1, 0, .32, .85); barrel(p, .3, -.6, 0, .28, .72); barrel(p, .34, .02, .85, .27, .7); p.tube([((-.75, -.1, .3), .27, .27), ((-.75, .65, .3), .27, .27)], C('7a5233'), 14, layer=PLANK)
@prop
def CratePile(p): crate(p, 0, 0, 0, .8, 4); crate(p, .86, .08, 0, .7, -7); crate(p, .1, .82, 0, .74, 12); crate(p, .15, .1, .8, .62, 22); crate(p, .95, .7, 0, .55, 30); sack(p, -.75, .1, 0, 80); sack(p, -.72, .5, 0, 95); sack(p, -.74, .3, .23, 85)
@prop
def FishRack(p):
    for s in (-1, 1): p.cyl((s * 1.5, -.4, 0), (s * 1.5, 0, 1.9), .04, WOOD, seg=6, layer=ROUGHW); p.cyl((s * 1.5, .4, 0), (s * 1.5, 0, 1.9), .04, WOOD, seg=6, layer=ROUGHW)
    for j, z in enumerate((1.85, 1.25)):
        p.cyl((-1.6, 0, z), (1.6, 0, z), .025, C('9a8450'), seg=6, layer=WOODL)
        for i in range(10): x = -1.35 + i * .3; p.tube([((x, 0, z), .01, .01), ((x, 0, z - .1), .05, .025), ((x, 0, z - .28), .06, .03), ((x, 0, z - .42), .015, .01), ((x, 0, z - .5), .05, .01)], tone(C('8a8478'), RND.uniform(.8, 1.15)), 8, layer=0, ang=80)
    basket(p, 1.1, -.8, 0, .36, .26, C('8a8478'), 12)
@prop
def Shrine(p):
    """土地公廟"""
    p.box((0, 0, .15), (2.2, 2.0, .3), STONE, layer=BLOCK); p.box((0, .3, 1.0), (1.7, 1.2, 1.4), C('8e2f24'), layer=8); p.box((0, -.32, .95), (.8, .1, 1.0), C('1a1210'), layer=0); p.box((0, .0, .6), (.6, .5, .5), GOLD); p.ball((0, -.2, 1.0), (.17, .16, .26), C('b8862e'), 10, 8, layer=METAL); p.roof((0, .25, 1.7), 1.9, 1.4, .7, C('7a4a34'), over=.3, lift=.25); p.tube([((0, -.85, .3), .13, .13), ((0, -.85, .45), .2, .2), ((0, -.85, .6), .22, .22)], C('6b5730'), 12, layer=METAL); text(p, '福德正神', (0, -.34, 1.56), .2, GOLD); [p.lantern((s * .75, -.5, 1.5)) for s in (-1, 1)]
@prop
def WirePole(p):
    """電報桿"""
    p.cyl((0, 0, -.3), (0, 0, 7.5), .13, C('6a5540'), .09, 10, layer=ROUGHW)
    for z in (6.6, 7.1): p.box((0, -.1, z), (1.7, .1, .12), C('5a4634'), layer=ROUGHW); [p.tube([((x, -.1, z + .06), .02, .02), ((x, -.1, z + .14), .045, .045), ((x, -.1, z + .22), .03, .03)], C('c8ccd0'), 8, layer=8) for x in (-.75, -.35, .35, .75)]
@prop
def Barricade(p):
    """拒馬"""
    p.cyl((-1.6, 0, .75), (1.6, 0, .75), .09, WOOD, seg=10, layer=ROUGHW)
    for i in range(7): x = -1.4 + i * .467; [p.tube([((x + e * .04, e * .85, .02), .05, .05), ((x + e * .04, -e * .62, 1.32), .045, .045), ((x + e * .04, -e * .72, 1.48), .005, .005)], tone(WOOD, RND.uniform(.8, 1.1)), 8, layer=ROUGHW) for e in (-1, 1)]
@prop
def StreetWork(p):
    """街壘：翻倒的車、桌椅、沙包"""
    for r in range(3): [sack(p, -1.9 + i * .72 + (r % 2) * .36, 0, r * .24, RND.uniform(-6, 6), .98, C('9a8860')) for i in range(6 - r % 2)]
    p.box((-.9, .75, .65), (2.2, .08, 1.2), WOOD, (62, 0, 6), layer=ROUGHW); crate(p, 1.2, .7, 0, .7, 15); crate(p, 1.75, .3, 0, .55, 40); barrel(p, .3, .8, 0); table(p, 2.4, .6); [p.cyl((-1.6 + k * 1.1, .4, 0), (-1.2 + k * 1.1, -.65, 1.35), .05, WOOD, .012, 7, layer=ROUGHW) for k in range(4)]
@prop
def Wreck(p):
    """燒壞的車與焦木"""
    k = C('2a2522'); p.box((0, 0, .35), (1.2, 2.3, .08), k, (8, 14, 10), layer=ROUGHW); p.box((.5, .2, .7), (.06, 1.8, .4), k, (0, 30, 12), layer=ROUGHW)
    for i in range(12): a = i * 2.4; p.cyl((math.cos(a) * 1.2, math.sin(a) * 1.4, .05), (math.cos(a + 1.9) * .7, math.sin(a + 1.9) * .8, RND.uniform(.15, .7)), .05, tone(k, RND.uniform(.7, 1.4)), .04, 7, layer=ROUGHW)
    n = 18; p.tube([((-.9, .4, .06), .5, .5), ((-.86, .42, .14), .5, .5)], k, n, layer=WOODL); debris(p, .2, -.3, 1.5, 22, [BRICK, C('4a4440'), C('6b5a4a')], random.Random(5), .22)
@prop
def WeaponRack(p):
    for s in (-1, 1): p.box((s * .9, 0, .6), (.09, .5, .09), WOOD_D, layer=ROUGHW); p.box((s * .9, 0, .8), (.09, .09, 1.6), WOOD_D, layer=ROUGHW)
    for z in (.6, 1.25): p.box((0, 0, z), (1.9, .08, .08), WOOD, layer=ROUGHW)
    for i in range(7): x = -.75 + i * .25; p.cyl((x, -.14, .02), (x, .02, 2.1), .017, tone(WOOD, 1.1), seg=7, layer=WOODL); p.tube([((x, .02, 2.1), .012, .03), ((x, .03, 2.2), .010, .045), ((x, .045, 2.42), .002, .003)], STEEL, 6); p.tube([((x, .016, 2.02), .05, .05), ((x, .02, 2.1), .015, .015)], RED, 7, layer=CLOTH)
@prop
def Trough(p):
    p.box((0, 0, .5), (2.4, .62, .07), WOOD, layer=ROUGHW); [p.box((0, e * .3, .66), (2.4, .06, .36), WOOD, layer=ROUGHW) for e in (-1, 1)]; [p.box((e * 1.18, 0, .66), (.06, .6, .36), WOOD, layer=ROUGHW) for e in (-1, 1)]; p.box((0, 0, .72), (2.25, .54, .02), C('3a4a4c'), layer=0, bev=0); [p.box((x, 0, .24), (.1, .55, .48), WOOD_D, layer=ROUGHW) for x in (-.9, .9)]; p.cyl((-1.5, -.7, 1.0), (1.5, -.7, 1.0), .05, WOOD, seg=8, layer=ROUGHW); [p.cyl((x, -.7, 0), (x, -.7, 1.1), .06, WOOD_D, seg=8, layer=ROUGHW) for x in (-1.35, 1.35)]
@prop
def Drum(p):
    for s in (-1, 1): p.box((s * .5, 0, .45), (.09, .8, .9), WOOD_R, (0, s * 6, 0), layer=WOODL)
    p.tube([((0, -.42, 1.25), .42, .42), ((0, -.2, 1.25), .53, .53), ((0, .2, 1.25), .53, .53), ((0, .42, 1.25), .42, .42)], C('9a2a1e'), 20, layer=PAINTW, caps=False, ang=80); [p.tube([((0, e * .42, 1.25), .43, .43), ((0, e * .435, 1.25), .42, .42)], C('cbb68a'), 20, layer=LEATH) for e in (-1, 1)]
@prop
def SackPile(p): [sacks(p, x, y, z, a) for x, y, z, a in ((0, 0, 0, 0), (1.0, .1, 0, 90), (.45, .3, .24, 45))]
@prop
def PotPlants(p): [plant(p, -.9 + i * .6, (i % 2) * .25, 0, RND.uniform(1.1, 1.7), [None, C('5f7a3a'), C('6a7a34')][i % 3]) for i in range(4)]
@prop
def Awning(p):
    """掛在牆邊的布棚"""
    [p.cyl((x, -1.9, 0), (x, -1.9, 2.3), .045, C('8a7348'), seg=8, layer=ROUGHW) for x in (-2.2, 0, 2.2)]; awning(p, -2.4, 2.4, 0, 2.9, 2.1, .55, *AWN[VAR % 4]); board(p, 3.6, .8, .74, -1.0); [basket(p, -1.4 + i * .7, -1.0, .78, .28, .2, VEG[(i + VAR) % 6], 14) for i in range(5)]
@prop
def Grave(p):
    for i, (x, h) in enumerate(((-1.4, .9), (0, 1.2), (1.5, .8))): p.box((x, 0, h / 2), (.55, .16, h), tone(STONE, .85), (RND.uniform(-6, 6), RND.uniform(-5, 5), 0), layer=8, bev=.04); p.ball((x, 1.0, 0), (.6, 1.0, .5), C('6a5a42'), 12, 8, layer=14)
@prop
def DrillPost(p):
    """練兵的草人"""
    p.cyl((0, 0, 0), (0, 0, 1.9), .06, WOOD, seg=8, layer=ROUGHW); p.cyl((-.6, 0, 1.4), (.6, 0, 1.4), .045, WOOD, seg=8, layer=ROUGHW); p.tube([((0, 0, .8), .16, .14), ((0, 0, 1.1), .23, .18), ((0, 0, 1.45), .2, .16), ((0, 0, 1.55), .08, .08)], C('b89a58'), 14, layer=THATCH, ang=80); p.ball((0, 0, 1.75), (.13, .14, .17), C('b89a58'), 12, 8, layer=THATCH); [p.tube([((0, 0, z), r, r * .82), ((0, 0, z + .04), r, r * .82)], C('6b5234'), 12, layer=CLOTH) for z, r in ((.95, .22), (1.25, .235))]


WALLS = {'House': [MOSSY, DAMAGED, 8], 'Hut': [CLAY] * 3, 'ShopA': [MOSSY, 8, BROKEN_P], 'QilouA': [MOSSY, 8, DAMAGED], 'QilouB': [BROKEN_P, 8, MOSSY], 'QilouC': [8, MOSSY, DAMAGED], 'Mansion': [8], 'JHouse': [8, MOSSY, 8], 'Tenshu': [MOSSY], 'Bunker': [8], 'Diaolou': [MOSSY], 'Barracks': [8], 'Yamen': [8], 'Yanglou': [8, MOSSY, 8]}
_mb = mat_id
def mat_id(col):
    h = '%02x%02x%02x' % tuple(int(round(c * 255)) for c in col[:3])
    if CUR in PROPS and h not in MAT_OF: return 8
    if CUR.startswith('Ruin') and h == '6f5447': return 7                          # 紅磚殘牆
    if CUR.startswith('Ruin') and h == 'a58a63': return 8
    return _mb(col)
def make(name):
    WALL[0] = WALLS.get(name, [CLAY if name.startswith(('RuinMud', 'RuinWallM', 'RuinLowM', 'Stupa')) else 8])[VAR % len(WALLS.get(name, [0]))]
    if name in PROPS:
        def f(): p = Part(name); PROPS[name](p); return [p]
        return f
    def f():
        random.seed(7); ps = MODELS[name](); x = globals().get('x_' + name)
        if x and LOD < 2: x(ps[0])
        return ps
    return f
