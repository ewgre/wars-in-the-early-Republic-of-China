# 嶺南僑鄉風格模型：由 build_models.py 載入，共用其中的 Part / human / model 等工具。
GREY, GREY_L, OCHRE, CREAM, STAIN = C("6f7275"), C("a5a39b"), C("b3955c"), C("c9bd9c"), C("7d6c4c")


def arch_pts(x, y, z, hw, rise, n=10):
    """拱形輪廓（由左至右）"""
    return [(x - hw * math.cos(math.pi * k / n), y, z + rise * math.sin(math.pi * k / n)) for k in range(n + 1)]


def arch_window(p, x, y, z, w, h, trim, face=-1, axis="y"):
    """帶弧形窗楣的長窗。axis='x' 時窗在側牆。"""
    def T(pts):
        return [(q[1], q[0], q[2]) for q in pts] if axis == "x" else pts
    d = lambda t: (t * face, 0, 0) if axis == "x" else (0, t * face, 0)
    outer = [(x - w / 2 - .14, y, z - h / 2 - .1)] + arch_pts(x, y, z + h / 2, w / 2 + .14, .5) + [(x + w / 2 + .14, y, z - h / 2 - .1)]
    inner = [(x - w / 2, y, z - h / 2)] + arch_pts(x, y, z + h / 2, w / 2, .36) + [(x + w / 2, y, z - h / 2)]
    p.poly(T(outer), d(.12), trim)
    p.poly(T(inner), d(.17), GLASS)
    bar = ((y + face * .18, x, z + .1), (.05, .06, h + .4)) if axis == "x" else ((x, y + face * .18, z + .1), (.06, .05, h + .4))
    p.box(*bar, WOOD_D)
    bar = ((y + face * .18, x, z + h / 4), (.05, w, .06)) if axis == "x" else ((x, y + face * .18, z + h / 4), (w, .05, .06))
    p.box(*bar, WOOD_D)


def gable(p, w, y, z, h, col, trim, th=.35):
    """巴洛克式山花：兩側捲肩、中央圓拱、頂飾"""
    pts = [(-w / 2, y, z), (-w / 2, y, z + h * .28), (-w * .36, y, z + h * .28), (-w * .31, y, z + h * .46), (-w * .25, y, z + h * .6), (-w * .19, y, z + h * .62)]
    pts += arch_pts(0, y, z + h * .66, w * .17, h * .34)
    pts += [(-q[0], q[1], q[2]) for q in reversed(pts[:6])]
    p.poly(pts, (0, th, 0), col)
    p.box((0, y - .03, z + .06), (w + .25, th + .25, .16), trim)
    p.poly(arch_pts(0, y - .08, z + h * .42, w * .12, h * .36), (0, .1, 0), trim)
    p.ball((0, y + th / 2, z + h * 1.06), .17, trim, 8, 5)
    for s in (-1, 1):
        p.box((s * w / 2, y + th / 2, z + h * .3), (.42, .5, h * .6), trim)
        p.ball((s * w / 2, y + th / 2, z + h * .68), .2, trim, 8, 5)


def townhouse(name, w, d, bays, floors, wall, trim, gh, sign=None, shutter=WOOD_D):
    """騎樓：底層柱廊、上層壓在人行道上"""
    p = Part(name)
    f, b, top = -d / 2, d / 2, 3.5 + (floors - 1) * 3.0
    p.box((0, 0, .08), (w + .1, d + .3, .4), STONE)
    p.box((0, (f + 2.4 + b) / 2, 1.8), (w, b - f - 2.4, 3.5), wall)
    p.box((0, 0, 3.5 + (floors - 1) * 1.5), (w, d - .2, (floors - 1) * 3.0), wall)
    bw = w / bays
    for i in range(bays + 1):
        x = -w / 2 + .24 + (w - .48) * i / bays
        p.box((x, f + .25, top / 2), (.48, .56, top), trim)
        p.box((x, f + .25, 3.1), (.66, .72, .2), trim)
        p.box((x, f + .25, .4), (.62, .7, .5), trim)
    for i in range(bays):
        x = -w / 2 + bw * (i + .5)
        hw = bw / 2 - .26
        p.poly([(x - hw, f + .12, 3.55)] + arch_pts(x, f + .12, 2.75, hw, .5) + [(x + hw, f + .12, 3.55)], (0, .3, 0), trim)
        p.box((x, f + 2.36, 1.45), (bw * .72, .1, 2.5), shutter)
        for k in range(5):
            p.box((x - bw * .3 + k * bw * .15, f + 2.29, 1.45), (.04, .05, 2.4), BLACK)
        for lv in range(1, floors):
            z = 3.5 + (lv - 1) * 3.0
            nw = 2 if bw > 2.4 else 1
            for q in range(nw):
                arch_window(p, x + (q - (nw - 1) / 2) * .95, f + .1, z + 1.55, .62 if nw == 2 else .9, 1.35, trim)
            p.box((x, f - .02, z + .5), (bw - .5, .2, .1), trim)
            p.box((x + bw * .2, f + .08, z + .22), (bw * .3, .05, .4), STAIN)      # 雨漬
    for lv in range(1, floors + 1):
        p.box((0, f + .1, 3.5 + (lv - 1) * 3.0), (w + .15, .55, .2), trim)
    if floors > 2:                                                               # 中央鐵欄陽台
        p.box((0, f - .45, 6.55), (bw * 1.05, .9, .14), trim)
        for k in range(9):
            p.box((-bw * .5 + bw * k / 8, f - .86, 7.0), (.035, .035, .8), IRON)
        p.box((0, f - .86, 7.4), (bw * 1.03, .06, .06), IRON)
    gable(p, w - .3, f + .05, top + .08, gh, wall, trim)
    p.box((0, b - .2, top + .35), (w, .3, .7), wall)
    for s in (-1, 1):
        p.box((s * (w / 2 - .12), 0, top + .3), (.24, d - .3, .6), wall)
    if sign:
        p.box((w / 2 - .5, f - .6, 4.6), (.1, .85, 2.3), sign)
        for k in range(3):
            p.box((w / 2 - .5, f - .6, 3.95 + k * .65), (.14, .42, .34), GOLD)
        p.box((w / 2 - .5, f - .4, 5.85), (.05, 1.0, .05), IRON)
    return p


@model
def QilouA():
    return [townhouse("QilouA", 8.4, 9, 3, 3, CREAM, C("aba184"), 2.6, C("7c2f26"))]
@model
def QilouB():
    return [townhouse("QilouB", 8.4, 9, 2, 3, OCHRE, C("c6b78e"), 2.0, C("23402f"), C("5a3a22"))]
@model
def QilouC():
    return [townhouse("QilouC", 8.4, 9, 3, 2, C("a39f92"), C("c4bda8"), 2.3, None, C("5f2c22"))]


@model
def Yamen():
    """街底的公署洋樓：黃牆、大山花、兩翼煙囪柱"""
    p = townhouse("Yamen", 17, 9, 5, 2, C("bd9a58"), C("d0b980"), 1.3)
    gable(p, 7.6, -4.62, 6.6, 3.9, C("bd9a58"), C("d0b980"), .5)
    for s in (-1, 1):
        for x in (5.2, 8.2):
            p.box((s * x, -4.3, 7.6), (.6, .6, 2.2), C("d0b980"))
            p.box((s * x, -4.3, 8.75), (.8, .8, .18), C("d0b980"))
    p.box((0, -4.75, 5.9), (3.4, .1, .7), BLACK)
    for k in range(4):
        p.box((-1.15 + k * .77, -4.82, 5.9), (.42, .05, .42), GOLD)
    return [p]


@model
def Stage():
    p = Part("Stage")
    p.box((0, 0, .6), (13, 6.5, 1.2), WOOD_D)
    p.box((0, -3.27, .6), (13, .06, 1.1), RED)
    for i in range(3):
        p.box((0, -3.5 - i * .35, .45 - i * .15), (2.6, .36, .9 - i * .3), WOOD)
    for x in (-6.2, -2.4, 2.4, 6.2):
        for y in (-2.9, 2.9):
            p.cyl((x, y, 1.2), (x, y, 5.6), .16, RED, seg=10)
    p.box((0, 3.0, 3.4), (12.4, .1, 4.4), C("8e1f18"))
    p.box((0, 0, 5.7), (13.4, 6.8, .25), C("8e1f18"))
    for i in range(9):                                                          # 垂幔與紅花
        x = -5.6 + i * 1.4
        p.poly([(x + .7, -3.05, 5.6)] + [(x + .7 * math.cos(math.pi * k / 8), -3.05, 5.6 - .75 * math.sin(math.pi * k / 8)) for k in range(1, 8)] + [(x - .7, -3.05, 5.6)], (0, .1, 0), RED if i % 2 else C("c23a28"))
    for x in (-4.3, 4.3):
        p.box((x, -3.08, 3.3), (.9, .06, 3.4), C("c23a28"))
        for k in range(4):
            p.box((x, -3.13, 4.4 - k * .75), (.42, .04, .42), GOLD)
    for x in (-2.4, 0, 2.4):
        p.lantern((x, -3.1, 4.6))
    p.box((0, .8, 1.75), (2.4, .9, .1), WOOD_R)
    for x in (-1, 1):
        p.box((x, .8, 1.45), (.12, .7, .55), WOOD_R)
    return [p]


@model
def Stair():
    """城牆內側的石階"""
    p = Part("Stair")
    p.box((0, 2.2, 2.7), (2.4, 2.3, 6.4), BRICK)
    p.box((0, 2.2, 5.87), (2.5, 2.4, .1), STONE)
    p.box((0, .72, 5.55), (1.7, .42, .24), STONE)
    for i in range(19):
        z = 5.92 - (i + 1) * .296
        p.box((1.2 + (i + .5) * .44, 2.2, z / 2 - .25), (.46, 2.2, z + .5), BRICK if i % 2 else BRICK_L)
        p.box((1.2 + (i + .5) * .44, 2.2, z - .02), (.5, 2.3, .06), STONE)
    return [p]
@model
def GateFort():
    """雙圓塔城門"""
    p = Part("GateFort")
    for s in (-1, 1):
        c = Vector((s * 5.35, 0, 0))
        p.tube([((c.x, 0, -.4), 2.75, 2.75), ((c.x, 0, .9), 2.65, 2.65), ((c.x, 0, 8.3), 2.35, 2.35), ((c.x, 0, 8.31), 2.6, 2.6), ((c.x, 0, 8.7), 2.6, 2.6)], GREY, 20)
        for k in range(10):
            a = 2 * math.pi * k / 10
            p.box((c.x + 2.35 * math.cos(a), 2.35 * math.sin(a), 9.2), (.45, .95, 1.0), GREY, (0, 0, math.degrees(a)))
        p.tube([((c.x, 0, 1.3), 2.68, 2.68), ((c.x, 0, 1.9), 2.66, 2.66)], GREY_L, 20)
        for y in (-1, 1):
            p.box((c.x, y * 2.5, 5.2), (.3, .3, 1.2), BLACK)
    hw = 2.95
    p.poly([(-hw, -1.9, 7.6), (-hw, -1.9, 3.5)] + arch_pts(0, -1.9, 3.5, hw - .02, 1.7, 12)[1:-1] + [(hw, -1.9, 3.5), (hw, -1.9, 7.6)], (0, 3.8, 0), GREY)
    for y in (-1.98, 1.78):
        o, i = arch_pts(0, y, 3.5, hw, 1.95, 12), arch_pts(0, y, 3.5, hw - .3, 1.6, 12)
        p.poly(o + list(reversed(i)), (0, .2, 0), GREY_L)
        for s in (-1, 1):
            p.box((s * (hw - .12), y + .1, 1.75), (.3, .24, 3.5), GREY_L)
        p.box((0, y + .08, 6.3), (2.5, .22, 1.0), GREY_L)
        for k in range(2):
            p.box((-.5 + k, y + (-.05 if y < 0 else .22), 6.3), (.6, .06, .6), BLACK)
    for k in range(4):
        for y in (-1.7, 1.7):
            p.box((-2.1 + k * 1.4, y, 8.0), (.85, .35, .8), GREY)
    p.box((0, 0, 8.6), (3.2, 2.2, 1.9), WOOD_D)
    p.roof((0, 0, 9.5), 3.6, 2.6, .9, over=.4, lift=.1)
    return [p]


@model
def Mansion():
    """灰磚大宅：三拱門廊、扇形女兒牆、雙瓦頂天井"""
    p = Part("Mansion")
    w, d, h = 22, 17, 6.6
    p.box((0, 0, .1), (w + .5, d + .5, .5), STONE)
    p.box((0, 1.2, h / 2), (w, d - 2.4, h), GREY)
    for s in (-1, 1):
        p.box((s * 7.8, -d / 2 + 1.25, h / 2), (6.4, 2.5, h), GREY)
    f = -d / 2
    p.box((0, f + 1.3, 5.9), (9.4, 2.6, 1.5), GREY)
    for i in range(4):
        x = -4.6 + 9.2 * i / 3
        p.cyl((x, f + .3, .3), (x, f + .3, 4.1), .24, GREY_L, seg=12)
        p.box((x, f + .3, 4.15), (.7, .7, .24), GREY_L)
    for i in range(3):
        x = -4.6 + 9.2 * (i + .5) / 3
        p.poly([(x - 1.54, f + .05, 5.2)] + arch_pts(x, f + .05, 4.2, 1.42, .75) + [(x + 1.54, f + .05, 5.2)], (0, .4, 0), GREY)
        p.lantern((x, f + .3, 3.9))
    p.box((0, f + 2.38, 1.7), (2.6, .12, 2.9), WOOD_R)
    for x in (-3.2, 3.2):
        arch_window(p, x, f + 2.42, 2.2, .9, 1.5, GREY_L)
    for z in (2.0, 5.0):
        for s in (-1, 1):
            for x in (6.2, 9.2):
                arch_window(p, s * x, f + .02, z, .9, 1.25, GREY_L)
            for y in (-5.5, -2, 1.5, 5):
                arch_window(p, y, s * (w / 2 - .02), z, .9, 1.25, GREY_L, s, "x")
    p.box((0, 0, h), (w + .4, d + .4, .25), GREY_L)
    p.box((0, 0, 3.55), (w + .12, d + .12, .16), GREY_L)

    def scallop(n, r, fn):                                                      # 扇形女兒牆
        for i in range(n):
            fn((i + .5) / n * 2 - 1, r)
    front = lambda y: (lambda u, r: p.poly([(u * w / 2 - r, y, h)] + arch_pts(u * w / 2, y, h + .45, r, .75, 8) + [(u * w / 2 + r, y, h)], (0, .28, 0), GREY_L))
    scallop(9, w / 18 - .05, front(f + .02))
    scallop(9, w / 18 - .05, front(-f - .3))
    for s in (-1, 1):
        x = s * (w / 2) - (.28 if s > 0 else 0)
        for i in range(7):
            c = -d / 2 + d * (i + .5) / 7
            r = d / 14 - .05
            p.poly([(x, c - r, h)] + [(x, q[0], q[2]) for q in arch_pts(c, 0, h + .45, r, .75, 8)] + [(x, c + r, h)], (.28, 0, 0), GREY_L)
    gable(p, 7, f - .08, h + .1, 2.7, GREY, GREY_L)
    p.box((0, -2.6, h + .7), (12, 4.2, 1.4), GREY)
    p.roof((0, -2.6, h + 1.4), 12, 4.4, 1.5, C("7a6a54"), .4, .1)
    p.box((0, 4.4, h + .8), (14, 5.0, 1.6), GREY)
    p.roof((0, 4.4, h + 1.6), 14, 5.2, 1.8, C("7a6a54"), .4, .1)
    return [p]


@model
def Diaolou():
    """開平式碉樓：五層，大門敞開，木樓梯一路走上挑出的柱廊；每層的小窗都是真的洞，可以往外打"""
    p = Part("Diaolou")
    w, H, t = 7.2, 3.6, .45
    I = H - t                                                                   # 裡面的半寬
    FL = (1.0, 4.9, 7.5, 10.1, 13.2)                                            # 各層地板
    def ring(z0, z1, o, i, col):                                                # 空心的一圈
        m, h, th = (z0 + z1) / 2, z1 - z0, o - i
        for s in (-1, 1):
            p.box((0, s * (o + i) / 2, m), (o * 2, th, h), col)
            p.box((s * (o + i) / 2, 0, m), (th, i * 2, h), col)
    def span(a, b, z0, z1, side, s, col=GREY_L):                                # 牆的一段；side=0 前後、1 左右
        c, l = (a + b) / 2, b - a
        p.box((c, s * (H - t / 2), (z0 + z1) / 2) if side == 0 else (s * (H - t / 2), c, (z0 + z1) / 2), (l, t, z1 - z0) if side == 0 else (t, l, z1 - z0), col)
    p.box((0, 0, .3), (w + .8, w + .8, 1.4), STONE)
    for k in range(4):                                                          # 門前石階
        p.box((0, -4.14 - k * .3, .15 - k * .125), (2.1, .32, 1.2 - k * .25), STONE)
    for s in (-1, 1):                                                           # 底層前後左右，前面留門
        span(-I, I, 1.0, 3.1, 1, s)
    span(-H, H, 1.0, 3.1, 0, 1)
    span(-H, -.68, 1.0, 3.1, 0, -1)
    span(.68, H, 1.0, 3.1, 0, -1)
    for lv in range(4):
        z = 3.6 + lv * 2.6
        for side in (0, 1):
            e = H if side == 0 else I
            for s in (-1, 1):
                mid = lv > 0 or side == 1
                cut = [-e, -2.21, -1.59] + ([-.31, .31] if mid else []) + [1.59, 2.21, e]
                for a, b in zip(cut[::2], cut[1::2]):
                    span(a, b, z - .5, z + .5, side, s)
                span(-e, e, z + .5, z + 2.1 if lv < 3 else 12.9, side, s)
                for q in (-1.9, 0, 1.9):
                    if q == 0 and not mid:
                        continue
                    def put(u, v, d, sz, col):                                  # u 沿牆、v 高、d 凸出牆面
                        o = s * (H + d)
                        p.box((u, o, v) if side == 0 else (o, u, v), sz if side == 0 else (sz[1], sz[0], sz[2]), col)
                    for g in (-1, 1):
                        put(q + g * .39, z, .03, (.16, .1, 1.32), CREAM)        # 窗框
                        put(q + g * .60, z, .07, (.28, .05, 1.0), C("5c2a20"))  # 打開的窗板
                    put(q, z + .60, .05, (1.0, .18, .18), CREAM)
                    put(q, z - .58, .07, (1.0, .24, .14), CREAM)
        ring(z + 1.3, z + 1.4, H + .05, H - .02, CREAM)
    for s in (-1, 1):                                                           # 門框與往裡開、貼著牆的鐵門
        p.box((s * .76, -H - .05, 2.1), (.2, .2, 2.2), CREAM)
        p.box((s * 1.03, -I + .04, 2.04), (.62, .06, 2.06), IRON)
    p.box((0, -H - .08, 3.3), (1.9, .35, .22), CREAM)
    for k in range(3):                                                          # 出挑
        ring(12.37 + k * .25, 12.63 + k * .25, H + .15 + k * .225, I, CREAM)
    W, z = w + 1.3, 13.2
    for n in range(4):                                                          # 樓梯：一層靠右、一層靠左
        z0, z1, s, d = FL[n], FL[n + 1], 1 if n % 2 == 0 else -1, 1 if n % 2 == 0 else -1
        cnt = round((z1 - z0) / .21)
        run, rise, top, x, hole = .225 if n == 0 else .26, (z1 - z0) / cnt, 2.25, s * 2.65, (2.95, 3.4, 3.4, 3.5)[n]
        for i in range(cnt):
            y = d * (top - (cnt - i - .5) * run)
            p.box((x, y, z0 + (i + 1) * rise - .05), (1.0, run + .03, .1), WOOD)
            p.box((x, y - d * run * .42, z0 + (i + .5) * rise), (.96, .04, rise), WOOD_D)
        y0, y1 = d * (top - cnt * run), d * top
        for e in (-.5, .5):
            p.poly([(x + e - .03, y0, z0), (x + e - .03, y0 + d * .3, z0), (x + e - .03, y1, z1 - .25), (x + e - .03, y1, z1)], (.06, 0, 0), WOOD_D)
        R = W / 2 if n == 3 else I + .02                                        # 樓板，留樓梯口
        a, b = sorted((d * top, d * (top - hole)))
        xs = s * 2.15
        p.box(((xs - s * R) / 2, 0, z1 - .08), (abs(xs + s * R), R * 2, .16), WOOD if n < 3 else STONE)
        for u, v in ((-R, a), (b, R)):
            p.box((s * (2.15 + R) / 2, (u + v) / 2, z1 - .08), (R - 2.15, v - u, .16), WOOD if n < 3 else STONE)
        if n == 3:
            p.box((s * (I + R) / 2, (a + b) / 2, z1 - .08), (R - I, b - a, .16), STONE)
        far = d * (top - hole)                                                  # 樓梯口的欄杆
        for yy in (a + .03, (a + b) / 2, b - .03):
            p.box((xs - s * .04, yy, z1 + .45), (.07, .07, .9), WOOD_D)
        p.box((xs - s * .04, (a + b) / 2, z1 + .9), (.08, b - a, .07), WOOD_D)
        p.box((xs - s * .04, (a + b) / 2, z1 + .45), (.05, b - a, .05), WOOD_D)
        p.box((s * 2.65, far, z1 + .9), (1.0, .08, .07), WOOD_D)
        p.box((s * 2.65, far, z1 + .45), (1.0, .05, .05), WOOD_D)
    def table(x, y, z, l, d, h):
        p.box((x, y, z + h), (l, d, .07), WOOD_R)
        for a in (-1, 1):
            for b in (-1, 1):
                p.box((x + a * (l / 2 - .07), y + b * (d / 2 - .07), z + h / 2), (.08, .08, h), WOOD_D)
    table(-1.0, 1.2, 1.0, 1.5, .8, .78)                                         # 一樓：飯桌、米缸、木箱
    for a in (-1, 1):
        table(-1.0, 1.2 + a * .75, 1.0, 1.3, .28, .44)
    for x, y, r in ((-2.7, 2.65, .32), (-1.95, 2.75, .28), (-2.75, 1.9, .28)):
        p.tube([((x, y, 1.0), r * .7, r * .7), ((x, y, 1.0 + r), r, r), ((x, y, 1.0 + r * 1.9), r * .75, r * .75), ((x, y, 1.0 + r * 2.05), r * .8, r * .8)], C("5a3a22"), 12)
    for x, y, zz, q in ((-2.6, -2.3, 0, 6), (-2.6, -1.5, 0, -4), (-2.55, -1.95, .6, 12)):
        p.box((x, y, 1.3 + zz), (.75, .65, .6), WOOD, (0, 0, q))
    for y in (-.9, .9):                                                         # 二樓：兩張床
        table(.2, y, 4.9, 1.9, .9, .42)
        p.box((.2, y, 5.40), (1.84, .84, .09), C("a08d62"))
        p.box((-.55, y, 5.50), (.3, .6, .12), C("a3946d"))
        p.box((.5, y, 5.47), (.9, .86, .08), C("7c2f26"))
    table(0, 0, 7.5, 1.7, .9, .78)                                              # 三樓：守夜的桌子
    for x, y in ((-.5, -.8), (.5, -.8), (0, .8)):
        table(x, y, 7.5, .36, .36, .44)
    for x, y, zz, q in ((-.5, .2, 0, 5), (.35, .1, 0, -8), (-.1, .15, .6, 14)):  # 四樓：彈藥箱
        p.box((x, y, 10.4 + zz), (.8, .6, .6), WOOD, (0, 0, q))
    r = 1.95                                                                    # 頂樓的小廳，前後都有門
    for s in (-1, 1):
        p.box((s * (r - .12), 0, z + 1.5), (.24, r * 2, 3.0), GREY_L)
        for g in (-1, 1):
            p.box((g * (r + .6) / 2, s * (r - .12), z + 1.5), (r - .6, .24, 3.0), GREY_L)
        p.box((0, s * (r - .12), z + 2.65), (1.2, .24, .7), GREY_L)
        p.box((0, s * r, z + 2.34), (1.5, .1, .14), CREAM)
    for i in range(5):
        for s in (-1, 1):
            q = -W / 2 + .3 + (W - .6) * i / 4
            for a in ((q, s * (W / 2 - .3)), (s * (W / 2 - .3), q)):
                p.cyl((a[0], a[1], z), (a[0], a[1], z + 2.6), .16, CREAM, seg=8)
            if i < 4:
                m, hw = q + (W - .6) / 8, (W - .6) / 8 - .16
                pts = [(m - hw - .02, 0, z + 2.9)] + arch_pts(m, 0, z + 2.2, hw, .5, 8) + [(m + hw + .02, 0, z + 2.9)]
                p.poly([(x, s * (W / 2 - .3) - .1, zz) for x, _, zz in pts], (0, .2, 0), CREAM)
                p.poly([(s * (W / 2 - .3) - .1, x, zz) for x, _, zz in pts], (.2, 0, 0), CREAM)
                p.box((m, s * (W / 2 - .3), z + .5), (hw * 2, .12, .9), CREAM)
                p.box((s * (W / 2 - .3), m, z + .5), (.12, hw * 2, .9), CREAM)
    p.box((0, 0, z + 3.0), (W + .3, W + .3, .28), CREAM)
    for sx in (-1, 1):
        for sy in (-1, 1):
            x, y = sx * (W / 2 - .5), sy * (W / 2 - .5)
            p.tube([((x, y, z - .9), .3, .3), ((x, y, z), .85, .85), ((x, y, z + 4.2), .8, .8), ((x, y, z + 4.25), 1.0, 1.0), ((x, y, z + 4.45), .95, .95), ((x, y, z + 5.7), .06, .06)], CREAM, 12)
            p.ball((x, y, z + 5.8), .13, GOLD, 6, 4)
    p.box((0, 0, z + 3.9), (4.4, 4.4, 1.8), GREY_L)
    for s in (-1, 1):
        arch_window(p, 0, s * 2.2, z + 3.8, 1.0, .8, CREAM, s)
    p.tube([((0, 0, z + 4.8), 3.0, 3.0), ((0, 0, z + 5.0), 2.9, 2.9), ((0, 0, z + 5.7), 1.6, 1.6), ((0, 0, z + 6.9), .12, .12)], C("4f6a55"), 8)
    p.cyl((0, 0, z + 6.8), (0, 0, z + 7.9), .06, GOLD, seg=6)
    return [p]


# ---------------------------------------------------------------- 三派軍閥與傘騎隊
@model
def Fengtian():
    """奉系：灰綠棉衣、皮帽"""
    return human(C("4c5449"), C("4c5449"), LEATHER, "field", C("4a3222"), LEATHER, .24, puttee=C("3f463d"), straps=LEATHER, trim=GOLD, collar=C("4a3222"))
@model
def Guangxi():
    """桂系：土黃軍服、竹編斗笠"""
    return human(C("8a7348"), C("8a7348"), C("7a5f3c"), "straw", C("b09458"), LEATHER, .14, puttee=C("6f6040"), straps=LEATHER, scarf=C("3f5a74"))
@model
def Wan():
    return human(C("3d4a63"), C("3d4a63"), BLACK, "peaked", C("3d4a63"), BLACK, .18, puttee=C("c9c2ae"), straps=BLACK, trim=GOLD)
@model
def Dian():
    return human(C("6d5b3a"), C("5a4b31"), LEATHER, "peaked", C("6d5b3a"), LEATHER, .16, puttee=C("5a4b31"), straps=LEATHER, collar=C("8c2a20"))
@model
def Jin():
    return human(C("7f7c74"), C("6d6a63"), BLACK, "field", C("7f7c74"), LEATHER, .26, puttee=C("d0c9b8"), trim=BLACK)
@model
def Xibei():
    return human(C("5b5348"), C("3d3831"), LEATHER, "skull", C("d8d2c4"), RED, .3, puttee=C("3d3831"), straps=LEATHER, scarf=C("5b3a24"))
@model
def Chuan():
    return human(C("4f6272"), C("4f6272"), C("a8894f"), "straw", C("c7a765"), LEATHER, .12, puttee=C("d2ccbb"), collar=C("2f3b46"))
@model
def Yue():
    return human(C("a08a5e"), C("8a764f"), BLACK, "fedora", C("7a6540"), LEATHER, .16, puttee=C("8a764f"), straps=LEATHER, scarf=C("2f5a50"))
@model
def Guard():
    """黑衣傘騎衛隊"""
    return human(C("17181c"), C("17181c"), BLACK, None, None, None, .16, trim=GOLD, collar=C("d8d2c4"))
@model
def Parasol():
    p = Part("Parasol")
    p.cyl((0, 0, 0), (0, 0, 2.75), .022, WOOD, seg=6)
    n = 16
    p.tube([((0, 0, 2.38), 1.28, 1.28), ((0, 0, 2.4), 1.27, 1.27), ((0, 0, 2.78), .05, .05)], C("33201c"), n)
    for i in range(n):
        a = 2 * math.pi * (i + .5) / n
        x, y, L = 1.2 * math.cos(a), 1.2 * math.sin(a), .22 + (i * 7 % 5) * .05
        p.box((x, y, 2.38 - L / 2), (.012, .012, L), BLACK)
        p.box((x, y, 2.33 - L), (.13, .02, .17), C("8d8a7c") if i % 2 else C("6e2a22"), (0, 0, math.degrees(a) + 90))
    return [p]
