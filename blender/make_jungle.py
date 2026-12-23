"""叢林與沙漠植物的葉片貼圖（全部由程式運算）。
用法: blender --background --python make_jungle.py -- <Resources/Textures 資料夾> <預覽圖資料夾>
jungle.bytes: 1024x1024 RGBA。左下＝下半棕櫚葉、上半芭蕉葉；右下竹葉；左上蕨叢；右上沙漠乾草
"""
import numpy as np, os, sys, zlib, struct
OUT, PRE = sys.argv[sys.argv.index("--") + 1:][:2]
src = open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "make_textures.py"), encoding="utf-8").read()
exec(src.split("樹葉與草\n", 1)[1].split("rn = np.random", 1)[0])                    # 借用 M、xx、yy、Card
exec("def png" + src.split("def png", 1)[1].split("sheet =", 1)[0])
rn = np.random.default_rng(77)


def g(lo, hi, base=(.72, .90, .56)):
    return np.array(base) * rn.uniform(lo, hi) * np.array([rn.uniform(.9, 1.1), 1, rn.uniform(.85, 1.1)])


P = Card([.55, .66, .40])                                    # 棕櫚：中肋兩側排滿細長小葉
for i in range(150):
    t = i / 150; x = .02 + .93 * t; ln = .47 * np.sin(np.pi * min(1, .12 + t * .86)) ** .6 * (1 - .25 * t)
    for s in (-1, 1):
        P.leaf(x, .5, s * (1.18 - .62 * t + rn.normal(0, .05)), max(.05, ln * rn.uniform(.85, 1.05)), .0085, g(.55, 1.08))
P.stem(0, .5, .97, .5, .012, np.array([.62, .62, .36]))
B = Card([.60, .74, .38])                                    # 芭蕉：一整片大葉，邊緣有撕裂
u = xx; hw = .44 * np.clip(np.sin(np.pi * np.clip(u * .97 + .02, 0, 1)), 0, 1) ** .42
v = (yy - .5) / np.maximum(hw, 1e-3); slant = u - np.abs(yy - .5) * .55
tear = np.zeros((M, M), bool)
for i in range(26):
    c, d, side = rn.uniform(.08, .9), rn.uniform(.25, .8), rn.choice([-1, 1])
    tear |= (np.abs(slant - c) < .006 * (np.abs(v) - d) / (1 - d) * 1.6) & (np.abs(v) > d) & (np.sign(yy - .5) == side)
m = (np.abs(v) < 1) & (u > .01) & (u < .99) & ~tear
rib = .5 + .5 * np.sin(slant * 2 * np.pi * 46)
lum = (.80 + .13 * rib + .14 * (yy > .5) - .16 * np.abs(v) ** 3)[..., None]
B.rgb = np.array([.66, .84, .40]) * lum; edge = np.clip((np.abs(v) - .9) * 8, 0, 1)[..., None] * .6
B.rgb = B.rgb * (1 - edge) + np.array([.62, .52, .28]) * edge; B.a = m * 1.0
B.stem(0, .5, .98, .5, .016, np.array([.86, .92, .58]))
K = Card([.62, .72, .40])                                    # 竹葉：左邊是小枝，一簇簇細長葉往下垂
for i in range(9):
    y0 = .5 + rn.normal(0, .03); ex, ey = rn.uniform(.55, .95), rn.uniform(.12, .9); K.stem(.02, y0, ex, ey, .004, np.array([.58, .60, .34]))
    for k in range(15):
        t = .15 + .85 * k / 15; K.leaf(.02 + (ex - .02) * t, y0 + (ey - y0) * t, rn.uniform(-1.25, .75), rn.uniform(.10, .17), .0125, g(.58, 1.1, (.80, .90, .52)))
F = Card([.46, .60, .32])                                    # 蕨叢：由底部散開的羽狀葉
for i in range(17):
    a = 1.57 + (i - 8) * .135 + rn.normal(0, .05); L = rn.uniform(.62, .95) * (1 - abs(i - 8) * .035); bx = .5 + (i - 8) * .012; col = g(.55, 1.05, (.66, .88, .46)); px, py = bx, 0.
    for k in range(1, 21):
        t = k / 20; w = a + (a - 1.57) * t * 1.1; nx, ny = px + np.cos(w) * L / 20, py + np.sin(w) * L / 20 * (1 - .35 * t * abs(a - 1.57)); F.stem(px, py, nx, ny, .0045, col * .7)
        if k > 3:
            for s in (-1, 1):
                F.leaf(nx, ny, w + s * 1.05, .105 * (1.05 - t) ** .7 + .012, .0085, col * (.6 + .5 * t))
        px, py = nx, ny
S = Card([.80, .72, .48])                                    # 乾草：稀疏帶刺的枯枝和黃葉
for i in range(70):
    x = rn.uniform(.32, .68); lean = (x - .5) * 2.6 + rn.normal(0, .3); h = rn.uniform(.3, .85); px, py = x, .0; col = np.array([.92, .82, .54]) * rn.uniform(.55, 1.1)
    for k in range(9):
        t = (k + 1) / 9; nx, ny = np.clip(x + lean * h * t * .7, .03, .97), h * t * (1 - .25 * abs(lean) * t); S.stem(px, py, nx, ny, .0048 * (1 - t) + .0016, col * (.6 + .4 * t))
        if k % 2: S.leaf(nx, ny, rn.uniform(0, 3.14), .06, .006, col)
        px, py = nx, ny


def tuft(c):
    o = c.out(); o[:8, :, 3] = c.a[8:9]; return o


half = lambda c: c.out()[::2]
im = np.concatenate([np.concatenate([np.concatenate([half(P), half(B)], 0), K.out()], 1), np.concatenate([tuft(F), tuft(S)], 1)], 0)
atlas = (np.clip(im, 0, 1) * 255 + .5).astype(np.uint8); atlas.tofile(os.path.join(OUT, "jungle.bytes"))
bg = atlas[..., :3] * (atlas[..., 3:] / 255.) + np.array([150, 170, 200]) * (1 - atlas[..., 3:] / 255.); png(os.path.join(PRE, "tex_jungle.png"), bg.astype(np.uint8)); print("JUNGLE OK", atlas.shape)