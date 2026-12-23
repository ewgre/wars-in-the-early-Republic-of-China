# 寫實畫風用的樹葉、臉部，以及玩家穿戴的裝備外觀。由 build_models.py 載入。
class Leaves(Part):
    """用貼圖面片組成的枝葉。quad: 0 闊葉 1 松枝 2 柳條 3 草叢"""

    def __init__(self, center):
        Part.__init__(self, "Leaves")
        self.mid, self.uv, self.n = Vector(center), [], []

    def card(self, c, u, v, col, quad):
        c, u, v = Vector(c), Vector(u) / 2, Vector(v) / 2
        o = len(self.v)
        pts = [c - u - v, c + u - v, c + u + v, c - u + v]
        self.v += pts
        self.f.append((o, o + 1, o + 2, o + 3))
        self.c.append(col)
        e = .006
        qx, qy = quad % 2 * .5, quad // 2 * .5
        self.uv += [(qx + e, qy + e), (qx + .5 - e, qy + e), (qx + .5 - e, qy + .5 - e), (qx + e, qy + .5 - e)]
        self.n += [((p - self.mid).normalized() + Vector((0, 0, .45))).normalized() for p in pts]


def shade(col, k):
    return (min(1, col[0] * k), min(1, col[1] * k), min(1, col[2] * k), 1.0)


def rand_dir(r):
    return Vector((r.gauss(0, 1), r.gauss(0, 1), r.gauss(0, 1))).normalized()


def broad(name, seed, h, rad, thick, cols, n=95):
    r = random.Random(seed)
    p = Part(name)
    lean = Vector((r.uniform(-.25, .25), r.uniform(-.25, .25), 0))
    p.tube([((0, 0, -.3), .34, .32), ((0, 0, .15), .25, .24), (lean * .4 + Vector((0, 0, h * .45)), .18, .18), (lean + Vector((0, 0, h)), .07, .07)], WOOD_D, 9)
    L = Leaves((lean.x, lean.y, h - .6))
    tips = []
    for i in range(9):
        a, q = i * 2.4, r.uniform(.5, .95)
        s = lean * q * .8 + Vector((0, 0, h * q))
        e = s + Vector((math.cos(a) * rad * r.uniform(.5, .8), math.sin(a) * rad * r.uniform(.5, .8), thick * r.uniform(.3, .9)))
        p.cyl(s, e, .065, WOOD_D, .02, 5)
        tips.append(e)
    for i in range(n):
        d = rand_dir(r)
        base = tips[i % 9]
        c = base + Vector((d.x * rad * .5, d.y * rad * .5, d.z * thick * .55))
        u = rand_dir(r)
        v = u.cross(rand_dir(r)).normalized()
        s = r.uniform(1.15, 1.75)
        k = .62 + .42 * max(0, min(1, (c.z - h + thick) / (2 * thick)))
        L.card(c, u * s, v * s, shade(cols[i % len(cols)], k), 0)
    return [p, L]


def head_mesh(h):
    """有額頭、眼窩、顴骨、下巴的頭部"""
    R = [(1.548, .030, .080, .000), (1.562, .049, .092, .045), (1.588, .061, .096, .068), (1.615, .069, .098, .085), (1.640, .074, .099, .094),
         (1.665, .077, .100, .100), (1.690, .079, .100, .104), (1.715, .079, .098, .105), (1.740, .076, .091, .101), (1.765, .066, .076, .088), (1.784, .044, .050, .060), (1.796, .012, .015, .018)]
    rows = []
    for a, b in zip(R, R[1:]):
        rows += [a, tuple((p + q) / 2 for p, q in zip(a, b))]
    rows.append(R[-1])
    seg, vs, fs = 26, [], []
    g = lambda d, s: math.exp(-(d / s) ** 2)
    for z, hw, f, b in rows:
        for k in range(seg):
            w = 2 * math.pi * k / seg
            c, s = math.cos(w), math.sin(w)
            x = hw * math.copysign(abs(c) ** .92, c)
            y = -.004 - (f * s if s > 0 else b * s)
            if s > 0:
                y += .010 * (g(x - .033, .016) + g(x + .033, .016)) * g(z - 1.671, .012)
                y -= .004 * g(z - 1.692, .008) * g(x, .055)
                y -= .008 * g(x, .02) * g(z - 1.566, .014)
            vs.append((x, y, z))
    n = len(rows)
    for i in range(n - 1):
        for k in range(seg):
            q = (k + 1) % seg
            fs.append((i * seg + k, i * seg + q, (i + 1) * seg + q, (i + 1) * seg + k))
    fs += [tuple(reversed(range(seg))), tuple((n - 1) * seg + k for k in range(seg))]
    h.add(vs, fs, SKIN)
    h.tube([((0, -.098, 1.694), .007, .007), ((0, -.113, 1.665), .008, .008), ((0, -.123, 1.644), .0125, .010), ((0, -.108, 1.633), .012, .007)], SKIN, 8)
    for s in (-1, 1):
        h.ball((s * .033, -.0805, 1.671), .0125, C("d9d4c8"), 10, 6)
        h.ball((s * .032, -.0885, 1.671), .0062, C("1f140e"), 8, 5)
        h.ball((s * .033, -.0815, 1.6795), (.0155, .0135, .006), SKIN_D, 8, 5)
        h.tube([((s * .014, -.1015, 1.692), .003, .003), ((s * .032, -.1, 1.698), .004, .005), ((s * .053, -.084, 1.693), .002, .003)], HAIR, 5)
        h.ball((s * .079, .006, 1.655), (.010, .020, .031), SKIN_D, 8, 6)
    h.ball((0, -.1015, 1.609), (.022, .0065, .0035), C("9c6250"), 8, 5)
    h.ball((0, -.1, 1.602), (.019, .0070, .0045), C("a86c58"), 8, 5)


# ---------------------------------------------------------------- 樹與作物
@model
def Pine():
    r = random.Random(5)
    p = Part("Pine")
    p.tube([((0, 0, -.3), .3, .3), ((0, 0, .2), .21, .21), ((.06, 0, 3), .15, .15), ((.03, .03, 8.2), .03, .03)], WOOD_D, 8)
    L = Leaves((0, 0, 3.2))
    for i in range(16):
        q = i / 15
        z = 1.5 + 6.2 * q
        ln = 2.5 * (1 - q) ** .85 + .35
        for k in range(6 if q < .8 else 4):
            a = i * 1.1 + k * math.pi * 2 / (6 if q < .8 else 4) + r.uniform(-.2, .2)
            d = Vector((math.cos(a), math.sin(a), r.uniform(-.42, -.2) + q * .5))
            u = d * ln * r.uniform(.9, 1.12)
            side = Vector((-math.sin(a), math.cos(a), r.uniform(-.35, .35))).normalized()
            L.card(Vector((.03, 0, z)) + u / 2, u, side * ln * .85, shade(C("4d6148") if (i + k) % 2 else C("56694a"), .72 + .4 * q), 1)
    return [p, L]


@model
def Tree():
    return broad("Tree", 11, 3.6, 2.2, 1.5, [C("707d45"), C("7d8850"), C("65743f")])


@model
def TreeB():
    return broad("TreeB", 23, 5.2, 2.0, 2.1, [C("6b7a48"), C("7f8a4c"), C("8a8648")], 110)


@model
def Willow():
    r = random.Random(9)
    p = Part("Willow")
    p.tube([((0, 0, -.3), .38, .36), ((.05, 0, .3), .27, .27), ((.15, 0, 1.8), .22, .22), ((-.1, 0, 3.9), .1, .1)], WOOD_D, 9)
    L = Leaves((0, 0, 3.6))
    for i in range(12):
        a = i * 2.4
        e = Vector((math.cos(a) * r.uniform(.8, 1.7), math.sin(a) * r.uniform(.8, 1.7), r.uniform(4.6, 5.4)))
        p.cyl((0, 0, 2.6 + i * .1), e, .06, WOOD_D, .02, 5)
    for i in range(54):
        a, d = i * 2.399, .5 + 1.7 * ((i * 7) % 11) / 11
        ln = r.uniform(2.2, 3.4)
        t = a + r.uniform(-.8, .8) + 1.57
        L.card((math.cos(a) * d, math.sin(a) * d, 5.4 - d * .35 - ln / 2), (math.cos(t) * 1.5, math.sin(t) * 1.5, 0), (math.cos(a) * .25, math.sin(a) * .25, ln), shade(C("8d9a58") if i % 2 else C("7d8b4e"), r.uniform(.75, 1.05)), 2)
    return [p, L]


@model
def Crop():
    r = random.Random(4)
    L = Leaves((0, 0, -2))
    for i in range(6):
        for k in range(5):
            x, y, a = -1.6 + i * .64 + r.uniform(-.1, .1), -1.5 + k * .75 + r.uniform(-.1, .1), r.uniform(0, 3.1)
            for q in (0, 1.57):
                L.card((x, y, .42), (math.cos(a + q) * .9, math.sin(a + q) * .9, 0), (0, 0, r.uniform(.8, 1)), shade(C("c4b25e") if (i + k) % 3 else C("a9a552"), r.uniform(.85, 1.1)), 3)
    return [L]


# ---------------------------------------------------------------- 裝備外觀：零件名稱就是骨架關節，會直接掛在人物身上
def bones(*names):
    piv = {"Torso": (0, 0, .95), "Head": (0, 0, 1.55), "ArmL": (.205, 0, 1.42), "ArmR": (-.205, 0, 1.42), "ForeL": (.235, 0, 1.14), "ForeR": (-.235, 0, 1.14),
           "ShinL": (.094, 0, .5), "ShinR": (-.094, 0, .5)}
    return [Part(n, piv[n]) for n in names]


def vest(t, col, bottom, low=.225, up=.02):
    t.tube([((0, 0, bottom), low, low * .82), ((0, 0, .98), .165 + up, .125 + up), ((0, 0, 1.1), .152 + up, .118 + up), ((0, -.01, 1.28), .19 + up, .137 + up),
            ((0, 0, 1.40), .19 + up, .124 + up), ((0, 0, 1.455), .135 + up, .10 + up), ((0, 0, 1.475), .10, .09)], col, 22)


def sleeves(ps, col, up, fore=True):
    for i, s in ((0, 1), (1, -1)):
        ps[i].ball((s * .2, 0, 1.4), (.062 + up, .066 + up, .064 + up), col, 12, 7)
        ps[i].tube([((s * .205, 0, 1.41), .056 + up, .062 + up), ((s * .235, 0, 1.13), .05 + up, .052 + up)], col, 12)
        if fore:
            ps[i + 2].ball((s * .235, 0, 1.14), .052 + up, col, 10, 6)
            ps[i + 2].tube([((s * .235, 0, 1.14), .051 + up, .052 + up), ((s * .245, -.01, .9), .046 + up, .046 + up)], col, 12)


@model
def GearHat():                                                                   # 沒戴帽子裝備時的呢帽
    h, = bones("Head")
    H = C("4a3a2c")
    h.tube([((0, 0, 1.735), .175, .2), ((0, 0, 1.75), .165, .19)], H, 22)
    h.tube([((0, 0, 1.745), .1, .117), ((0, .005, 1.82), .095, .11), ((0, .01, 1.86), .07, .09)], H, 18)
    h.tube([((0, 0, 1.75), .103, .12), ((0, 0, 1.775), .102, .119)], BLACK, 18)
    return [h]


@model
def Gear0():                                                                     # 斗笠
    h, = bones("Head")
    h.tube([((0, 0, 1.70), .32, .32), ((0, 0, 1.79), .16, .16), ((0, 0, 1.89), .015, .015)], C("c7a765"), 24)
    for s in (-1, 1):
        h.cyl((s * .085, -.02, 1.73), (s * .03, -.085, 1.555), .004, BLACK, seg=4)
    return [h]


@model
def Gear1():                                                                     # 牛皮帽
    h, = bones("Head")
    h.tube([((0, 0, 1.70), .1, .118), ((0, 0, 1.76), .104, .12), ((0, .005, 1.83), .075, .088), ((0, .005, 1.85), .02, .025)], LEATHER, 16)
    h.tube([((0, 0, 1.70), .112, .13), ((0, 0, 1.745), .114, .132)], C("8a6a48"), 16)
    for s in (-1, 1):
        h.box((s * .095, .02, 1.655), (.02, .09, .13), LEATHER, (0, s * -6, 0))
    return [h]


@model
def Gear2():                                                                     # 德式鋼盔
    h, = bones("Head")
    c = C("555b4e")
    h.tube([((0, .01, 1.665), .137, .158), ((0, .008, 1.69), .122, .142), ((0, .005, 1.73), .114, .134), ((0, .005, 1.79), .1, .118), ((0, .005, 1.835), .06, .075), ((0, .005, 1.85), .015, .02)], c, 20)
    for s in (-1, 1):
        h.cyl((s * .108, -.01, 1.75), (s * .13, -.01, 1.75), .012, IRON, seg=8)
        h.cyl((s * .085, -.02, 1.69), (s * .03, -.085, 1.553), .006, LEATHER, seg=5)
    return [h]


@model
def Gear3():                                                                     # 棉襖
    ps = bones("ArmL", "ArmR", "ForeL", "ForeR", "Torso")
    c = C("5e4a3c")
    vest(ps[4], c, .68, .235, .034)
    sleeves(ps, c, .018)
    for k in range(6):
        z = .78 + k * .115
        r = (.215, .205, .2, .19, .215, .226)[k]
        ps[4].tube([((0, 0, z), r + .008, r * .78 + .01), ((0, 0, z + .012), r + .008, r * .78 + .01)], C("4b3a2f"), 22)
    ps[4].tube([((0, 0, 1.46), .1, .1), ((0, 0, 1.53), .09, .09)], C("8d8371"), 14)
    return ps


@model
def Gear4():                                                                     # 牛皮甲
    t, a, b = bones("Torso", "ArmL", "ArmR")
    vest(t, C("6b4529"), .74, .225, .024)
    for k in range(4):
        t.tube([((0, 0, .78 + k * .06), .232 - k * .009, .19 - k * .008), ((0, 0, .8 + k * .06), .23 - k * .009, .188 - k * .008)], LEATHER, 22)
    for z in (1.08, 1.2, 1.32):
        t.box((0, -.168, z), (.11, .02, .025), LEATHER)
        t.box((0, -.18, z), (.03, .012, .034), IRON)
    for p, s in ((a, 1), (b, -1)):
        p.ball((s * .212, 0, 1.395), (.082, .09, .075), LEATHER, 12, 7)
    return [t, a, b]


@model
def Gear5():                                                                     # 護心鐵甲
    t, a, b = bones("Torso", "ArmL", "ArmR")
    vest(t, C("3a2c22"), .72, .228, .024)
    for r in range(6):                                                           # 甲片
        z = .76 + r * .09
        rx, ry = (.232, .222, .205, .194, .2, .213)[r], (.19, .178, .16, .15, .156, .163)[r]
        for k in range(20):
            w = 2 * math.pi * (k + r % 2 * .5) / 20
            t.box((rx * math.cos(w), ry * math.sin(w), z), (.012, .056, .085), C("7c8084"), (0, 0, math.degrees(math.atan2(math.sin(w) / ry, math.cos(w) / rx))))
    t.tube([((0, -.15, 1.29), .11, .11), ((0, -.182, 1.29), .1, .1), ((0, -.192, 1.29), .04, .04)], STEEL, 20)
    t.tube([((0, -.158, 1.29), .12, .12), ((0, -.172, 1.29), .118, .118)], GOLD, 20)
    for p, s in ((a, 1), (b, -1)):
        for k in range(3):
            p.ball((s * (.213 + k * .008), 0, 1.40 - k * .06), (.088 - k * .006, .096 - k * .006, .05), C("7c8084"), 12, 6)
    return [t, a, b]


@model
def Gear6():                                                                     # 防彈絲甲
    ps = bones("ArmL", "ArmR", "ForeL", "ForeR", "Torso")
    c = C("1f2733")
    vest(ps[4], c, .6, .238, .03)
    sleeves(ps, c, .012)
    t = ps[4]
    t.tube([((0, 0, 1.45), .098, .098), ((0, 0, 1.535), .082, .082)], c, 16)
    for z in (.61, 1.0):
        t.tube([((0, 0, z), .24 if z < .8 else .2, .197 if z < .8 else .16), ((0, 0, z + .025), .238 if z < .8 else .2, .195 if z < .8 else .16)], GOLD, 22)
    for k in range(5):
        t.box((0, -.172 + (.012 if k in (0, 1) else 0), 1.08 + k * .07), (.13, .016, .012), GOLD)
    return ps


def fore(col, draw):
    ps = bones("ForeL", "ForeR")
    for p, s in zip(ps, (1, -1)):
        draw(p, s, col)
    return ps


def glove(p, s, col, cuff=.93):
    p.tube([((s * .245, -.01, cuff), .054, .054), ((s * .246, -.012, .905), .036, .04), ((s * .247, -.015, .85), .03, .049), ((s * .247, -.02, .8), .025, .042)], col, 12)
    for j in range(4):
        p.cyl((s * .247, -.046 + j * .017, .81), (s * .237, -.046 + j * .017, .768), .0115, col, .0095, 6)
    p.box((s * .224, -.058, .862), (.027, .028, .07), col, (18, 0, 0))


@model
def Gear7():                                                                     # 布護腕
    def d(p, s, c):
        for k in range(6):
            z = .905 + k * .028
            p.tube([((s * (.2445 - k * .001), -.009, z), .049 + k * .001, .05 + k * .001), ((s * (.244 - k * .001), -.009, z + .023), .052 + k * .001, .052 + k * .001)], c if k % 2 else C("b5aa92"), 12)
    return fore(C("c9bfa8"), d)


@model
def Gear8():                                                                     # 皮手套
    return fore(C("4d3220"), lambda p, s, c: glove(p, s, c, .97))


@model
def Gear9():                                                                     # 鐵護手
    def d(p, s, c):
        glove(p, s, C("3a2a20"))
        for k in range(4):
            z = .92 + k * .05
            p.tube([((s * .244, -.009, z), .058 + k * .002, .058 + k * .002), ((s * .243, -.009, z + .044), .053 + k * .002, .053 + k * .002)], c, 14)
        p.box((s * .275, -.02, .86), (.012, .07, .075), c, (0, s * -4, 0))
    return fore(C("85898d"), d)


def feet(draw):
    ps = bones("ShinL", "ShinR")
    for p, s in zip(ps, (.094, -.094)):
        draw(p, s)
    return ps


def boot(p, x, col, top, wide):
    p.tube([((x, .004, top), wide, wide + .004), ((x, .012, .3), .062, .068), ((x, .004, .12), .05, .056), ((x, .01, .06), .052, .066)], col, 14)
    p.tube([((x, .068, .055), .048, .05), ((x, -.05, .05), .054, .048), ((x, -.155, .034), .041, .032), ((x, -.178, .03), .02, .02)], col, 12)
    p.box((x, -.045, .008), (.1, .25, .022), BLACK)


@model
def Gear10():                                                                    # 草鞋
    def d(p, x):
        st = C("b09458")
        p.box((x, -.045, .012), (.105, .27, .026), st)
        for y in (-.12, -.04, .03):
            p.tube([((x, y, .04), .055, .056), ((x, y + .022, .042), .055, .056)], st, 10)
        for k in range(4):
            p.tube([((x, .004, .1 + k * .05), .052 + k * .003, .058 + k * .003), ((x, .004, .118 + k * .05), .052 + k * .003, .058 + k * .003)], st, 10)
    return feet(d)


@model
def Gear11():                                                                    # 馬靴
    return feet(lambda p, x: boot(p, x, C("5a3722"), .46, .072))


@model
def Gear12():                                                                    # 軍靴加綁腿
    def d(p, x):
        boot(p, x, C("26211e"), .24, .063)
        for k in range(6):
            z = .235 + k * .037
            p.tube([((x, .008, z), .062, .067), ((x, .008, z + .03), .066, .071)], C("8b7f5e") if k % 2 else C("7a6f52"), 12)
    return feet(d)


@model
def Gear13():                                                                    # 平安符
    t, = bones("Torso")
    t.tube([((-.07, -.13, 1.43), .004, .004), ((0, -.19, 1.24), .004, .004), ((.07, -.13, 1.43), .004, .004)], RED, 5)
    t.box((0, -.2, 1.19), (.055, .016, .085), RED)
    t.box((0, -.21, 1.195), (.032, .008, .05), GOLD)
    t.cyl((0, -.2, 1.15), (0, -.2, 1.08), .008, RED, .014, 6)
    return [t]


@model
def Gear14():                                                                    # 子彈帶
    t, = bones("Torso")
    for i in range(26):
        w = 2 * math.pi * i / 26
        z = 1.2 - .2 * math.cos(w)
        rx, ry = (.232, .19) if z < 1.08 else (.226, .178)
        x, y = rx * math.cos(w), -ry * math.sin(w)
        t.box((x, y, z), (.022, .06, .055), LEATHER, (0, 0, math.degrees(math.atan2(y / ry, x / rx))))
        t.cyl((x * 1.07, y * 1.07, z - .03), (x * 1.07, y * 1.07, z + .035), .009, GOLD, .005, 6)
    return [t]


@model
def Gear15():                                                                    # 望遠鏡
    t, = bones("Torso")
    t.tube([((-.08, -.12, 1.44), .006, .006), ((-.05, -.19, 1.24), .006, .006)], LEATHER, 5)
    t.tube([((.08, -.12, 1.44), .006, .006), ((.05, -.19, 1.24), .006, .006)], LEATHER, 5)
    for s in (-1, 1):
        t.cyl((s * .034, -.215, 1.24), (s * .04, -.215, 1.12), .023, BLACK, .032, 12)
        t.cyl((s * .034, -.215, 1.265), (s * .034, -.215, 1.24), .026, IRON, seg=12)
    t.box((0, -.215, 1.2), (.05, .02, .04), IRON)
    return [t]


@model
def Armband():                                                                   # 臂章：顏色由遊戲依派系染色
    a, = bones("ArmL")
    a.tube([((.2185, 0, 1.30), .062, .067), ((.226, 0, 1.225), .06, .064)], C("ffffff"), 14)
    return [a]
