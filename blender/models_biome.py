# 叢林、沙漠植物與戰場遺跡。由 build_models.py 載入。
class Fronds(Leaves):
    """用 jungle.bytes 圖集的葉片；strip 把一片長葉彎成好幾節。"""
    RECT = {"palm": (0, 0, .5, .25), "banana": (0, .25, .5, .5), "bamboo": (.5, 0, 1, .5), "fern": (0, .5, .5, 1), "scrub": (.5, .5, 1, 1)}

    def __init__(self, center):
        Leaves.__init__(self, center)
        self.name = "Fronds"

    def strip(self, pts, side, w, col, kind):
        x0, y0, x1, y1 = Fronds.RECT[kind]
        n, side = len(pts), Vector(side)
        rows = []
        for i, q in enumerate(pts):
            u = x0 + .004 + (x1 - x0 - .008) * i / (n - 1)
            rows.append([(Vector(q) + side * w / 2 * s, (u, v)) for s, v in ((-1, y0 + .003), (1, y1 - .003))])
        for a, b in zip(rows, rows[1:]):                                   # 每一節用自己的四個頂點，順序要和面一致
            o = len(self.v)
            for p, uv in (a[0], b[0], b[1], a[1]):
                self.v.append(p)
                self.uv.append(uv)
                self.n.append(((p - self.mid).normalized() * .5 + Vector((0, 0, 1))).normalized())
            self.f.append((o, o + 1, o + 2, o + 3))
            self.c.append(col)

def frond(L, base, a, ln, rise, drop, w, col, kind, seg=5):
    """從 base 朝方位角 a 伸出：先往上 rise，再垂下 drop"""
    d = Vector((math.cos(a), math.sin(a), 0))
    L.strip([Vector(base) + d * ln * (t - .18 * t * t) + Vector((0, 0, rise * math.sin(t * 1.9) - drop * t * t)) for t in [i / seg for i in range(seg + 1)]], (-math.sin(a), math.cos(a), 0), w, col, kind)


TRUNK, GREENW = C("6b5a44"), C("6f8a45")


@model
def Palm():
    r = random.Random(41)
    p = Part("Palm")
    p.tube([((.9 * (i / 9) ** 2, 0, -.3 + 7.2 * i / 9), .2 - .008 * i + (.03 if i % 2 else 0), .2 - .008 * i + (.03 if i % 2 else 0)) for i in range(10)], TRUNK, 9)
    top = (.9, 0, 6.85)
    L = Fronds((.9, 0, 5.6))
    for i in range(17):
        frond(L, top, i * 2.4 + r.uniform(-.15, .15), r.uniform(2.7, 3.4), [1.5, .9, .35][i % 3], [1.3, 1.9, 2.5][i % 3], 1.35, shade(C("6f8a48"), r.uniform(.8, 1.12)), "palm")
    for i in range(5):
        p.ball((.9 + .22 * math.cos(i * 1.26), .22 * math.sin(i * 1.26), 6.65), .13, C("5a3a22"), 7, 5)
    return [p, L]


@model
def Banana():
    r = random.Random(42)
    p = Part("Banana")
    L = Fronds((0, 0, .8))
    for q, (x, y, h) in enumerate(((0, 0, 1.9), (.7, .35, 1.4), (-.5, .55, 1.1))):
        p.tube([((x, y, -.2), .16, .16), ((x, y, h * .6), .12, .12), ((x, y, h), .06, .06)], GREENW, 8)
        for i in range(8 - q):
            frond(L, (x, y, h - .15), i * 2.4 + q, r.uniform(1.7, 2.4), r.uniform(.9, 1.6), r.uniform(.8, 1.7), .72, shade(C("7d9c4e"), r.uniform(.78, 1.15)), "banana", 4)
    return [p, L]


@model
def Bamboo():
    r = random.Random(43)
    p = Part("Bamboo")
    L = Fronds((0, 0, 4))
    for i in range(17):
        a, d = i * 2.4, .28 * math.sqrt(i)
        x, y, h, lean = math.cos(a) * d, math.sin(a) * d, r.uniform(5.5, 8.5), r.uniform(.5, 1.7)
        at = lambda t: (x + math.cos(a) * lean * t * t, y + math.sin(a) * lean * t * t, -.2 + h * t)
        p.tube([(at(t / 5), .055 - .007 * t, .055 - .007 * t) for t in range(6)], shade(C("8a9a4e"), r.uniform(.8, 1.1)), 6)
        for k in range(7):
            t = .38 + .62 * k / 6
            frond(L, at(t), r.uniform(0, 6.28), r.uniform(1.1, 1.7), .15, r.uniform(.4, .9), 1.15, shade(C("8fa052"), r.uniform(.75, 1.15)), "bamboo", 2)
    return [p, L]


@model
def Banyan():
    """榕樹：板根、氣根、寬大的樹冠"""
    ps = broad("Banyan", 44, 7.2, 4.6, 2.2, [C("4f6a34"), C("5c783c"), C("466030")], 170)
    p, L = ps
    r = random.Random(45)
    for i in range(5):
        a = i * 1.26
        p.poly([(math.cos(a) * .2, math.sin(a) * .2, .75), (math.cos(a) * .8, math.sin(a) * .8, -.15), (math.cos(a) * .2, math.sin(a) * .2, -.15)], (-math.sin(a) * .1, math.cos(a) * .1, 0), WOOD_D)
    for i in range(9):                                                     # 氣根大多懸在半空，不會擋路
        a, d = i * 2.4, r.uniform(.9, 2.2)
        p.cyl((math.cos(a) * d, math.sin(a) * d, r.uniform(5.6, 6.8)), (math.cos(a) * d * .95, math.sin(a) * d * .95, r.choice([-.1, r.uniform(2.8, 4), r.uniform(2.8, 4)])), .03, TRUNK, .022, 5)
    for i in range(16):                                                    # 垂掛的藤
        a, d, ln = i * 2.4 + 1, r.uniform(1.5, 4.2), r.uniform(2, 3.6)
        L.card((math.cos(a) * d, math.sin(a) * d, 6.4 - ln / 2), (-math.sin(a) * .9, math.cos(a) * .9, 0), (0, 0, ln), shade(C("5c783c"), r.uniform(.7, 1)), 2)
    return ps


@model
def DeadTree():
    r = random.Random(46)
    p = Part("DeadTree")
    W = C("8f8474")

    def limb(a, d, ln, rad, lv):
        b = a + d * ln
        p.tube([(a, rad, rad), ((a + b) / 2 + rand_dir(r) * ln * .07, rad * .8, rad * .8), (b, rad * .5, rad * .5)], W, 7 if lv < 2 else 4)
        if lv < 3:
            for _ in range(3 if lv < 2 else 2):
                limb(a + (b - a) * r.uniform(.5, .98), (d + rand_dir(r) * .85 + Vector((0, 0, .1))).normalized(), ln * r.uniform(.5, .7), rad * .5, lv + 1)
    limb(Vector((0, 0, -.3)), Vector((.18, .05, 1)).normalized(), 2.8, .27, 0)
    return [p]


@model
def Poplar():
    """胡楊：乾旱地區的金黃老樹"""
    return broad("Poplar", 47, 4.4, 2.0, 1.7, [C("b8963e"), C("c7a548"), C("a08a3c")], 95)


@model
def Yardang():
    """雅丹：風蝕成的土墩"""
    r = random.Random(48)
    p = Part("Yardang")
    for x, y, h, w in ((0, 0, 4.6, 2.0), (2.2, .8, 2.7, 1.5), (-1.9, -.7, 1.7, 1.4)):
        n = 9
        p.tube([((x + r.uniform(-.1, .1), y, -.5 + (h + .5) * i / n), w * (1.12 - .55 * i / n + (.14 if i % 2 else -.05)), w * .72 * (1.12 - .5 * i / n + (.14 if i % 2 else -.05))) for i in range(n + 1)], C("a58a63"), 9, lambda a, i: 1 + .1 * math.sin(a * 3 + i * .4) + .06 * math.sin(a * 7 + x))
    return [p]


# ---------------------------------------------------------------- 遺跡：牆由一段一段的磚柱組成，頂端崩成鋸齒
def broken(p, a, b, h, th, col, r, holes=(), low=.35, step=.45):
    """a、b 是牆的兩端 (x, y)；holes 是 (中心位置, 寬, 底, 頂)，low 是最矮剩幾成"""
    a, b = Vector((a[0], a[1], 0)), Vector((b[0], b[1], 0))
    ln = (b - a).length
    n = max(2, round(ln / step))
    d = (b - a) / n
    ang = math.degrees(math.atan2(d.y, d.x))
    ph, top = r.uniform(0, 6), h
    for i in range(n):
        s = (i + .5) * ln / n
        k = .5 + .5 * math.sin(s * .9 + ph) * math.cos(s * .37 + ph * 2)
        top = h * max(low, min(1, low + (1 - low) * (k * 1.25) + r.uniform(-.09, .09)))
        c = a + d * (i + .5)
        spans = [(-.4, top)]
        for hc, hw, z0, z1 in holes:
            if abs(s - hc) < hw / 2:
                spans = [(-.4, min(top, z0))] if z0 > .05 else []
                if top > z1 + .15:
                    spans.append((z1, top))
        for z0, z1 in spans:
            if z1 - z0 > .06:
                p.box((c.x, c.y, (z0 + z1) / 2), (ln / n + .012, th * r.uniform(.94, 1.04), z1 - z0), col, (0, 0, ang))


def debris(p, x, y, rad, n, cols, r, big=.34):
    for _ in range(n):
        a, d = r.uniform(0, 6.28), rad * math.sqrt(r.random())
        s = big * r.uniform(.4, 1.2)
        p.box((x + math.cos(a) * d, y + math.sin(a) * d, s * .3 + (rad - d) * .22), (s * 1.5, s, s * .8), r.choice(cols), (r.uniform(-30, 30), r.uniform(-30, 30), r.uniform(0, 180)))


def ruin_house(name, seed, wall, base, h, char=True):
    r = random.Random(seed)
    p = Part(name)
    w, d = 8.2, 6.6
    broken(p, (-w / 2, -d / 2), (w / 2, -d / 2), h, .38, wall, r, [(w / 2, 1.9, 0, 2.5), (1.5, 1.1, 1.05, 2.1), (w - 1.5, 1.1, 1.05, 2.1)], .42)
    broken(p, (-w / 2, d / 2), (w / 2, d / 2), h, .38, wall, r, [(w * .3, 2.1, 0, 2.4), (w * .72, 1.2, 1.05, 2.1)], .3)
    for s in (-1, 1):
        broken(p, (s * w / 2, -d / 2), (s * w / 2, d / 2), h * 1.12, .38, wall, r, [(d * .5, 1.2, 1.05, 2.1)], .34)
    broken(p, (-w / 2 + .2, .6), (-.7, .6), h * .7, .24, base, r, [], .3)
    if char:                                                                # 燒塌的樑
        for x0, y0, z0, x1, y1, z1 in ((-3.6, -2.6, 2.9, 1.4, 1.8, .1), (3.7, 2.4, 2.6, .8, -1.2, .1), (-3.4, 3.0, 2.4, -1.6, -1.6, .15)):
            p.cyl((x0, y0, z0), (x1, y1, z1), .11, BLACK, seg=6)
    debris(p, 2.6, 1.7, 1.1, 14, [wall, base], r)
    debris(p, -w / 2 - .5, 1, .9, 9, [wall, base], r)
    return [p]


ADOBE, ADOBE_D = C("a58a63"), C("8f7650")


@model
def RuinHouse():
    return ruin_house("RuinHouse", 51, BRICK, PLASTER, 3.5)


@model
def RuinHouseB():
    return ruin_house("RuinHouseB", 52, C("6f5447"), PLASTER, 4.3)


@model
def RuinMud():
    return ruin_house("RuinMud", 53, ADOBE, ADOBE, 3.0, False)


def ruin_wall(name, seed, col, ln, h, low, hole, th=.42):
    r = random.Random(seed)
    p = Part(name)
    broken(p, (-ln / 2, 0), (ln / 2, 0), h, th, col, r, hole, low)
    debris(p, ln * .32, -.6, .8, 8, [col], r)
    debris(p, -ln * .3, .6, .6, 5, [col], r)
    return [p]


@model
def RuinWall():
    return ruin_wall("RuinWall", 54, STONE, 7.5, 3.8, .3, [(2, 1.2, 1.1, 2.2), (5.6, 1.7, 0, 2.6)])


@model
def RuinWallM():
    return ruin_wall("RuinWallM", 55, ADOBE, 8, 3.2, .3, [(2.4, 1.2, 1.1, 2.0)], .6)


@model
def RuinLow():
    """齊胸矮牆：剛好可以蹲在後面、從上面開槍"""
    return ruin_wall("RuinLow", 56, BRICK_L, 4, 1.12, .84, [])


@model
def RuinLowM():
    return ruin_wall("RuinLowM", 57, ADOBE, 4, 1.12, .84, [], .55)


@model
def Rubble():
    r = random.Random(58)
    p = Part("Rubble")
    p.tube([((0, 0, -.3), 2.0, 1.3), ((.1, 0, .35), 1.45, .95), ((.1, .05, .8), .7, .45), ((.1, 0, .98), .15, .1)], C("8a857a"), 9, lambda a, i: 1 + .12 * math.sin(a * 5 + i))
    debris(p, 0, 0, 1.7, 40, [BRICK, BRICK_L, STONE, PLASTER], r, .36)
    p.cyl((-1.7, .3, .2), (1.2, -.5, 1.35), .09, WOOD_D, seg=6)
    return [p]


@model
def RuinColumn():
    r = random.Random(59)
    p = Part("RuinColumn")
    p.box((0, 0, .1), (1.5, 1.5, .7), STONE)
    p.box((0, 0, .5), (1.25, 1.25, .25), BRICK_L)
    p.tube([((0, 0, .6), .42, .42), ((0, 0, 2.6), .38, .38), ((.03, 0, 3.6), .37, .37), ((.12, .05, 3.95), .22, .26)], C("8e2f24"), 14)
    p.tube([((1.1, -.9, .32), .36, .36), ((2.7, -1.6, .34), .36, .36)], C("8e2f24"), 12)
    debris(p, .8, .8, .7, 7, [STONE, BRICK_L], r, .28)
    return [p]


@model
def RuinArch():
    """殘存的石門：兩座門墩和半道拱"""
    r = random.Random(60)
    p = Part("RuinArch")
    for s in (-1, 1):
        broken(p, (s * 1.7, -.7), (s * 4.3, -.7), 5.2, .6, STONE, r, [], .62)
        broken(p, (s * 1.7, .7), (s * 4.3, .7), 5.2, .6, STONE, r, [], .55)
        broken(p, (s * 1.95, -.7), (s * 1.95, .7), 4.6, .5, BRICK_L, r, [], .9)
        broken(p, (s * 4.1, -.7), (s * 4.1, .7), 4.2, .5, BRICK_L, r, [], .7)
    for i in range(9):
        a = math.pi * (i + .5) / 11
        p.box((-1.85 * math.cos(a), 0, 3.4 + 1.5 * math.sin(a)), (.62, 1.9, .5), STONE if i % 2 else BRICK_L, (0, -90 + math.degrees(a), 0))
    debris(p, 1.5, -1.7, 1.2, 14, [STONE, BRICK_L], r, .45)
    return [p]


@model
def Stupa():
    """傾頹的磚塔，塔頂已經崩掉"""
    r = random.Random(61)
    p = Part("Stupa")
    z, w = -.3, 2.5
    for i in range(5):
        h = 2.0 - i * .16
        p.tube([((0, 0, z), w, w), ((0, 0, z + h), w * .93, w * .93)], ADOBE if i % 2 == 0 else ADOBE_D, 8)
        if i < 4:
            p.tube([((0, 0, z + h), w * 1.02, w * 1.02), ((0, 0, z + h + .12), w * 1.16, w * 1.16), ((0, 0, z + h + .3), w * .9, w * .9)], C("95928a"), 8)
            for k in range(4):
                a = k * math.pi / 2 + math.pi / 8 * (i % 2)
                p.box((math.cos(a) * w * .9, math.sin(a) * w * .9, z + h * .5), (.35, .62, .95), BLACK, (0, 0, math.degrees(a)))
        z += h + .25
        w *= .85
    broken(p, (-w, 0), (w, 0), 1.2, w, ADOBE_D, r, [], .2)
    for q in p.v[-8 * 6:]:
        pass
    debris(p, 2.8, .6, 1.4, 20, [ADOBE, ADOBE_D, BRICK_L], r, .4)
    return [p]