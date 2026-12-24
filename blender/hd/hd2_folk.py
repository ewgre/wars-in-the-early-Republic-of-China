# 平民：用主角的頭、手、骨架（hero.blend），另外裁長衫、馬褂、短褂、襖裙、旗袍和帽子，每種人三級細節。
# 用法: $env:SEX='m'; blender -b hero_m.blend --python hd2_folk.py -- 輸出資料夾 [預覽圖資料夾]
import bpy, bmesh, sys, os, math, random
import numpy as np
from mathutils import Vector, Matrix
from mathutils.kdtree import KDTree
from mathutils.bvhtree import BVHTree
A = sys.argv[sys.argv.index('--') + 1:]; OUT = A[0]; PRE = A[1] if len(A) > 1 else None; SEX = os.environ.get('SEX', 'm'); FEM = SEX == 'f'; os.makedirs(OUT, exist_ok=True); S = bpy.context.scene
O = bpy.data.objects; rig = O['Human.rig']; bone = {b.name: b.head_local.copy() for b in rig.data.bones}
sm = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(min(1, max(0, (x - a) / (b - a))))
C1, C2, C3, STRAW, SHOE, WHITE, LEATHER, GOLD = range(8)
top = max(v.co.z for v in O['Skin'].data.vertices); ez = sum(v.co.z for v in O['Eyes'].data.vertices) / len(O['Eyes'].data.vertices); hem = min(v.co.z for v in O['Coat'].data.vertices); hip, knee = bone['thigh_l'].z, bone['calf_l'].z; necky = bone['neck_01'].z


# ---------------------------------------------------------------- 貼圖：頭部用的合成一張
def img(name): i = bpy.data.images.load(os.path.join(os.path.dirname(OUT), '..', 'HD', 'Hero', name + '.png')) if False else bpy.data.images.load(HERODIR + '\\' + name + '.png'); a = np.empty(len(i.pixels), 'f'); i.pixels.foreach_get(a); return a.reshape(i.size[1], i.size[0], 4)
HERODIR = os.path.join(os.path.dirname(os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))), 'x'); HERODIR = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), os.pardir, os.pardir, 'MinguoRider', 'Assets', 'Resources', 'HD', 'Hero'))
def fit(a, n): k = a.shape[0] // n; return a[:n * k, :n * k].reshape(n, k, n, k, 4).mean((1, 3)) if k >= 1 else np.repeat(np.repeat(a, n // a.shape[0], 0), n // a.shape[0], 1)
def grey(a): l = a[..., :3] @ np.array([.3, .5, .2]); m = (l * a[..., 3]).sum() / max(1e-6, a[..., 3].sum()); g = np.clip(l / max(m, .004), .3, 1.9) * .5; return np.dstack([g, g, g, a[..., 3]])
HAIRS = (4, 3) if FEM else (1, 2); REG = {'Skin': (0, 0, 2048), 'Hair%d' % HAIRS[0]: (2048, 1024, 1024), 'Hair%d' % HAIRS[1]: (2048, 512, 512), 'Eyes': (2560, 512, 512), 'Brow': (2048, 0, 512), 'White': (2560, 0, 512)}
W, H = 3072, 2048; at = np.zeros((H, W, 4), 'f')
for k, (x, y, n) in REG.items():
    a = np.ones((n, n, 4), 'f') * (.5, .5, .5, 1) if k == 'White' else fit(img('Skin' + SEX if k == 'Skin' else 'HeroBrow' if k == 'Brow' else k), n)
    if k.startswith('Hair') or k == 'Brow': a = grey(a)
    if k == 'Skin' or k == 'Eyes': a[..., 3] = 1
    at[y:y + n, x:x + n] = a
i = bpy.data.images.new('Head', W, H, alpha=True); i.alpha_mode = 'CHANNEL_PACKED'; i.pixels.foreach_set(at.ravel()); i.filepath_raw = OUT + '\\Folk' + SEX + '_H.png'; i.file_format = 'PNG'; i.save()
clothA = img('Hero' + SEX + '_A'); lumA = np.where(clothA[..., :3] <= .04045, clothA[..., :3] / 12.92, ((clothA[..., :3] + .055) / 1.055) ** 2.4) @ np.array([.3, .59, .11])


# ---------------------------------------------------------------- 零件
def setw(o, fn):
    o.vertex_groups.clear(); vg = {}
    for v in o.data.vertices:
        w = fn(v.co); s = sum(w.values()) or 1
        for k, q in w.items():
            if q > .004: vg.setdefault(k, None); vg[k] = vg[k] or o.vertex_groups.new(name=k); vg[k].add([v.index], q / s, 'REPLACE')
def finish(o, slot, head=None, atlas=True, shade=None):
    """統一資料層：UV 貼圖、M 公尺座標、Col（亮度基準、遮蔽、0、部位）"""
    me = o.data; uv = me.uv_layers[0] if me.uv_layers else None; n = len(me.loops); u = np.zeros((n, 2), 'f')
    if uv: uv.data.foreach_get('uv', u.ravel()) if False else None
    if uv: b = np.empty(n * 2, 'f'); uv.data.foreach_get('uv', b); u = b.reshape(-1, 2)
    while me.uv_layers: me.uv_layers.remove(me.uv_layers[0])
    while me.color_attributes: me.color_attributes.remove(me.color_attributes[0])
    if head: x, y, s = REG[head]; u = np.mod(u, 1.0001) if head != 'White' else np.full((n, 2), .5); u = (u * s + (x, y)) / (W, H)
    l0 = me.uv_layers.new(name='UV'); l0.data.foreach_set('uv', u.astype('f').ravel()); l1 = me.uv_layers.new(name='M'); m = np.zeros((n, 2), 'f')
    for p in me.polygons:
        a = max(range(3), key=lambda k: abs(p.normal[k]) * (1, 1, .9)[k])
        for li, vi in zip(p.loop_indices, p.vertices): c = me.vertices[vi].co; m[li] = (c.y, c.z) if a == 0 else (c.x, c.z) if a == 1 else (c.x, c.y)
    l1.data.foreach_set('uv', m.ravel()); c = np.ones((len(me.vertices), 4), 'f')
    if head: c[:, 0] = 0 if head == 'Skin' else .5 if head == 'Eyes' else 1
    else:
        if atlas and uv: k = lumA[np.clip((u[:, 1] * 2048).astype(int), 0, 2047), np.clip((u[:, 0] * 2048).astype(int), 0, 2047)]; c[:, 0] = min(1, max(.012, float(np.median(k))) * 4)
        else: c[:, 0] = 0
        c[:, 3] = (slot + .5) / 8
    if shade: c[:, 1] = [shade(v.co) for v in me.vertices]
    ca = me.color_attributes.new(name='Col', type='FLOAT_COLOR', domain='POINT'); ca.data.foreach_set('color', c.ravel()); me.materials.clear(); me.materials.append(MH if head else MC); [setattr(p, 'material_index', 0) for p in me.polygons]; [setattr(p, 'use_smooth', True) for p in me.polygons]; return o
MH, MC = bpy.data.materials.new('Head'), bpy.data.materials.new('Cloth')
def copy(n, keep=None, morph=None):
    s = O[n]; o = s.copy(); o.data = s.data.copy(); S.collection.objects.link(o); o.parent = None; o.modifiers.clear()
    if o.data.shape_keys:
        kb = o.data.shape_keys.key_blocks; b = np.empty(len(o.data.vertices) * 3, 'f'); kb[0].data.foreach_get('co', b); r = b.copy()
        for k, w in (morph or {}).items():
            if k in kb: a = np.empty_like(b); kb[k].data.foreach_get('co', a); r += (a - b) * w
        o.shape_key_clear(); o.data.vertices.foreach_set('co', r); o.data.update()
    if keep: bm = bmesh.new(); bm.from_mesh(o.data); bm.verts.ensure_lookup_table(); bmesh.ops.delete(bm, geom=[v for v in bm.verts if not keep(v)], context='VERTS'); bm.to_mesh(o.data); bm.free()
    return o
def mesh(name, v, f): m = bpy.data.meshes.new(name); m.from_pydata([tuple(p) for p in v], [], f); m.update(); o = bpy.data.objects.new(name, m); S.collection.objects.link(o); return o
def cut(o, r):
    if r < 1: bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o; m = o.modifiers.new('d', 'DECIMATE'); m.ratio = r; bpy.ops.object.modifier_apply(modifier='d')
    return o

coat = O['Coat']; gi = {g.index: g.name for g in coat.vertex_groups}; armw = {v.index: sum(g.weight for g in v.groups if gi[g.group].startswith(('upperarm', 'lowerarm', 'hand'))) for v in coat.data.vertices}
bm = bmesh.new(); bm.from_mesh(coat.data); bm.verts.ensure_lookup_table(); isl = {}; kinds = []
for v in bm.verts:
    if v.index in isl: continue
    st = [v]; isl[v.index] = len(kinds); c = []
    while st:
        a = st.pop(); c.append(a.index)
        for e in a.link_edges:
            b = e.other_vert(a)
            if b.index not in isl: isl[b.index] = len(kinds); st.append(b)
    zs = [coat.data.vertices[q].co.z for q in c]; kinds.append('shell' if len(c) > 2000 else 'collar' if max(zs) > necky + .06 else 'extra')
bm.free(); shell = [v for v in coat.data.vertices if kinds[isl[v.index]] == 'shell']; torso = [v for v in shell if armw[v.index] < .25]
kd = KDTree(len(torso)); [kd.insert(v.co, i) for i, v in enumerate(torso)]; kd.balance(); tw = [{gi[g.group]: g.weight for g in v.groups} for v in torso]; ctr = sum((v.co.y for v in torso if v.co.z > 1.0)) / len([1 for v in torso if v.co.z > 1.0])
legs = [v.co for n in ('Legs', 'Shoes') for v in O[n].data.vertices]; body = [v.co for v in torso]


def hull(z, srcs):
    ps = sorted({(round(c.x, 4), round(c.y, 4)) for s in srcs for c in s if abs(c.z - z) < .024})
    def half(q):
        h = []
        for p in q:
            while len(h) > 1 and (h[-1][0] - h[-2][0]) * (p[1] - h[-2][1]) - (h[-1][1] - h[-2][1]) * (p[0] - h[-2][0]) <= 0: h.pop()
            h.append(p)
        return h[:-1]
    return half(ps) + half(ps[::-1]) if len(ps) > 3 else None
def rad(h, a):
    dx, dy = math.sin(a), -math.cos(a); best = 0
    for (x0, y0), (x1, y1) in zip(h, h[1:] + h[:1]):
        y0, y1 = y0 - ctr, y1 - ctr; ex, ey = x1 - x0, y1 - y0; d = dx * ey - dy * ex
        if abs(d) > 1e-9: t = (x0 * ey - y0 * ex) / d; s = (x0 * dy - y0 * dx) / d; best = max(best, t) if -1e-6 <= s <= 1 + 1e-6 else best
    return best
tb = BVHTree.FromPolygons([v.co for v in coat.data.vertices], [tuple(p.vertices) for p in coat.data.polygons if all(armw[i] < .4 for i in p.vertices)])
def weigh(c):
    """衣襬：上面跟身體，往下慢慢分給左右腿"""
    t = sm(hip - .10, hip + .06, c.z); w = {}
    if t > 0:
        _, i, _ = kd.find(c)
        for k, q in tw[i].items(): w[k] = w.get(k, 0) + q * t
    if t < 1:
        l = sm(-.11, .11, c.x); u = sm(hip + .05, knee, c.z) if False else 1 - sm(knee, hip + .05, c.z); v = (1 - sm(.05, knee + .05, c.z)) * .62; p = .72 - .60 * u
        for k, q in (('pelvis', p), ('thigh_l', (1 - p) * l * (1 - v)), ('thigh_r', (1 - p) * (1 - l) * (1 - v)), ('calf_l', (1 - p) * l * v), ('calf_r', (1 - p) * (1 - l) * v)): w[k] = w.get(k, 0) + q * (1 - t)
    return w
def drape(z1, z0, slot, off=.004, flare=.10, fold=.012, k=9, n=84, tight=0, src=None, pleat=False, under=False, skin=True):
    """垂下來的衣襬：沿著身體的外框往下掛，越下面皺褶越深"""
    rows = max(8, int((z1 - z0) / .035)); v = []; f = []; prev = None; r2 = random.Random(int(z0 * 1000) + slot); ph = [r2.uniform(0, 6.28) for _ in range(4)]
    for j in range(rows + 1):
        z = z1 + (z0 - z1) * j / rows; h = hull(z, src or (body, legs)); t = j / rows; R = []
        for i in range(n):
            a = 2 * math.pi * i / n; r = (rad(h, a) if h else 0) + off
            if skin and z > z1 - .13:                                               # 上緣貼著衣服，往下才撐開
                d = Vector((math.sin(a), -math.cos(a), 0)); q = tb.ray_cast(Vector((0, ctr, z)) + d * .6, -d)[0]; r = r + ((Vector((q.x, q.y - ctr)).length + off * .4) - r) * (1 - sm(0, .13, z1 - z)) if q else r
            if prev: g = prev[i] * (1 - tight * .02) + (z1 - z0) / rows * flare * (1 - tight); r = max(r, g)
            if under and z > hem + .035: hb_ = hull(z, (body,)); r = min(r, rad(hb_, a) - .012) if hb_ else r
            R.append(r)
        R = [(R[i - 2] + R[i - 1] * 2 + R[i] * 3 + R[(i + 1) % n] * 2 + R[(i + 2) % n]) / 9 for i in range(n)]; prev = R; am = fold * sm(.08, 1, t)
        for i in range(n):
            a = 2 * math.pi * i / n; w = math.sin(a * k + ph[0] + .5 * math.sin(a * 3 + ph[1])) * .6 + math.sin(a * (k * 2 + 1) + ph[2] + t * 1.5) * .25 + math.sin(a * 4 + ph[3]) * .35
            if pleat: w = (abs((a * 15 / math.pi) % 2 - 1) * 2 - 1) * (1 if abs(math.sin(a)) > .42 else .12)
            q = R[i] + am * w; v.append(Vector((math.sin(a) * q, ctr - math.cos(a) * q, z + .010 * math.sin(a * 5 + ph[1]) * t)))
    for j in range(rows):
        for i in range(n): i2 = (i + 1) % n; f.append((j * n + i, (j + 1) * n + i, (j + 1) * n + i2, j * n + i2))
    m = len(v); v += [p + (Vector((0, ctr, p.z)) - p).normalized() * .006 for p in v[-n:]]; f += [(m - n + i, m + i, m + (i + 1) % n, m - n + (i + 1) % n) for i in range(n)]      # 下襬的厚度
    o = mesh('drape', v, f); fix(o); setw(o, weigh); mid = {}
    return finish(o, slot, atlas=False, shade=lambda c: .62 + .38 * sm(z0 - .02, z0 + .25, c.z) if z0 < .5 else 1)
def fix(o):
    b = bmesh.new(); b.from_mesh(o.data); bmesh.ops.recalc_face_normals(b, faces=b.faces); b.to_mesh(o.data); b.free(); c = Vector((0, ctr, 0)); s = sum((p.normal.x * p.center.x + p.normal.y * (p.center.y - ctr)) * p.area for p in o.data.polygons)
    if s < 0: o.data.flip_normals()
def jacket(slot, low, collar=True, arm=True, extra=False, grow=0, sleeve=None):
    ki = isl; o = copy('Coat', lambda v: (kinds[ki[v.index]] == 'shell' and (v.co.z > low or armw[v.index] > .3) and (arm or armw[v.index] < .62) and (sleeve is None or armw[v.index] < .3 or abs(v.co.x) < sleeve)) or collar and kinds[ki[v.index]] == 'collar' or extra and kinds[ki[v.index]] == 'extra')
    if grow: [setattr(v, 'co', v.co + v.normal * grow) for v in o.data.vertices]
    return finish(cut(o, .8), slot)
fbv = BVHTree.FromPolygons([v.co for v in coat.data.vertices], [tuple(p.vertices) for p in coat.data.polygons])
def knots(pts, slot, off=.004, src=None):
    """盤扣：一條橫的布繩加一顆結"""
    out = []
    for x, z, ang in pts:
        h = fbv.ray_cast(Vector((x, -1, z)), Vector((0, 1, 0))); h = h[0] if h[0] else Vector((x, ctr - .12, z)); h = h + Vector((0, -off, 0)); d = Vector((math.cos(ang), 0, math.sin(ang)))
        v = []; f = []
        for s in range(9): c = h + d * ((s / 8 - .5) * .062) + Vector((0, -.004 - .003 * (1 - abs(s / 4 - 1)), 0)); r = .0045 if s not in (3, 4, 5) else .0082; v += [c + Vector((0, math.cos(q * 1.0472) * r, 0)) + d.cross(Vector((0, 1, 0))) * math.sin(q * 1.0472) * r for q in range(6)]
        for s in range(8): f += [(s * 6 + q, s * 6 + (q + 1) % 6, s * 6 + 6 + (q + 1) % 6, s * 6 + 6 + q) for q in range(6)]
        o = mesh('knot', v, f); fix(o); setw(o, weigh if z < .95 else lambda c: tw[kd.find(c)[1]]); out.append(finish(o, slot, atlas=False))
    return out
def simple(n, slot, r=1, grow=0):
    o = copy(n)
    if grow: [setattr(v, 'co', v.co + v.normal * grow) for v in o.data.vertices]
    return finish(cut(o, r), slot)
def sash(z, slot, h=.05):
    v = []; f = []; n = 48; hl = hull(z, (body,))
    for j, (dz, dr) in enumerate(((-h, .004), (-h * .5, .014), (0, .012), (h * .5, .014), (h, .004))):
        for i in range(n): a = 2 * math.pi * i / n; r = rad(hl, a) + dr + .003 * math.sin(a * 5 + j); v.append(Vector((math.sin(a) * r, ctr - math.cos(a) * r, z + dz + .006 * math.sin(a * 2))))
    f = [(j * n + i, j * n + (i + 1) % n, (j + 1) * n + (i + 1) % n, (j + 1) * n + i) for j in range(4) for i in range(n)]; o = mesh('sash', v, f); fix(o); setw(o, lambda c: tw[kd.find(c)[1]]); return finish(o, slot, atlas=False)


# ---------------------------------------------------------------- 帽子
hb = BVHTree.FromPolygons([v.co for v in O['Skin'].data.vertices], [tuple(p.vertices) for p in O['Skin'].data.polygons]); hc = (min(v.co.y for v in O['Skin'].data.vertices if v.co.z > ez + .03) + max(v.co.y for v in O['Skin'].data.vertices if v.co.z > ez + .03)) / 2
def lathe(rows, slot, n=40, crease=None):
    """rows: (高度, 橫半徑, 前後半徑)；從下往上"""
    v = []; f = []
    for z, rx, ry in rows:
        for i in range(n): a = 2 * math.pi * i / n; p = Vector((math.sin(a) * rx, hc - math.cos(a) * ry, z)); v.append(crease(p, a) if crease else p)
    for j in range(len(rows) - 1): f += [(j * n + i, j * n + (i + 1) % n, (j + 1) * n + (i + 1) % n, (j + 1) * n + i) for i in range(n)]
    f.append(tuple(range((len(rows) - 1) * n, len(rows) * n))); o = mesh('hat', v, f); b = bmesh.new(); b.from_mesh(o.data); bmesh.ops.recalc_face_normals(b, faces=b.faces); b.to_mesh(o.data); b.free()
    if sum(p.normal.z * p.area for p in o.data.polygons) < 0: o.data.flip_normals()
    setw(o, lambda c: {'head': 1}); return finish(o, slot, atlas=False)
def skull(z): q = [hb.ray_cast(Vector((0, hc, z)) + d * .4, -d)[0] for d in (Vector((1, 0, 0)), Vector((0, -1, 0)), Vector((0, 1, 0)))]; return abs(q[0].x) + .008, (abs(q[1].y - hc) + abs(q[2].y - hc)) / 2 + .010
bz = ez + .052; RX, RY = skull(bz)
def skullcap(slot, knob): rows = [(bz - .004, RX * .99, RY * .99), (bz, RX + .005, RY + .005), (bz + .022, RX + .005, RY + .005), (bz + .024, RX + .001, RY + .001)] + [(bz + .024 + (top + .016 - bz - .024) * math.sin(t), RX * math.cos(t) ** .8, RY * math.cos(t) ** .8) for t in [k / 7 * 1.5 for k in range(1, 8)]]; return [lathe(rows, slot, 48, lambda p, a: Vector((p.x * (1 - .018 * abs(math.cos(a * 3)) ** 6), hc + (p.y - hc) * (1 - .018 * abs(math.cos(a * 3)) ** 6), p.z))), lathe([(top + .012, .006, .006), (top + .018, .011, .011), (top + .026, .011, .011), (top + .032, .004, .004)], knob, 12)]
def fedora(slot, band):
    b = lambda p, a: p + Vector((0, 0, .016 * abs(math.sin(a)) ** 2 - .006 * abs(math.cos(a)))); brim = lathe([(bz + .004, RX, RY), (bz + .002, RX + .03, RY + .032), (bz + .000, RX + .062, RY + .066), (bz + .006, RX + .062, RY + .066), (bz + .009, RX + .03, RY + .032), (bz + .010, RX, RY)], slot, 48, b)
    crown = lathe([(bz + .004, RX + .004, RY + .004), (bz + .05, RX * .97, RY * .97), (bz + .092, RX * .84, RY * .88), (bz + .106, RX * .66, RY * .76), (bz + .096, RX * .3, RY * .5), (bz + .088, .004, .02)], slot, 40, lambda p, a: Vector((p.x * (1 - .16 * sm(bz + .05, bz + .1, p.z) * max(0, math.cos(a)) ** 2), p.y, p.z)))
    return [brim, crown, lathe([(bz + .006, RX + .003, RY + .003), (bz + .008, RX + .008, RY + .008), (bz + .030, RX + .005, RY + .005), (bz + .032, RX * .97, RY * .97)], band, 40)]
def cone(slot): R = .25; return [lathe([(bz - .012, R - .004, R - .004), (bz - .006, R, R), (bz + .020, R * .80, R * .80), (bz + .055, R * .54, R * .54), (bz + .095, R * .28, R * .28), (bz + .135, .012, .012)], slot, 40), lathe([(bz - .008, R * .97, R * .97), (bz + .012, R * .78, R * .78), (bz + .048, R * .5, R * .5), (bz + .07, R * .34, R * .34)], slot, 24)]
def turban(slot): wob = lambda p, a: p + Vector((0, 0, .012 * math.sin(a * 1 + .8) + .003 * math.sin(a * 9 + p.z * 200))); return [lathe([(bz - .012, RX * .98, RY * .98), (bz - .004, RX + .012, RY + .012), (bz + .012, RX + .017, RY + .016), (bz + .026, RX + .010, RY + .010), (bz + .036, RX + .015, RY + .014), (bz + .052, RX + .007, RY + .007), (bz + .07, RX * .88, RY * .88), (top + .012, RX * .5, RY * .5), (top + .018, .01, .01)], slot, 48, wob)]
def headscarf(slot):
    v = []; f = []; n = 28; m = 12
    for j in range(m + 1):
        for i in range(n + 1): a = math.pi * (.22 + 1.56 * i / n); t = j / m * 2.05; z = top + .012 - (1 - math.cos(min(t, 1.57))) * .085 - max(0, t - 1.57) * .16; g = math.sin(min(t, 1.57)); v.append(Vector((math.sin(a) * (RX + .010) * g, hc - math.cos(a) * (RY + .012) * g + .012 * j / m, z + .003 * math.sin(a * 7))))
    f = [(j * (n + 1) + i, j * (n + 1) + i + 1, (j + 1) * (n + 1) + i + 1, (j + 1) * (n + 1) + i) for j in range(m) for i in range(n)]; o = mesh('scarf', v, f)
    if sum(p.normal.z * p.area for p in o.data.polygons) < 0: o.data.flip_normals()
    setw(o, lambda c: {'head': 1}); return [finish(o, slot, atlas=False)]


def head(hair, hat, morph, beard=0):
    out = [finish(cut(copy('Skin', None, morph), .62), 0, 'Skin'), finish(copy('Eyes', None, morph), 0, 'Eyes'), finish(copy('Brow', None, morph), 0, 'Brow')]
    if hair: k = 'Hair%d' % hair; out.append(finish(copy(('HairH%d' if hat else 'Hair%d') % hair, None, morph), 0, k))
    if beard:
        o = copy('Beard%d' % beard, None, morph); b = bmesh.new(); b.from_mesh(o.data); b.verts.ensure_lookup_table(); r = random.Random(3); dead = []
        for q in range(0, len(b.verts) - 4, 5):
            if r.random() > .30: dead += [b.verts[q + e] for e in range(5)]
            else:
                c = b.verts[q].co.lerp(b.verts[q + 1].co, .5)
                for e in range(4): s = b.verts[q + e]; m = (b.verts[q + (e // 2) * 2].co + b.verts[q + (e // 2) * 2 + 1].co) / 2
                for e0 in (0, 2): p1, p2 = b.verts[q + e0].co.copy(), b.verts[q + e0 + 1].co.copy(); m = (p1 + p2) / 2; b.verts[q + e0].co = m + (p1 - m) * 2.4; b.verts[q + e0 + 1].co = m + (p2 - m) * 2.4
        bmesh.ops.delete(b, geom=dead, context='VERTS'); b.to_mesh(o.data); b.free(); out.append(finish(o, 0, 'White'))
    return out
DIAG = [(.012, necky - .015, 0), (-.045, necky - .045, .5), (-.095, necky - .085, .9), (-.135, necky - .16, 1.2)]; MID = [(.012, necky - .03 - i * .085, 0) for i in range(6)]
def gown(slot=C1, trim=C3, z0=.10, tight=0, flare=.10, fold=.013, k=8): zt = necky - .17; return [jacket(slot, zt - .05), drape(zt, z0, slot, .003, flare, fold, k, tight=tight)] + knots(DIAG, trim)
def trousers(slot, wraps=None, shoes='Shoes', shoe=SHOE): return [simple('Legs', slot)] + ([simple('Wraps', wraps)] if wraps is not None else [finish_low(slot)]) + [simple(shoes, shoe, .7)]
def finish_low(slot):
    """不打綁腿：寬褲管一路到腳踝"""
    v = []; f = []; n = 28
    for s in (-1, 1):
        o0 = len(v); nm = 'l' if s > 0 else 'r'; a, b = bone['calf_' + nm] + Vector((0, 0, .03)), bone['foot_' + nm] + Vector((0, 0, .03)); wl = [c for c in (q.co for q in O['Legs'].data.vertices) if c.x * s > .02]; R0 = sum((Vector((c.x - a.x, c.y - a.y))).length for c in wl if abs(c.z - a.z) < .03) / max(1, len([1 for c in wl if abs(c.z - a.z) < .03])) + .006
        for j in range(11):
            t = j / 10; c = a.lerp(b, t)
            for i in range(n): q = 2 * math.pi * i / n; r = R0 * (1 - .03 * t) + .004 * math.sin(q * 5 + t * 5) + .005 * math.sin(t * 19 + q * 2) * t; v.append(c + Vector((math.sin(q) * r, -math.cos(q) * r, 0)))
        f += [(o0 + j * n + i, o0 + j * n + (i + 1) % n, o0 + (j + 1) * n + (i + 1) % n, o0 + (j + 1) * n + i) for j in range(10) for i in range(n)]
    o = mesh('cuff', v, f); b = bmesh.new(); b.from_mesh(o.data); bmesh.ops.recalc_face_normals(b, faces=b.faces); b.to_mesh(o.data); b.free(); setw(o, lambda c: {('calf_l' if c.x > 0 else 'calf_r'): sm(0, 1, .5 + (.06 + bone['calf_l'].z - c.z) * 8), ('thigh_l' if c.x > 0 else 'thigh_r'): 1 - sm(0, 1, .5 + (.06 + bone['calf_l'].z - c.z) * 8)}); return finish(o, slot, atlas=False)
def longcoat(slot, trim): return [jacket(slot, hem - 1)] + knots(MID, trim)

if not FEM:
    KINDS = {
        'Gent': lambda: head(1, True, {'LongP': .5, 'NoseP': .3}, 1) + gown() + skullcap(C3, GOLD) + [simple('Shoes', SHOE, .7), simple('Legs', C2, .3)],
        'Merchant': lambda: head(2, True, {'WideP': .9, 'ChinP': .4}, 1) + gown() + [jacket(C2, necky - .24, collar=False, grow=.013), drape(necky - .19, hem + .10, C2, .028, .13, .006, 7)] + knots(MID[:5], GOLD, .034) + skullcap(C2, C3) + [simple('Shoes', SHOE, .7)],
        'Clerk': lambda: head(1, True, {'WideM': .5, 'EyeP': .4}) + gown(flare=.07) + fedora(C2, SHOE) + [simple('Shoes', LEATHER, .7), simple('Scarf', C3, .6)],
        'Elder': lambda: head(2, True, {'LongP': .8, 'WideM': .7}, 2) + gown(fold=.016) + skullcap(C2, C2) + [simple('Shoes', SHOE, .7)],
        'Farmer': lambda: head(2, True, {'ChinP': .6, 'WideP': .2}) + longcoat(C1, C3) + [sash(bone['spine_01'].z + .01, C3)] + trousers(C2, WHITE, 'G10', STRAW) + cone(STRAW),
        'Porter': lambda: head(1, True, {'ChinP': .9, 'NoseP': .5}) + longcoat(C1, C2) + [sash(bone['spine_01'].z + .01, C2)] + trousers(C2) + turban(WHITE)}
else:
    KINDS = {
        'Lady': lambda: head(4, False, {'ChinM': .5, 'EyeP': .5}) + gown(z0=.17, tight=.55, flare=.02, fold=.005, k=5) + [simple('Shoes', C3, .7)],
        'Wife': lambda: head(4, False, {'WideP': .4}) + longcoat(C1, C3) + [drape(hem + .16, .09, C2, .000, .16, .012, 9, src=(legs, [c for c in body if c.z > hem + .05]), pleat=True, under=True, skin=False)] + [simple('Shoes', C3, .7)],
        'Villager': lambda: head(4, True, {'ChinP': .4, 'WideP': .5}) + longcoat(C1, C3) + trousers(C2) + headscarf(C3),
        'Student': lambda: head(3, False, {'ChinM': .4, 'EyeP': .6, 'LongM': .3}) + longcoat(C1, WHITE) + [drape(hem + .16, .46, C2, .000, .20, .010, 9, src=(legs, [c for c in body if c.z > hem + .05]), pleat=True, under=True, skin=False)] + [simple('Shoes', SHOE, .7), simple('Wraps', WHITE)]}


def render(objs, name):
    pal = [(.09, .13, .24), (.05, .05, .06), (.30, .05, .05), (.42, .30, .13), (.02, .02, .02), (.55, .52, .45), (.12, .06, .03), (.6, .4, .1)]
    if 'ok' not in MC:
        for m, im in ((MH, O_H), (MC, None)):
            m.use_nodes = True; n = m.node_tree.nodes; l = m.node_tree.links; b = n['Principled BSDF']; b.inputs['Roughness'].default_value = .7; c = n.new('ShaderNodeVertexColor'); c.layer_name = 'Col'
            if im: t = n.new('ShaderNodeTexImage'); t.image = im; l.new(t.outputs['Color'], b.inputs['Base Color']); l.new(t.outputs['Alpha'], b.inputs['Alpha']); uv = n.new('ShaderNodeUVMap'); uv.uv_map = 'UV'; l.new(uv.outputs[0], t.inputs[0])
            else:
                r = n.new('ShaderNodeValToRGB'); r.color_ramp.interpolation = 'CONSTANT'
                while len(r.color_ramp.elements) < 8: r.color_ramp.elements.new(.5)
                for q, e in enumerate(r.color_ramp.elements): e.position = q / 8; e.color = (*pal[q], 1)
                l.new(c.outputs['Alpha'], r.inputs[0]); l.new(r.outputs[0], b.inputs['Base Color'])
        MC['ok'] = 1; w = bpy.data.worlds.new('w'); S.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.7, .75, .85, 1); w.node_tree.nodes['Background'].inputs[1].default_value = .8; su = bpy.data.lights.new('s', 'SUN'); su.energy = 3; so = bpy.data.objects.new('s', su); so.rotation_euler = (.9, .2, .7); S.collection.objects.link(so)
        cd = bpy.data.cameras.new('c'); cd.type = 'ORTHO'; cd.ortho_scale = 1.95; co = bpy.data.objects.new('c', cd); S.collection.objects.link(co); S.camera = co; S.render.engine = 'CYCLES'; S.cycles.samples = 12; pr = bpy.context.preferences.addons['cycles'].preferences; pr.compute_device_type = 'OPTIX'; pr.get_devices(); [setattr(d, 'use', True) for d in pr.devices]; S.cycles.device = 'GPU'; S.render.resolution_x, S.render.resolution_y = 420, 760
    for o in O: o.hide_render = o.type == 'MESH' and o not in objs
    for k, a in enumerate((25, 160)): q = math.radians(a); S.camera.location = (math.sin(q) * 4, -math.cos(q) * 4, .88); S.camera.rotation_euler = (math.radians(90), 0, q); S.render.filepath = f'{PRE}\\{name}_{k}.png'; bpy.ops.render.render(write_still=True)
O_H = i; made = []
for name, fn in KINDS.items():
    ps = fn(); bpy.ops.object.select_all(action='DESELECT'); [p.select_set(True) for p in ps]; bpy.context.view_layer.objects.active = ps[0]; bpy.ops.object.join(); o = bpy.context.object; o.name = name + '_LOD0'; me = o.data; me.calc_loop_triangles(); n0 = len(me.loop_triangles); lods = [o]
    if n0 > 21000: cut(o, 21000 / n0); me.calc_loop_triangles(); n0 = len(me.loop_triangles)
    for k, want in ((1, 5200), (2, 1300)): c = o.copy(); c.data = o.data.copy(); S.collection.objects.link(c); c.name = f'{name}_LOD{k}'; cut(c, want / n0); lods.append(c)
    for c in lods:
        for g in [g for g in c.vertex_groups if g.name not in rig.data.bones]: c.vertex_groups.remove(g)
        bpy.ops.object.select_all(action='DESELECT'); c.select_set(True); bpy.context.view_layer.objects.active = c; bpy.ops.object.vertex_group_limit_total(limit=4); bpy.ops.object.vertex_group_normalize_all(lock_active=False); c.data.calc_loop_triangles()
    print('FOLK', name, [len(c.data.loop_triangles) for c in lods], flush=True)
    if PRE: render([o], name)
    made += lods
for o in made: o.parent = rig; o.matrix_parent_inverse = Matrix(); o.modifiers.clear(); o.modifiers.new('Armature', 'ARMATURE').object = rig
bpy.ops.object.select_all(action='DESELECT'); rig.hide_set(False); rig.select_set(True); [o.select_set(True) for o in made]
bpy.ops.export_scene.fbx(filepath=OUT + '\\Folk' + SEX + '.fbx', use_selection=True, object_types={'ARMATURE', 'MESH'}, add_leaf_bones=False, bake_anim=False, use_mesh_modifiers=False, mesh_smooth_type='OFF', use_tspace=False, colors_type='LINEAR', axis_forward='-Z', axis_up='Y', apply_scale_options='FBX_SCALE_ALL'); print('FOLK DONE')
