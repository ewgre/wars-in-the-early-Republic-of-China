# 鋼筋混凝土碉堡：由 build_models.py 載入。正面朝 -Y，射口在 z 1.15–1.9，門在背面。
CONC, CONC_D, SLIT = C("8f8d85"), C("74726a"), C("2a2a28")
SLOT_LO, SLOT_HI = 1.15, 1.9


def octagon(r, z, y=0):
    return [(r * math.cos(math.radians(22.5 + k * 45)), y + r * math.sin(math.radians(22.5 + k * 45)), z) for k in range(8)]


@model
def Pillbox():
    """機槍堡：八角形，前面三面是連續射口，後面有門"""
    p = Part("Pillbox")
    ap, wd = 2.75, 2.28
    p.poly(octagon(3.2, -.7), (0, 0, .75), CONC_D)
    p.poly(octagon(3.45, 2.45), (0, 0, .42), CONC)
    p.poly(octagon(2.7, 2.87), (0, 0, .2), CONC_D)
    for k in range(8):
        a = math.radians(k * 45 - 90)
        c, s, rz = math.cos(a), math.sin(a), k * 45
        at = lambda z, t=0, d=0: ((ap + d) * c - t * s, (ap + d) * s + t * c, z)
        if k in (0, 1, 7):
            p.box(at(SLOT_LO / 2), (wd, .5, SLOT_LO), CONC, (0, 0, rz))
            p.box(at((SLOT_HI + 2.45) / 2), (wd, .5, 2.45 - SLOT_HI), CONC, (0, 0, rz))
            p.box(at(SLOT_LO - .04, 0, .2), (wd * .96, .3, .1), CONC_D, (0, 0, rz))
        elif k == 4:
            for q in (-1, 1):
                p.box(at(1.225, q * .87), (.55, .5, 2.45), CONC, (0, 0, rz))
            p.box(at(2.27), (1.2, .5, .36), CONC, (0, 0, rz))
        else:
            p.box(at(1.225), (wd, .5, 2.45), CONC, (0, 0, rz))
    for k in range(8):      # 轉角
        a = math.radians(22.5 + k * 45)
        p.box((2.96 * math.cos(a), 2.96 * math.sin(a), 1.225), (.34, .34, 2.45), CONC_D, (0, 0, 22.5 + k * 45))
    return [p]


@model
def Blockhouse():
    """大碉堡：前、左、右都有射口，後面有門，外側石階可以上屋頂"""
    p = Part("Blockhouse")
    p.box((0, 0, -.33), (8.2, 8.2, .75), CONC_D)
    p.box((0, 0, 2.86), (8.5, 8.5, .32), CONC)
    for rz in (0, 90, -90):      # 前面與兩側
        m = Matrix.Rotation(math.radians(rz), 3, "Z")
        at = lambda x, z, y=-3.75: tuple(m @ Vector((x, y, z)))
        wide = 7 if rz else 8
        p.box(at(0, SLOT_LO / 2), (wide, .5, SLOT_LO), CONC, (0, 0, rz))
        p.box(at(0, 2.3), (wide, .5, .8), CONC, (0, 0, rz))
        for x, w in ((-3.2, .6), (3.2, .6), (-1, .32), (1, .32)) if rz else ((-3.45, 1.1), (3.45, 1.1), (-1, .32), (1, .32)):
            p.box(at(x, 1.525), (w, .5, .75), CONC, (0, 0, rz))
        p.box(at(0, SLOT_LO - .05, -3.96), (5.9, .3, .1), CONC_D, (0, 0, rz))
    for x0, x1 in ((-4, -2.98), (-1.82, 4)):      # 背面，門在左後方
        p.box(((x0 + x1) / 2, 3.75, 1.35), (x1 - x0, .5, 2.7), CONC)
    p.box((-2.4, 3.75, 2.38), (1.16, .5, .64), CONC)
    for i in range(12):      # 石階
        h = (i + 1) * .252
        p.box((3.83 - i * .34, 4.72, h / 2 - .2), (.34, 1.35, h + .4), CONC_D if i % 2 else CONC)
    p.box((-.6, 4.72, 1.31), (1.05, 1.35, 3.42), CONC)
    for x in range(-3, 4, 2):      # 屋頂胸牆
        for rz in (0, 90, -90):
            m = Matrix.Rotation(math.radians(rz), 3, "Z")
            p.box(tuple(m @ Vector((x, -4.0, 3.65))), (1.25, .4, .5), CONC, (0, 0, rz))
    for rz in (0, 90, -90):
        m = Matrix.Rotation(math.radians(rz), 3, "Z")
        p.box(tuple(m @ Vector((0, -4.0, 3.2))), (7.6 if rz else 8.4, .4, .4), CONC, (0, 0, rz))
    p.box((-2.65, 4.0, 3.4), (3.1, .4, .85), CONC)
    p.box((2.15, 4.0, 3.4), (4.1, .4, .85), CONC)
    return [p]


@model
def BunkerRuin():
    """炸毀的碉堡：塌下來的混凝土板和鋼筋"""
    p = Part("BunkerRuin")
    rng = random.Random(7)
    p.poly(octagon(3.2, -.7), (0, 0, .78), CONC_D)
    for x, y, z, sx, sy, sz, a, b, c in ((-1.4, -.4, .7, 3.0, 2.4, .4, 18, -24, 12), (1.5, .5, .6, 2.8, 2.2, .4, -14, 26, 40), (.2, -1.9, .55, 2.3, .5, 1.3, 24, 4, 8), (-2.4, 1.5, .6, .5, 2.0, 1.5, 0, 14, 20), (2.5, -1.0, .5, .5, 1.6, 1.2, 4, -18, -25)):
        p.box((x, y, z), (sx, sy, sz), rng.choice((CONC, CONC_D)), (a, b, c))
    for i in range(16):
        a, d, s = rng.uniform(0, 6.28), rng.uniform(1.2, 3.8), rng.uniform(.2, .6)
        p.box((d * math.cos(a), d * math.sin(a), s * .3), (s, s * .8, s * .6), rng.choice((CONC, CONC_D, STONE)), (rng.uniform(-30, 30), rng.uniform(-30, 30), rng.uniform(0, 90)))
    for i in range(9):
        a, d = rng.uniform(0, 6.28), rng.uniform(.6, 2.4)
        o = Vector((d * math.cos(a), d * math.sin(a), .8))
        p.cyl(o, o + Vector((rng.uniform(-.5, .5), rng.uniform(-.5, .5), rng.uniform(.4, .9))), .025, C("5a3a28"), seg=4)
    return [p]


@model
def Wire():
    """鐵絲網：三根木樁拉起交叉的鐵絲"""
    p = Part("Wire")
    for x in (-2, 0, 2):
        p.box((x, 0, .45), (.1, .1, 1.2), WOOD_D, (0, 6 if x else -5, 0))
    for z0, z1 in ((.25, .95), (.95, .25), (.6, .6), (.3, .3), (.9, .9)):
        for s in (-1, 1):
            p.cyl((0, 0, z0), (2 * s, 0, z1), .014, C("4a4a48"), seg=3)
    for i in range(7):      # 纏成圈的刺鐵絲
        x = -1.8 + i * .6
        ring = [(x + .12 * math.cos(k), .3 * math.cos(k), .5 + .38 * math.sin(k)) for k in [j * math.pi / 4 for j in range(9)]]
        for q, r in zip(ring, ring[1:]):
            p.cyl(q, r, .012, C("5a4a40"), seg=3)
    return [p]
