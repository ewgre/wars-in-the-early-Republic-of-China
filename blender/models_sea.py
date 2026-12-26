# 出海用的帆船、碼頭，以及日本本島與台灣的日式建築
WHITE_J = C("cfc6b2")


@model
def Junk():
    """漁家大帆船：原點在水線，甲板高 1.2，長約 21 公尺。
    船身、甲板、帆都做成有厚度的封閉形狀：單片薄面會被 recalc_face_normals 翻面，遊戲裡就會破圖"""
    p = Part("Junk")
    st = []                                                                      # (y, 半寬, 船底, 船舷, 甲板)
    for i in range(13):
        k = i / 12
        y = -10.5 + 21 * k
        w = 3.2 * (1 - abs(2 * k - 1.06) ** 3.2) ** .6 if abs(2 * k - 1.06) < 1 else .5
        w = max(w, 1.0 if k < .5 else 2.0)
        lift = 1.5 * max(0, .3 - k) / .3 + 1.2 * max(0, k - .72) / .28
        st.append((y, w, -1.3 + lift * .7, 1.75 + lift, max(1.2, 1.0 + lift)))
    deck = lambda y: next(a[4] + (b[4] - a[4]) * (y - a[0]) / (b[0] - a[0]) for a, b in zip(st, st[1:]) if y <= b[0])
    vs, fs = [], []
    for y, w, lo, hi, d in st:                                                    # 一圈 11 點：外殼 7 點，船舷內側和甲板 4 點
        vs += [(-w, y, hi), (-w * .94, y, .4), (-w * .55, y, lo + .2), (0, y, lo), (w * .55, y, lo + .2), (w * .94, y, .4), (w, y, hi),
               (w - .16, y, hi), (w - .2, y, d), (-w + .2, y, d), (-w + .16, y, hi)]
    for i in range(12):
        for j in range(11):
            a, b = i * 11 + j, i * 11 + (j + 1) % 11
            fs.append((a, b, b + 11, a + 11))
    fs += [tuple(range(10, -1, -1)), tuple(12 * 11 + j for j in range(11))]
    o = len(p.c)
    p.add(vs, fs, WOOD)
    for i in range(12):
        p.c[o + i * 11 + 7] = p.c[o + i * 11 + 9] = WOOD_D
        p.c[o + i * 11 + 8] = C("6b3f24")
    for s in (-1, 1):                                                              # 船舷壓條、船頭船尾的擋板
        p.tube([((s * (w - .08), y, hi), .13, .1) for y, w, _, hi, _ in st], WOOD_D, 6)
        y, w, _, hi, d = st[0 if s < 0 else -1]
        p.box((0, y + s * .02, (hi + d) / 2 - .05), (w * 2 - .04, .2, hi - d + .3), WOOD)
        p.box((0, y + s * .02, hi + .12), (w * 2 + .1, .3, .12), WOOD_D)
    for y in (-8.2, -3, 3.2):
        p.box((0, y, deck(y) + .02), (3.0, .1, .08), WOOD_D)
    # 船尾艙棚
    for s in (-1, 1):
        for y in (6.0, 8.8):
            p.cyl((s * 1.75, y, deck(y) - .05), (s * 1.75, y, 4.05), .08, WOOD_D, seg=6)
    p.box((0, 7.4, 4.1), (4.1, 3.6, .14), C("a68d52"))
    p.box((0, 7.4, 4.25), (3.2, 3.7, .18), C("b39a5c"))
    p.lantern((0, 9.0, 3.5))
    # 桅杆與硬帆
    for y, h, w in ((-6.2, 9, 4.2), (.2, 13, 6.4)):
        p.cyl((0, y, deck(y) - .1), (0, y, h + 1.6), .17, WOOD, .09, 8)
        n, z0, z1 = 6, 3.6, h + .2
        H = (z1 - z0) / n
        edge = lambda t: (-w * .32 * (1 - .33 * t), w * .68 * (1 - .33 * t))       # 帆越高越窄
        vs, fs = [], []
        for i in range(2 * n + 1):                                                 # 每格中間往後鼓
            t = i / (2 * n)
            a, b = edge(t)
            z, q = z0 + (z1 - z0) * t, y + .2 + (.17 * H if i % 2 else 0)
            vs += [(a, q, z), (b, q, z + .1), (b, q + .06, z + .1), (a, q + .06, z)]
        for i in range(2 * n):
            for j in range(4):
                a, b = i * 4 + j, i * 4 + (j + 1) % 4
                fs.append((a, b, b + 4, a + 4))
        fs += [(3, 2, 1, 0), tuple(8 * n + j for j in range(4))]
        p.add(vs, fs, C("7c2f26"))
        for i in range(n + 1):
            a, b = edge(i / n)
            z = z0 + (z1 - z0) * i / n
            p.cyl((a - .08, y + .23, z), (b + .08, y + .23, z + .1), .08 if i in (0, n) else .065, WOOD_D if i in (0, n) else C("b39a5c"), seg=6)
        for i in range(1, 4):                                                      # 帆索：從竹條的末端拉到甲板
            p.cyl((edge(i / n)[1] + .05, y + .23, z0 + H * i + .1), (1.2, y + 4.4, deck(y + 4.4)), .025, C("a68d52"), seg=4)
    p.box((0, 10.75, .6), (.16, 1.0, 3.0), WOOD_D)                                   # 舵
    p.cyl((0, 10.7, 3.3), (0, 8.6, 3.0), .07, WOOD, seg=6)
    p.cyl((0, 10.75, 2.0), (0, 10.75, 3.36), .09, WOOD, seg=6)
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
