# 日本、朝鮮、台灣城裡的建築。不用亂數，放在最後面載入，其他模型的樣子不會變。
JADE, WHITE_T, NAVY_C = C("4f6a55"), C("cfc6b2"), C("2f3f5a")
RBRICK = C("8a4636")


def skirt(p, w, d, z, out, inn, h, col=TILE, rib=TILE_D):
    """腰簷：四面斜瓦，中間是平的"""
    a = [(-w / 2 - out, -d / 2 - out, z), (w / 2 + out, -d / 2 - out, z), (w / 2 + out, d / 2 + out, z), (-w / 2 - out, d / 2 + out, z)]
    b = [(-w / 2 + inn, -d / 2 + inn, z + h), (w / 2 - inn, -d / 2 + inn, z + h), (w / 2 - inn, d / 2 - inn, z + h), (-w / 2 + inn, d / 2 - inn, z + h)]
    p.add(a + b, [(3, 2, 1, 0), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7), (4, 5, 6, 7)], col)
    for i in range(4):
        p.cyl(a[i], b[i], .13, rib, seg=5)
        p.cyl(a[i], a[(i + 1) % 4], .11, rib, seg=5)


def irimoya(p, w, d, z, h, out=1.3, lift=.4, col=TILE):
    """歇山頂：下面一圈斜瓦，上面再一個人字頂"""
    k = min(w, d) * .2
    skirt(p, w, d, z, out, k, h * .42, col)
    p.roof((0, 0, z + h * .4), w - 2 * k - .2, d - 2 * k - .2, h * .62, col, over=.55, lift=lift)


def lattice(p, x, y, z, w, h, n, back=None):
    """直條木格子窗"""
    p.box((x, y + .05, z + h / 2), (w, .08, h), back or GLASS)
    for i in range(n + 1):
        p.box((x - w / 2 + w * i / n, y - .04, z + h / 2), (.07, .08, h), WOOD_D)
    for e in (0, 1):
        p.box((x, y - .04, z + h * e), (w + .1, .12, .1), WOOD_D)


@model
def Machiya():
    """町屋：臨街兩層木造店鋪，格子窗、布簾、小腰簷"""
    p = Part("Machiya")
    p.box((0, .1, .12), (8.3, 7.8, .5), STONE)
    p.box((0, .5, 1.75), (8.1, 6.6, 2.9), WOOD_D)
    lattice(p, -2.35, -2.9, .5, 3.0, 2.15, 12)
    lattice(p, 2.75, -2.9, .5, 2.3, 2.15, 9)
    p.box((.4, -2.84, 1.55), (1.7, .1, 2.3), C("2a211b"))
    for i in range(4):
        p.box((-.25 + i * .43, -3.05, 2.25), (.4, .04, .8), NAVY_C)
    p.cyl((-.6, -3.05, 2.68), (1.4, -3.05, 2.68), .03, C("a68d52"), seg=5)
    p.add([(-4.2, -4.1, 2.72), (4.2, -4.1, 2.72), (4.2, -2.6, 3.3), (-4.2, -2.6, 3.3), (-4.2, -4.1, 2.6), (4.2, -4.1, 2.6), (4.2, -2.6, 3.14), (-4.2, -2.6, 3.14)],
          [(0, 1, 2, 3), (7, 6, 5, 4), (4, 5, 1, 0), (5, 6, 2, 1), (7, 4, 0, 3)], TILE)
    for x in (-4.0, -.75, 1.55, 4.0):
        p.box((x, -3.0, 1.75), (.16, .16, 2.9), WOOD)
    p.box((0, .5, 4.35), (8.1, 6.6, 2.3), WHITE_T)
    lattice(p, 0, -2.86, 3.75, 6.6, 1.15, 22)
    for x in (-4.0, 4.0):
        for y in (-2.75, .5, 3.75):
            p.box((x, y, 4.35), (.18, .18, 2.3), WOOD_D)
    p.box((0, -2.8, 5.45), (8.2, .14, .16), WOOD_D)
    p.roof((0, .5, 5.5), 8.1, 6.8, 2.0, over=.55, lift=.05)
    p.box((3.55, -3.35, 4.3), (.1, .7, 1.7), WOOD)
    return [p]


@model
def Pagoda():
    """五重塔"""
    p = Part("Pagoda")
    p.box((0, 0, .45), (9.4, 9.4, 1.1), STONE, top=(.94, .94))
    for i in range(3):
        p.box((0, -4.95 + i * .32, .16 + i * .3), (2.6, .7, .32), BRICK_L)
    z, w = 1.0, 6.4
    for f in range(5):
        h = 2.7 - f * .12
        p.box((0, 0, z + h / 2), (w, w, h), WHITE_T)
        for s in (-1, 1):
            for i in range(4):
                o = -w / 2 + w * i / 3
                p.box((o, s * w / 2, z + h / 2), (.2, .16, h), WOOD_R)
                p.box((s * w / 2, o, z + h / 2), (.16, .2, h), WOOD_R)
            p.box((0, s * w / 2, z + h * .48), (w / 3 - .25, .14, h * .82), WOOD_D)
            p.box((s * w / 2, 0, z + h * .48), (.14, w / 3 - .25, h * .82), WOOD_D)
            if f:
                p.box((0, s * (w / 2 + .5), z + .5), (w + 1.1, .08, .1), WOOD_R)
                p.box((s * (w / 2 + .5), 0, z + .5), (.08, w + 1.1, .1), WOOD_R)
        p.box((0, 0, z + h - .1), (w + .9, w + .9, .3), WOOD_R)
        z += h
        skirt(p, w, w, z, 1.9 - f * .08, w * (.13 if f < 4 else .44), .85 if f < 4 else 2.0)
        z += .72
        w -= .72
    z += 1.2
    p.cyl((0, 0, z - .4), (0, 0, z + 4.6), .09, C("6b5730"), .04, 6)
    for i in range(7):
        p.cyl((0, 0, z + .5 + i * .42), (0, 0, z + .6 + i * .42), .5 - i * .045, GOLD, seg=10)
    p.ball((0, 0, z + 4.5), .2, GOLD, 8, 5)
    return [p]


@model
def JTemple():
    """寺院本堂：高床、迴廊、大屋頂"""
    p = Part("JTemple")
    p.box((0, 0, .4), (16, 12, 1.0), STONE, top=(.97, .97))
    for i in range(3):
        p.box((0, -6.5 + i * .36, .14 + i * .3), (4.4, .8, .3), BRICK_L)
    p.box((0, 0, 1.05), (14.6, 10.6, .24), WOOD)
    p.box((0, .6, 3.0), (12.2, 7.8, 3.8), WHITE_T)
    for i in range(6):
        x = -6.6 + i * 2.64
        for y in (-4.9, 4.9):
            p.cyl((x, y, 1.1), (x, y, 4.9), .18, WOOD_D, seg=8)
        p.box((x * .92, -3.34, 3.0), (.22, .14, 3.8), WOOD_D)
    for s in (-1, 1):
        for y in (-2.4, 0, 2.4):
            p.cyl((s * 6.9, y, 1.1), (s * 6.9, y, 4.9), .18, WOOD_D, seg=8)
        lattice(p, s * 3.65, -3.36, 1.3, 2.1, 2.5, 8)
    for x in (-1.05, 1.05):
        p.box((x, -3.36, 2.55), (2.0, .12, 2.7), WOOD)
        for k in range(4):
            p.box((x, -3.43, 1.6 + k * .62), (1.9, .06, .08), WOOD_D)
    for y in (-4.9, 4.9):
        p.box((0, y, 4.75), (13.9, .24, .34), WOOD_D)
    for s in (-1, 1):
        p.box((s * 6.9, 0, 4.75), (.24, 10, .34), WOOD_D)
    irimoya(p, 14, 10, 4.95, 5.6, 1.7, .5)
    p.cyl((2.9, -5.2, 3.9), (2.9, -5.2, 4.7), .03, BLACK, seg=4)
    p.lantern((2.9, -5.2, 3.6))
    p.lantern((-2.9, -5.2, 3.6))
    return [p]


@model
def TenshuB():
    """大天守：高石垣上五層，旁邊連一座小櫓"""
    p = Part("TenshuB")
    p.box((0, 0, 2.6), (24, 21, 5.4), STONE, top=(.82, .8))
    for i in range(12):
        p.box((0, -11.3 + i * .2, .22 + i * .43), (3.6, .9, .46), BRICK_L)
    z, w, d = 5.2, 17.6, 14.6
    for f in range(5):
        h = 3.5 - f * .25
        p.box((0, 0, z + h / 2), (w, d, h), WHITE_T)
        p.box((0, 0, z + .35), (w + .1, d + .1, .7), WOOD_D)
        p.box((0, 0, z + h - .2), (w + .5, d + .5, .3), WOOD_D)
        n = 6 - f
        for s in (-1, 1):
            for i in range(n):
                p.window((-w / 2 + w * (i + .5) / n, s * (d / 2), z + h * .56), .85, .9, face=s)
            for i in range(max(2, n - 1)):
                p.window((s * (w / 2), -d / 2 + d * (i + .5) / max(2, n - 1), z + h * .56), .85, .9, face=s, axis="x")
        z += h
        if f == 4:
            irimoya(p, w, d, z, 4.2, 1.2, .4, JADE)
            for s in (-1, 1):                                                    # 金鯱
                p.ball((s * (w * .3 + .7), 0, z + 4.75), (.32, .24, .7), GOLD, 8, 5)
            break
        skirt(p, w, d, z - .05, 1.5, 1.3, 1.1, JADE)
        if f in (0, 2):                                                          # 千鳥破風
            for s in (-1, 1):
                y = s * (d / 2 + 1.0)
                p.add([(-2.6, y, z + .1), (2.6, y, z + .1), (0, y, z + 2.0), (-2.6, y - s * 2.6, z + 1.0), (2.6, y - s * 2.6, z + 1.0), (0, y - s * 2.6, z + 2.0)],
                      [(0, 1, 2) if s < 0 else (2, 1, 0), (0, 2, 5, 3) if s < 0 else (3, 5, 2, 0), (2, 1, 4, 5) if s < 0 else (5, 4, 1, 2)], WHITE_T)
                for q in (-1, 1):
                    p.cyl((q * 3.0, y + s * .05, z + .02), (0, y + s * .05, z + 2.2), .16, TILE_D, seg=6)
        z += .9
        w, d = w - 2.7, d - 2.4
    p.box((0, -7.35, 6.6), (2.6, .2, 2.8), WOOD_R)
    for x in (-.65, .65):
        for k in range(4):
            p.box((x, -7.47, 5.6 + k * .65), (1.15, .06, .1), IRON)
    return [p]


@model
def Hanok():
    """韓屋：石基、木柱白牆、紙門、廊台、翹角瓦頂"""
    p = Part("Hanok")
    p.box((0, 0, .2), (8.4, 6.6, .8), STONE, top=(.97, .97))
    p.box((-1.4, -3.45, .12), (1.8, .6, .34), BRICK_L)
    p.box((0, .5, 1.95), (7.6, 4.6, 2.7), WHITE_T)
    p.box((-1.3, -2.45, .72), (5.0, 1.3, .14), WOOD)
    for x, w in ((-2.55, 2.1), (0, 2.1)):
        p.box((x, -1.83, 1.75), (w, .1, 1.95), GLASS)
        for i in range(7):
            p.box((x - w / 2 + w * i / 6, -1.9, 1.75), (.1 if i % 3 == 0 else .04, .06, 1.95), WOOD)
        for k in range(5):
            p.box((x, -1.9, .8 + 1.95 * k / 4), (w, .05, .05), WOOD)
    p.window((2.6, -1.8, 1.95), 1.2, 1.1, WOOD)
    for x in (-3.8, -1.27, 1.27, 3.8):
        p.box((x, -1.84, 1.95), (.2, .16, 2.7), WOOD)
        p.box((x, 2.8, 1.95), (.2, .14, 2.7), WOOD)
        p.cyl((x, -2.95, .55), (x, -2.95, 3.25), .11, WOOD, seg=8)
        p.box((x, -2.95, .52), (.4, .4, .24), BRICK_L)
    for s in (-1, 1):
        for y in (.5, 2.7):
            p.box((s * 3.82, y, 1.95), (.14, .18, 2.7), WOOD)
        p.box((s * 3.82, .5, 1.2), (.1, 4.6, .12), WOOD)
        p.box((s * 3.82, .5, .85), (.09, 4.5, .6), BRICK)
    p.box((0, -2.95, 3.2), (7.9, .2, .22), WOOD)
    p.roof((0, 0, 3.3), 8.0, 6.1, 2.1, over=.75, lift=.62)
    return [p]


@model
def KPalace():
    """宮殿正殿：兩層石台、朱柱、青綠樑枋、重簷"""
    p = Part("KPalace")
    p.box((0, 0, .55), (19, 16, 1.2), BRICK_L, top=(.99, .99))
    p.box((0, .3, 1.55), (16.4, 13.2, .9), BRICK_L, top=(.99, .99))
    for i in range(6):
        p.box((0, -8.5 + i * .4, .16 + i * .33), (4.0, 1.0, .34), STONE)
    for s in (-1, 1):
        p.box((s * 2.25, -7.4, 1.1), (.4, 2.8, .5), STONE, (22, 0, 0))
        for i in range(5):                                                       # 石欄
            p.box((s * (3.2 + i * 1.5), -7.75, 1.5), (.24, .24, .85), STONE)
        p.box((s * 6.2, -7.75, 1.7), (6.2, .14, .16), STONE)
    z = 2.0
    p.box((0, .3, z + 2.1), (12.6, 8.6, 4.2), WHITE_T)
    for i in range(6):
        x = -6.6 + i * 2.64
        for y in (-4.5, 5.1):
            p.cyl((x, y, z), (x, y, z + 4.3), .24, WOOD_R, seg=10)
            p.box((x, y, z + .08), (.7, .7, .2), STONE)
    for s in (-1, 1):
        for y in (-1.8, .8, 3.0):
            p.cyl((s * 6.6, y, z), (s * 6.6, y, z + 4.3), .24, WOOD_R, seg=10)
        p.box((s * 6.6, .3, z + 4.0), (.3, 9.8, .5), C("3f6a58"))
        p.box((s * 6.6, .3, z + 3.62), (.24, 9.8, .16), C("a62a20"))
    for y in (-4.5, 5.1):
        p.box((0, y, z + 4.0), (13.5, .3, .5), C("3f6a58"))
        p.box((0, y, z + 3.62), (13.5, .24, .16), C("a62a20"))
    for i in range(5):
        lattice(p, -5.0 + i * 2.5, -4.05, z + .25, 2.0, 2.9, 7)
    skirt(p, 13.2, 9.8, z + 4.35, 1.8, 1.6, 1.35)
    p.box((0, .15, z + 6.3), (10.0, 6.6, 1.7), WOOD_R)
    for i in range(6):
        for y in (-3.2, 3.5):
            p.box((-4.6 + i * 1.84, y, z + 6.3), (1.4, .12, .95), C("3f6a58"))
    p.box((0, .15, z + 7.1), (10.6, 7.2, .3), C("3f6a58"))
    irimoya(p, 10.4, 7.2, z + 7.25, 4.2, 1.7, .7)
    p.box((0, -4.35, z + 5.95), (2.6, .16, 1.0), BLACK)
    p.box((0, -4.45, z + 5.95), (2.3, .06, .74), GOLD)
    return [p]


@model
def KGate():
    """宮門前的木門樓：柱距 9.4，車馬可以從中間過"""
    p = Part("KGate")
    for s in (-1, 1):
        for y in (-1.1, 1.1):
            p.cyl((s * 4.7, y, .3), (s * 4.7, y, 6.0), .26, WOOD_R, .24, 10)
            p.cyl((s * 4.7, y, 0), (s * 4.7, y, .5), .42, STONE, .36, 10)
        p.box((s * 4.7, 0, 5.5), (.3, 2.7, .4), C("3f6a58"))
    for y in (-1.1, 1.1):
        p.box((0, y, 5.35), (10.6, .3, .5), C("3f6a58"))
        p.box((0, y, 5.86), (11.0, .34, .3), C("a62a20"))
        for i in range(12):
            p.box((-4.9 + i * .89, y, 6.15), (.36, .5, .3), C("3f6a58"))
    p.box((0, -1.32, 5.5), (2.8, .1, 1.0), BLACK)
    p.box((0, -1.39, 5.5), (2.5, .04, .74), GOLD)
    p.roof((0, 0, 6.35), 10.8, 3.4, 1.7, over=.85, lift=.6)
    return [p]


@model
def RedShop():
    """紅磚洋樓街屋：亭仔腳、白色飾帶、巴洛克山牆"""
    p = Part("RedShop")
    p.box((0, 0, .1), (8.4, 8.0, .4), STONE)
    p.box((0, 1.1, 1.9), (8.3, 5.6, 3.3), RBRICK)
    p.box((0, -1.74, 1.55), (6.6, .1, 2.4), WOOD_D)
    for i in range(5):
        p.box((-2.64 + i * 1.32, -1.82, 1.55), (1.2, .06, 2.3), WOOD if i != 2 else C("2a211b"))
    for x in (-3.75, -1.3, 1.3, 3.75):                                           # 亭仔腳的磚柱
        p.box((x, -3.6, 1.6), (.62, .62, 2.8), RBRICK)
        p.box((x, -3.6, .42), (.76, .76, .3), WHITE_T)
        p.box((x, -3.6, 2.98), (.78, .78, .2), WHITE_T)
    p.box((0, -3.6, 3.3), (8.3, .66, .56), RBRICK)
    p.box((0, -3.95, 3.62), (8.4, .16, .2), WHITE_T)
    p.box((0, .05, 5.3), (8.3, 7.7, 3.4), RBRICK)
    for z in (4.15, 6.55):
        p.box((0, -3.83, z), (8.36, .12, .16), WHITE_T)
    for x in (-2.55, 0, 2.55):
        p.box((x, -3.85, 5.3), (1.7, .12, 2.1), WHITE_T)
        p.window((x, -3.9, 5.25), 1.05, 1.6, C("3f6a58"))
        p.box((x, -3.95, 6.36), (.34, .14, .4), WHITE_T)
        p.box((x, -4.02, 4.32), (1.5, .3, .12), WHITE_T)
    for x in (-3.95, 3.95):
        for k in range(5):
            p.box((x, -3.86, 4.45 + k * .5), (.36 if k % 2 else .52, .1, .26), WHITE_T)
    p.box((0, -3.75, 7.1), (8.5, .34, .3), WHITE_T)                              # 女兒牆與山牆
    for x in (-3.9, -1.95, 1.95, 3.9):
        p.box((x, -3.72, 7.65), (.44, .36, .9), RBRICK)
        p.box((x, -3.72, 8.15), (.56, .46, .16), WHITE_T)
    for s in (-1, 1):
        for i in range(5):
            p.box((s * (2.35 + i * .3), -3.72, 7.55), (.12, .14, .62), WHITE_T)
        p.box((s * 2.92, -3.72, 7.92), (1.7, .22, .12), WHITE_T)
    arc = [(-1.72, 0), (1.72, 0), (1.6, .75), (1.05, 1.0), (.8, 1.55), (0, 1.9), (-.8, 1.55), (-1.05, 1.0), (-1.6, .75)]
    p.poly([(x, -3.9, 7.25 + z) for x, z in arc], (0, .34, 0), RBRICK)
    for (x0, z0), (x1, z1) in zip(arc[1:], arc[2:] + arc[:1]):
        p.cyl((x0, -3.88, 7.25 + z0), (x1, -3.88, 7.25 + z1), .09, WHITE_T, seg=6)
    p.cyl((0, -3.98, 8.2), (0, -3.86, 8.2), .42, WHITE_T, seg=14)
    for s in (-1, 1):
        p.box((s * 4.05, .2, 7.3), (.2, 7.4, .7), RBRICK)
    p.box((0, 3.75, 7.3), (8.3, .2, .7), RBRICK)
    p.box((0, .1, 7.02), (8.1, 7.2, .06), C("8f8d85"))
    return [p]


@model
def TaiOffice():
    """總督府：紅磚白帶，中央高塔"""
    p = Part("TaiOffice")
    p.box((0, 0, .35), (21.6, 13.4, .9), STONE)
    W, D, H = 20.6, 11.6, 9.6
    p.box((0, .4, .8 + H / 2), (W, D, H), RBRICK)
    for s in (-1, 1):                                                            # 兩側突出的翼樓
        p.box((s * 8.7, -.2, .8 + H / 2 + .5), (4.0, 12.8, H + 1.0), RBRICK)
        p.box((s * 8.7, -.2, H + 2.0), (4.5, 13.3, .36), WHITE_T)
        p.box((s * 8.7, -.2, H + 2.5), (3.4, 12, .9), C("4f6a55"), top=(.55, .85))
    for k in range(3):
        z = 2.45 + k * 3.15
        p.box((0, .4, z + 1.62), (W + .24, D + .24, .24), WHITE_T)
        for s in (-1, 1):
            p.box((s * 8.7, -.2, z + 1.62), (4.24, 13.04, .24), WHITE_T)
            for q in (-.75, .75):
                p.box((s * 8.7 + q, -6.64, z), (1.0, .1, 1.9), WHITE_T)
                p.window((s * 8.7 + q, -6.68, z), .62, 1.5, C("3f6a58"))
            for i in range(3):
                x = s * (2.95 + i * 1.6)
                p.box((x, -5.44, z), (1.16, .1, 2.0), WHITE_T)
                p.window((x, -5.48, z), .74, 1.6, C("3f6a58"))
            for i in range(4):
                p.window((s * 10.7, -4.4 + i * 2.8, z), .9, 1.5, C("3f6a58"), s, "x")
        for i in range(8):
            p.window((-8.75 + i * 2.5, 6.2, z), .9, 1.5, C("3f6a58"), 1)
        for z2 in (z - .75, z + .75):                                            # 紅白相間的橫帶
            p.box((0, -5.41, z2), (12.9, .06, .16), WHITE_T)
    p.box((0, .4, H + 1.0), (W + .5, D + .5, .36), WHITE_T)
    p.box((0, .4, H + 1.5), (W - 1.4, D - 1.4, 1.0), C("4f6a55"), top=(.82, .5))
    # 中央塔
    p.box((0, -4.2, 9.6), (4.6, 4.6, 17.6), RBRICK)
    for k in range(9):
        p.box((0, -4.2, 3.0 + k * 1.75), (4.76, 4.76, .2), WHITE_T)
    for z in (12.0, 15.4):
        p.box((0, -6.54, z), (1.7, .1, 2.3), WHITE_T)
        p.window((0, -6.58, z), 1.1, 1.8, C("3f6a58"))
        for s in (-1, 1):
            p.window((s * 2.34, -4.2, z), 1.1, 1.8, C("3f6a58"), s, "x")
    p.box((0, -4.2, 18.6), (5.4, 5.4, .5), WHITE_T)
    for sx in (-1, 1):
        for sy in (-1, 1):
            p.box((sx * 2.1, -4.2 + sy * 2.1, 19.6), (.7, .7, 1.7), RBRICK)
            p.box((sx * 2.1, -4.2 + sy * 2.1, 20.6), (.9, .9, .3), WHITE_T, top=(.4, .4))
    p.box((0, -4.2, 19.9), (3.1, 3.1, 2.2), RBRICK)
    p.box((0, -4.2, 21.1), (3.6, 3.6, .3), WHITE_T)
    p.box((0, -4.2, 22.0), (3.2, 3.2, 1.6), C("4f6a55"), top=(.12, .12))
    p.cyl((0, -4.2, 22.6), (0, -4.2, 25.4), .06, IRON, seg=6)
    # 門廊
    for s in (-1, 1):
        for y in (-8.2,):
            p.box((s * 2.0, y, 1.9), (.7, .7, 3.4), RBRICK)
            p.box((s * 2.0, y, 3.55), (.9, .9, .24), WHITE_T)
    p.box((0, -7.4, 3.95), (5.2, 2.6, .5), WHITE_T)
    p.box((0, -6.56, 2.2), (2.2, .12, 2.7), WOOD_D)
    for i in range(3):
        p.box((0, -9.0 + i * .34, .1 + i * .24), (4.6, .8, .26), STONE)
    return [p]
