# 戰車、反坦克砲、手榴彈、地雷、地刺。由 build_models.py 載入。前方是 -Y。
TGREEN, TBROWN, TIRON = C("4f5337"), C("6b5637"), C("2c2b2a")


@model
def Tank():
    """參考 1930 年代的日本中戰車：短車身、圓砲塔、短管砲；不放任何旗幟標誌"""
    r = random.Random(61)
    b = Part("Body")
    b.box((0, .1, .95), (1.5, 4.5, .75), TGREEN)
    b.box((0, -1.9, 1.05), (1.5, .9, .6), TGREEN, (28, 0, 0))
    b.box((0, .25, 1.45), (2.05, 3.0, .42), TGREEN, top=(.86, .9))
    b.box((0, 1.95, 1.3), (1.5, .8, .4), TBROWN)
    for x in (-.45, 0, .45):
        b.box((x, 1.95, 1.52), (.28, .6, .05), TIRON)
    b.box((.5, -1.35, 1.5), (.42, .12, .18), TIRON)                       # 駕駛員觀察窗
    b.cyl((-.55, -1.3, 1.45), (-.55, -1.85, 1.45), .05, TIRON, seg=8)      # 車首機槍
    for s in (-1, 1):
        x = s * 1.05
        b.box((x, .1, 1.3), (.5, 4.7, .06), TGREEN)                       # 擋泥板
        pts = [(-2.25, .75), (-1.95, .32), (-1.6, .06), (1.6, .06), (2.05, .32), (2.3, .8), (2.05, 1.12), (-2.0, 1.12)]
        n = len(pts)
        for i in range(n):                                                # 一片片的履帶板
            (y0, z0), (y1, z1) = pts[i], pts[(i + 1) % n]
            ln = math.hypot(y1 - y0, z1 - z0)
            k = max(1, round(ln / .19))
            for j in range(k):
                t = (j + .5) / k
                b.box((x, y0 + (y1 - y0) * t, z0 + (z1 - z0) * t), (.4, ln / k * .82, .07), TIRON, (math.degrees(math.atan2(z1 - z0, y1 - y0)), 0, 0))
        for y in (-1.25, -.62, 0, .62, 1.25):
            b.cyl((x - .13, y, .4), (x + .13, y, .4), .29, TBROWN, seg=12)
            b.cyl((x + s * .13, y, .4), (x + s * .17, y, .4), .1, TIRON, seg=8)
        for y, z in ((-1.95, .72), (1.98, .74)):
            b.cyl((x - .13, y, z), (x + .13, y, z), .33, TIRON, seg=12)
        b.box((s * 1.2, 1.2, 1.42), (.24, .8, .2), TBROWN)
    for i in range(16):
        b.ball((r.uniform(-.7, .7), -1.72, 1.2 + r.uniform(-.15, .2)), .025, TIRON, 5, 3)
    t = Part("Turret", (0, -.1, 1.68))
    t.tube([((0, -.1, 1.64), .82, .82), ((0, -.1, 1.72), .82, .82), ((0, -.12, 2.18), .68, .72), ((0, -.12, 2.24), .5, .55)], TGREEN, 16)
    t.cyl((.22, .15, 2.2), (.22, .15, 2.42), .26, TBROWN, seg=12)
    t.box((0, -.82, 1.95), (.5, .28, .34), TGREEN)
    t.cyl((0, .55, 1.95), (0, .95, 1.95), .05, TIRON, seg=8)
    for i in range(12):
        a = 2 * math.pi * i / 12
        t.ball((.79 * math.cos(a), -.1 + .79 * math.sin(a), 1.78), .022, TIRON, 5, 3)
    g = Part("Barrel", (0, -.85, 1.95))
    g.cyl((0, -.85, 1.95), (0, -2.1, 1.95), .075, TIRON, .06, seg=12)
    g.cyl((0, -.85, 1.95), (0, -1.2, 1.95), .12, TGREEN, seg=12)
    return [b, t, g] + [wheel(n, x, y, .2, .08) for n, x, y in (("WheelFL", .85, -1.6), ("WheelFR", -.85, -1.6), ("WheelBL", .85, 1.6), ("WheelBR", -.85, 1.6))]


@model
def AtGun():
    g = C("5b6048")
    b = Part("AtGun")
    b.box((0, -.25, .85), (1.5, .05, .8), g, (-8, 0, 0))
    b.box((0, -.2, .42), (.9, .05, .25), g)
    b.cyl((0, .1, .85), (0, -1.75, .9), .045, TIRON, .036, seg=10)
    b.cyl((0, -1.75, .9), (0, -1.88, .9), .06, TIRON, seg=10)
    b.box((0, .15, .84), (.18, .6, .2), g)
    b.cyl((-.75, 0, .4), (.75, 0, .4), .045, TIRON, seg=8)
    for s in (-1, 1):
        b.cyl((s * .68, 0, .4), (s * .8, 0, .4), .4, BLACK, seg=16)
        b.cyl((s * .8, 0, .4), (s * .83, 0, .4), .24, g, seg=12)
        b.cyl((s * .15, .15, .42), (s * .62, 2.0, .12), .05, g, seg=8)
        b.box((s * .64, 2.05, .1), (.3, .08, .24), TIRON)
    b.box((1.25, 1.1, .16), (.7, .4, .3), WOOD)
    return [b]


@model
def Grenade():
    """木柄手榴彈"""
    p = Part("Grenade")
    p.cyl((0, 0, -.12), (0, 0, .1), .014, WOOD, seg=8)
    p.cyl((0, 0, .1), (0, 0, .2), .034, TIRON, seg=10)
    return [p]


@model
def AtGrenade():
    p = Part("AtGrenade")
    p.cyl((0, 0, -.14), (0, 0, .08), .016, WOOD, seg=8)
    for i in range(6):
        a = math.pi * i / 3
        p.cyl((.045 * math.cos(a), .045 * math.sin(a), .07), (.045 * math.cos(a), .045 * math.sin(a), .19), .026, TIRON, seg=8)
    p.cyl((0, 0, .05), (0, 0, .22), .032, C("4a4a3a"), seg=8)
    return [p]


@model
def AtMine():
    p = Part("AtMine")
    p.cyl((0, 0, 0), (0, 0, .07), .2, C("4b4a36"), .17, seg=16)
    p.cyl((0, 0, .07), (0, 0, .1), .08, TIRON, seg=12)
    return [p]


@model
def Satchel():
    p = Part("Satchel")
    p.box((0, 0, .14), (.34, .2, .28), C("8d7a52"))
    p.box((0, -.11, .18), (.3, .02, .14), C("77653f"))
    p.cyl((0, 0, .28), (.05, 0, .42), .012, C("c9b98f"), seg=6)
    return [p]


@model
def MineMound():
    p = Part("MineMound")
    p.cyl((0, 0, -.05), (0, 0, .05), .3, C("6d5a40"), .17, seg=10)
    p.cyl((0, 0, .04), (0, 0, .1), .035, TIRON, seg=6)
    return [p]


@model
def Spikes():
    """一排削尖的木樁地刺，尖端朝 -Y（城外）"""
    r = random.Random(62)
    p = Part("Spikes")
    p.box((0, .1, .08), (4.1, .16, .16), WOOD_D)
    for i in range(13):
        x = -1.95 + .325 * i + r.uniform(-.05, .05)
        h = r.uniform(.85, 1.1)
        y = -.55 - r.uniform(0, .15)
        p.cyl((x, .18, .02), (x + r.uniform(-.05, .05), y * .75, h * .75), .05, WOOD, .045, seg=7)
        p.cyl((x, y * .75, h * .75), (x, y, h), .045, C("c6a877"), .004, seg=7)
    return [p]

@model
def Ladder():
    """攻城木梯：立著，梯腳在原點，長 8 公尺；兩根原木、一格一格的橫檔用麻繩綁住，頂端有鐵鉤"""
    r = random.Random(71)
    p = Part("Ladder")
    for s in (-1, 1):
        pts = [((s * (.34 - .04 * i / 8) + r.uniform(-.012, .012), r.uniform(-.012, .012), i), .058 - .002 * i, .058 - .002 * i) for i in range(9)]
        p.tube(pts, WOOD, seg=10)
        p.cyl((s * .3, 0, 7.85), (s * .3, .34, 7.95), .022, TIRON, seg=8)
        p.cyl((s * .3, .34, 7.95), (s * .3, .36, 7.6), .02, TIRON, .008, seg=8)
        p.cyl((s * .34, 0, -.02), (s * .34, 0, .14), .066, TIRON, seg=10)
    for i in range(22):
        z = .34 + i * .345
        w = .43 - .04 * z / 8
        p.cyl((-w, -.02, z + r.uniform(-.015, .015)), (w, -.02, z + r.uniform(-.015, .015)), .027, C("8f6a45"), seg=8)
        for s in (-1, 1):
            p.cyl((s * (w - .1), -.01, z - .035), (s * (w - .1), -.01, z + .035), .068, C("b9a47c"), seg=8)
    return [p]


@model
def Mantlet():
    """攻城用的活動木盾：厚木板拼成，中間有射口，後面兩根撐腳和一對木輪；正面朝 -Y"""
    r = random.Random(72)
    p = Part("Mantlet")
    for i in range(9):
        x = -1.2 + .3 * i
        h = 1.75 + r.uniform(-.09, .07)
        lo = .12 + r.uniform(0, .04)
        col = C(r.choice(["6f4d31", "7a5637", "644429", "80603f"]))
        if i in (3, 5):
            p.box((x, -.02 - .1 * .5, (lo + 1.12) / 2), (.285, .09, 1.12 - lo), col, (-6, 0, 0))
            p.box((x, -.1, (1.42 + h) / 2), (.285, .09, h - 1.42), col, (-6, 0, 0))
        else:
            p.box((x, -.06, (lo + h) / 2), (.285, .09, h - lo), col, (-6, 0, 0))
    for z in (.42, 1.02, 1.58):
        p.box((0, .02 - .1 * z * .4, z), (2.66, .07, .13), WOOD_D, (-6, 0, 0))
    for s in (-1, 1):
        p.cyl((s * .85, -.02, 1.5), (s * .85, 1.05, .05), .05, WOOD, seg=8)
        p.cyl((s * .85, .0, .3), (s * .85, .92, .22), .04, WOOD_D, seg=8)
        p.cyl((s * 1.36, .12, .3), (s * 1.46, .12, .3), .3, WOOD, seg=18)
        p.cyl((s * 1.33, .12, .3), (s * 1.49, .12, .3), .07, TIRON, seg=10)
    p.cyl((-1.5, .12, .3), (1.5, .12, .3), .035, TIRON, seg=8)
    return [p]


@model
def Berm():
    """臨時挖的土堆：人蹲在後面剛好擋住；正面朝 -Y"""
    r = random.Random(73)
    p = Part("Berm")
    n, m = 18, 9
    vs, fs = [], []
    for i in range(n + 1):
        for j in range(m + 1):
            u, v = i / n * 2 - 1, j / m * 2 - 1
            h = 1.28 * max(0, 1 - abs(u) ** 3.2) * max(0, 1 - v * v) ** .8 * (1 + r.uniform(-.09, .09))
            vs.append((u * 2.6 + r.uniform(-.05, .05), v * 1.25 + r.uniform(-.04, .04), h - .06))
    for i in range(n):
        for j in range(m):
            a = i * (m + 1) + j
            fs.append((a, a + m + 1, a + m + 2, a + 1))
    p.add(vs, fs, C("6b573d"))
    for i in range(22):
        x, y = r.uniform(-2.1, 2.1), r.uniform(-1.05, 1.0)
        h = 1.28 * (1 - abs(x / 2.6) ** 3.2) * (1 - (y / 1.25) ** 2) ** .8 - .06
        k = r.uniform(.05, .11)
        p.box((x, y, h - k * .2), (k * 2.2, k * 1.7, k * 1.3), C(r.choice(["7b6748", "5d4b35", "75634a"])), (r.uniform(-40, 40), r.uniform(-40, 40), r.uniform(0, 180)), top=(.6, .7))
    return [p]


@model
def Flamer():
    p = Part("Flamer")
    p.cyl((0, .22, -.02), (0, -.62, .02), .022, TIRON, seg=8)
    p.box((0, .1, -.08), (.03, .05, .13), WOOD, (-12, 0, 0))
    p.box((0, -.25, -.06), (.03, .05, .11), WOOD)
    p.cyl((0, -.62, .02), (0, -.78, .025), .036, TIRON, .026, seg=10)
    p.cyl((0, .2, -.02), (0, .42, -.16), .018, BLACK, seg=6)
    return [p]


@model
def FuelTank():
    p = Part("FuelTank")
    for s in (-1, 1):
        p.cyl((s * .11, 0, .02), (s * .11, 0, .5), .1, TGREEN, seg=12)
        p.ball((s * .11, 0, .5), .1, TGREEN, 12, 6)
    p.cyl((0, .1, .08), (0, .1, .42), .05, C("8a3326"), seg=10)
    p.box((0, .02, .27), (.36, .05, .04), TIRON)
    return [p]


@model
def Launcher():
    p = Part("Launcher")
    p.cyl((0, -.02, .03), (0, -.58, .03), .042, TIRON, seg=14)
    p.cyl((0, -.54, .03), (0, -.62, .03), .05, BLACK, seg=14)
    p.cyl((0, .1, .0), (0, -.1, .0), .085, TIRON, seg=16)
    for i in range(6):
        a = i * math.pi / 3
        p.cyl((math.cos(a) * .055, -.105, math.sin(a) * .055), (math.cos(a) * .055, -.11, math.sin(a) * .055), .02, C("b08a3a"), seg=8)
    p.box((0, .02, -.12), (.035, .06, .15), WOOD, (-14, 0, 0))
    p.box((0, -.3, -.04), (.05, .2, .06), WOOD)
    p.box((0, .3, -.03), (.045, .36, .1), WOOD, (8, 0, 0))
    p.box((0, .49, -.06), (.05, .03, .14), BLACK, (8, 0, 0))
    p.box((0, -.5, .09), (.012, .03, .05), C("b08a3a"))
    return [p]