# 主角：髮型、鬍子、捏臉變形、圍巾與十幾件裝備。由 hd_soldier.py 在 HERO=m/f 時載入，共用它的變數。
# 用法：$env:HERO='m'; blender -b -P hd_soldier.py -- 工作資料夾 輸出資料夾
import numpy as np, random
from bl_ext.user_default.mpfb.services.clothesservice import ClothesService as CS
RES = sys.argv[-1]; os.makedirs(RES, exist_ok=True); TG = r'C:\ting\game\_tools\blender_user\extensions\user_default\mpfb\data\targets'; random.seed(5)
bpy.data.objects.remove(hair)
HN = {1: 'short01', 2: 'short04', 3: 'braid01', 4: 'ponytail01', 5: 'long01'}; hairs = {k: asset(r'hair\%s\%s.mhclo' % (h, h), 'Hair') for k, h in HN.items()}
# ───── 捏臉：記下每種臉型讓各網格移動多少 ─────
MO = {'WideP': [('head/head-fat-incr', .6), ('cheek/l-cheek-volume-incr', .35), ('cheek/r-cheek-volume-incr', .35)], 'WideM': [('head/head-fat-decr', 1), ('cheek/l-cheek-volume-decr', .5), ('cheek/r-cheek-volume-decr', .5)],
      'ChinP': [('chin/chin-width-incr', 1), ('chin/chin-bones-incr', .8)], 'ChinM': [('chin/chin-width-decr', 1), ('chin/chin-triangle', .7)], 'LongP': [('chin/chin-height-incr', .75), ('chin/chin-jaw-drop-incr', .4)], 'LongM': [('chin/chin-height-decr', .9), ('chin/chin-jaw-drop-decr', .5)],
      'NoseP': [('nose/nose-volume-incr', .8), ('nose/nose-scale-depth-incr', .6)], 'NoseM': [('nose/nose-volume-decr', .7), ('nose/nose-scale-depth-decr', .8)], 'EyeP': [('eyes/l-eye-scale-incr', 1), ('eyes/r-eye-scale-incr', 1)], 'EyeM': [('eyes/l-eye-scale-decr', .8), ('eyes/r-eye-scale-decr', .8)]}
def coords(o): a = np.empty(len(o.data.vertices) * 3, 'f'); o.data.vertices.foreach_get('co', a); return a.reshape(-1, 3)
FO = dict(Eyes=eyes, Brow=brow, **{'Hair%d' % k: o for k, o in hairs.items()}); base = {k: coords(o) for k, o in FO.items()}; base['Skin'] = coords(b); DL = {}
for n, ts in MO.items():
    for i, (t, w_) in enumerate(ts): T.load_target(b, TG + '\\' + t.replace('/', '\\') + '.target.gz', weight=w_, name='m%d' % i)
    d = np.zeros_like(base['Skin']); kb = b.data.shape_keys.key_blocks
    for k in list(kb)[1:]: a = np.empty(d.size, 'f'); k.data.foreach_get('co', a); d += (a.reshape(-1, 3) - base['Skin']) * k.value
    DL[('Skin', n)] = d
    for k, o in FO.items(): CS.fit_clothes_to_human(o, b); DL[(k, n)] = coords(o) - base[k]
    b.shape_key_clear()
for k, o in FO.items(): o.data.vertices.foreach_set('co', base[k].ravel()); o.data.update()
print('MORPH', {n: [round(float(np.abs(DL[(k, n)]).max()), 4) for k in ('Skin', 'Eyes', 'Hair1')] for n in MO})
def oid(o): a = o.data.attributes.new('oid', 'INT', 'POINT'); a.data.foreach_set('value', list(range(len(o.data.vertices))))
def morph(o, key):
    a = np.empty(len(o.data.vertices), 'i'); o.data.attributes['oid'].data.foreach_get('value', a); c = coords(o); o.shape_key_add(name='Basis')
    for n in MO: k = o.shape_key_add(name=n); k.data.foreach_set('co', (c + DL[(key, n)][a]).ravel()); k.value = 0
for o in (b, *FO.values()): oid(o)

hz = top - .080; ez = sum(v.co.z for v in eyes.data.vertices) / len(eyes.data.vertices); fb = BVHTree.FromPolygons([v.co for v in skin_full.data.vertices], [tuple(p.vertices) for p in skin_full.data.polygons]); fy = fb.ray_cast(Vector((0, -2, ez)), Vector((0, 1, 0)))[0].y
z = ez
while fb.ray_cast(Vector((0, -2, z)), Vector((0, 1, 0)))[0].y < fy + .022: z -= .002
kz = z; back = max(v.co.y for v in skin_full.data.vertices if v.co.z > ez); print('FACE eye', round(ez, 3), 'chin', round(kz, 3), 'back', round(back, 3))
def kill(o, f):
    bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.delete(bm, geom=[v for v in bm.verts if f(v.co)], context='VERTS'); bm.to_mesh(o.data); bm.free()
# 髮髻：馬尾剪掉，後腦盤一個髻
h4 = hairs[4]; kill(h4, lambda c: c.y > back + .020 or c.z < kz - .02); uvl = h4.data.uv_layers.active; ps = sorted(h4.data.polygons, key=lambda p: abs(p.center.z - (ez + .06)) + abs(p.center.x) - p.center.y * .3)[0]; us = [uvl.data[i].uv.copy() for i in ps.loop_indices]; uc = sum(us, Vector((0, 0))) / len(us); ur = max((u - uc).length for u in us)
tz = ez + .040; v = []; f = []; uv = []; N = 28; M = 14
for j in range(M + 1):
    for i in range(N + 1):
        t = math.pi * j / M; a = 2 * math.pi * i / N; r = .036 * (1 + .07 * math.sin(a * 3 + t * 5) + .03 * math.sin(a * 9 + t * 11)); d = Vector((math.sin(t) * math.cos(a), math.cos(t) * -1, math.sin(t) * math.sin(a))); v.append(Vector((0, back + .022, tz)) + Vector((d.x * 1.08, d.y * .85, d.z)) * r); uv.append((uc.x + (i / N * 2 - 1) * ur * .8, uc.y + (j / M * 2 - 1) * ur * .8))
for j in range(M):
    for i in range(N): q = j * (N + 1) + i; f.append((q, q + N + 1, q + N + 2, q + 1))
bun = new('Bun', v, f); ul = bun.data.uv_layers.new(name=uvl.name)
for p in bun.data.polygons:
    for li, vi in zip(p.loop_indices, p.vertices): ul.data[li].uv = uv[vi]
bun.data.materials.append(h4.data.materials[0]); a = bun.data.attributes.new('oid', 'INT', 'POINT'); a.data.foreach_set('value', [0] * len(v)); only(bun); h4.select_set(True); bpy.context.view_layer.objects.active = h4; bpy.ops.object.join()
# 鬍子：一根一根的毛
tri = []; nb = {v.index: v.co.copy() for v in b.data.vertices}
for p in b.data.polygons:
    if all(i in body_set for i in p.vertices):
        q = list(p.vertices)
        for k in range(1, len(q) - 1): tri.append((q[0], q[k], q[k + 1]))
def beard(name, dens, inside, flow, length, width):
    v = []; f = []; src = []
    for t in tri:
        A_, B_, C_ = (nb[i] for i in t); c = (A_ + B_ + C_) / 3
        if c.z > ez or c.z < kz - .05 or c.y > fy + .13: continue
        nr = (B_ - A_).cross(C_ - A_); ar = nr.length / 2; nr.normalize(); n = ar * dens; n = int(n) + (random.random() < n % 1)
        for _ in range(n):
            r1, r2 = random.random(), random.random()
            if r1 + r2 > 1: r1, r2 = 1 - r1, 1 - r2
            p = A_ + (B_ - A_) * r1 + (C_ - A_) * r2; u = (p.z - kz) / (ez - kz); w = inside(abs(p.x), u, p.y - fy)
            if random.random() > w: continue
            d = (flow(p, u, nr) + Vector((random.uniform(-.22, .22), random.uniform(-.1, .1), random.uniform(-.15, .15)))).normalized(); L = length(abs(p.x), u) * random.uniform(.6, 1.15); sd = d.cross(nr); sd = (sd if sd.length > .01 else Vector((1, 0, 0))).normalized() * width; q = len(v)
            m1 = p + (d * .8 + nr * .55).normalized() * L * .5; e = m1 + (d - nr * .10).normalized() * L * .5; v += [p - sd, p + sd, m1 + sd * .8, m1 - sd * .8, e]; f += [(q, q + 1, q + 2, q + 3), (q + 3, q + 2, q + 4)]; src += [t[0]] * 5
    o = new(name, v, f); a = o.data.attributes.new('oid', 'INT', 'POINT'); a.data.foreach_set('value', src); print('BEARD', name, len(f)); return o
sg = lambda x: 1 if x > 0 else -1
beards = [beard('Beard1', 9e5, lambda x, u, y: 1 if .42 < u + max(0, x - .012) * 5 < .565 and .0015 < x < .033 and u > .36 else 0, lambda p, u, n: Vector((sg(p.x) * 1.0, -.1, -.38 + max(0, abs(p.x) - .02) * 18)), lambda x, u: .013, .0006),
 beard('Beard2', 7e5, lambda x, u, y: 1 if (u < .17 and x < .021 and y < .05) or (.17 <= u < .27 and x < .006) or (.44 < u < .555 and .002 < x < .026) else 0, lambda p, u, n: Vector((-p.x * 9, .12, -1)) if u < .3 else Vector((sg(p.x), -.1, -.7)), lambda x, u: .046 if u < .17 else .010, .0006),
 beard('Beard3', 2.2e5, lambda x, u, y: 0 if x < .029 and .215 < u < .425 else 1 if u < .565 - max(0, .055 - x) * (4 if u > .43 and x > .034 else 0) and (u > .42 or x > .027 or u < .3) else (1 if x > .062 and u < .95 and y > .055 else 0), lambda p, u, n: Vector((sg(p.x) * .35, 0, -1)), lambda x, u: .010 + .012 * max(0, .4 - u), .0009)]
def outward(o):      # 面一律朝外，不然烘出來是黑的
    bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    if bm.calc_volume(signed=True) < 0: bmesh.ops.reverse_faces(bm, faces=bm.faces)
    bm.to_mesh(o.data); bm.free(); o.data.update(); return o
# ───── 圍巾 ─────
RED = mat('Scarf', (.36, .018, .014), .9, bump=.5, bscale=140, sheen=.3); v = []; f = []; N = 64; K = 10
for i in range(N):
    a = 2 * math.pi * i / N; p = rimat(a); d = Vector((math.sin(a), -math.cos(a), 0)); w1 = .010 * math.sin(a * 2 + .6) + .005 * math.sin(a * 5)
    for k in range(K): t = 2 * math.pi * k / K; r = 1 + .16 * math.sin(k * 2.1 + a * 4) + .08 * math.sin(a * 13 + k); v.append(p + d * (.024 + math.cos(t) * .021 * r) + Vector((0, 0, .004 + w1 * .6 + math.sin(t) * .030 * r)))
for i in range(N):
    for k in range(K): f.append((i * K + k, i * K + (k + 1) % K, ((i + 1) % N) * K + (k + 1) % K, ((i + 1) % N) * K + k))
scarf = [outward(new('Scarf', v, f, RED))]
def drape(x0, x1, z0, z1, off, wav, seed, mt):
    v = []; f = []; nx, nz = 14, 30
    for lay in (0, 1):
        for j in range(nz + 1):
            for i in range(nx + 1):
                t = j / nz; x = x0 + (x1 - x0) * i / nx + .012 * math.sin(t * 3 + seed) * t; zz = z1 + (z0 - z1) * t; p, q = hit(x, zz); p = p or Vector((x, fy, zz)); v.append(Vector((x, p.y - off - wav * (1 + math.sin(i / nx * 9 + t * 2.5 + seed)) - lay * .004, zz)))
    R = (nx + 1) * (nz + 1)
    for lay in (0, 1):
        for j in range(nz):
            for i in range(nx): q = lay * R + j * (nx + 1) + i; g = (q, q + 1, q + nx + 2, q + nx + 1); f.append(g if lay == 0 else g[::-1])
    for j in range(nz):
        for i in (0, nx): q = j * (nx + 1) + i; g = (q, q + nx + 1, q + nx + 1 + R, q + R); f.append(g if i else g[::-1])
    for i in range(nx): q = nz * (nx + 1) + i; f += [(q, q + 1, q + 1 + R, q + R), (i, i + R, i + 1 + R, i + 1)]
    return outward(new('Tail', v, f, mt))
scarf += [drape(-.075, -.005, waist + .10, necky - .005, .022, .0035, 0, RED), drape(-.040, .022, waist + .19, necky - .005, .031, .003, 2, RED)]
# ───── 裝備 ─────
def recolor(m, c, var=.18):
    r = next(x for x in m.node_tree.nodes if x.type == 'VALTORGB'); r.color_ramp.elements[0].color = (*[k * (1 - var) for k in c], 1); r.color_ramp.elements[1].color = (*[min(1, k * (1 + var)) for k in c], 1)
recolor(CLOTH, (.030, .046, .082)); recolor(WRAP, (.115, .100, .075)); recolor(BOOT, (.055, .030, .018), .4)
PANT = mat('Pant', (.040, .036, .034), .93, bump=.35, bscale=220, sheen=.2); tro.data.materials.clear(); tro.data.materials.append(PANT)
def tiles(name, c1, c2, w, h, mort, smo, dist, rough, metal, soft=.3):
    """繞著身體排的甲片／絎縫：磚紋凹凸"""
    m = mat(name, c1, rough, metal, 0, var=.3, vscale=24); n = m.node_tree.nodes; l = m.node_tree.links; bs = n['Principled BSDF']; tc = n.new('ShaderNodeTexCoord'); s = n.new('ShaderNodeSeparateXYZ'); l.new(tc.outputs['Object'], s.inputs[0])
    sb = n.new('ShaderNodeMath'); sb.operation = 'SUBTRACT'; l.new(s.outputs[1], sb.inputs[0]); sb.inputs[1].default_value = ctr.y; at = n.new('ShaderNodeMath'); at.operation = 'ARCTAN2'; l.new(s.outputs[0], at.inputs[0]); l.new(sb.outputs[0], at.inputs[1]); mu = n.new('ShaderNodeMath'); mu.operation = 'MULTIPLY'; l.new(at.outputs[0], mu.inputs[0]); mu.inputs[1].default_value = .15
    cb = n.new('ShaderNodeCombineXYZ'); l.new(mu.outputs[0], cb.inputs[0]); l.new(s.outputs[2], cb.inputs[1]); br = n.new('ShaderNodeTexBrick'); br.inputs['Scale'].default_value = 1; br.inputs['Brick Width'].default_value = w; br.inputs['Row Height'].default_value = h; br.inputs['Mortar Size'].default_value = mort; br.inputs['Mortar Smooth'].default_value = smo; l.new(cb.outputs[0], br.inputs['Vector'])
    mx = n.new('ShaderNodeMix'); mx.data_type = 'RGBA'; r = next(x for x in n if x.type == 'VALTORGB'); l.new(br.outputs['Fac'], mx.inputs['Factor']); l.new(r.outputs['Color'], mx.inputs[6]); mx.inputs[7].default_value = (*c2, 1); l.new(mx.outputs[2], bs.inputs['Base Color'])
    iv = n.new('ShaderNodeMath'); iv.operation = 'SUBTRACT'; iv.inputs[0].default_value = 1; l.new(br.outputs['Fac'], iv.inputs[1]); bp = n.new('ShaderNodeBump'); bp.inputs['Strength'].default_value = 1; bp.inputs['Distance'].default_value = dist; l.new(iv.outputs[0], bp.inputs['Height']); l.new(bp.outputs['Normal'], bs.inputs['Normal']); return m
QUILT = tiles('Quilt', (.150, .088, .045), (.070, .040, .020), .09, .055, .012, 1, .012, .95, 0); PLATE = tiles('Plate', (.42, .42, .43), (.05, .04, .035), .036, .046, .0035, .25, .006, .42, 1); HIDE = mat('Hide', (.155, .070, .028), .52, bump=.6, bscale=90, var=.45, vscale=14); SILK = tiles('Silk', (.020, .035, .100), (.030, .050, .130), .05, .05, .010, .6, .0015, .45, 0)
IRON = mat('Iron', (.40, .40, .41), .4, metal=1, bump=.15, bscale=60, var=.3, vscale=30); GOLD = mat('Gold', (.62, .40, .11), .35, metal=1, var=.2); GLOVE = mat('Glove', (.085, .042, .020), .55, bump=.5, bscale=160, var=.4); STRAW = mat('Straw', (.42, .30, .13), .9, bump=.9, bscale=120, var=.4, vscale=40); BLK = mat('Black', (.018, .017, .016), .38, bump=.4, bscale=90, var=.4)
def shell(src, name, keep, infl, m, thick=.004):
    bm = bmesh.new(); bm.from_mesh(src.data); bm.normal_update(); bmesh.ops.delete(bm, geom=[f for f in bm.faces if not keep(f.calc_center_median())], context='FACES'); bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
    bmesh.ops.smooth_vert(bm, verts=[v for v in bm.verts if v.is_boundary], factor=.5, use_axis_x=True, use_axis_y=True, use_axis_z=True); me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free(); o = bpy.data.objects.new(name, me); S.collection.objects.link(o); me.materials.clear(); me.materials.append(m)
    for _ in range(2): pass
    inflate(o, infl if callable(infl) else lambda c: infl)
    if thick: q = o.modifiers.new('s', 'SOLIDIFY'); q.thickness = thick; q.offset = 1; apply_mods(o)
    smooth(o); return o
sx = P('upperarm_l').x; ua = (P('lowerarm_l') - P('upperarm_l')); fa = (P('hand_l') - P('lowerarm_l'))
def along(c, o, a): return (Vector((abs(c.x), c.y, c.z)) - o).dot(a) / a.length_squared
arm = lambda c: along(c, P('upperarm_l'), ua); low = lambda c: along(c, P('lowerarm_l'), fa)
vest = lambda c: abs(c.x) < sx * .93 and c.z > hem - .02
G = {}
G[3] = [shell(jac, 'g3', lambda c: True, lambda c: .009 * min(1, max(0, 1 - fore(c) * 0)), QUILT, 0)]; col2 = [o for o in parts if o.name.startswith('Collar')][0].copy(); col2.data = col2.data.copy(); S.collection.objects.link(col2); inflate(col2, lambda c: .004); col2.data.materials.clear(); col2.data.materials.append(QUILT); G[3].append(col2)
G[4] = [shell(jac, 'g4', vest, .010, HIDE, .005)]
G[5] = [shell(jac, 'g5', vest, .011, PLATE, .005), shell(jac, 'g5s', lambda c: -.12 < arm(c) < .48 and abs(c.x) > sx * .86, .013, PLATE, .004)]
G[6] = [shell(jac, 'g6', vest, .008, SILK, .004), shell(jac, 'g6t', lambda c: vest(c) and c.z < hem + .012, .0125, GOLD, .002)]
p, q = hit(0, necky - .175); q = Vector((0, -1, .12)).normalized(); disc = []; PRD = [(0, .026), (.040, .024), (.052, .020), (.056, .024), (.064, .023), (.068, .012), (.068, 0)]; v = []; f = []; n = 40
for r, h in PRD:
    for i in range(n): a = 2 * math.pi * i / n; v.append(Vector((math.sin(a) * (r + .0004), -h, math.cos(a) * (r + .0004))) + p + Vector((0, .002, 0)))
for j in range(len(PRD) - 1):
    for i in range(n): f.append((j * n + i, (j + 1) * n + i, (j + 1) * n + (i + 1) % n, j * n + (i + 1) % n))
mi = new('mirror', v, f, IRON); mi.data.materials.append(GOLD)
for fc in mi.data.polygons: fc.material_index = 1 if fc.index >= 2 * n else 0
G[5].append(mi)
G[7] = [shell(jac, 'g7', lambda c: .38 < low(c) < 1.01 and abs(c.x) > .3, lambda c: .005 + .004 * ((c.z / .022) % 1), WRAP, .002)]
G[9] = [shell(jac, 'g9', lambda c: .30 < low(c) < .97 and abs(c.x) > .3, .009, IRON, .004), shell(jac, 'g9t', lambda c: (.30 < low(c) < .37 or .90 < low(c) < .97) and abs(c.x) > .3, .012, GOLD, .003)]
G[8] = [shell(skin_full, 'g8', lambda c: abs(c.x) > .3 and low(c) > .93, .0022, GLOVE, 0), shell(jac, 'g8c', lambda c: .72 < low(c) < 1.01 and abs(c.x) > .3, .006, GLOVE, .003)]
shoes.data.materials.clear(); shoes.data.materials.append(BOOT); smooth(shoes); inflate(shoes, lambda c: .003)
def shoe(name, m): o = shoes.copy(); o.data = shoes.data.copy(); o.name = name; o.modifiers.clear(); S.collection.objects.link(o); o.data.materials.clear(); o.data.materials.append(m); return o
def boot(name, m, up, infl):
    o = cut(tights, name, lambda i, c: c.z < up + .06 and abs(c.x) < .34); trim(o, (0, 0, up), (0, 0, 1)); trim(o, (0, 0, ankle - .03), (0, 0, -1)); subdiv(o, 1); inflate(o, infl); q = o.modifiers.new('s', 'SOLIDIFY'); q.thickness = .004; q.offset = 1; apply_mods(o); o.data.materials.clear(); o.data.materials.append(m); smooth(o); return o
G[10] = [shoe('g10', STRAW)] + [boot('g10w', STRAW, ankle + .10, lambda c: .010 + .003 * ((c.z / .016) % 1))]
G[11] = [shoe('g11', HIDE), boot('g11b', HIDE, knee - .05, lambda c: .004 + .009 * step(ankle - .03, ankle + .06, c.z) + .010 * step(ankle + .05, knee, c.z))]; G[12] = [shoe('g12', BLK), boot('g12b', BLK, ankle + .20, lambda c: .004 + .009 * step(ankle - .03, ankle + .06, c.z) + .003 * step(ankle, ankle + .2, c.z))]
def tube(name, pts, r, m, n=8):
    v = []; f = []
    for i, p in enumerate(pts):
        d = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized(); u = d.cross(Vector((0, 1, 0.01))).normalized(); w = d.cross(u); v += [p + (u * math.cos(2 * math.pi * k / n) + w * math.sin(2 * math.pi * k / n)) * r for k in range(n)]
    for i in range(len(pts) - 1):
        for k in range(n): f.append((i * n + k, i * n + (k + 1) % n, (i + 1) * n + (k + 1) % n, (i + 1) * n + k))
    f += [tuple(range(n))[::-1], tuple(range((len(pts) - 1) * n, len(pts) * n))]; return outward(new(name, v, f, m))
def cord(x0, z0, x1, r, m, off=.010):
    pts = []
    for i in range(18): t = i / 17; x = x0 + (x1 - x0) * t ** .8; zz = z0 + (necky - .02 - z0) * t; p, q = hit(x, zz); pts.append(p + Vector((0, -off, 0)))
    return tube('cord', pts, r, m, 6)
cz = necky - .27; p, _ = hit(.045, cz); G[13] = [box('charm', (.036, .012, .050), Matrix.Translation(p + Vector((0, -.016, -.02))), RED, .004), box('charmt', (.040, .015, .010), Matrix.Translation(p + Vector((0, -.016, .003))), GOLD, .002), cord(.040, cz, -.075, .0018, GOLD, .014), cord(.050, cz, .085, .0018, GOLD, .014)]
co = Vector((0, ctr.y, (waist + necky) / 2 - .02)); lp, n2, c2 = slice_loop(jac, co, Vector((-.80, 0, .60)), lim=.19, off=.009); G[14] = [ribbon('bando', lp, n2, c2, .046, .005, HIDE)]
for i in range(len(lp)):
    if i % 3 == 0 and lp[i].y < ctr.y - .03:
        d = lp[i] - c2; d -= n2 * d.dot(n2); d.normalize(); t = n2.cross(d); m4 = Matrix(((t.x, d.x, n2.x, 0), (t.y, d.y, n2.y, 0), (t.z, d.z, n2.z, 0), (0, 0, 0, 1))); c = lp[i] + d * .010; G[14].append(tube('round', [c - n2 * .026, c + n2 * .022, c + n2 * .034], .0052, GOLD, 8))
bz = necky - .235; p, _ = hit(0, bz); G[15] = []
for s in (-1, 1):
    c = p + Vector((s * .026, -.040, 0)); G[15] += [tube('bino', [c + Vector((0, 0, .040)), c + Vector((0, 0, .010)), c, c - Vector((0, 0, .050))], .015, BLK, 14), tube('binl', [c - Vector((0, 0, .030)), c - Vector((0, 0, .058))], .021, BLK, 16), tube('binr', [c - Vector((0, 0, .052)), c - Vector((0, 0, .060))], .022, GOLD, 16), cord(s * .040, bz + .03, s * .085, .0035, HIDE, .016)]
G[15].append(box('binb', (.040, .014, .030), Matrix.Translation(p + Vector((0, -.040, .002))), BLK, .003))
grp = {'Coat': [o for o in parts if not o.name.startswith(('Trousers', 'Puttees', 'Belt', 'Buckle', 'Strap'))], 'Belt': [o for o in parts if o.name.startswith(('Belt', 'Buckle', 'Strap'))], 'Scarf': scarf, 'Legs': [tro], 'Wraps': [wr], 'Shoes': [shoes], **{'G%d' % k: v for k, v in G.items()}}
SKINS = os.environ.get('SKINS', ''); HX = {}; RTX = {}      # SKINS=1：改做付費外觀的四套衣服（見 hd_hero_skins.py）
if SKINS: exec(compile(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'hd_hero_skins.py'), encoding='utf8').read(), 'hd_hero_skins.py', 'exec'))
# 皮膚只留頭、頸、手
hx = wrist - .03; kill(skin_full, lambda c: False); bm = bmesh.new(); bm.from_mesh(b.data); bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.index not in body_set or not (v.co.z > necky - .02 and abs(v.co.x) < .14 or abs(v.co.x) > hx)], context='VERTS'); bm.to_mesh(b.data); bm.free(); smooth(b)
for m in list(b.modifiers): b.modifiers.remove(m)
bpy.data.objects.remove(tights)
# ───── 合併、減面、烘焙 ─────
RT = {'Coat': .16, 'Legs': .14, 'Wraps': .16, 'G3': .16, 'G4': .16, 'G5': .20, 'G6': .16, 'G7': .3, 'G9': .3, 'G8': .8, 'Scarf': .8, **RTX}; HIs = []; LOs = []
for i, (k, ob) in enumerate(grp.items()):
    for o in ob: o.vertex_groups.clear(); o.modifiers.clear(); o.parent = None
    lo = []
    for o in ob if SKINS else ():
        q = o.copy(); q.data = o.data.copy(); S.collection.objects.link(q); lo.append(q)
        if o.get('sm'): m = q.modifiers.new('s', 'SMOOTH'); m.factor = .5; m.iterations = int(o['sm']); only(q); bpy.ops.object.modifier_apply(modifier='s')
    only(ob[0]); [o.select_set(True) for o in ob]
    if len(ob) > 1: bpy.ops.object.join()
    h = bpy.context.object; h.name = 'Hi' + k
    if lo:
        only(lo[0]); [o.select_set(True) for o in lo]
        if len(lo) > 1: bpy.ops.object.join()
        c = bpy.context.object
    else: c = h.copy(); c.data = h.data.copy(); S.collection.objects.link(c)
    c.name = k; HIs.append(h); LOs.append(c); r = RT.get(k, 1)
    if k in HX: only(h); [o.select_set(True) for o in HX[k]]; bpy.context.view_layer.objects.active = h; bpy.ops.object.join()      # 只給高模的細節，烘進貼圖
    if r < 1: only(c); m = c.modifiers.new('d', 'DECIMATE'); m.ratio = r; bpy.ops.object.modifier_apply(modifier='d')
    while c.data.uv_layers: c.data.uv_layers.remove(c.data.uv_layers[0])
    c.data.uv_layers.new(name='UV')
    for a in list(c.data.attributes):
        if a.name == 'oid': c.data.attributes.remove(a)
bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in LOs]; bpy.context.view_layer.objects.active = LOs[0]; bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.smart_project(angle_limit=math.radians(64), island_margin=0, area_weight=.4); bpy.ops.uv.select_all(action='SELECT'); bpy.ops.uv.average_islands_scale(); bpy.ops.uv.pack_islands(margin=.0018, rotate=True); bpy.ops.object.mode_set(mode='OBJECT')
def spread(k):
    for i, (h, c) in enumerate(zip(HIs, LOs)):
        for o in (h, c): o.data.transform(Matrix.Translation((k * i * 3, 0, 0)))
S.render.engine = 'CYCLES'; pr = bpy.context.preferences.addons['cycles'].preferences; pr.compute_device_type = 'OPTIX'; pr.get_devices(); [setattr(d_, 'use', True) for d_ in pr.devices]; S.cycles.device = 'GPU'; Z = 2048; mats_ = {s.material for h in HIs for s in h.material_slots if s.material}
for m in mats_: m.node_tree.nodes['Principled BSDF'].inputs['Sheen Weight'].default_value = 0
bk = bpy.data.materials.new('Bake'); bk.use_nodes = True; tn = bk.node_tree.nodes.new('ShaderNodeTexImage'); bk.node_tree.nodes.active = tn
# 物件座標花紋要在移開之前固定下來：移的是物件，不是頂點
for i, (h, c) in enumerate(zip(HIs, LOs)): h.location.x = c.location.x = i * 3; c.data.materials.clear(); c.data.materials.append(bk); [setattr(p, 'material_index', 0) for p in c.data.polygons]
# 高模也合成一件，烘一次就好；花紋改讀移動前的座標
for m in mats_:
    for x in [x for x in m.node_tree.nodes if x.type == 'TEX_COORD']:
        at = m.node_tree.nodes.new('ShaderNodeAttribute'); at.attribute_name = 'rest'; [m.node_tree.links.new(at.outputs['Vector'], t) for t in [l.to_socket for l in x.outputs['Object'].links]]
for h in HIs: a = h.data.attributes.new('rest', 'FLOAT_VECTOR', 'POINT'); a.data.foreach_set('vector', coords(h).ravel())
only(HIs[0]); [h.select_set(True) for h in HIs]; bpy.ops.object.join(); HIs = [bpy.context.object]
only(LOs[0]); [o.select_set(True) for o in LOs]; bpy.ops.object.duplicate(); bpy.ops.object.join(); LO = bpy.context.object; hid = [o for o in bpy.data.objects if o.type == 'MESH' and o not in HIs and o != LO]
for o in hid: o.hide_render = True
BK = S.render.bake; BK.use_selected_to_active = True; BK.cage_extrusion, BK.max_ray_distance = (.015, .036) if SKINS else (.012, .030); BK.margin = 6
def bake(kind, name, cs, sm, **kw):
    im = bpy.data.images.new(name, Z, Z); im.colorspace_settings.name = cs; tn.image = im; S.cycles.samples = sm; only(LO); [h.select_set(True) for h in HIs]; bpy.context.view_layer.objects.active = LO; bpy.ops.object.bake(type=kind, **kw); return im
px = lambda i: np.array(i.pixels[:], 'f').reshape(-1, 4)
def save(arr, name, cs): i = bpy.data.images.new(name, Z, Z, alpha=True); i.colorspace_settings.name = cs; i.alpha_mode = 'CHANNEL_PACKED'; i.pixels.foreach_set(arr.ravel()); i.filepath_raw = RES + '\\' + name + '.png'; i.file_format = 'PNG'; i.save()
nm = ('Skins' if SKINS else 'Hero') + HERO; N_ = px(bake('NORMAL', nm + '_n', 'Non-Color', 8)); R_ = px(bake('ROUGHNESS', 'r', 'Non-Color', 4)); O_ = px(bake('AO', 'o', 'Non-Color', 32)); met = {m: m.node_tree.nodes['Principled BSDF'].inputs['Metallic'].default_value for m in mats_}
for m in mats_: m.node_tree.nodes['Principled BSDF'].inputs['Metallic'].default_value = 0
A_ = px(bake('DIFFUSE', 'a', 'sRGB', 4, pass_filter={'COLOR'}))
# 皺褶裡有些點會烘到背面或落空：法線攤平，顏色拿旁邊的補
bad = (N_[:, 2] < .5) | (A_[:, :3].max(1) < .0015); N_[bad] = (.5, .5, 1, 1); N_[:, 3] = 1; O_[bad, :3] = .8; R_[bad, :3] = .85; print('BAD', round(float(bad.mean()), 4)); c2 = A_[:, :3].reshape(Z, Z, 3).copy(); ok = ~bad.reshape(Z, Z)
for _ in range(24):
    s_ = np.zeros_like(c2); k_ = np.zeros((Z, Z), 'f')
    for ax, st in ((0, 1), (0, -1), (1, 1), (1, -1)): m_ = np.roll(ok, st, ax); s_ += np.roll(c2, st, ax) * m_[..., None]; k_ += m_
    g_ = ~ok & (k_ > 0); c2[g_] = s_[g_] / k_[g_][:, None]; ok |= g_
A_[:, :3] = c2.reshape(-1, 3); save(N_, nm + '_N', 'Non-Color')
for m in mats_: e = m.node_tree.nodes['Principled BSDF']; e.inputs['Emission Strength'].default_value = 1; e.inputs['Emission Color'].default_value = (met[m],) * 3 + (1,)
M_ = px(bake('EMIT', 'm', 'Non-Color', 4)); A_[:, :3] *= .4 + .6 * np.clip(O_[:, :1], 0, 1); A_[:, 3] = 1; Q = np.zeros_like(A_); Q[:, 0] = M_[:, 0]; Q[:, 1] = O_[:, 0]; Q[:, 3] = 1 - R_[:, 0]; save(A_, nm + '_A', 'sRGB'); save(Q, nm + '_M', 'Non-Color')
bpy.data.objects.remove(LO)
for h in HIs: bpy.data.objects.remove(h)
# ───── 權重與輸出 ─────
rigid = {'Belt': None}
for c in LOs:
    c.location.x = 0; only(c); c.vertex_groups.clear(); d = c.modifiers.new('dt', 'DATA_TRANSFER'); d.object = skin_full; d.use_vert_data = True; d.data_types_verts = {'VGROUP_WEIGHTS'}; d.vert_mapping = 'POLYINTERP_NEAREST'; bpy.ops.object.datalayout_transfer(modifier='dt'); apply_mods(c)
    for g in [g for g in c.vertex_groups if g.name not in rig.data.bones]: c.vertex_groups.remove(g)
    if c.name != 'G8':      # 袖口跟前臂，不跟手掌和手指，不然會被扯破
        for v_ in c.data.vertices:
            for sd in 'lr':
                far = [g for g in v_.groups if (n_ := c.vertex_groups[g.group].name).endswith('_' + sd) and n_.startswith(('hand', 'thumb', 'index', 'middle', 'ring', 'pinky'))]; w_ = sum(g.weight for g in far)
                if w_ > 0: ids = [g.group for g in far]; [c.vertex_groups[i].remove([v_.index]) for i in ids]; (c.vertex_groups.get('lowerarm_' + sd) or c.vertex_groups.new(name='lowerarm_' + sd)).add([v_.index], w_, 'ADD')
    if SKINS: hang(c)
    if c.name in ('G13', 'G15'): c.vertex_groups.clear(); c.vertex_groups.new(name='spine_03').add(range(len(c.data.vertices)), 1, 'REPLACE')
    if c.name == 'Scarf':      # 圍巾的尾巴跟胸口，不跟手臂
        for g in [g for g in c.vertex_groups if g.name not in ('neck_01', 'spine_01', 'spine_02', 'spine_03', 'head')]: c.vertex_groups.remove(g)
        for v_ in c.data.vertices:
            if not v_.groups: c.vertex_groups['spine_03'].add([v_.index], 1, 'REPLACE')
        only(c); bpy.ops.object.vertex_group_normalize_all(lock_active=False)
sys.path.insert(0, r'C:\ting\game_hd\blender\hd'); import hd_armfix
OUTS = list(LOs); heads = {'Skin': b, **FO}
if SKINS: heads = {}; hairs = {}; beards = []
def bind(o):
    for m in list(o.modifiers): o.modifiers.remove(m)
    o.parent = rig; o.matrix_parent_inverse = Matrix(); o.modifiers.new('Armature', 'ARMATURE').object = rig
def headw(o): o.vertex_groups.clear(); o.vertex_groups.new(name='head').add(range(len(o.data.vertices)), 1, 'REPLACE')
for k, o in list(hairs.items()):
    if k < 3 or k == 4: headw(o)
    c = o.copy(); c.data = o.data.copy(); S.collection.objects.link(c); c.name = 'HairH%d' % k; kill(c, lambda q: q.z > hz + .030); morph(c, 'Hair%d' % k); OUTS.append(c)
for k, o in heads.items(): o.name = k; morph(o, k); OUTS.append(o)
for o in (eyes, brow): headw(o)
for o in beards: headw(o); morph(o, 'Skin'); OUTS.append(o)
for o in OUTS:
    bind(o)
    for g in [g for g in o.vertex_groups if g.name not in rig.data.bones]: o.vertex_groups.remove(g)
    if o in LOs and o.name != 'Scarf' or o is b: hd_armfix.relax(o, rig, smooth=False)
def tex(o, name, z):
    for ms in o.data.materials:
        for n in ms.node_tree.nodes:
            if n.type == 'TEX_IMAGE' and n.image and 'norm' not in n.image.filepath.lower(): i = n.image.copy(); i.scale(z, z); i.filepath_raw = RES + '\\' + name + '.png'; i.file_format = 'PNG'; i.save(); return
tex(b, 'Skin' + HERO, 2048)
if HERO == 'm': tex(eyes, 'Eyes', 512); tex(brow, 'HeroBrow', 512); [tex(o, 'Hair%d' % k, 1024) for k, o in hairs.items()]
one = bpy.data.materials.new('One')
for o in OUTS: o.data.materials.clear(); o.data.materials.append(one); [setattr(p, 'material_index', 0) for p in o.data.polygons]; o.data.calc_loop_triangles()
print('UV', round(float(1 - bad.mean()), 3), 'TRIS', {o.name: len(o.data.loop_triangles) for o in OUTS}); bpy.ops.wm.save_as_mainfile(filepath=OUT + r'\hero.blend')
for o in rig.data.bones: pass
bpy.ops.object.select_all(action='DESELECT'); rig.hide_set(False); rig.select_set(True); [(o.hide_set(False), o.select_set(True)) for o in OUTS]
bpy.ops.export_scene.fbx(filepath=RES + '\\' + nm + '.fbx', use_selection=True, object_types={'ARMATURE', 'MESH'}, add_leaf_bones=False, bake_anim=False, use_mesh_modifiers=False, mesh_smooth_type='FACE', use_tspace=False, axis_forward='-Z', axis_up='Y', apply_scale_options='FBX_SCALE_ALL'); print('HERO DONE')