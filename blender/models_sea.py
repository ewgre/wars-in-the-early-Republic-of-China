# 出海用的帆船、碼頭，以及日本本島與台灣的日式建築
WHITE_J = C("cfc6b2")


@model
def Junk():
    """漁家大帆船：原點在水線，甲板高 1.2，長約 21 公尺"""
    p = Part("Junk")
    st = []                                                                      # (y, 半寬, 船底, 船舷)
    for i in range(13):
        k = i / 12
        y = -10.5 + 21 * k
        w = 3.2 * (1 - abs(2 * k - 1.06) ** 3.2) ** .6 if abs(2 * k - 1.06) < 1 else .5
        w = max(w, 1.0 if k < .5 else 2.0)
        lift = 1.5 * max(0, .3 - k) / .3 + 1.2 * max(0, k - .72) / .28
        st.append((y, w, -1.3 + lift * .7, 1.75 + lift))
    vs, fs = [], []
    for y, w, lo, hi in st:
        vs += [(-w, y, hi), (-w * .94, y, .4), (-w * .55, y, lo + .2), (0, y, lo), (w * .55, y, lo + .2), (w * .94, y, .4), (w, y, hi)]
    for i in range(12):
        for j in range(6):
            a = i * 7 + j
            fs.append((a, a + 1, a + 8, a + 7))
    fs.append(tuple(range(6, -1, -1)))
    fs.append(tuple(12 * 7 + j for j in range(7)))
    p.add(vs, fs, WOOD)
    p.add([(x * .93, y, z) for x, y, z in vs], [tuple(reversed(f)) for f in fs[:-2]], WOOD_D)
    for (y0, w0, _, h0), (y1, w1, _, h1) in zip(st, st[1:]):                       # 甲板與船舷壓條
        z0, z1 = max(1.2, h0 - .75), max(1.2, h1 - .75)
        p.add([(-w0 * .96, y0, z0), (w0 * .96, y0, z0), (w1 * .96, y1, z1), (-w1 * .96, y1, z1)], [(0, 1, 2, 3)], C("6b3f24"))
        for s in (-1, 1):
            p.cyl((s * w0, y0, h0), (s * w1, y1, h1), .11, WOOD_D, seg=6)
    for y in (-8.2, -3, 3.2, 8.2):
        p.box((0, y, 1.22), (3.6, .1, .06), WOOD_D)
    # 船尾艙棚
    for s in (-1, 1):
        for y in (6.0, 8.8):
            p.cyl((s * 1.75, y, 1.2), (s * 1.75, y, 4.0), .08, WOOD_D, seg=6)
    p.box((0, 7.4, 4.1), (4.1, 3.6, .14), C("a68d52"))
    p.box((0, 7.4, 4.25), (3.2, 3.7, .18), C("b39a5c"))
    p.lantern((0, 9.4, 3.5))
    # 桅杆與硬帆
    for y, h, w, c in ((-6.2, 9, 4.2, C("7c2f26")), (.2, 13, 6.4, C("7c2f26"))):
        p.cyl((0, y, 1), (0, y, h + 1.6), .17, WOOD, .09, 8)
        n = 6
        for i in range(n):
            z0, z1 = 3.6 + (h - 3.4) * i / n, 3.6 + (h - 3.4) * (i + 1) / n
            u0, u1 = 1 - .055 * i, 1 - .055 * (i + 1)
            b = .28
            q = [(-w * .32 * u0, y + .2, z0), (w * .68 * u0, y + .2, z0 + .1), (w * .68 * u1, y + .2, z1 + .1), (-w * .32 * u1, y + .2, z1)]
            m = [((q[0][0] + q[3][0]) / 2, y + .2 + b, (z0 + z1) / 2), ((q[1][0] + q[2][0]) / 2, y + .2 + b, (z0 + z1) / 2 + .1)]
            p.add([q[0], q[1], m[1], m[0], q[2], q[3]], [(0, 1, 2, 3), (3, 2, 4, 5), (3, 2, 1, 0), (5, 4, 2, 3)], c)
            p.cyl(q[0], q[1], .05, C("b39a5c"), seg=5)
        p.cyl(q[3], q[2], .07, WOOD_D, seg=5)
        for i in range(3):
            p.cyl((w * .68, y + .2, 4 + i * h * .25), (1.2, y + 5, 1.7), .02, C("a68d52"), seg=3)
    p.box((0, 10.7, .6), (.16, 1.0, 3.0), WOOD_D)                                    # 舵
    p.cyl((0, 10.5, 2.6), (0, 8.4, 2.9), .07, WOOD, seg=6)
    for x, y in ((-1.9, 4.4), (1.8, 4.8)):
        p.box((x, y, 1.6), (.8, .8, .8), WOOD)
    return [p]


@model
def Pier():
    """木碼頭：從原點往前伸 44 公尺，原點高度就是橋面"""
    p = Part("Pier")
    p.box((0, -22, -.14), (4.4, 44, .26), WOOD)
    for i in range(44):
        p.box((0, -.5 - i, .005), (4.6, .9, .05), C("6b3f24") if i % 3 else WOOD)
    for i in range(9):
        y = -1 - i * 5.3
        for s in (-1, 1):
            p.cyl((s * 2.15, y, -9), (s * 2.15, y, .75 if i % 2 == 0 else -.05), .17, WOOD_D, seg=7)
        p.box((0, y, -.42), (4.7, .22, .3), WOOD_D)
    for s in (-1, 1):
        p.box((s * 1.7, -41 + s, .3), (.7, .7, .7), WOOD)
    return [p]


@model
def Net():
    """曬漁網的木架"""
    p = Part("Net")
    for x in (-2.4, 0, 2.4):
        p.cyl((x, 0, 0), (x, 0, 2.3), .06, WOOD, seg=6)
    p.cyl((-2.6, 0, 2.2), (2.6, 0, 2.2), .05, WOOD, seg=5)
    for i in range(12):
        x = -2.4 + i * 4.8 / 11
        p.box((x, .04 * math.sin(i * 2), 1.45), (.03, .03, 1.5), C("a68d52"))
    for k in range(6):
        p.box((0, 0, .75 + k * .27), (4.8, .03, .03), C("a68d52"))
    p.box((1.5, .8, .3), (.9, .7, .6), WOOD)
    return [p]


@model
def Torii():
    """鳥居：柱距 9.4，車馬可以從中間過"""
    p = Part("Torii")
    red = C("9c2d24")
    for s in (-1, 1):
        p.cyl((s * 4.7, 0, 0), (s * 4.55, 0, 6.6), .3, red, .26, 12)
        p.cyl((s * 4.7, 0, 0), (s * 4.7, 0, .5), .42, STONE, seg=12)
    p.box((0, 0, 5.2), (10.4, .3, .42), red)
    p.box((0, 0, 5.85), (.6, .2, .9), WOOD_D)
    for i in range(12):
        x0, x1 = -6.2 + 12.4 * i / 12, -6.2 + 12.4 * (i + 1) / 12
        z = lambda x: 6.75 + .5 * (abs(x) / 6.2) ** 2.4
        p.box(((x0 + x1) / 2, 0, (z(x0) + z(x1)) / 2), (1.06, .5, .4), red, (0, -math.degrees(math.atan2(z(x1) - z(x0), x1 - x0)), 0))
        p.box(((x0 + x1) / 2, 0, (z(x0) + z(x1)) / 2 + .3), (1.06, .72, .2), BLACK, (0, -math.degrees(math.atan2(z(x1) - z(x0), x1 - x0)), 0))
    return [p]


def shoji(p, w, y, z, h, n):
    """和室拉門"""
    p.box((0, y, z + h / 2), (w, .1, h), GLASS)
    for i in range(n * 3 + 1):
        p.box((-w / 2 + w * i / (n * 3), y - .06, z + h / 2), (.12 if i % 3 == 0 else .04, .06, h), WOOD_D)
    for k in range(5):
        p.box((0, y - .06, z + h * k / 4), (w, .05, .05), WOOD_D)


@model
def JHouse():
    """和式民家：白牆木架、簷廊、紙門"""
    p = Part("JHouse")
    p.box((0, 0, .15), (8.4, 6.6, .7), STONE)
    p.box((0, .4, 1.9), (7.8, 5.0, 2.8), WHITE_J)
    p.box((0, -2.75, .5), (7.8, 1.3, .16), WOOD)
    shoji(p, 6.2, -2.14, .6, 2.1, 4)
    for x in (-3.9, -1.3, 1.3, 3.9):
        p.box((x, -3.2, 1.85), (.17, .17, 2.8), WOOD_D)
        p.box((x, 2.92, 1.9), (.17, .1, 2.8), WOOD_D)
    for s in (-1, 1):
        for y in (-2.0, .4, 2.8):
            p.box((s * 3.92, y, 1.9), (.1, .17, 2.8), WOOD_D)
        p.box((s * 3.92, .4, 1.9), (.1, 5, .14), WOOD_D)
    p.roof((0, 0, 3.3), 8, 6.0, 2.4, over=.7, lift=.12)
    return [p]


@model
def Tenshu():
    """天守閣：石垣上四層白牆，每層一圈瓦簷"""
    p = Part("Tenshu")
    p.box((0, 0, 1.6), (19, 16, 3.4), STONE, top=(.86, .84))
    for i in range(7):                                                           # 石階
        p.box((0, -8.9 + i * .42, .22 + i * .44), (3.2, 1.0, .5), BRICK_L)
    z, w, d = 3.2, 14.6, 11.6
    for f in range(4):
        h = 3.6 - f * .35
        p.box((0, 0, z + h / 2), (w, d, h), WHITE_J)
        p.box((0, 0, z + .35), (w + .1, d + .1, .7), WOOD_D)
        n = 5 - f
        for i in range(n):
            x = -w / 2 + w * (i + .5) / n
            for s in (-1, 1):
                p.window((x, s * (d / 2), z + h * .58), .9, .9, face=s)
        for i in range(max(2, n - 1)):
            y = -d / 2 + d * (i + .5) / max(2, n - 1)
            for s in (-1, 1):
                p.window((s * (w / 2), y, z + h * .58), .9, .9, face=s, axis="x")
        z += h
        if f == 3:
            p.roof((0, 0, z), w, d, 3.0, over=1.1, lift=.4)
            for s in (-1, 1):                                                    # 金鯱
                p.ball((s * (w / 2 + .5), 0, z + 3.7), (.3, .22, .6), GOLD, 8, 5)
            break
        o, q = 1.5, 1.35                                                         # 腰簷：四面斜瓦
        a = [(-w / 2 - o, -d / 2 - o, z - .1), (w / 2 + o, -d / 2 - o, z - .1), (w / 2 + o, d / 2 + o, z - .1), (-w / 2 - o, d / 2 + o, z - .1)]
        b = [(-w / 2 + q, -d / 2 + q, z + 1.1), (w / 2 - q, -d / 2 + q, z + 1.1), (w / 2 - q, d / 2 - q, z + 1.1), (-w / 2 + q, d / 2 - q, z + 1.1)]
        p.add(a + b, [(3, 2, 1, 0), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7), (4, 5, 6, 7)], TILE)
        for i in range(4):
            p.cyl(a[i], b[i], .13, TILE_D, seg=5)
            p.cyl(a[i], a[(i + 1) % 4], .12, TILE_D, seg=5)
        z += .9
        w, d = w - 2.7, d - 2.5
    p.box((0, -5.85, 4.5), (2.4, .2, 2.6), WOOD_R)
    return [p]
