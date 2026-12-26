"""民國遊戲模型產生器 (Blender 4.5+)
用法: blender --background --python build_models.py -- <fbx輸出資料夾> <預覽圖資料夾>
所有模型面向 Blender -Y，匯入 Unity 後面向 +Z。
顏色存在頂點色；alpha=0 代表夜間會發光（窗戶、燈籠、車燈）。
"""
import bpy, bmesh, math, os, sys, random
from mathutils import Vector, Matrix, Euler

argv = sys.argv[sys.argv.index("--") + 1:]
OUT, PREVIEW = argv[0], argv[1]
os.makedirs(OUT, exist_ok=True)
os.makedirs(PREVIEW, exist_ok=True)
random.seed(7)


def C(h, glow=False):
    h = h.lstrip("#")
    return (int(h[0:2], 16) / 255, int(h[2:4], 16) / 255, int(h[4:6], 16) / 255, 0.0 if glow else 1.0)


SKIN, SKIN_D = C("d9a67c"), C("c48f66")
HAIR, BLACK, STEEL, IRON = C("1d1815"), C("201e1e"), C("aab0b5"), C("4a4d50")
WOOD, WOOD_D, WOOD_R = C("7a5233"), C("4a3122"), C("7d2a20")
TILE, TILE_D = C("4c5358"), C("3a4045")
BRICK, BRICK_L, PLASTER, STONE = C("7f7d78"), C("95928a"), C("cfc6b2"), C("8a877f")
GLASS, LAMP = C("e8b765", True), C("ffcf7a", True)
CARGLASS = C("56666b")
RED, GOLD, CANVAS, LEATHER = C("a62a20"), C("c79a3b"), C("a3946d"), C("5d3a22")


class Part:
    """一個網格物件；座標用模型空間，pivot 是關節位置。"""

    def __init__(self, name, pivot=(0, 0, 0), parent=None):
        self.name, self.pivot, self.parent = name, Vector(pivot), parent
        self.v, self.f, self.c = [], [], []

    def add(self, verts, faces, col):
        o = len(self.v)
        self.v += [Vector(p) for p in verts]
        self.f += [tuple(i + o for i in f) for f in faces]
        self.c += [col] * len(faces)
        return self

    def box(self, c, s, col, rot=(0, 0, 0), top=(1, 1)):
        m = Euler([math.radians(a) for a in rot]).to_matrix()
        c = Vector(c)
        vs = []
        for z in (-.5, .5):
            k = top if z > 0 else (1, 1)
            for x, y in ((-.5, -.5), (.5, -.5), (.5, .5), (-.5, .5)):
                vs.append(c + m @ Vector((x * s[0] * k[0], y * s[1] * k[1], z * s[2])))
        return self.add(vs, [(3, 2, 1, 0), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], col)

    def tube(self, path, col, seg=10, fn=None):
        """path: [(中心, 半徑x, 半徑另一軸)]"""
        n = len(path)
        cs = [Vector(p[0]) for p in path]
        vs, fs = [], []
        for i in range(n):
            t = (cs[min(i + 1, n - 1)] - cs[max(i - 1, 0)]).normalized()
            ref = Vector((1, 0, 0)) if abs(t.x) < .9 else Vector((0, 1, 0))
            a = (ref - t * ref.dot(t)).normalized()
            b = t.cross(a)
            for k in range(seg):
                w = 2 * math.pi * k / seg
                q = fn(w, i) if fn else 1
                vs.append(cs[i] + a * math.cos(w) * path[i][1] * q + b * math.sin(w) * path[i][2] * q)
        for i in range(n - 1):
            for k in range(seg):
                k2 = (k + 1) % seg
                fs.append((i * seg + k, i * seg + k2, (i + 1) * seg + k2, (i + 1) * seg + k))
        fs.append(tuple(reversed(range(seg))))
        fs.append(tuple((n - 1) * seg + k for k in range(seg)))
        return self.add(vs, fs, col)

    def cyl(self, a, b, r, col, r2=None, seg=10):
        r2 = r if r2 is None else r2
        return self.tube([(a, r, r), (b, r2, r2)], col, seg)

    def ball(self, c, r, col, seg=10, rings=6):
        if not hasattr(r, "__len__"):
            r = (r, r, r)
        c = Vector(c)
        path = []
        for i in range(rings + 1):
            w = math.pi * i / rings
            s = max(math.sin(w), .02)
            path.append(((c.x, c.y, c.z - math.cos(w) * r[2]), r[0] * s, r[1] * s))
        return self.tube(path, col, seg)

    def poly(self, pts, axis_vec, col):
        """把平面多邊形沿 axis_vec 擠出"""
        n = len(pts)
        d = Vector(axis_vec)
        vs = [Vector(p) for p in pts] + [Vector(p) + d for p in pts]
        fs = [tuple(reversed(range(n))), tuple(range(n, 2 * n))]
        fs += [(i, (i + 1) % n, (i + 1) % n + n, i + n) for i in range(n)]
        return self.add(vs, fs, col)

    def roof(self, c, w, d, h, col=TILE, over=.8, lift=.35, ribs=True):
        """中式瓦頂：凹曲屋面、翹角、瓦壟、屋脊。c 是屋簷高度中心。"""
        cx, cy, cz = c
        W, D = w / 2 + over, d / 2 + over
        nx, ny = 10, 12

        def z(u, v):
            a = 1 - abs(v)
            return cz + h * (a ** 1.35) + lift * abs(u) ** 4 * abs(v) ** 2

        vs, fs = [], []
        for th in (0, -.14):
            for i in range(nx + 1):
                for j in range(ny + 1):
                    u, v = i / nx * 2 - 1, j / ny * 2 - 1
                    vs.append((cx + u * W, cy + v * D, z(u, v) + th))
        S = (nx + 1) * (ny + 1)
        idx = lambda i, j: i * (ny + 1) + j
        for i in range(nx):
            for j in range(ny):
                q = (idx(i, j), idx(i + 1, j), idx(i + 1, j + 1), idx(i, j + 1))
                fs.append(q)
                fs.append(tuple(S + k for k in reversed(q)))
        edge = [idx(i, 0) for i in range(nx + 1)] + [idx(nx, j) for j in range(1, ny + 1)] + \
               [idx(i, ny) for i in range(nx - 1, -1, -1)] + [idx(0, j) for j in range(ny - 1, 0, -1)]
        for k in range(len(edge)):
            a, b = edge[k], edge[(k + 1) % len(edge)]
            fs.append((a, a + S, b + S, b))
        self.add(vs, fs, col)
        if ribs:
            n = int(2 * W / .55)
            for r in range(n + 1):
                u = r / n * 2 - 1
                for s in (-1, 1):
                    p = [((cx + u * W * .985, cy + s * k / 5 * D, z(u, s * k / 5) + .03), .07, .07) for k in range(6)]
                    self.tube(p, TILE_D, 5)
        p = [((cx + u * W, cy, z(u, 0) + .12 + .25 * abs(u) ** 4), .16, .2) for u in [k / 8 * 2 - 1 for k in range(9)]]
        self.tube([(a, .15, .22) for a, _, _ in p], TILE_D, 6)
        for s in (-1, 1):  # 山牆三角
            x = cx + s * (w / 2 - .12)
            self.poly([(x - .1, cy - d / 2, cz - .05), (x - .1, cy + d / 2, cz - .05), (x - .1, cy, cz + h * .86)], (.2, 0, 0), BRICK)

    def window(self, c, w, h, frame=WOOD_D, face=-1, axis="y"):
        x, y, z = c
        if axis == "y":
            self.box((x, y, z), (w + .2, .16, h + .2), frame)
            self.box((x, y + face * .06, z), (w, .1, h), GLASS)
            for k in range(1, 4):
                self.box((x - w / 2 + w * k / 4, y + face * .12, z), (.05, .05, h), frame)
            for k in range(1, 3):
                self.box((x, y + face * .12, z - h / 2 + h * k / 3), (w, .05, .05), frame)
        else:
            self.box((x, y, z), (.16, w + .2, h + .2), frame)
            self.box((x + face * .06, y, z), (.1, w, h), GLASS)
            for k in range(1, 4):
                self.box((x + face * .12, y - w / 2 + w * k / 4, z), (.05, .05, h), frame)

    def lantern(self, c):
        x, y, z = c
        self.cyl((x, y, z + .28), (x, y, z + .55), .015, BLACK, seg=4)
        self.ball((x, y, z), (.24, .24, .27), C("e0402c", True), 8, 6)
        self.cyl((x, y, z + .22), (x, y, z + .29), .11, GOLD, seg=8)
        self.cyl((x, y, z - .29), (x, y, z - .22), .11, GOLD, seg=8)
        self.cyl((x, y, z - .5), (x, y, z - .28), .03, GOLD, seg=5)


MODELS = {}


def model(fn):
    MODELS[fn.__name__] = fn
    return fn


# ---------------------------------------------------------------- 材質分類：顏色決定貼圖種類，編號寫進頂點色 alpha
# 0 素面 1 布 2 皮膚 3 皮革 4 金屬 5 木 6 瓦 7 磚 8 灰泥 9 石塊 10 葉叢 11 稻草 12 毛髮 15 岩石
MAT_OF = {}
for _i, _s in {1: "7c2f26 a3946d a08d62 917f57 9c2d24", 2: "d9a67c c48f66 9c6250 a86c58 9a5a4a", 3: "5d3a22 6b4529 4d3220 5a3722 26211e 8a6a48 3a2a20",
               4: "aab0b5 4a4d50 c79a3b c9c9c4 b8a26b 8d7a4c 7c8084 85898d 6b5730 555b4e", 5: "6b3f24 5c2f1a 7a5233 4a3122 7d2a20 5a3a22 5f2c22 5c2a20", 6: "4c5358 5d5236 7a6a54 4f6a55",
               7: "7f7d78 6f7275 8a4636", 8: "cfc6b2 a5a39b a58a63 8f8d85 8e2f24", 9: "8a877f 95928a", 11: "b39a5c a68d52 bfa355 c7a765 b09458", 12: "1d1815", 15: "7d7a72"}.items():
    for _h in _s.split():
        MAT_OF[_h] = _i
CUR = ""


def mat_id(col):
    h = "%02x%02x%02x" % tuple(int(round(c * 255)) for c in col[:3])
    if h in MAT_OF:
        return MAT_OF[h]
    if CUR.startswith("Horse"):
        return 12
    if CUR in ("Car", "Truck", "Rickshaw", "Stall", "Jar", "Lamp", "Sandbag", "Pistol"):
        return 0
    if h == "201e1e":
        return 1 if CUR in HUMANS else 5
    if CUR in HUMANS or CUR in ("Dadao", "Spear", "Rifle", "Flag", "Tent", "Parasol", "Stage", "Katana", "Axe", "Staff", "Guandao") or CUR.startswith(("Gear", "Arm")):
        return 1
    return 8


HUMANS = set()


def build_leaves(p):
    me = bpy.data.meshes.new(p.name)
    me.from_pydata(p.v, [], p.f)
    me.uv_layers.new(name="UV")
    me.color_attributes.new("Col", "BYTE_COLOR", "CORNER")
    uv, ca = me.uv_layers["UV"], me.color_attributes["Col"]      # 兩層都建好才取用，否則舊參照會失效
    for poly in me.polygons:
        poly.use_smooth = True
        for li in poly.loop_indices:
            uv.data[li].uv = p.uv[li]
            ca.data[li].color_srgb = p.c[poly.index]
    me.normals_split_custom_set(p.n)
    me.materials.append(MAT)
    ob = bpy.data.objects.new(p.name, me)
    bpy.context.collection.objects.link(ob)
    return ob


def build(parts):
    objs = {}
    for p in parts:
        if isinstance(p, Leaves):
            objs[p.name] = (build_leaves(p), p)
            continue
        me = bpy.data.meshes.new(p.name)
        me.from_pydata([v - p.pivot for v in p.v], [], p.f)
        bm = bmesh.new()
        bm.from_mesh(me)
        cols = bm.faces.layers.int.new("c")
        bm.faces.ensure_lookup_table()
        for i, fc in enumerate(bm.faces):
            fc[cols] = i
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        bmesh.ops.triangulate(bm, faces=[fc for fc in bm.faces if len(fc.verts) > 4], ngon_method="EAR_CLIP")
        bm.to_mesh(me)
        bm.free()
        ca = me.color_attributes.new("Col", "BYTE_COLOR", "CORNER")
        src = [d.value for d in me.attributes["c"].data]
        for poly in me.polygons:
            col = p.c[src[poly.index]]
            if col[3] > .5:
                col = (col[0], col[1], col[2], (255 - 8 * mat_id(col)) / 255)
            poly.use_smooth = True
            for li in poly.loop_indices:
                ca.data[li].color_srgb = col
        me.set_sharp_from_angle(angle=math.radians(38))
        me.materials.append(MAT)
        ob = bpy.data.objects.new(p.name, me)
        bpy.context.collection.objects.link(ob)
        objs[p.name] = (ob, p)
    for ob, p in objs.values():
        ob.location = p.pivot  # 關節階層由 Unity 端 Rig 接上，避免 FBX 軸向轉換讓子關節位移
    return [o for o, _ in objs.values()]


# ---------------------------------------------------------------- 人物
def human(coat, pants, shoes=BLACK, hat=None, hatc=None, belt=None, skirt=0, hair=True, straps=None,
          puttee=None, female=False, trim=None, scarf=None, collar=None):
    w = .88 if female else 1
    t = Part("Torso", (0, 0, .95))
    t.tube([((0, 0, .86), .165 * w, .125), ((0, 0, .98), .165 * w, .125), ((0, 0, 1.1), .15 * w, .115),
            ((0, -.01, 1.28), .19 * w, .135), ((0, 0, 1.4), .205 * w, .125), ((0, 0, 1.45), .175 * w, .105), ((0, 0, 1.49), .1, .085),
            ((0, 0, 1.5), .06, .06)], coat, 20)
    if skirt:
        t.tube([((0, 0, 1.0), .168 * w, .13), ((0, 0, .9), .192, .15), ((0, 0, .9 - skirt * .5), .2, .165),
                ((0, 0, .9 - skirt), .22, .195)], coat, 32, lambda w, i: 1 + (0, .008, .025, .05)[i] * math.sin(w * 8 + i * .5))
    t.tube([((0, 0, 1.46), .075, .075), ((0, -.005, 1.56), .07, .07)], collar or coat, 10)
    t.cyl((0, 0, 1.5), (0, -.01, 1.6), .052, SKIN)
    if trim:
        for z in (1.36, 1.25, 1.14, 1.03):
            t.ball((0, -.137, z), .014, trim, 6, 4)
    if belt:
        t.tube([((0, 0, 1.0), .175 * w, .138), ((0, 0, 1.06), .17 * w, .134)], belt, 14)
        t.box((0, -.137, 1.03), (.06, .02, .05), GOLD)
        for s in (-1, 1):
            t.box((s * .1, -.13, 1.0), (.09, .06, .09), belt)
            t.box((s * .085, -.133, 1.31), (.085, .022, .09), coat, (-4, 0, s * 8))          # 胸前口袋
            t.box((s * .085, -.142, 1.352), (.092, .016, .022), coat, (-4, 0, s * 8))
        t.box((0, -.138, 1.24), (.03, .014, .36), coat)
    if straps:
        t.box((0, -.128, 1.24), (.035, .03, .47), straps, (3, 38, 0))
        t.box((0, .122, 1.24), (.035, .03, .47), straps, (-3, 38, 0))
    if scarf:
        t.tube([((0, 0, 1.47), .11, .1), ((0, -.01, 1.52), .1, .1), ((0, 0, 1.56), .085, .085)], scarf, 10)
        t.box((.06, -.14, 1.36), (.08, .03, .26), scarf, (6, 0, 6))
    h = Part("Head", (0, 0, 1.55), "Torso")
    head_mesh(h)
    if hair:
        h.tube([((0, .032, 1.6), .072, .068), ((0, .03, 1.64), .082, .082), ((0, .021, 1.7), .088, .092), ((0, .004, 1.752), .084, .1), ((0, .001, 1.784), .064, .077), ((0, .003, 1.806), .02, .025)], HAIR, 18)
    if female:
        h.ball((0, .12, 1.68), (.055, .05, .055), HAIR, 8, 6)
        h.cyl((-.09, .12, 1.7), (.09, .12, 1.72), .008, GOLD, seg=5)
    H = hatc
    if hat == "fedora":
        h.tube([((0, 0, 1.735), .175, .2), ((0, 0, 1.75), .165, .19)], H, 16)
        h.tube([((0, 0, 1.745), .1, .117), ((0, .005, 1.82), .095, .11), ((0, .01, 1.86), .07, .09)], H, 14)
        h.tube([((0, 0, 1.75), .103, .12), ((0, 0, 1.775), .102, .119)], BLACK, 14)
    elif hat == "straw":
        h.tube([((0, 0, 1.7), .29, .29), ((0, 0, 1.78), .15, .15), ((0, 0, 1.87), .015, .015)], H, 16)
    elif hat == "skull":
        h.tube([((0, 0, 1.72), .093, .11), ((0, 0, 1.78), .083, .098), ((0, 0, 1.83), .03, .035)], H, 12)
        h.ball((0, 0, 1.84), .017, RED, 6, 4)
    elif hat in ("peaked", "field", "octagon"):
        big = {"peaked": .125, "field": .095, "octagon": .115}[hat]
        seg = 8 if hat == "octagon" else 14
        h.tube([((0, 0, 1.715), .093, .111), ((0, 0, 1.755), .094, .112), ((0, 0, 1.8), big, big + .014),
                ((0, .01, 1.825), big * .8, big * .85)], H, seg)
        h.box((0, -.135, 1.725), (.14, .085, .012), BLACK if hat == "peaked" else H, (14, 0, 0))
        h.ball((0, -.118, 1.765), .014, RED if hat == "octagon" else GOLD, 6, 4)
        if hat == "field":  # 帽垂布
            for s in (-1, 0, 1):
                h.box((s * .06, .105 - abs(s) * .02, 1.63), (.055, .012, .18), H, (-8, 0, s * 25))
    parts = [t, h]
    for s, n in ((1, "L"), (-1, "R")):
        k = w
        a = Part("Arm" + n, (s * .205 * k, 0, 1.42), "Torso")
        a.ball((s * .186 * k, 0, 1.394), (.068, .066, .058), coat, 14, 8)
        a.tube([((s * .205 * k, 0, 1.41), .054, .06), ((s * .235 * k, 0, 1.14), .048, .05)], coat, 10)
        fo = Part("Fore" + n, (s * .235 * k, 0, 1.14), "Arm" + n)
        fo.ball((s * .235 * k, 0, 1.14), .05, coat, 8, 6)
        fo.tube([((s * .235 * k, 0, 1.14), .049, .05), ((s * .245 * k, -.01, .9), .042, .042)], coat, 10)
        fo.tube([((s * .245 * k, -.01, .92), .026, .03), ((s * .247 * k, -.015, .85), .024, .043),
                 ((s * .247 * k, -.02, .805), .018, .034)], SKIN, 10)
        for j in range(4):
            fo.cyl((s * .247 * k, -.044 + j * .016, .812), (s * .238 * k, -.044 + j * .016, .768), .0088, SKIN, .007, 5)
        fo.box((s * .225 * k, -.055, .86), (.02, .022, .065), SKIN, (18, 0, 0))
        l = Part("Leg" + n, (s * .09 * k, 0, .92), None)
        l.tube([((s * .09 * k, 0, .95), .085, .1), ((s * .092 * k, 0, .75), .08, .085),
                ((s * .094 * k, 0, .5), .058, .062)], pants, 10)
        sh = Part("Shin" + n, (s * .094 * k, 0, .5), "Leg" + n)
        low = puttee or pants
        sh.ball((s * .094 * k, 0, .5), .06, pants, 8, 6)
        sh.tube([((s * .094 * k, 0, .49), .058, .06), ((s * .094 * k, .012, .35), .055, .062),
                 ((s * .094 * k, 0, .1), .04, .045)], low, 10)
        if puttee:
            for i in range(4):
                z = .17 + i * .075
                sh.tube([((s * .094 * k, .006, z), .052, .058), ((s * .094 * k, .006, z + .015), .052, .058)], C("8b7f5e"), 10)
        sh.tube([((s * .094 * k, .055, .05), .042, .045), ((s * .094 * k, -.05, .045), .048, .042),
                 ((s * .094 * k, -.15, .03), .035, .026)], shoes, 8)
        parts += [a, fo, l, sh]
    return parts


@model
def Hero():
    return human(C("2f3b46"), C("3a332c"), LEATHER, None, None, LEATHER, .22, straps=LEATHER, trim=GOLD, scarf=C("9c2d24"))
@model
def CivMan():
    return human(C("3d4f66"), C("23232a"), BLACK, "skull", BLACK, skirt=.72, trim=C("1d2430"))
@model
def CivGent():
    return human(C("4b4038"), C("4b4038"), BLACK, "fedora", C("2c2724"), skirt=.14, collar=C("d8d2c4"), trim=BLACK)
@model
def CivWoman():
    return human(C("8c3a4a"), C("c9a78c"), C("6d2230"), skirt=.62, female=True, trim=GOLD)
@model
def Farmer():
    return human(C("74777a"), C("4a5560"), C("7a5f3c"), "straw", C("c7a765"), skirt=.1, trim=C("50555a"))
@model
def Bandit():
    return human(C("4a3527"), C("2b2622"), BLACK, "skull", C("5d2620"), RED, .15, puttee=C("6f6752"), straps=LEATHER)
@model
def Police():
    return human(C("23262e"), C("23262e"), BLACK, "peaked", C("23262e"), BLACK, .16, puttee=C("d2ccbb"), trim=GOLD)
@model
def Warlord():
    return human(C("6b7480"), C("6b7480"), BLACK, "peaked", C("6b7480"), LEATHER, .18, puttee=C("6b7480"), straps=LEATHER, trim=GOLD)
@model
def Nra():
    return human(C("5d6a55"), C("5d6a55"), BLACK, "peaked", C("5d6a55"), LEATHER, .16, puttee=C("77785c"), straps=LEATHER)
@model
def RedArmy():
    return human(C("7d8a94"), C("7d8a94"), C("7a5f3c"), "octagon", C("7d8a94"), LEATHER, .14, puttee=C("98a0a4"), collar=RED)
@model
def Japan():
    return human(C("9b8a58"), C("9b8a58"), LEATHER, "field", C("9b8a58"), LEATHER, .16, puttee=C("a3946d"), straps=LEATHER)


def horse_parts(B, M, HOOF=C("2a221c")):
    b = Part("Body", (0, 0, 1.2))
    b.tube([((0, .84, 1.3), .08, .1), ((0, .76, 1.28), .2, .22), ((0, .55, 1.24), .27, .3), ((0, .2, 1.18), .27, .3),
            ((0, -.2, 1.17), .275, .32), ((0, -.5, 1.22), .24, .32), ((0, -.72, 1.26), .17, .24), ((0, -.82, 1.28), .08, .12)], B, 16)
    for s in (-1, 1):
        b.ball((s * .13, -.52, 1.2), (.135, .2, .25), B, 12, 8)
        b.ball((s * .13, .52, 1.23), (.155, .28, .27), B, 12, 8)
    b.tube([((0, .42, 1.215), .286, .318), ((0, .2, 1.18), .29, .322), ((0, -.1, 1.172), .291, .327), ((0, -.28, 1.18), .286, .333)], C("7c2f26"), 28, lambda w, i: 1 if math.sin(w) > -.2 else .84)
    for s in (-1, 1):
        b.box((s * .3, -.02, 1.12), (.02, .05, .5), LEATHER)
        b.box((s * .32, -.02, .85), (.1, .14, .03), IRON)
    b.tube([((0, -.2, 1.57), .1, .06), ((0, -.1, 1.52), .16, .045), ((0, .15, 1.52), .19, .05), ((0, .3, 1.6), .15, .05)], LEATHER, 10)
    n = Part("Neck", (0, -.62, 1.35), "Body")
    n.tube([((0, -.5, 1.28), .17, .25), ((0, -.72, 1.5), .13, .2), ((0, -.93, 1.75), .1, .15), ((0, -1.05, 1.93), .085, .11)], B, 12)
    for i in range(9):
        k = i / 8
        n.box((0, -.5 - .5 * k, 1.56 + .44 * k), (.05, .15, .2), M, (-45, 0, 0), (.4, .7))
    h = Part("HeadH", (0, -1.03, 1.92), "Neck")
    h.tube([((0, -.98, 1.95), .08, .1), ((0, -1.1, 1.92), .1, .13), ((0, -1.3, 1.78), .075, .1), ((0, -1.47, 1.65), .06, .07),
            ((0, -1.54, 1.6), .045, .05)], B, 10)
    h.box((0, -1.24, 1.87), (.035, .22, .02), C("d9cfc0"), (36, 0, 0))
    for s in (-1, 1):
        h.tube([((s * .05, -1.01, 2.02), .03, .02), ((s * .06, -1.01, 2.1), .025, .015), ((s * .06, -1.02, 2.16), .005, .005)], B, 6)
        h.ball((s * .088, -1.17, 1.9), (.018, .026, .024), BLACK, 6, 4)
        h.box((s * .084, -1.25, 1.79), (.012, .02, .24), LEATHER, (-50, 0, 0))
    h.tube([((0, -1.37, 1.73), .078, .098), ((0, -1.39, 1.715), .076, .095)], LEATHER, 10)
    t = Part("Tail", (0, .82, 1.36), "Body")
    t.tube([((0, .8, 1.37), .04, .04), ((0, .95, 1.28), .06, .06), ((0, 1.02, .95), .08, .07), ((0, 1.0, .6), .03, .03)], M, 8)
    parts = [b, n, h, t]
    for nm, y, z, hind in (("F", -.52, 1.1, 0), ("H", .58, 1.14, 1)):
        for s, sd in ((1, "L"), (-1, "R")):
            x = s * .16
            l = Part("Leg" + nm + sd, (x, y, z), "Body")
            kn = (x, y + (.08 if hind else 0), .6)
            l.tube([((x, y, z + .06), .11, .17 if hind else .13), ((x, y - (.03 if hind else 0), .85), .08, .1), (kn, .052, .06)], B, 10)
            c = Part("Cannon" + nm + sd, kn, "Leg" + nm + sd)
            c.ball(kn, .057, B, 8, 6)
            c.tube([(kn, .048, .052), ((x, kn[1], .35), .036, .04), ((x, kn[1], .14), .045, .05), ((x, kn[1] - .03, .08), .045, .05)], M, 8)
            c.tube([((x, kn[1] - .03, .09), .05, .06), ((x, kn[1] - .045, 0), .065, .078)], HOOF, 8)
            parts += [l, c]
    return parts


@model
def Horse():
    return horse_parts(C("6e4226"), C("1f1712"))
@model
def HorseWhite():
    return horse_parts(C("d6d0c4"), C("b4ada0"), C("5a5248"))
@model
def HorseBlack():
    return horse_parts(C("2f2925"), C("141110"))
@model
def HorseGold():
    return horse_parts(C("a8763f"), C("e0cfa8"))


# ---------------------------------------------------------------- 武器（握把在原點，刀刃/槍口朝 -Y）
@model
def Dadao():
    p = Part("Dadao")
    p.cyl((0, .16, 0), (0, -.1, 0), .017, C("8c2a20"), seg=8)
    p.tube([((0, .2, 0), .035, .035), ((0, .185, 0), .035, .035)], GOLD, 8)
    p.box((0, -.11, 0), (.03, .025, .13), GOLD)
    p.poly([(-.005, -.12, -.03), (-.005, -.12, .025), (-.005, -.6, .035), (-.005, -.74, .07), (-.005, -.7, -.03), (-.005, -.55, -.075), (-.005, -.3, -.05)], (.01, 0, 0), STEEL)
    p.box((0, .24, -.06), (.05, .02, .16), RED, (20, 0, 0))
    return [p]
@model
def Spear():
    p = Part("Spear")
    p.cyl((0, .9, 0), (0, -1.3, 0), .018, WOOD, seg=8)
    p.poly([(-.006, -1.3, -.02), (-.006, -1.3, .02), (-.006, -1.4, .045), (-.006, -1.62, 0), (-.006, -1.4, -.045)], (.012, 0, 0), STEEL)
    p.tube([((0, -1.3, 0), .03, .03), ((0, -1.18, -.01), .06, .06)], RED, 8)
    return [p]
@model
def Rifle():
    p = Part("Rifle")
    p.box((0, .28, -.05), (.04, .34, .11), WOOD, (-10, 0, 0))
    p.box((0, .06, 0), (.036, .2, .055), WOOD)
    p.box((0, -.32, 0), (.036, .6, .045), WOOD)
    p.cyl((0, -.05, .03), (0, -.86, .03), .011, IRON, seg=8)
    p.box((0, .02, .035), (.034, .2, .03), IRON)
    p.cyl((0, .06, .04), (-.07, .07, .02), .008, STEEL, seg=6)
    p.box((0, .03, -.055), (.012, .09, .012), IRON)
    p.box((0, -.82, .05), (.006, .012, .025), IRON)
    return [p]
@model
def Pistol():
    p = Part("Pistol")
    p.tube([((0, .01, -.09), .018, .024), ((0, -.01, .01), .015, .018)], WOOD, 8)
    p.box((0, -.05, .035), (.026, .17, .04), IRON)
    p.box((0, -.09, -.01), (.024, .05, .06), IRON)
    p.cyl((0, -.12, .042), (0, -.26, .042), .008, IRON, seg=8)
    return [p]


# ---------------------------------------------------------------- 車輛
def wheel(name, x, y, r=.38, w=.13):
    p = Part(name, (x, y, r))
    p.tube([((x - w / 2, y, r), r * .93, r * .93), ((x - w / 4, y, r), r, r), ((x + w / 4, y, r), r, r), ((x + w / 2, y, r), r * .93, r * .93)], BLACK, 18)
    p.cyl((x - w / 2 - .01, y, r), (x + w / 2 + .01, y, r), r * .72, C("b8a26b"), seg=18)
    for i in range(5):
        a = math.pi * i / 5
        p.box((x, y, r), (w + .05, .035, r * 1.36), C("8d7a4c"), (math.degrees(a), 0, 0))
    p.cyl((x - w / 2 - .05, y, r), (x + w / 2 + .05, y, r), .065, STEEL, seg=10)
    return p


def front(b, col, y0, hood):
    b.tube([((0, y0, .82), .4, .32), ((0, y0 + .06, .84), .43, .35), ((0, y0 + hood, .9), .55, .42)], col, 14)
    b.box((0, y0 - .02, .8), (.56, .05, .52), C("c9c9c4"))
    for i in range(7):
        b.box((-.21 + i * .07, y0 - .05, .8), (.02, .02, .46), IRON)
    for s in (-1, 1):
        b.tube([((s * .5, y0 + .02, .95), .13, .13), ((s * .5, y0 + .16, .95), .07, .07)], C("c9c9c4"), 12)
        b.cyl((s * .5, y0, .95), (s * .5, y0 + .03, .95), .11, LAMP, seg=12)
    b.box((0, y0 - .2, .48), (1.6, .06, .1), C("c9c9c4"))


def fender(b, x, y, r, col):
    pts = []
    for i in range(9):
        a = math.pi * (i / 8) * 1.0
        pts.append(((x, y - math.cos(a) * (r + .1), r + math.sin(a) * (r + .1)), .13, .025))
    b.tube(pts, col, 8)


@model
def Car():
    body, blk = C("5b1f1f"), C("1e1d1f")
    b = Part("Body")
    b.box((0, 0, .5), (1.0, 3.7, .14), blk)
    front(b, body, -1.75, 1.05)
    b.box((0, .5, .82), (1.42, 2.3, .55), body, top=(1.02, 1.0))
    b.box((0, .62, 1.38), (1.36, 1.95, .6), body, top=(.93, .92))
    b.box((0, .62, 1.72), (1.4, 2.05, .1), blk, top=(.9, .92))
    b.box((0, -.36, 1.4), (1.14, .05, .42), CARGLASS, (-4, 0, 0))
    b.box((0, 1.59, 1.42), (.7, .05, .28), CARGLASS, (4, 0, 0))
    for s in (-1, 1):
        for y in (.12, 1.05):
            b.box((s * .66, y, 1.41), (.05, .68, .38), CARGLASS, (0, s * -4, 0))
            b.box((s * .725, y + .24, 1.0), (.03, .12, .03), C("c9c9c4"))
        b.box((s * .725, .6, .82), (.015, .02, .5), blk)
        b.box((s * .8, .05, .42), (.26, 1.7, .05), blk)
        fender(b, s * .74, -1.25, .38, blk)
        fender(b, s * .74, 1.25, .38, blk)
    b.tube([((0, 1.72, .95), .36, .36), ((0, 1.86, .95), .36, .36)], BLACK, 18)
    b.tube([((0, 1.84, .95), .22, .22), ((0, 1.88, .95), .22, .22)], C("b8a26b"), 14)
    return [b] + [wheel(n, x, y) for n, x, y in (("WheelFL", .74, -1.25), ("WheelFR", -.74, -1.25), ("WheelBL", .74, 1.25), ("WheelBR", -.74, 1.25))]
@model
def Truck():
    g, blk = C("56604a"), C("1e1d1f")
    b = Part("Body")
    b.box((0, .2, .62), (1.0, 5.0, .16), blk)
    front(b, g, -2.35, .95)
    b.box((0, -.85, 1.0), (1.6, 1.15, .7), g)
    b.box((0, -.8, 1.66), (1.55, 1.05, .66), g, top=(.95, .9))
    b.box((0, -.8, 2.02), (1.65, 1.2, .08), blk)
    b.box((0, -1.32, 1.66), (1.25, .06, .42), CARGLASS)
    for s in (-1, 1):
        b.box((s * .77, -.8, 1.66), (.05, .7, .4), CARGLASS)
        fender(b, s * .84, -1.65, .45, blk)
        b.box((s * .95, 1.35, 1.2), (.06, 2.9, .5), WOOD)
        for y in (.1, 1.35, 2.6):
            b.box((s * .99, y, 1.2), (.06, .1, .6), WOOD_D)
    b.box((0, 1.35, .95), (1.95, 2.9, .1), WOOD)
    b.box((0, 2.78, 1.2), (1.95, .06, .5), WOOD)
    arch = []
    for i in range(9):
        a = math.pi * i / 8
        arch.append((-.98 * math.cos(a), -.05, 1.45 + .85 * math.sin(a)))
    b.poly(arch, (0, 2.8, 0), CANVAS)
    return [b] + [wheel(n, x, y, .45, .17) for n, x, y in (("WheelFL", .84, -1.65), ("WheelFR", -.84, -1.65), ("WheelBL", .84, 1.75), ("WheelBR", -.84, 1.75))]
@model
def Rickshaw():
    b = Part("Rickshaw")
    b.box((0, .35, .75), (.7, .6, .08), C("7c2f26"))
    b.box((0, .65, 1.05), (.7, .08, .6), C("7c2f26"), (-12, 0, 0))
    b.tube([((-.36, .3, 1.55), .5, .03), ((.36, .3, 1.55), .5, .03)], BLACK, 10)
    for s in (-1, 1):
        b.cyl((s * .33, .3, .7), (s * .33, -1.4, .75), .022, WOOD_D, seg=6)
        b.cyl((s * .34, .55, .8), (s * .34, .5, 1.55), .012, IRON, seg=5)
        for i in range(14):
            a, c = 2 * math.pi * i / 14, 2 * math.pi * (i + 1) / 14
            b.cyl((s * .45, .4 + .48 * math.cos(a), .5 + .48 * math.sin(a)), (s * .45, .4 + .48 * math.cos(c), .5 + .48 * math.sin(c)), .025, BLACK, seg=5)
        for i in range(4):
            b.box((s * .45, .4, .5), (.015, .015, .94), C("b8a26b"), (i * 45, 0, 0))
    b.cyl((-.45, .4, .5), (.45, .4, .5), .025, IRON, seg=6)
    return [b]


# ---------------------------------------------------------------- 建築（正面朝 -Y）
def timber_front(p, w, y, z, h, bays, door=True):
    for i in range(bays + 1):
        p.cyl((-w / 2 + w * i / bays, y, z), (-w / 2 + w * i / bays, y, z + h), .13, WOOD_R, seg=10)
    p.box((0, y, z + h - .15), (w + .2, .2, .3), WOOD_R)
    for i in range(bays):
        x = -w / 2 + w * (i + .5) / bays
        if door and i == bays // 2:
            p.box((x, y + .12, z + 1.15), (w / bays - .5, .12, 2.3), WOOD_D)
            p.box((x, y + .04, z + 1.15), (.04, .06, 2.2), BLACK)
            for s in (-1, 1):
                p.ball((x + s * .15, y + .03, z + 1.1), .045, GOLD, 6, 4)
        else:
            p.window((x, y + .1, z + 1.55), w / bays - .7, 1.2, WOOD_R)


@model
def House():
    p = Part("House")
    p.box((0, 0, .1), (8.6, 6.8, .8), STONE)
    p.box((0, .15, 1.9), (8, 5.6, 2.9), PLASTER)
    p.box((0, .15, .85), (8.06, 5.66, .8), BRICK)
    p.box((0, -3.5, .12), (2, .8, .4), STONE)
    timber_front(p, 7.8, -2.75, .5, 2.8, 3)
    for s in (-1, 1):
        p.window((s * 4.03, 0, 2.0), 1.2, .9, face=s, axis="x")
    p.roof((0, 0, 3.3), 8, 5.8, 2.0)
    return [p]
@model
def Hut():
    p = Part("Hut")
    mud = C("a58a63")
    p.box((0, 0, 1.2), (6, 4.6, 2.6), mud)
    p.box((0, -2.33, 1.0), (1.1, .1, 2.0), WOOD_D)
    p.window((1.9, -2.32, 1.5), .9, .8)
    p.window((-1.9, -2.32, 1.5), .9, .8)
    th = C("b39a5c")
    for k in range(4):
        o = .55 - k * .02
        zz = 2.35 + k * .48
        d = 5.7 * (1 - k * .24)
        p.box((0, 0, zz), (6 + 2 * o - k * .1, d, .56), th if k % 2 else C("a68d52"), top=(.98, .74))
    for i in range(5):
        p.cyl((-2.4 + i * .2, -2.6, 0), (-2.4 + i * .2, -2.45, 1.3), .05, WOOD, seg=5)
    return [p]


def shop(sign, wall):
    p = Part("Shop")
    p.box((0, 0, .1), (7.2, 8.4, .5), STONE)
    p.box((0, .3, 3.3), (6.8, 7.4, 6.2), wall)
    timber_front(p, 6.8, -3.5, .3, 2.9, 3)
    p.box((0, -4.0, 3.35), (7.4, 1.6, .16), WOOD_D)       # 騎樓/陽台
    for i in range(4):
        x = -3.4 + 6.8 * i / 3
        p.cyl((x, -4.65, .2), (x, -4.65, 6.1), .11, WOOD_R, seg=8)
    p.box((0, -4.65, 4.3), (7, .08, .1), WOOD_R)
    for i in range(24):
        p.box((-3.3 + 6.6 * i / 23, -4.65, 3.85), (.05, .05, .85), WOOD_R)
    timber_front(p, 6.6, -3.45, 3.4, 2.8, 3, door=False)
    p.box((0, -4.8, 3.1), (3.0, .14, .75), BLACK)
    p.box((0, -4.86, 3.1), (2.8, .06, .6), sign)
    for i in range(4):                                     # 招牌字感筆畫
        for q in range(3):
            p.box((-1.0 + i * .66, -4.91, 2.93 + q * .17), (.4 - q * .06, .03, .05), GOLD)
        p.box((-1.0 + i * .66, -4.91, 3.1), (.05, .03, .44), GOLD)
    p.box((3.1, -5.1, 4.6), (.1, .7, 2.2), sign)
    p.box((3.1, -4.95, 5.75), (.06, .9, .06), IRON)
    for s in (-1, 1):
        p.lantern((s * 2.2, -4.8, 2.6))
    p.roof((0, 0, 6.35), 6.9, 8.0, 2.1, over=.7)
    return [p]


@model
def ShopA():
    return shop(C("8c2a20"), PLASTER)
@model
def ShopB():
    return shop(C("23402f"), BRICK_L)
@model
def Yanglou():
    """民國洋樓：磚柱拱廊、山花、欄杆"""
    p = Part("Yanglou")
    w, cream, br = 9.0, C("d6c9a8"), C("8a4636")
    p.box((0, .8, 4.6), (w, 7.6, 9.0), br)
    p.box((0, 0, .1), (w + .4, 9.6, .4), STONE)
    for z in (3.5, 6.6, 9.2):
        p.box((0, -.1, z), (w + .4, 9.5, .28), cream)
    for i in range(4):
        x = -w / 2 + .35 + (w - .7) * i / 3
        p.box((x, -4.3, 4.6), (.62, .62, 9.0), cream)
        p.box((x, -4.3, 3.25), (.85, .85, .22), cream)
        p.box((x, -4.3, .5), (.85, .85, .5), cream)
    for lv, z in enumerate((.3, 3.6, 6.7)):
        for i in range(3):
            x = -w / 2 + .35 + (w - .7) * (i + .5) / 3
            hw = (w - .7) / 6 - .31
            top = z + 2.95
            pts = [(x - hw, -4.45, top)] + [(x - hw * math.cos(math.pi * k / 10), -4.45, top - .85 + .75 * math.sin(math.pi * k / 10)) for k in range(11)] + [(x + hw, -4.45, top)]
            p.poly(pts, (0, .3, 0), cream)
            if lv or i != 1:
                p.window((x, -3.02, z + 1.5), 1.25, 1.6, cream)
            else:
                p.box((x, -3.02, z + 1.25), (1.7, .14, 2.5), WOOD_D)
            if lv:
                p.box((x, -4.35, z + .95), (hw * 2, .16, .1), cream)
                for q in range(6):
                    p.cyl((x - hw + .2 + q * (hw * 2 - .4) / 5, -4.35, z), (x - hw + .2 + q * (hw * 2 - .4) / 5, -4.35, z + .92), .065, cream, seg=6)
    for s in (-1, 1):
        for z in (2.0, 5.1, 8.0):
            for y in (0, 2.6):
                p.window((s * (w / 2 + .02), y, z), 1.0, 1.4, cream, s, "x")
    p.box((0, -4.35, 9.75), (w + .3, .3, .8), cream)
    arc = [(1.9 * math.cos(math.pi * k / 12), -4.5, 10.1 + 1.2 * math.sin(math.pi * k / 12)) for k in range(13)]
    p.poly(arc, (0, .3, 0), cream)
    p.tube([((0, -4.6, 10.55), .38, .38), ((0, -4.5, 10.55), .38, .38)], br, 14)
    for s in (-1, 1):
        p.ball((s * w / 2, -4.35, 10.4), .24, cream, 8, 6)
    return [p]
@model
def Temple():
    p = Part("Temple")
    p.box((0, 0, .5), (16, 12.5, 1.0), STONE)
    for i in range(4):
        p.box((0, -6.4 - i * .35, .4 - i * .12), (4.5, .4, .8 - i * .22), STONE)
    p.box((0, .8, 2.9), (13, 7.6, 3.9), C("8e2f24"))
    timber_front(p, 13, -3.1, 1.0, 3.8, 5)
    for i in range(6):
        for y in (-5.0, 5.2):
            p.cyl((-6.5 + 13 * i / 5, y, 1), (-6.5 + 13 * i / 5, y, 4.9), .22, WOOD_R, seg=12)
    p.box((0, 0, 4.85), (14, 11, .35), C("2f5a50"))
    p.roof((0, 0, 5.0), 14, 11, 2.2, C("5d5236"), 1.3, .9)
    p.box((0, 0, 7.0), (9, 5, 1.8), C("8e2f24"))
    p.roof((0, 0, 7.7), 9, 5.5, 2.3, C("5d5236"), 1.2, .9)
    p.box((0, -5.2, 4.3), (2.4, .12, .8), BLACK)
    for i in range(3):
        p.box((-.65 + i * .65, -5.28, 4.3), (.4, .03, .4), GOLD)
    for s in (-1, 1):
        p.lantern((s * 3.6, -5.6, 3.9))
        p.box((s * 3.4, -7.3, .6), (.9, 1.2, 1.2), STONE)      # 石獅
        p.ball((s * 3.4, -7.4, 1.55), (.36, .42, .42), STONE, 10, 6)
        p.ball((s * 3.4, -7.55, 2.05), (.33, .33, .33), STONE, 10, 6)
        p.tube([((s * 3.4, -6.95, 1.2), .3, .3), ((s * 3.4, -7.0, 1.7), .22, .22)], STONE, 8)
    p.tube([((0, -8.9, 0), .3, .3), ((0, -8.9, .4), .5, .5), ((0, -8.9, .8), .55, .55)], C("6b5730"), 12)
    return [p]
@model
def Wall():
    p = Part("Wall")
    p.box((0, 0, 2.4), (10.05, 2.4, 5.8), BRICK, top=(1, .82))
    p.box((0, 0, .1), (10.1, 2.7, 1.2), STONE)
    p.box((0, 0, 5.35), (10.05, 2.25, .2), BRICK_L)
    for i in range(6):
        p.box((-4.2 + i * 1.68, -.98, 5.85), (1.05, .35, .9), BRICK)
    p.box((0, 1.0, 5.65), (10, .25, .5), BRICK)
    for r in range(6):
        p.box((0, -1.12 + r * .035, 1.1 + r * .7), (10.04, .06, .04), C("5f5d59"))
    return [p]
@model
def Gate():
    p = Part("Gate")
    for s in (-1, 1):
        p.box((s * 5.1, 0, 3.3), (4.6, 5.4, 7.6), BRICK, top=(.94, .9))
        p.box((s * 5.1, 0, .2), (4.9, 5.7, 1.2), STONE)
    hw, sp = 2.9, 3.6
    pts = [(-hw, -2.5, 7.0)] + [(-hw * math.cos(math.pi * k / 12), -2.5, sp + 1.9 * math.sin(math.pi * k / 12)) for k in range(13)] + [(hw, -2.5, 7.0)]
    p.poly(pts, (0, 5, 0), BRICK)
    p.box((0, 0, 7.1), (14.6, 5.4, .3), BRICK_L)
    for y in (-2.6, 2.6):
        for i in range(9):
            p.box((-6.8 + i * 1.7, y, 7.65), (1.0, .32, .9), BRICK)
    p.box((0, -2.62, 6.2), (3.0, .16, .85), STONE)
    for i in range(3):
        p.box((-.8 + i * .8, -2.72, 6.2), (.45, .05, .5), C("7a2a20"))
    p.box((0, 0, 8.7), (8.5, 3.6, 3.0), C("8e2f24"))
    timber_front(p, 8.5, -1.95, 7.2, 2.9, 5)
    p.roof((0, 0, 10.2), 9, 4.2, 2.0, over=1.1, lift=.7)
    for s in (-1, 1):
        p.lantern((s * 3.4, -2.95, 5.2))
        p.box((s * 2.55, 1.2, 2.3), (.18, 2.2, 4.4), WOOD_D, (0, 0, s * 8))
    return [p]
@model
def Tower():
    p = Part("Tower")
    p.box((0, 0, 4.2), (4.6, 4.6, 9.0), BRICK, top=(.82, .82))
    p.box((0, 0, 8.8), (5, 5, .35), STONE)
    for s in (-1, 1):
        for i in range(3):
            p.box((-1.9 + i * 1.9, s * 2.3, 9.4), (1.0, .3, .9), BRICK)
            p.box((s * 2.3, -1.9 + i * 1.9, 9.4), (.3, 1.0, .9), BRICK)
        for z in (3.5, 6.3):
            p.box((0, s * (2.28 - z * .045), z), (.35, .12, .8), BLACK)
            p.box((s * (2.28 - z * .045), 0, z), (.12, .35, .8), BLACK)
    p.box((0, -2.28, 1.0), (1.2, .12, 2.1), WOOD_D)
    return [p]
@model
def Bunker():
    p = Part("Bunker")
    cc = C("8f8d85")
    p.tube([((0, 0, -.3), 3.6, 3.6), ((0, 0, 2.2), 3.4, 3.4), ((0, 0, 2.7), 2.9, 2.9), ((0, 0, 2.95), 1.4, 1.4)], cc, 16)
    for i in range(5):
        a = -math.pi / 2 + (i - 2) * .6
        p.box((3.42 * math.cos(a), 3.42 * math.sin(a), 1.5), (.3, 1.2, .32), BLACK, (0, 0, math.degrees(a)))
    p.box((0, 3.4, .95), (1.1, .4, 1.9), IRON)
    return [p]
@model
def Barracks():
    p = Part("Barracks")
    p.box((0, 0, 1.6), (14, 6, 3.6), BRICK_L)
    p.box((0, 0, .1), (14.4, 6.4, .5), STONE)
    p.box((0, -3.04, 1.4), (1.6, .14, 2.3), WOOD_D)
    for x in (-5.4, -3.2, 3.2, 5.4):
        p.window((x, -3.03, 2.0), 1.1, 1.2)
    p.roof((0, 0, 3.4), 14, 6, 1.9, over=.6, lift=.1)
    return [p]
@model
def Tent():
    p = Part("Tent")
    p.poly([(-2, -2.4, 0), (2, -2.4, 0), (1.75, -2.4, .6), (0, -2.4, 2.4), (-1.75, -2.4, .6)], (0, 4.8, 0), CANVAS)
    p.poly([(-.6, -2.45, 0), (.6, -2.45, 0), (0, -2.45, 1.8)], (0, .08, 0), C("3a3324"))
    p.cyl((0, -2.6, 2.4), (0, 2.6, 2.4), .05, WOOD, seg=6)
    for s in (-1, 1):
        for y in (-2.4, 2.4):
            p.cyl((s * 1.7, y, .6), (s * 2.7, y * 1.15, 0), .015, CANVAS, seg=4)
    return [p]
@model
def Bridge():
    p = Part("Bridge")
    n = 14
    L, W = 26.0, 7.0
    def zz(k):
        return 1.35 * math.sin(math.pi * k / n)
    pts = [(-W / 2, -L / 2 + L * k / n, zz(k) + .05) for k in range(n + 1)]
    pts += [(-W / 2, L / 2 - L * k / n, zz(n - k) - .75) for k in range(n + 1)]
    p.poly(pts, (W, 0, 0), STONE)
    for y in (-6.5, 0, 6.5):
        p.box((0, y, -1.9), (W - .4, 1.6, 4.4), BRICK_L)
    for s in (-1, 1):
        for k in range(n):
            y0, y1 = -L / 2 + L * k / n, -L / 2 + L * (k + 1) / n
            ang = math.degrees(math.atan2(zz(k + 1) - zz(k), y1 - y0))
            p.box((s * (W / 2 - .15), (y0 + y1) / 2, (zz(k) + zz(k + 1)) / 2 + .45), (.22, L / n * 1.01, .75), BRICK_L, (ang, 0, 0))
        for k in range(0, n + 1, 2):
            y = -L / 2 + L * k / n
            p.box((s * (W / 2 - .15), y, zz(k) + .6), (.34, .34, 1.2), STONE)
            p.ball((s * (W / 2 - .15), y, zz(k) + 1.3), .19, STONE, 8, 5)
    return [p]


# ---------------------------------------------------------------- 道具與自然物
@model
def Rock():
    p = Part("Rock")
    rnd = random.Random(3)
    path = [((rnd.uniform(-.1, .1), rnd.uniform(-.1, .1), -.4 + i * .42), [1.2, 1.35, 1.1, .7, .2][i], [1.0, 1.1, .95, .5, .15][i]) for i in range(5)]
    p.tube(path, C("7d7a72"), 7)
    return [p]
@model
def Crate():
    p = Part("Crate")
    p.box((0, 0, .4), (.9, .9, .8), WOOD)
    for s in (-1, 1):
        for z in (.08, .72):
            p.box((0, s * .46, z), (.96, .06, .12), WOOD_D)
            p.box((s * .46, 0, z), (.06, .96, .12), WOOD_D)
        p.box((0, s * .46, .4), (.1, .05, .8), WOOD_D, (0, 45, 0))
    return [p]
@model
def Jar():
    p = Part("Jar")
    p.tube([((0, 0, 0), .2, .2), ((0, 0, .3), .36, .36), ((0, 0, .6), .3, .3), ((0, 0, .72), .18, .18), ((0, 0, .8), .22, .22)], C("6b4028"), 12)
    return [p]
@model
def Sandbag():
    p = Part("Sandbag")
    for r in range(3):
        for i in range(5 - (r % 2)):
            x = -1.6 + i * .8 + (r % 2) * .4
            p.ball((x, 0, .16 + r * .26), (.44, .3, .17), C("a08d62") if (i + r) % 2 else C("917f57"), 8, 5)
    return [p]
@model
def Flag():
    p = Part("Pole")
    p.cyl((0, 0, 0), (0, 0, 9), .08, WOOD_D, .05, 8)
    p.box((0, 0, .15), (.7, .7, .5), STONE)
    p.ball((0, 0, 9.1), .13, GOLD, 8, 5)
    f = Part("Cloth", (0, 0, 8.9))
    N = 10
    vs, fs = [], []
    for sd in (-.012, .012):
        for i in range(N + 1):
            for z in (7.2, 8.85):
                vs.append((i * .26, .16 * math.sin(i * .9) * i / N + sd, z - .02 * i))
    S = 2 * (N + 1)
    for i in range(N):
        q = (2 * i, 2 * i + 2, 2 * i + 3, 2 * i + 1)
        fs.append(q)
        fs.append(tuple(S + k for k in reversed(q)))
    for i in range(N):  # 四邊封口成薄板；兩張分開的薄片會被 recalc_face_normals 翻成同一面
        for z in (0, 1):
            fs.append((2 * i + z, S + 2 * i + z, S + 2 * i + 2 + z, 2 * i + 2 + z))
    for i in (0, 2 * N):
        fs.append((i, i + 1, S + i + 1, S + i))
    f.add(vs, fs, C("ffffff"))
    return [p, f]
@model
def Stall():
    p = Part("Stall")
    p.box((0, 0, .8), (2.6, 1.2, .1), WOOD)
    for s in (-1, 1):
        for y in (-.55, .55):
            p.cyl((s * 1.25, y, 0), (s * 1.25, y, 2.3), .04, WOOD_D, seg=6)
    for i in range(6):
        p.box((-1.35 + i * .54, -.05, 2.38), (.54, 1.9, .05), RED if i % 2 else C("d8cba8"), (12, 0, 0))
    cl = [C("c4622c"), C("b8a13a"), C("6d8a3c"), C("a8322a")]
    for i in range(4):
        p.box((-.95 + i * .63, -.05, .9), (.55, .8, .14), WOOD_D)
        for k in range(6):
            p.ball((-1.1 + i * .63 + (k % 3) * .15, -.25 + (k // 3) * .3, 1.0), .085, cl[i], 7, 5)
    return [p]
@model
def Lamp():
    p = Part("Lamp")
    p.cyl((0, 0, 0), (0, 0, .5), .14, IRON, .08, 8)
    p.cyl((0, 0, .5), (0, 0, 3.6), .05, IRON, seg=8)
    p.box((0, 0, 3.85), (.26, .26, .42), LAMP, top=(1.35, 1.35))
    p.tube([((0, 0, 4.07), .3, .3), ((0, 0, 4.3), .04, .04)], IRON, 4)
    return [p]
@model
def Hay():
    p = Part("Hay")
    p.tube([((0, 0, 0), 1.2, 1.2), ((0, 0, .8), 1.3, 1.3), ((0, 0, 1.6), .8, .8), ((0, 0, 2.2), .1, .1)], C("bfa355"), 12)
    return [p]
@model
def Fence():
    p = Part("Fence")
    for x in (-1.9, 0, 1.9):
        p.cyl((x, 0, -.2), (x, 0, 1.2), .07, WOOD_D, seg=6)
    for z in (.45, .95):
        p.box((0, 0, z), (4, .06, .12), WOOD)
    return [p]

exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "models_lingnan.py"), encoding="utf-8").read())
exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "models_bunker.py"), encoding="utf-8-sig").read())
exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "models_trench.py"), encoding="utf-8-sig").read())
exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "models_gear.py"), encoding="utf-8").read())
exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "models_arms.py"), encoding="utf-8").read())
HUMANS |= {"Hero", "CivMan", "CivGent", "CivWoman", "Farmer", "Bandit", "Police", "Warlord", "Nra", "RedArmy", "Japan", "Fengtian", "Guangxi", "Wan", "Dian", "Jin", "Xibei", "Chuan", "Yue", "Guard"}
exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "models_face.py"), encoding="utf-8").read())
exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "models_nations.py"), encoding="utf-8").read())
exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "models_sea.py"), encoding="utf-8").read())
exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "models_biome.py"), encoding="utf-8").read())
exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "models_tank.py"), encoding="utf-8").read())
exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "models_east.py"), encoding="utf-8").read())
ONLY = set(argv[3].split(",")) if len(argv) > 3 else None      # 只輸出指定的模型，其他檔案不動

# ---------------------------------------------------------------- 輸出
def clear():
    for o in list(bpy.data.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    for m in list(bpy.data.meshes):
        bpy.data.meshes.remove(m)


bpy.ops.wm.read_factory_settings(use_empty=True)
MAT = bpy.data.materials.new("Minguo")
MAT.use_nodes = True
nt = MAT.node_tree
att = nt.nodes.new("ShaderNodeVertexColor")
att.layer_name = "Col"
bsdf = nt.nodes["Principled BSDF"]
bsdf.inputs["Roughness"].default_value = .8
nt.links.new(att.outputs["Color"], bsdf.inputs["Base Color"])

tris = 0
for name, fn in MODELS.items():
    clear()
    CUR = name
    ps = fn()      # 每個都要跑過，亂數順序才不會變
    if ONLY and name not in ONLY:
        continue
    obs = build(ps)
    n = sum(len(pl.vertices) - 2 for o in obs for pl in o.data.polygons)
    tris += n
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, name + ".fbx"), use_selection=False, object_types={"MESH"},
                             apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", bake_space_transform=True, use_triangles=True,
                             mesh_smooth_type="OFF", colors_type="SRGB", bake_anim=False, add_leaf_bones=False)
    print("MODEL", name, n)
print("TOTAL_TRIS", tris, "MODELS", len(MODELS))

# 全部模型排進同一個 .blend，並分組渲染預覽圖
clear()
sc = bpy.context.scene
sheets = {"people": ["Hero", "CivMan", "CivGent", "CivWoman", "Farmer", "Bandit", "Police", "Warlord", "Nra", "RedArmy", "Japan"],
          "vehicles": ["Horse", "Car", "Truck", "Rickshaw", "Dadao", "Spear", "Rifle", "Pistol"],
          "buildings": ["House", "Hut", "ShopA", "ShopB", "Yanglou", "Temple"],
          "forts": ["Wall", "Gate", "Tower", "Bunker", "Barracks", "Tent", "Bridge"],
          "props": ["Pine", "Tree", "Willow", "Rock", "Crate", "Jar", "Sandbag", "Flag", "Stall", "Lamp", "Hay", "Fence", "Crop"], "arms": ["Katana", "Axe", "Staff", "Guandao", "Type38", "Shotgun", "Smg", "Lmg", "Revolver", "Nambu"], "gear": ["GearHat"] + ["Gear%d" % i for i in range(16)],
          "lingnan": ["GateFort", "QilouA", "QilouB", "QilouC", "Yamen"], "manor": ["Stage", "Mansion", "Diaolou"],
          "nations": ["Wan", "Dian", "Jin", "Xibei", "Chuan", "Yue", "HorseWhite", "HorseBlack", "HorseGold"],
          "sea": ["Junk", "Pier", "Net"], "jungle": ["Palm", "Banana", "Bamboo", "Banyan", "DeadTree", "Poplar", "Yardang"], "ruins": ["RuinHouse", "RuinHouseB", "RuinMud", "RuinWall", "RuinWallM"], "ruins2": ["RuinLow", "RuinLowM", "Rubble", "RuinColumn", "RuinArch", "Stupa"], "trench": ["TrenchWall", "TrenchFloor"], "bunker": ["Pillbox", "Blockhouse", "BunkerRuin", "Wire"], "war": ["Tank", "AtGun", "Spikes", "Ladder", "Mantlet", "Berm", "MineMound", "AtMine", "Satchel", "FuelTank", "Flamer", "Launcher", "Grenade", "AtGrenade"], "japan": ["Torii", "JHouse", "Tenshu"], "east1": ["JHouse", "Machiya", "Hanok", "RedShop", "KGate", "Pagoda"], "east2": ["Tenshu", "TenshuB", "JTemple", "KPalace", "TaiOffice"],
          "troops": ["Hero", "CivWoman", "Warlord", "Fengtian", "Guangxi", "Guard", "Parasol"]}
if len(argv) > 2:  # 只渲染指定的預覽圖，例如 people,vehicles
    sheets = {k: v for k, v in sheets.items() if k in argv[2].split(",")}
sc.render.engine = "CYCLES"
sc.cycles.samples = 24
sc.cycles.use_denoising = False
sc.render.resolution_x, sc.render.resolution_y = 1600, 700
sc.view_settings.view_transform = "Standard"
world = bpy.data.worlds.new("W")
sc.world = world
world.use_nodes = True
world.node_tree.nodes["Background"].inputs[0].default_value = (.62, .7, .8, 1)
world.node_tree.nodes["Background"].inputs[1].default_value = .8
sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN"))
sun.data.energy = 3
sun.rotation_euler = (math.radians(45), 0, math.radians(-35))
sc.collection.objects.link(sun)
row_y = 0
for sheet, names in sheets.items():
    x, tall, far = 0, 0, 0
    for nm in names:
        CUR = nm
        obs = build(MODELS[nm]())
        bpy.context.view_layer.update()
        pts = [o.matrix_world @ Vector(c) for o in obs for c in o.bound_box]
        lo, hi = min(q.x for q in pts), max(q.x for q in pts)
        gap = .35 if sheet in ("people", "vehicles") else 1.5
        for o in obs:
            if not o.parent:
                o.location += Vector((x - lo, row_y, 0))
        x += hi - lo + gap
        tall = max(tall, max(q.z for q in pts))
    cam = bpy.data.objects.new("Cam_" + sheet, bpy.data.cameras.new(sheet))
    sc.collection.objects.link(cam)
    cam.data.type = "ORTHO"
    cam.data.ortho_scale = max(x * 1.03, tall * 1600 / 700 * 1.35)
    cam.data.clip_end = 60
    tgt = Vector((x / 2, row_y, tall * .45))
    dr = Vector((-.28, -1, .3)).normalized()
    cam.location = tgt + dr * 28
    cam.rotation_euler = (-dr).to_track_quat("-Z", "Y").to_euler()
    sc.camera = cam
    sc.render.filepath = os.path.join(PREVIEW, sheet + ".png")
    bpy.ops.render.render(write_still=True)
    row_y += 80
if len(argv) <= 2:
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(os.path.dirname(os.path.abspath(__file__)), "minguo_models.blend"))
