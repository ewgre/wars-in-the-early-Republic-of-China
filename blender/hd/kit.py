# 高畫質道具工具：建零件、程式材質（掉漆、積塵、鏽、木紋）、烘焙、輸出。由 hd_tank.py、hd_gear.py 使用。前方是 -Y。
import bpy, bmesh, math, os, sys, random
import numpy as np
from mathutils import Vector, Matrix, Euler
S = bpy.context.scene
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
R = random.Random(9)
P = []          # 所有零件
ORIG = {}       # 部件名稱 → 軸心
cur = ['Body']
def part(n, o=(0, 0, 0)): cur[0] = n; ORIG[n] = Vector(o)
# ── 材質 ──
def mat(name, col, rough=.6, metal=0, wear=.5, dust=.5, kind='', sc=1., bump=.35, under=(.17, .155, .14), low=0, camo=None, tint=False, pts=None):
    m = bpy.data.materials.new(name); m.use_nodes = True; n = m.node_tree.nodes; l = m.node_tree.links; b = n['Principled BSDF']; out = next(x for x in n if x.type == 'OUTPUT_MATERIAL')
    def N(t, **k):
        x = n.new('ShaderNode' + t)
        for a, v in k.items(): setattr(x, a, v)
        return x
    tc = N('NewGeometry'); mp = N('Mapping'); l.new(tc.outputs['Position'], mp.inputs[0]); mp.inputs['Scale'].default_value = [1 / sc] * 3
    def nz(s, d=8, ro=.6, vec=None, dist=0): x = N('TexNoise'); x.inputs['Scale'].default_value = s; x.inputs['Detail'].default_value = d; x.inputs['Roughness'].default_value = ro; x.inputs['Distortion'].default_value = dist; l.new((vec or mp).outputs[0], x.inputs['Vector']); return x.outputs['Fac']
    def M(op, a, b_=0., c=None, clamp=False):
        x = N('Math', operation=op, use_clamp=clamp)
        for i, v in enumerate((a, b_, c)):
            if v is None: continue
            if isinstance(v, (int, float)): x.inputs[i].default_value = v
            else: l.new(v, x.inputs[i])
        return x.outputs[0]
    def mr(v, a, c, d=0., e=1.): x = N('MapRange'); l.new(v, x.inputs[0]); [x.inputs[i + 1].__setattr__('default_value', q) for i, q in enumerate((a, c, d, e))]; return x.outputs[0]
    def mix(f, a, b_, mode='MIX'):
        x = N('Mix', data_type='RGBA', blend_type=mode)
        if isinstance(f, (int, float)): x.inputs[0].default_value = f
        else: l.new(f, x.inputs[0])
        for i, v in ((6, a), (7, b_)):
            if isinstance(v, tuple): x.inputs[i].default_value = (*v, 1)
            else: l.new(v, x.inputs[i])
        return x.outputs[2]
    big, fine, mid = nz(2.6), nz(46, 6, .7), nz(13, 8, .65)
    base = tuple(col)
    if camo:      # 三色斑塊加細黃條
        w = nz(.95, 2, .45, dist=.6); w2 = nz(1.25, 2, .4, dist=.4)
        base = mix(mr(w, .515, .53), tuple(col), camo[0]); base = mix(mr(w2, .56, .575), base, camo[1])
        base = mix(M('MULTIPLY', mr(w, .497, .505), mr(w, .527, .519)), base, camo[2])
    if kind == 'wood': g = N('Mapping'); l.new(tc.outputs['Position'], g.inputs[0]); g.inputs['Scale'].default_value = (22 / sc, 1.6 / sc, 22 / sc); gr = nz(1.6, 9, .7, g, .4); base = mix(mr(gr, .3, .7), tuple(c * .45 for c in col), tuple(min(1, c * 1.5) for c in col))
    if kind in ('fur', 'hair'):
        g = N('Mapping'); l.new(tc.outputs['Position'], g.inputs[0]); g.inputs['Scale'].default_value = (150, 34, 60) if kind == 'fur' else (120, 90, 9); gr = nz(1.4, 6, .7, g, .6); c1 = N('RGB'); c1.outputs[0].default_value = (*col, 1); c1.name = 'c1'; base = c1.outputs[0]
        if pts:
            c2 = N('RGB'); c2.outputs[0].default_value = (*pts, 1); c2.name = 'c2'; s0 = N('SeparateXYZ'); l.new(tc.outputs['Position'], s0.inputs[0]); dv = N('VectorMath', operation='DISTANCE'); l.new(tc.outputs['Position'], dv.inputs[0]); dv.inputs[1].default_value = (0, -1.50, 1.60); w = nz(9, 4)
            leg = mr(M('ADD', s0.outputs[2], M('MULTIPLY', M('SUBTRACT', w, .5), .22)), .80, .50); muz = mr(M('ADD', dv.outputs['Value'], M('MULTIPLY', M('SUBTRACT', w, .5), .06)), .19, .08); base = mix(M('MAXIMUM', leg, muz), base, c2.outputs[0])
        st = N('CombineColor'); q = mr(gr, .25, .75, .78, 1.2) if kind == 'fur' else mr(gr, .3, .7, .45, 1.5); [l.new(q, st.inputs[i]) for i in range(3)]; base = mix(1., base, st.outputs[0], 'MULTIPLY')
    if kind == 'cloth': gr = nz(120, 3, .8)
    if kind == 'plank':      # 甲板木條：每條顏色不同，中間黑色捻縫
        hz = N('SeparateXYZ'); l.new(tc.outputs['Position'], hz.inputs[0]); bq = N('CombineXYZ'); l.new(hz.outputs[1], bq.inputs[0]); l.new(hz.outputs[0], bq.inputs[1]); br = N('TexBrick'); l.new(bq.outputs[0], br.inputs['Vector']); br.inputs['Scale'].default_value = 1.; br.inputs['Brick Width'].default_value = .75; br.inputs['Row Height'].default_value = .034; br.inputs['Mortar Size'].default_value = .0028; br.inputs['Color1'].default_value = (*[c * 1.25 for c in col], 1); br.inputs['Color2'].default_value = (*[c * .72 for c in col], 1); br.inputs['Mortar'].default_value = (.03, .026, .022, 1); base = br.outputs['Color']; base = mix(mr(mid, .5, .68, 0., .5), base, (.30, .27, .23))
    if kind == 'hull':      # 船殼：直向流鏽、接縫板、水線以下的紅漆
        g = N('Mapping'); l.new(tc.outputs['Position'], g.inputs[0]); g.inputs['Scale'].default_value = (7, 7, .45); st = nz(1.5, 7, .72, g); hz = N('SeparateXYZ'); l.new(tc.outputs['Position'], hz.inputs[0]); z_ = hz.outputs[2]
        near = mr(M('ADD', z_, M('MULTIPLY', M('SUBTRACT', nz(3.2, 5, .6), .5), .5)), .75, .02, .10, 1.); st2 = nz(3.4, 5, .6, g); base = mix(mr(st2, .46, .62, 0., .55), base, tuple(c * .62 for c in col)); base = mix(mr(st2, .47, .36, 0., .30), base, tuple(min(1, c * 1.45) for c in col)); base = mix(M('MULTIPLY', mr(st, .53, .64), M('MULTIPLY', near, .9)), base, (.20, .085, .034)); base = mix(mr(M('ADD', z_, M('MULTIPLY', M('SUBTRACT', st, .5), .55)), .17, .05, 0., .62), base, (.19, .10, .05))
        br = N('TexBrick'); bq = N('CombineXYZ'); l.new(hz.outputs[1], bq.inputs[0]); l.new(z_, bq.inputs[1]); l.new(bq.outputs[0], br.inputs['Vector']); br.inputs['Scale'].default_value = 1.; br.inputs['Brick Width'].default_value = .9; br.inputs['Row Height'].default_value = .21; br.inputs['Mortar Size'].default_value = .004; br.inputs['Color1'].default_value = (1, 1, 1, 1); br.inputs['Color2'].default_value = (.86, .87, .88, 1); br.inputs['Mortar'].default_value = (.6, .58, .55, 1); base = mix(.8, base, br.outputs['Color'], 'MULTIPLY')
        wl = M('ADD', z_, M('MULTIPLY', M('SUBTRACT', mid, .5), .02)); base = mix(mr(wl, .035, .025), base, (.16, .032, .022))
    g8 = mr(big, .3, .7, .78, 1.2); cc = N('CombineColor'); [l.new(g8, cc.inputs[i]) for i in range(3)]; base = mix(1., base, cc.outputs[0], 'MULTIPLY')
    bv = N('Bevel', samples=8); bv.inputs['Radius'].default_value = .014 * sc; dt = N('VectorMath', operation='DOT_PRODUCT'); l.new(bv.outputs[0], dt.inputs[0]); l.new(tc.outputs['Normal'], dt.inputs[1])
    edge = mr(dt.outputs['Value'], .985, .86); chip = mr(M('ADD', M('MULTIPLY', edge, .75 * wear + .25), M('MULTIPLY', mid, .8)), .70 + .2 * (1 - wear), .78 + .2 * (1 - wear)); chip = M('MULTIPLY', chip, 1. if wear > 0 else 0.)
    ao = N('AmbientOcclusion', samples=8); ao.inputs['Distance'].default_value = .16 * sc; cav = mr(ao.outputs['AO'], .85, .25)
    sx = N('SeparateXYZ'); l.new(tc.outputs['Position'], sx.inputs[0]); lo = mr(sx.outputs[2], 1.25, .1, 0., low); up = N('SeparateXYZ'); l.new(tc.outputs['Normal'], up.inputs[0]); top = mr(up.outputs[2], .5, 1., 0., .3)
    d = M('MULTIPLY', M('ADD', M('ADD', cav, lo), top), mr(big, .3, .68, .25, 1.1)); d = M('MULTIPLY', d, dust, clamp=True)
    cold = mix(chip, base, under); rust = M('MULTIPLY', mr(nz(7, 9, .75), .60, .70), .55 * wear if metal > .4 or kind == 'paint' else 0.); cold = mix(rust, cold, (.13, .052, .02)); colr = mix(M('MULTIPLY', d, .85), cold, (.25, .185, .11))
    me = M('MULTIPLY', M('ADD', float(metal), M('MULTIPLY', chip, .75 if kind == 'paint' else 0.), clamp=True), M('SUBTRACT', 1., M('MAXIMUM', d, rust), clamp=True))
    ro = M('ADD', float(rough), M('MULTIPLY', M('SUBTRACT', fine, .5), .25)); ro = M('SUBTRACT', ro, M('MULTIPLY', chip, .2)); ro = M('ADD', ro, M('MULTIPLY', M('MAXIMUM', d, rust), .4), clamp=True)
    bp = N('Bump'); bp.inputs['Strength'].default_value = bump; bp.inputs['Distance'].default_value = .006 * sc; h = M('ADD', M('MULTIPLY', fine, .5), M('MULTIPLY', mid, .4)); h = M('SUBTRACT', h, M('MULTIPLY', chip, .5)); h = M('ADD', h, M('MULTIPLY', d, .4))
    if kind in ('wood', 'cloth', 'fur', 'hair'): h = M('ADD', h, M('MULTIPLY', gr, .9))
    l.new(h, bp.inputs['Height']); l.new(bv.outputs[0], bp.inputs['Normal']); l.new(bp.outputs[0], b.inputs['Normal'])
    e = N('Emission'); cmb = N('CombineColor'); l.new(me, cmb.inputs[0]); l.new(ro, cmb.inputs[2]); m['e'] = e.name
    c3 = N('CombineColor'); l.new(M('MULTIPLY', 1. if tint else 0., M('SUBTRACT', 1., M('MAXIMUM', M('MULTIPLY', d, .85), M('MAXIMUM', chip, rust)), clamp=True)), c3.inputs[0])
    MATS[name] = (m, e, out, colr, cmb.outputs[0], c3.outputs[0], tint); return m
MATS = {}
# ── 幾何 ──
def obj(v, f, m, fine=False, ang=35, dens=1.):
    me = bpy.data.meshes.new('p'); me.from_pydata([tuple(q) for q in v], [], f); me.materials.append(m); bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5); bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    for e in bm.edges: e.smooth = len(e.link_faces) == 2 and e.calc_face_angle(4) < math.radians(ang)
    for q in bm.faces: q.smooth = True
    bm.to_mesh(me); bm.free(); o = bpy.data.objects.new('p', me); S.collection.objects.link(o); o['part'] = cur[0]; o['fine'] = fine; o['dens'] = dens; P.append(o); return o
def inst(o, mx): c = o.copy(); S.collection.objects.link(c); c.matrix_world = mx; c['part'] = cur[0]; c['inst'] = 1; P.append(c); return c
def rot(r): return Euler([math.radians(a) for a in r]).to_matrix()
def box(c, s, m, r=(0, 0, 0), top=(1, 1), bev=0, **k):
    q = rot(r); c = Vector(c); v = [c + q @ Vector((x * s[0] * (top[0] if z > 0 else 1), y * s[1] * (top[1] if z > 0 else 1), z * s[2])) for z in (-.5, .5) for x, y in ((-.5, -.5), (.5, -.5), (.5, .5), (-.5, .5))]
    o = obj(v, [(3, 2, 1, 0), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], m, **k)
    if bev: bevel(o, bev)
    return o
def bevel(o, w, seg=2):
    bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.bevel(bm, geom=[e for e in bm.edges if not e.smooth], offset=w, segments=seg, profile=.5, affect='EDGES', clamp_overlap=True)
    for e in bm.edges: e.smooth = len(e.link_faces) == 2 and e.calc_face_angle(4) < math.radians(50)
    for q in bm.faces: q.smooth = True
    bm.to_mesh(o.data); bm.free(); return o
def frame(d):
    d = Vector(d).normalized(); a = Vector((0, 0, 1)) if abs(d.z) < .9 else Vector((1, 0, 0)); x = a.cross(d).normalized(); return x, d.cross(x), d
def lathe(prof, o, axis, m, seg=24, **k):
    """prof：沿軸的（距離, 半徑）；半徑 0 收成一點"""
    x, y, d = frame(axis); o = Vector(o); v = []; f = []; n = len(prof)
    for t, r in prof:
        for i in range(seg): a = 2 * math.pi * i / seg; v.append(o + d * t + x * math.cos(a) * r + y * math.sin(a) * r)
    for j in range(n - 1):
        for i in range(seg): k2 = (i + 1) % seg; q = (j * seg + i, j * seg + k2, (j + 1) * seg + k2, (j + 1) * seg + i); f.append(q)
    ring = abs(prof[0][0] - prof[-1][0]) + abs(prof[0][1] - prof[-1][1]) < 1e-6
    if prof[0][1] > 1e-6 and not ring: f.append(tuple(range(seg))[::-1])
    if prof[-1][1] > 1e-6 and not ring: f.append(tuple((n - 1) * seg + i for i in range(seg)))
    f2 = []
    for q in f:      # 收成一點的地方去掉重複頂點
        s = []
        for i in q:
            if not any((v[i] - v[j]).length < 1e-6 for j in s): s.append(i)
        if len(s) > 2: f2.append(tuple(s))
    return obj(v, f2, m, **k)
def cyl(a, b, r, m, r2=None, seg=16, ch=0, **k):
    a, b = Vector(a), Vector(b); L = (b - a).length; r2 = r if r2 is None else r2; p = [(0, r - ch), (ch, r), (L - ch, r2), (L, r2 - ch)] if ch else [(0, r), (L, r2)]; return lathe(p, a, b - a, m, seg, **k)
def prism(yz, x0, x1, m, axis='x', **k):
    n = len(yz); mk = (lambda t, p: (t, p[0], p[1])) if axis == 'x' else (lambda t, p: (p[0], t, p[1])) if axis == 'y' else (lambda t, p: (p[0], p[1], t))
    v = [mk(x0, p) for p in yz] + [mk(x1, p) for p in yz]; return obj(v, [tuple(range(n)), tuple(range(n, 2 * n))[::-1]] + [(i, i + n, (i + 1) % n + n, (i + 1) % n) for i in range(n)], m, **k)
def frustum(b0, b1, z0, z1, m, **k):
    """b=(x0,x1,y0,y1)"""
    v = [(b[i], b[2 + j], z) for b, z in ((b0, z0), (b1, z1)) for i, j in ((0, 0), (1, 0), (1, 1), (0, 1))]; return obj(v, [(3, 2, 1, 0), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], m, **k)
def tube(pts, r, m, seg=8, sub=4, closed=False, **k):
    pts = [Vector(p) for p in pts]; q = []
    if sub > 1 and len(pts) > 2:
        for i in range(len(pts) - 1):
            a, b, c, d = pts[max(0, i - 1)], pts[i], pts[i + 1], pts[min(len(pts) - 1, i + 2)]
            for j in range(sub): t = j / sub; q.append(.5 * ((2 * b) + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
        q.append(pts[-1])
    else: q = pts
    v = []; f = []; x = None
    for i, p in enumerate(q):
        d = (q[min(i + 1, len(q) - 1)] - q[max(i - 1, 0)]).normalized(); x = frame(d)[0] if x is None else (x - d * x.dot(d)).normalized(); y = d.cross(x)
        for j in range(seg): a = 2 * math.pi * j / seg; v.append(p + (x * math.cos(a) + y * math.sin(a)) * r)
    for i in range(len(q) - 1):
        for j in range(seg): f.append((i * seg + j, i * seg + (j + 1) % seg, (i + 1) * seg + (j + 1) % seg, (i + 1) * seg + j))
    f += [tuple(range(seg))[::-1], tuple((len(q) - 1) * seg + j for j in range(seg))]; return obj(v, f, m, ang=50, **k)
def loft(secs, m, caps=True, closed=True, **k):
    """secs：一圈圈的點，每圈點數相同"""
    n = len(secs[0]); v = [Vector(p) for s in secs for p in s]; f = []
    for j in range(len(secs) - 1):
        for i in range(n if closed else n - 1): f.append((j * n + i, j * n + (i + 1) % n, (j + 1) * n + (i + 1) % n, (j + 1) * n + i))
    if caps: f += [tuple(range(n)), tuple(range((len(secs) - 1) * n, len(secs) * n))[::-1]]
    return obj(v, f, m, **k)
def rr(w, z0, z1, r, y, x=0, n=5, r2=None):
    """圓角矩形的一圈（在 xz 平面）；r 上角、r2 下角"""
    r2 = r if r2 is None else r2; o = []
    for cx, cz, a0, q in ((w / 2 - r2, z0 + r2, -90, r2), (w / 2 - r, z1 - r, 0, r), (-w / 2 + r, z1 - r, 90, r), (-w / 2 + r2, z0 + r2, 180, r2)):
        for i in range(n + 1): a = math.radians(a0 + 90 * i / n); o.append((x + cx + q * math.cos(a), y, cz + q * math.sin(a)))
    return o
def smooth(pts, sub=5):
    pts = [Vector(p) for p in pts]; q = []
    for i in range(len(pts) - 1):
        a, b, c, d = pts[max(0, i - 1)], pts[i], pts[i + 1], pts[min(len(pts) - 1, i + 2)]
        for j in range(sub): t = j / sub; q.append(.5 * ((2 * b) + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    return q + [pts[-1]]
def sweep(yz, x, prof, m, th=.012, **k):
    """擋泥板：剖面 prof（橫向, 法向）沿 (y,z) 路線掃過去"""
    pts = smooth([(0, p[0], p[1]) for p in yz]); secs = []; full = list(prof) + [(a, b - th) for a, b in reversed(prof)]
    for i, p in enumerate(pts):
        d = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized(); nr = Vector((0, -d.z, d.y)); secs.append([Vector((x + a, p.y, p.z)) + nr * b for a, b in full])
    return loft(secs, m, ang=50, **k)
_rv = {}
def rivet(p, nrm, m, r=.017):
    """圓頭鉚釘；同一種只烘一次"""
    k = (m.name, r)
    if k not in _rv or _rv[k].name not in bpy.data.objects: o = lathe([(0, r), (r * .45, r * .8), (r * .7, 0)], (0, 0, 0), (0, 0, 1), m, 6, fine=True, dens=1.4); _rv[k] = o; x, y, d = frame(nrm); o.matrix_world = Matrix.Translation(p) @ Matrix((x, y, d)).transposed().to_4x4(); return
    x, y, d = frame(nrm); inst(_rv[k], Matrix.Translation(p) @ Matrix((x, y, d)).transposed().to_4x4())
def rivets(a, b, n, nrm, m, r=.017):
    for i in range(n): rivet(Vector(a).lerp(Vector(b), i / max(1, n - 1)), nrm, m, r)
# ── 烘焙與輸出 ──
def only(os_):
    bpy.ops.object.select_all(action='DESELECT')
    for o in os_: o.select_set(True)
    bpy.context.view_layer.objects.active = os_[0]
def bake(name, out, Z=2048, margin=.0016, variants=()):
    bpy.context.view_layer.update(); un = [o for o in P if not o.get('inst')]; print('PIECES', len(P), 'UNIQUE', len(un))
    for o in un:
        while o.data.uv_layers: o.data.uv_layers.remove(o.data.uv_layers[0])
        o.data.uv_layers.new(name='UV')
    only(un); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.smart_project(angle_limit=math.radians(60), island_margin=0); bpy.ops.uv.select_all(action='SELECT'); bpy.ops.uv.average_islands_scale(); bpy.ops.object.mode_set(mode='OBJECT')
    for o in un:
        k = o.get('dens', 1)
        for q in o.data.uv_layers[0].data: q.uv *= k
    only(un); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.select_all(action='SELECT'); bpy.ops.uv.pack_islands(margin=margin, rotate=True); bpy.ops.object.mode_set(mode='OBJECT')
    ms = [t[0] for t in MATS.values()]; me = bpy.data.meshes.new('All'); bm = bmesh.new()
    for o in un:
        k, h = len(bm.verts), len(bm.faces); bm.from_mesh(o.data); bm.verts.ensure_lookup_table(); bm.faces.ensure_lookup_table(); mi = ms.index(o.data.materials[0])
        for v in bm.verts[k:]: v.co = o.matrix_world @ v.co
        for f in bm.faces[h:]: f.material_index = mi
    bm.to_mesh(me); bm.free(); [me.materials.append(x) for x in ms]; al = bpy.data.objects.new('All', me); S.collection.objects.link(al)
    for o in un: o.hide_render = True
    bpy.context.view_layer.update(); S.render.engine = 'CYCLES'; pr = bpy.context.preferences.addons['cycles'].preferences; pr.compute_device_type = 'OPTIX'; pr.get_devices(); [setattr(d, 'use', True) for d in pr.devices]; S.cycles.device = 'GPU'
    B = S.render.bake; B.use_selected_to_active = False; B.margin = 6; B.use_clear = True; tns = []
    for m, *_ in MATS.values(): t = m.node_tree.nodes.new('ShaderNodeTexImage'); m.node_tree.nodes.active = t; tns.append(t)
    def go(kind, cs, sm):
        im = bpy.data.images.new(kind, Z, Z, float_buffer=kind == 'EMIT'); im.colorspace_settings.name = cs
        for t in tns: t.image = im
        S.cycles.samples = sm; only([al]); bpy.ops.object.bake(type=kind); return im
    def px(i): a = np.empty(Z * Z * 4, 'f'); i.pixels.foreach_get(a); return a.reshape(-1, 4)
    im = go('NORMAL', 'Non-Color', 24); im.filepath_raw = out + f'\\{name}_N.png'; im.file_format = 'PNG'; im.save(); O = px(go('AO', 'Non-Color', 64))
    def emit(i):
        for m, e, o, a, b, c, _ in MATS.values(): m.node_tree.links.new((a, b, c)[i], e.inputs[0]); m.node_tree.links.new(e.outputs[0], o.inputs['Surface'])
        return px(go('EMIT', 'Non-Color', 24))
    A, Q = emit(0), emit(1)
    if any(t[-1] for t in MATS.values()): C = emit(2); C[:, 3] = 1; i = bpy.data.images.new('C', Z, Z); i.colorspace_settings.name = 'Non-Color'; i.pixels.foreach_set(np.clip(C, 0, 1).astype('f').ravel()); i.filepath_raw = out + f'\\{name}_C.png'; i.file_format = 'PNG'; i.save()
    lin = np.clip(A[:, :3] * (.5 + .5 * np.clip(O[:, :1], 0, 1)), 0, 1); A[:, :3] = np.where(lin <= .0031308, lin * 12.92, 1.055 * lin ** (1 / 2.4) - .055); A[:, 3] = 1; Mx = np.zeros_like(A); Mx[:, 0] = Q[:, 0]; Mx[:, 1] = O[:, 0]; Mx[:, 3] = 1 - Q[:, 2]
    for t, a in (('A', A), ('M', Mx)):
        i = bpy.data.images.new(t, Z, Z, alpha=True); i.colorspace_settings.name = 'Non-Color'; i.alpha_mode = 'CHANNEL_PACKED'; i.pixels.foreach_set(np.clip(a, 0, 1).astype('f').ravel()); i.filepath_raw = out + f'\\{name}_{t}.png'; i.file_format = 'PNG'; i.save()
    def color(E, fn):
        lin = np.clip(E[:, :3] * (.5 + .5 * np.clip(O[:, :1], 0, 1)), 0, 1); E[:, :3] = np.where(lin <= .0031308, lin * 12.92, 1.055 * lin ** (1 / 2.4) - .055); E[:, 3] = 1
        i = bpy.data.images.new(fn, Z, Z); i.colorspace_settings.name = 'Non-Color'; i.pixels.foreach_set(np.clip(E, 0, 1).astype('f').ravel()); i.filepath_raw = out + f'\\{fn}.png'; i.file_format = 'PNG'; i.save()
    for tag, fn in variants: fn(); color(emit(0), name + tag + '_A')
    bpy.data.objects.remove(al)
    print('BAKED', name, 'mean', A[:, :3].mean(0))
def join(parts, name, o, ratio=1):
    """合成一個部件，軸心搬到 o"""
    me = bpy.data.meshes.new(name); bm = bmesh.new()
    for p in parts: k = len(bm.verts); bm.from_mesh(p.data); bm.verts.ensure_lookup_table(); [setattr(v, 'co', p.matrix_world @ v.co) for v in bm.verts[k:]]
    bm.to_mesh(me); bm.free(); me.transform(Matrix.Translation(-Vector(o))); me.materials.clear(); ob = bpy.data.objects.new(name, me); S.collection.objects.link(ob); ob.location = o
    if ratio < 1: only([ob]); d = ob.modifiers.new('d', 'DECIMATE'); d.ratio = ratio; bpy.ops.object.modifier_apply(modifier='d')
    me = ob.data; me.calc_loop_triangles(); print('MESH', name, len(me.loop_triangles)); return ob
def export(path, obs):
    only(obs); bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={'MESH'}, bake_space_transform=True, mesh_smooth_type='FACE', axis_forward='-Z', axis_up='Y', apply_scale_options='FBX_SCALE_ALL')
def preview(tex, out, obs, shots, res=(1400, 800)):
    for o in P: o.hide_render = True
    m = bpy.data.materials.new('Pv'); m.use_nodes = True; n = m.node_tree.nodes; l = m.node_tree.links; b = n['Principled BSDF']; I = {}
    for t in 'ANM': x = n.new('ShaderNodeTexImage'); x.image = bpy.data.images.load(tex + f'_{t}.png'); x.image.colorspace_settings.name = 'sRGB' if t == 'A' else 'Non-Color'; x.image.alpha_mode = 'CHANNEL_PACKED'; I[t] = x
    l.new(I['A'].outputs[0], b.inputs['Base Color']); q = n.new('ShaderNodeNormalMap'); l.new(I['N'].outputs[0], q.inputs['Color']); l.new(q.outputs[0], b.inputs['Normal']); s = n.new('ShaderNodeSeparateColor'); l.new(I['M'].outputs[0], s.inputs[0]); l.new(s.outputs[0], b.inputs['Metallic']); i = n.new('ShaderNodeInvert'); l.new(I['M'].outputs[1], i.inputs[1]); l.new(i.outputs[0], b.inputs['Roughness'])
    for o in obs: o.data.materials.clear(); o.data.materials.append(m)
    g = bpy.data.materials.new('G'); g.use_nodes = True; g.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (.22, .2, .16, 1); bpy.ops.mesh.primitive_plane_add(size=200); bpy.context.object.data.materials.append(g)
    w = bpy.data.worlds.new('w'); S.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.55, .65, .78, 1); d = bpy.data.lights.new('l', 'SUN'); d.energy = 3.6; d.angle = .01; o = bpy.data.objects.new('l', d); o.rotation_euler = (math.radians(46), 0, math.radians(-40)); S.collection.objects.link(o)
    c = bpy.data.cameras.new('c'); co = bpy.data.objects.new('c', c); S.collection.objects.link(co); S.camera = co; S.cycles.samples = 32; S.cycles.use_denoising = True; S.view_settings.view_transform = 'AgX'; S.render.resolution_x, S.render.resolution_y = res; c.clip_start = .01
    for nm, p, t, ln in shots: co.location = p; co.rotation_euler = (Vector(t) - Vector(p)).to_track_quat('-Z', 'Y').to_euler(); c.lens = ln; S.render.filepath = out + '\\' + nm + '.png'; bpy.ops.render.render(write_still=True)