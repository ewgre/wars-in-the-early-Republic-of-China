# 高畫質津浦線「藍鋼皮」特快：火車頭（含煤水車）、客車廂、鐵軌。blender -b -P hd_train.py -- 工作資料夾 輸出資料夾。車頭朝 -Y，軌面在 z=0.18
import sys, os; W, OUT = sys.argv[-2:]; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); os.makedirs(W, exist_ok=True); os.makedirs(OUT, exist_ok=True)
from kit import *
pi = math.pi; Z0 = .18
BK = mat('Black', (.018, .018, .02), .45, 0, .45, .6, 'paint', low=1., bump=.2, under=(.16, .15, .14)); IR = mat('Iron', (.055, .052, .05), .55, .7, .5, .7, low=.6); ST = mat('Steel', (.33, .32, .30), .3, 1, .4, .35, bump=.15); BR = mat('Brass', (.55, .36, .12), .3, 1, .3, .3, bump=.1)
RD = mat('Red', (.30, .025, .018), .5, 0, .5, .5, 'paint', bump=.2); BU = mat('Blue', (.022, .058, .15), .42, 0, .5, .5, 'paint', low=1.6, bump=.18, under=(.2, .19, .18)); CR = mat('Cream', (.55, .47, .30), .5, 0, .4, .5, 'paint', bump=.15); GL = mat('Glass', (.018, .022, .026), .08, 0, 0, .2, bump=.02)
RF = mat('Roof', (.075, .073, .07), .8, 0, .2, .7, bump=.5); WD = mat('Wood', (.13, .075, .04), .85, 0, .5, .8, 'wood', sc=.5, bump=.7, low=.3); CO = mat('Coal', (.012, .012, .013), .55, 0, 0, .1, sc=.3, bump=1.6); GV = mat('Gravel', (.21, .19, .165), .95, 0, 0, .5, sc=.25, bump=1.9); LN = mat('Lens', (.6, .57, .45), .12, .2, 0, .15, bump=.05)
_w = {}
def wheel(y, r, s, spokes):
    """輪子：同樣大小只烘一次；s 是左右"""
    c = Vector((s * .72, y, Z0 + r))
    if r not in _w:
        k = len(P); X = (1, 0, 0); lathe([(-.065, r - .09), (-.065, r - .005), (.05, r), (.055, r + .028), (.075, r + .028), (.075, r - .09), (-.065, r - .09)], c, X, ST, 36); lathe([(-.05, r - .13), (-.05, r - .085), (.06, r - .085), (.06, r - .13), (-.05, r - .13)], c, X, RD if r > .6 else BK, 36); lathe([(-.09, 0), (-.09, .10), (-.05, .15), (.07, .15)], c, X, RD if r > .6 else BK, 20)
        for i in range(spokes): a = i * 2 * pi / spokes; d = Vector((0, math.cos(a), math.sin(a))); cyl(c + d * .13, c + d * (r - .11), .034, RD if r > .6 else BK, .026, seg=7)
        if r > .6: loft([[c + Vector((x, math.cos(a) * q, math.sin(a) * q)) for a in [pi * (.62 + .76 * i / 9) for i in range(10)] + [pi * (1.38 - .76 * i / 9) for i in range(0)]] + [c + Vector((x, -(r - .30), math.sin(pi * 1.38) * (r - .13))), c + Vector((x, -(r - .30), math.sin(pi * .62) * (r - .13)))] for x, q in ((-.075, r - .12), (.0, r - .12))], RD, ang=30)
        bpy.context.view_layer.update(); _w[r] = (P[k:], c.copy(), s); return
    src, c0, s0 = _w[r]; T = Matrix.Translation(c) @ (Matrix.Identity(4) if s == s0 else Matrix.Rotation(pi, 4, 'Z')) @ Matrix.Translation(-c0)
    for o in src: inst(o, T @ o.matrix_world)
def axles(ys, r, spokes=9):
    for y in ys: [wheel(y, r, s, spokes) for s in (1, -1)]; cyl((-.7, y, Z0 + r), (.7, y, Z0 + r), .07, IR, seg=12)
def buffer(y, d):
    box((0, y, 1.06), (2.5, .12, .34), RD, bev=.015)
    for s in (-1, 1): lathe([(0, .13), (.05, .13), (.06, .085), (.30, .085), (.31, .055), (.42, .055), (.43, .21), (.455, .22), (.47, .20), (.475, 0)], (s * .86, y + d * .05, 1.06), (0, d, 0), IR, 24); rivets((s * .5, y + d * .063, .95), (s * .5, y + d * .063, 1.17), 3, (0, d, 0), RD, .02)
    box((0, y + d * .2, 1.02), (.18, .34, .22), IR, bev=.03); box((0, y + d * .38, 1.02), (.26, .12, .28), IR, bev=.04)
def bogie(y, r=.44, half=.95):
    axles((y - half, y + half), r)
    for s in (-1, 1): prism([(y - half - .25, .52), (y - half + .1, .80), (y + half - .1, .80), (y + half + .25, .52), (y + half + .2, .46), (y + half - .25, .64), (y - half + .25, .64), (y - half - .2, .46)], s * .93 - .04, s * .93 + .04, IR); [box((s * .95, y + q * half, Z0 + r), (.16, .26, .26), IR, bev=.03) for q in (-1, 1)]; [lathe([(k * .045, .10 if k % 2 else .075) for k in range(8)], (s * .93, y + q, .34), (0, 0, 1), IR, 14) for q in (-.2, .2)]
    box((0, y, .70), (1.8, .34, .2), IR, bev=.03)
def Loco():
    zb = 2.22; Y = (0, 1, 0)
    # 鍋爐：煙箱、鐵箍、火箱
    lathe([(0, .62), (.02, .70), (.04, .80), (1.10, .80), (1.12, .84), (1.17, .84), (1.19, .79)] + [q for k in range(4) for q in ((2.2 + k * 1.05, .79 + k * .012), (2.21 + k * 1.05, .806 + k * .012), (2.27 + k * 1.05, .806 + k * .012), (2.28 + k * 1.05, .79 + k * .012))] + [(7.35, .84)], (0, -4.75, zb), Y, BK, 48)
    lathe([(0, .64), (.03, .62), (.08, .50), (.13, .30), (.15, 0)], (0, -4.74, zb), (0, -1, 0), BK, 40); lathe([(0, .10), (.05, .09), (.09, .04), (.10, 0)], (0, -4.89, zb), (0, -1, 0), ST, 16); [box((math.cos(a) * .64, -4.77, zb + math.sin(a) * .64), (.09, .07, .13), IR, (0, 90 - math.degrees(a), 0), bev=.012) for a in [k * pi / 5 for k in range(10)]]; tube([(-.42, -4.86, zb + .16), (0, -4.93, zb + .16), (.42, -4.86, zb + .16)], .018, ST, 8)
    lathe([(0, .42), (.06, .36), (.12, .27), (.55, .23), (.62, .25), (.66, .31), (.72, .32), (.72, .24), (.40, .20)], (0, -4.15, zb + .72), (0, 0, 1), BK, 32); lathe([(0, .40), (.05, .33), (.30, .30), (.42, .24), (.50, .12), (.52, 0)], (0, -2.2, zb + .73), (0, 0, 1), BR, 32); lathe([(0, .38), (.05, .32), (.30, .30), (.38, .25), (.42, 0)], (0, -.6, zb + .75), (0, 0, 1), BK, 32)
    [lathe([(0, .05), (.16, .05), (.17, .07), (.22, .07), (.30, .02), (.31, 0)], (x, 1.5, zb + .82), (0, 0, 1), BR, 14) for x in (-.13, .13)]; lathe([(0, .02), (.20, .02), (.21, .06), (.30, .10), (.31, 0)], (0, .5, zb + .8), (0, 0, 1), BR, 16)
    lathe([(0, .0), (0, .21), (.03, .24), (.30, .24), (.33, .21)], (0, -4.62, zb + 1.06), Y, BK, 24); lathe([(0, .21), (.02, .19), (.04, .10), (.05, 0)], (0, -4.62, zb + 1.06), (0, -1, 0), LN, 24); box((0, -4.5, zb + .82), (.3, .3, .1), BK, bev=.02)
    for s in (-1, 1):
        box((s * 1.08, -.95, 1.52), (.52, 7.0, .05), BK, bev=.01); box((s * 1.32, -.95, 1.45), (.03, 7.0, .13), RD, bev=.006); tube([(s * .87, -4.5, zb + .28), (s * .90, -2, zb + .30), (s * .93, 2.5, zb + .32)], .02, ST, 8); [cyl((s * .80, y, zb + .27), (s * .92, y, zb + .30), .018, BR, seg=8) for y in (-4.2, -2.6, -1, .6, 2.1)]; tube([(s * .55, -4.0, zb + .62), (s * .72, -3.0, zb + .52), (s * .84, -1.5, zb + .12), (s * .86, .8, zb - .25)], .035, ST, 8)
        prism([(-2.75, 1.54), (-2.70, 1.74), (-2.45, 1.90), (-1.35, 1.90), (-1.1, 1.74), (-1.05, 1.54)], s * 1.0 - .20, s * 1.0 + .20, BK); lathe([(0, .0), (0, .17), (.03, .19), (1.2, .19), (1.23, .17), (1.23, 0)], (s * 1.02, .15, 1.78), Y, BK, 20)
        # 汽缸、連桿
        lathe([(0, 0), (.0, .27), (.03, .31), (.08, .31), (.10, .27), (.95, .27), (.97, .31), (1.02, .31), (1.05, .27), (1.05, 0)], (s * 1.06, -4.2, .98), Y, BK, 28); lathe([(0, 0), (0, .16), (1.05, .16), (1.05, 0)], (s * 1.06, -4.2, 1.36), Y, BK, 20); cyl((s * 1.06, -3.2, .98), (s * 1.06, -2.35, .98), .035, ST, seg=12); box((s * 1.06, -2.35, .98), (.12, .30, .22), ST, bev=.02); [box((s * 1.06, -2.75, .98 + q), (.09, 1.2, .05), ST, bev=.008) for q in (-.15, .15)]
        q = Z0 + .80 - .30; loft([[(s * 1.00 + a, y, z + b) for a, b in ((-.03, -w), (.03, -w), (.03, w), (-.03, w))] for y, z, w in ((-2.0, q, .10), (-1.8, q, .055), (-.4, q, .055), (-.2, q, .11), (0, q, .055), (1.4, q, .055), (1.62, q, .10))], ST, ang=20); [lathe([(0, .13), (.10, .13), (.13, .06), (.14, 0)], (s * .97, y, q), (s, 0, 0), ST, 18) for y in (-1.9, -.2, 1.5)]; loft([[(s * 1.09 + a, y, z + b) for a, b in ((-.028, -w), (.028, -w), (.028, w), (-.028, w))] for y, z, w in ((-2.42, .98, .09), (-2.2, .97, .05), (-.4, q + .03, .06), (-.12, q, .11))], ST, ang=20)
        box((s * .52, -.7, .98), (.09, 8.2, .52), IR, bev=.01); [box((s * 1.06, 2.95, z), (.42, .34, .035), IR, bev=.008) for z in (.55, .90)]; [box((s * 1.25, 2.95 + k * .17, .95), (.03, .03, .95), IR) for k in (-1, 1)]
    axles((-1.9, -.2, 1.5), .80, 14); axles((-4.35, -3.05), .45); buffer(-5.15, -1)
    for i in range(11): x = -1.0 + i * .2; tube([(x, -5.2, .84), (x * .8, -5.55, .50), (x * .55, -5.92 + abs(x) * .32, .27)], .026, RD, 7, 2)
    box((0, -5.2, .84), (2.2, .08, .08), RD, bev=.01); tube([(-1.0, -5.58, .27), (0, -5.93, .27), (1.0, -5.58, .27)], .035, RD, 8, 5)
    # 駕駛室
    for s in (-1, 1): box((s * 1.28, 2.85, 1.98), (.05, 1.5, .95), BK, bev=.01); [box((s * 1.28, y, 2.86), (.05, w, .82), BK, bev=.008) for y, w in ((2.16, .12), (2.88, .10), (3.54, .12))]; box((s * 1.28, 2.85, 3.26), (.05, 1.5, .12), BK); [box((s * 1.27, y, 2.86), (.016, .60, .80), GL) for y in (2.52,)]; box((s * 1.31, 2.85, 2.06), (.012, .95, .34), BR, bev=.004); box((s * 1.306, 2.85, 2.45), (.02, 1.5, .03), RD); tube([(s * 1.34, 3.66, 1.5), (s * 1.36, 3.68, 2.2), (s * 1.34, 3.66, 2.9)], .02, ST, 8)
    box((0, 2.12, 2.4), (2.56, .05, 1.8), BK); [box((s * .95, 2.09, 2.88), (.34, .03, .52), GL, bev=.01) for s in (-1, 1)]; box((0, 3.1, 1.50), (2.56, 2.0, .06), IR); box((0, 2.2, 2.0), (1.4, .16, 1.1), IR, bev=.04); [lathe([(0, .11), (.05, .11), (.06, 0)], (x, 2.28, z), Y, BR, 18) for x, z in ((-.35, 2.62), (0, 2.72), (.35, 2.62))]
    arc = lambda w, z, h, y, t=0: [(math.sin(a) * w, y, z + (math.cos(a) - math.cos(1.1)) * h - t) for a in [-1.1 + 2.2 * k / 14 for k in range(15)]]; loft([arc(1.60, 3.28, .75, y) + arc(1.57, 3.28, .75, y, .05)[::-1] for y in (1.85, 2.9, 4.0)], RF, ang=50)
    # 煤水車
    box((0, 6.55, 1.05), (2.3, 4.7, .24), IR, bev=.02); [box((s * 1.28, 6.55, 1.92), (.05, 4.6, 1.5), BK, bev=.012) for s in (-1, 1)]; box((0, 4.28, 1.75), (2.52, .05, 1.15), BK); box((0, 8.85, 1.92), (2.56, .05, 1.5), BK, bev=.01); [box((0, y, 2.68), (2.62, .08, .07), BK, bev=.015) for y in (4.28, 8.85)]; [box((s * 1.30, 6.55, 2.68), (.08, 4.65, .07), BK, bev=.015) for s in (-1, 1)]; [rivets((s * 1.306, 4.4, z), (s * 1.306, 8.7, z), 34, (s, 0, 0), BK, .013) for s in (-1, 1) for z in (1.24, 2.58)]; [box((s * 1.306, 6.55, 1.92), (.012, 1.9, .34), BR, bev=.004) for s in (-1, 1)]
    R.seed(7); g = [[(x, y, 2.35 + .62 * (1 - (x / 1.3) ** 2) * (1 - ((y - 6.2) / 2.2) ** 2 * .7) + R.uniform(-.06, .06)) for x in [-1.24 + 2.48 * i / 13 for i in range(14)]] for y in [4.34 + 4.44 * j / 20 for j in range(21)]]; loft(g, CO, caps=False, closed=False, ang=20)
    for k in range(40): x, y = R.uniform(-1.0, 1.0), R.uniform(4.6, 8.4); r = R.uniform(.05, .12); lathe([(-r, 0), (-r * .6, r * .8), (r * .2, r), (r * .8, r * .6), (r, 0)], (x, y, 2.38 + .62 * (1 - (x / 1.3) ** 2) * (1 - ((y - 6.2) / 2.2) ** 2 * .7)), (R.uniform(-1, 1), R.uniform(-1, 1), 1), CO, 6, ang=15, fine=True)
    bogie(5.35, .45, .72); bogie(7.75, .45, .72); buffer(8.95, 1)
def Coach():
    L = 5.6
    box((0, 0, 1.08), (2.5, L * 2, .22), IR, bev=.02); [box((s * 1.0, 0, .80), (.10, 4.4, .16), IR, bev=.02) for s in (-1, 1)]; [box((s * .7, y, .72), (.7, 1.1, .42), IR, bev=.03) for s, y in ((-1, -.6), (1, .7))]
    for s in (-1, 1):
        X = s * 1.36; box((X, 0, 1.68), (.05, 9.6, .98), BU, bev=.01); box((X, 0, 3.10), (.05, 9.6, .30), BU, bev=.01); box((X + s * .012, 0, 2.17), (.05, 9.62, .045), CR, bev=.008); box((X + s * .012, 0, 1.24), (.05, 9.62, .035), CR, bev=.006); box((X + s * .012, 0, 3.0), (.05, 9.62, .03), CR, bev=.006)
        n = 9; ys = [-4.27 + i * 1.0675 for i in range(n)]; ed = [-4.8] + [y + .53 for y in ys[:-1]] + [4.8]
        for i, y in enumerate(ed): box((X, y + (.09 if i == 0 else -.09 if i == n else 0), 2.57), (.05, .18 if i in (0, n) else .25, .78), BU, bev=.008); rivets((X + s * .027, y + (.09 if i == 0 else -.09 if i == n else 0), 1.30), (X + s * .027, y + (.09 if i == 0 else -.09 if i == n else 0), 2.10), 9, (s, 0, 0), BU, .012)
        for i, y in enumerate(ys):
            box((X - s * .015, y, 2.57), (.012, .84, .80), GL); [box((X, y, z), (.045, .84, .045), WD, bev=.006, fine=True) for z in (2.20, 2.60, 2.95)]; [box((X, y + q, 2.57), (.045, .045, .78), WD, bev=.006, fine=True) for q in (-.40, .40)]
        rivets((X + s * .027, -4.7, 1.32), (X + s * .027, 4.7, 1.32), 60, (s, 0, 0), BU, .012); rivets((X + s * .027, -4.7, 3.18), (X + s * .027, 4.7, 3.18), 60, (s, 0, 0), BU, .012); box((X + s * .03, 0, 1.70), (.012, 2.0, .26), BR, bev=.004)
    for e in (-1, 1):
        y = e * 4.8; box((0, y, 2.2), (2.7, .05, 2.05), BU, bev=.01); box((0, y + e * .03, 2.08), (.78, .03, 1.78), WD, bev=.015); box((0, y + e * .045, 2.52), (.50, .02, .62), GL, bev=.01); lathe([(0, .03), (.05, .025), (.06, 0)], (.28, y + e * .05, 1.98), (0, e, 0), BR, 12); [box((s * .92, y + e * .03, 2.52), (.40, .02, .66), GL, bev=.01) for s in (-1, 1)]
        for s in (-1, 1): tube([(s * 1.24, y + e * .70, 1.2), (s * 1.24, y + e * .70, 2.12), (s * .50, y + e * .70, 2.12), (s * .50, y + e * .70, 1.2)], .022, BR, 8, 1); [cyl((s * x, y + e * .70, 1.2), (s * x, y + e * .70, 2.1), .012, IR, seg=6) for x in (.68, .86, 1.04)]; cyl((s * 1.28, y + e * .66, 1.2), (s * 1.28, y + e * .66, 3.24), .03, IR, seg=10); [box((s * 1.32, y + e * .36, z), (.30, .52, .04), IR, bev=.008) for z in (.42, .74)]; [box((s * 1.30, y + e * (.36 + q), .72), (.30, .025, .72), IR) for q in (-.27, .27)]
        buffer(e * L, e)
    # 屋頂：兩側圓弧，中間高起的氣樓
    arc = lambda w, h, z, t, y: [(math.sin(a) * w / math.sin(1.25), y, z + (math.cos(a) - math.cos(1.25)) * h - t) for a in [-1.25 + 2.5 * k / 18 for k in range(19)]]
    loft([arc(1.46, .62, 3.22, 0, y) + arc(1.43, .62, 3.22, .05, y)[::-1] for y in (-5.6, -2.8, 0, 2.8, 5.6)], RF, ang=50); [box((s * .60, 0, 3.72), (.04, 9.0, .26), BU) for s in (-1, 1)]; [box((s * .625, -4.2 + i * .84, 3.73), (.012, .52, .15), GL, fine=True) for s in (-1, 1) for i in range(11)]; loft([arc(.74, .18, 3.84, 0, y) + arc(.72, .18, 3.84, .04, y)[::-1] for y in (-4.7, 0, 4.7)], RF, ang=50); [box((0, y, 3.72), (1.2, .04, .26), BU) for y in (-4.5, 4.5)]; [lathe([(0, .07), (.10, .07), (.11, .13), (.17, .11), (.19, 0)], (0, y, 3.95), (0, 0, 1), IR, 14) for y in (-3, -1, 1, 3)]
    bogie(-3.5); bogie(3.5)
def Track():
    R.seed(3); loft([[(x + R.uniform(-.04, .04), y, z + R.uniform(-.02, .02)) for x, z in ((-1.9, -.45), (-1.62, -.12), (-1.3, .015), (-.8, .03), (0, .02), (.8, .03), (1.3, .015), (1.62, -.12), (1.9, -.45))] for y in [-2.5 + .25 * i for i in range(21)]], GV, caps=False, closed=False, ang=20)
    for s in (-1, 1): loft([[(s * .745 + x, y, .045 + z) for x, z in ((-.065, 0), (.065, 0), (.065, .012), (.012, .025), (.012, .09), (.035, .10), (.035, .13), (-.035, .13), (-.035, .10), (-.012, .09), (-.012, .025), (-.065, .012))] for y in (-2.5, 2.5)], ST, ang=30)
    sl = None
    for i in range(8):
        y = -2.19 + i * .6257
        if sl is None: sl = box((0, y, -.005), (2.45, .22, .11), WD, bev=.012); bpy.context.view_layer.update()
        else: inst(sl, Matrix.Translation((R.uniform(-.04, .04), i * .6257, 0)) @ sl.matrix_world)
        [box((s * .745 + q, y, .062), (.05, .07, .03), IR, fine=True) for s in (-1, 1) for q in (-.09, .09)]
names = ['Loco', 'Coach', 'Track']; own = {}
for i, n in enumerate(names):
    k = len(P); part(n); globals()[n](); bpy.context.view_layer.update(); own[n] = P[k:]
    for o in own[n]: o.matrix_world = Matrix.Translation((i * 8, 0, 0)) @ o.matrix_world
    if n == 'Loco': _w = {r: v for r, v in _w.items() if False} if False else {r: (a, c + Vector((0, 0, 0)), s) for r, (a, c, s) in _w.items()}; bpy.context.view_layer.update(); OFF = 1
print('BUILT', len(P)); bake('Train', OUT); obs = []
for i, n in enumerate(names): a = join(own[n], n, (i * 8, 0, 0)); b_ = join([o for o in own[n] if not o.get('fine')], n + '_L1', (i * 8, 0, 0), {'Loco': .16, 'Coach': .16, 'Track': .25}[n]); a.location = b_.location = (0, 0, 0); bpy.context.view_layer.update(); export(OUT + f'\\{n}.fbx', [a, b_]); b_.hide_render = True; obs.append(a)
obs[1].location = (0, 15.3, 0); extra = []
for k in range(8): t = obs[2].copy(); S.collection.objects.link(t); t.location = (0, -7.5 + k * 5, 0); extra.append(t)
obs[2].hide_render = True
preview(OUT + '\\Train', W, obs + extra, (('t1', (-7.5, -10.5, 3.4), (0, 0, 1.7), 34), ('t2', (8.5, 9, 3.6), (0, 14, 1.8), 30), ('t3', (-5, -2, 2), (0, -1.5, 1.4), 32)))
