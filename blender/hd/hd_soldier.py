# 高畫質版士兵：MPFB 人體 + 布料模擬軍裝。用法：blender -b -P hd_soldier.py -- 輸出資料夾 [sheet]
import bpy, bmesh, math, os, sys
from mathutils import Vector, Matrix, noise
from bl_ext.user_default.mpfb.services.humanservice import HumanService as H
from bl_ext.user_default.mpfb.services.targetservice import TargetService as T
A = r'C:\ting\game\_tools\blender_user\extensions\.user\user_default\mpfb\data'
OUT = sys.argv[sys.argv.index('--') + 1]; HERO = os.environ.get('HERO', ''); FEM = HERO == 'f'      # HERO=m/f：改做主角（見 hd_hero_parts.py）
os.makedirs(OUT, exist_ok=True)
bpy.ops.wm.read_homefile(use_empty=True) if False else None
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
S = bpy.context.scene

def only(o):
    bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o
def apply_mods(o):
    only(o)
    for m in list(o.modifiers): bpy.ops.object.modifier_apply(modifier=m.name)
def smooth(o):
    for p in o.data.polygons: p.use_smooth = True
def new(name, verts, faces, mat=None):
    me = bpy.data.meshes.new(name); me.from_pydata(verts, [], faces); me.update(); o = bpy.data.objects.new(name, me); S.collection.objects.link(o)
    if mat: me.materials.append(mat)
    smooth(o); return o
def cut(src, name, keep):
    """複製 src，只留下所有頂點都符合 keep(索引, 座標) 的面"""
    o = src.copy(); o.data = src.data.copy(); o.name = name; S.collection.objects.link(o); o.modifiers.clear(); o.parent = None
    bm = bmesh.new(); bm.from_mesh(o.data); bm.verts.ensure_lookup_table()
    ok = [keep(v.index, v.co) for v in bm.verts]
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if not all(ok[v.index] for v in f.verts)], context='FACES')
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
    bm.to_mesh(o.data); bm.free(); o.data.materials.clear(); return o
def group_set(o, name):
    i = o.vertex_groups[name].index
    return {v.index for v in o.data.vertices if any(g.group == i and g.weight > .5 for g in v.groups)}

# ───── 材質 ─────
def mat(name, col, rough=.85, metal=0, bump=0, bscale=60, var=.18, vscale=7, sheen=0):
    m = bpy.data.materials.new(name); m.use_fake_user = True; m.use_nodes = True; n = m.node_tree.nodes; l = m.node_tree.links; b = n['Principled BSDF']
    b.inputs['Roughness'].default_value = rough; b.inputs['Metallic'].default_value = metal
    if sheen: b.inputs['Sheen Weight'].default_value = sheen
    tc = n.new('ShaderNodeTexCoord'); nz = n.new('ShaderNodeTexNoise'); nz.inputs['Scale'].default_value = vscale; nz.inputs['Detail'].default_value = 8; l.new(tc.outputs['Object'], nz.inputs['Vector'])
    r = n.new('ShaderNodeValToRGB'); r.color_ramp.elements[0].position = .3; r.color_ramp.elements[1].position = .72
    r.color_ramp.elements[0].color = (*[c * (1 - var) for c in col], 1); r.color_ramp.elements[1].color = (*[min(1, c * (1 + var)) for c in col], 1)
    l.new(nz.outputs['Fac'], r.inputs['Fac']); l.new(r.outputs['Color'], b.inputs['Base Color'])
    if bump:
        n2 = n.new('ShaderNodeTexNoise'); n2.inputs['Scale'].default_value = bscale; n2.inputs['Detail'].default_value = 6; l.new(tc.outputs['Object'], n2.inputs['Vector'])
        bp = n.new('ShaderNodeBump'); bp.inputs['Strength'].default_value = bump; bp.inputs['Distance'].default_value = .004; l.new(n2.outputs['Fac'], bp.inputs['Height']); l.new(bp.outputs['Normal'], b.inputs['Normal'])
    return m
CLOTH = mat('Cloth', (.118, .135, .150), .92, bump=.35, bscale=220, sheen=.25)
WRAP = mat('Wrap', (.150, .150, .128), .95, bump=.5, bscale=200, var=.25)
LEATHER = mat('Leather', (.085, .040, .018), .48, bump=.5, bscale=130, var=.4, vscale=18)
BOOT = mat('Boot', (.030, .022, .016), .5, bump=.5, bscale=90, var=.5, vscale=14)
BRASS = mat('Brass', (.55, .36, .12), .34, metal=1, var=.25, vscale=60)
BAND = mat('Band', (.32, .035, .025), .9, bump=.3, bscale=220)

# ───── 人體 ─────
b = H.create_human(macro_detail_dict=dict(gender=0.0 if FEM else 1.0, age=.5 if HERO else .54, muscle=.5 if FEM else .62, weight=.44, proportions=.68 if FEM else .62, height=.6 if FEM else .56, cupsize=.42 if FEM else .5, firmness=.6 if FEM else .5, race=dict(asian=1.0, caucasian=0, african=0)))
T.bake_targets(b)
rig = H.add_builtin_rig(b, 'game_engine')
SK = 'young_asian_female' if FEM else 'young_asian_male'; H.set_character_skin(A + r'\skins\%s\%s.mhmat' % (SK, SK), b, skin_type='MAKESKIN')
def asset(p, t):
    o = H.add_mhclo_asset(A + '\\' + p, b, asset_type=t, subdiv_levels=0); return o
eyes = asset(r'eyes\low-poly\low-poly.mhclo', 'Eyes'); brow = asset(r'eyebrows\eyebrow010\eyebrow010.mhclo', 'Eyebrows'); hair = asset(r'hair\short02\short02.mhclo', 'Hair'); shoes = asset(r'clothes\shoes05\shoes05.mhclo', 'Clothes')
bpy.context.view_layer.update()
J = {k.name: rig.matrix_world @ k.head_local for k in rig.data.bones}
def P(n): return J[n]
body_set = group_set(b, 'body'); tight = group_set(b, 'helper-tights')
skin_full = cut(b, 'Collider', lambda i, c: i in body_set)
tights = cut(b, 'Tights', lambda i, c: i in tight)
top = max(v.co.z for v in skin_full.data.vertices)
print('TOP', round(top, 3), {k: tuple(round(x, 3) for x in J[k]) for k in ('neck_01', 'head', 'pelvis', 'upperarm_l', 'hand_l', 'thigh_l', 'calf_l', 'foot_l')}, 'tights', len(tights.data.polygons), min(v.co.z for v in tights.data.vertices), max(v.co.z for v in tights.data.vertices))
waist = P('spine_01').z + .055; crotch = P('thigh_l').z - .085; knee = P('calf_l').z; ankle = P('foot_l').z
wrist = abs(P('hand_l').x) - .012; necky = P('neck_01').z

def subdiv(o, n):
    m = o.modifiers.new('s', 'SUBSURF'); m.levels = n; apply_mods(o)
def inflate(o, f):
    o.data.update(); ns = [v.normal.copy() for v in o.data.vertices]
    for v, n in zip(o.data.vertices, ns): v.co += n * f(v.co)
def simulate(o, pin, frames, shrink, stiff=8, bend=.6, mass=.25):
    import numpy as np, hashlib
    co = np.empty(len(o.data.vertices) * 3, 'f'); o.data.vertices.foreach_get('co', co); key = hashlib.md5(co.round(5).tobytes() + repr((frames, shrink, stiff, bend, mass, [round(pin(v.co), 3) for v in o.data.vertices])).encode()).hexdigest()[:12]; fn = OUT + '\\sim_' + o.name + '_' + key + '.npy'
    if os.path.exists(fn): o.data.vertices.foreach_set('co', np.load(fn)); o.data.update(); smooth(o); return
    g = o.vertex_groups.new(name='PIN')
    for v in o.data.vertices:
        w = pin(v.co)
        if w > 0: g.add([v.index], w, 'REPLACE')
    m = o.modifiers.new('Cloth', 'CLOTH'); s = m.settings; s.quality = 5; s.mass = mass; s.tension_stiffness = stiff; s.compression_stiffness = stiff; s.shear_stiffness = stiff * .6; s.bending_stiffness = bend
    s.vertex_group_mass = 'PIN'; s.shrink_min = shrink; s.air_damping = 3; m.collision_settings.distance_min = .003; m.collision_settings.collision_quality = 3
    m.collision_settings.use_self_collision = True; m.collision_settings.self_distance_min = .003
    m.point_cache.frame_start = 1; m.point_cache.frame_end = frames
    for f in range(1, frames + 1): S.frame_set(f)
    apply_mods(o); S.frame_set(1); smooth(o); o.data.vertices.foreach_get('co', co); np.save(fn, co)
def trim(o, co, no, sel=lambda c: True):
    """在平面上切齊，丟掉法線那一側（只處理 sel 選到的面）"""
    bm = bmesh.new(); bm.from_mesh(o.data); fs = [f for f in bm.faces if sel(f.calc_center_median())]
    g = list({v for f in fs for v in f.verts} | {e for f in fs for e in f.edges}) + fs
    bmesh.ops.bisect_plane(bm, geom=g, plane_co=co, plane_no=no, clear_outer=True); bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 4]); bm.to_mesh(o.data); bm.free()
def step(a, c, x): t = max(0, min(1, (x - a) / (c - a))); return t * t * (3 - 2 * t)

only(skin_full); skin_full.modifiers.new('Collision', 'COLLISION'); skin_full.collision.thickness_outer = .004
# 褲子：膝上寬鬆，膝下收進綁腿
tro = cut(tights, 'Trousers', lambda i, c: abs(c.x) < .34 and c.z < waist + .12); trim(tro, (0, 0, waist + .03), (0, 0, 1)); trim(tro, (0, 0, knee - .09), (0, 0, -1))
subdiv(tro, 2); inflate(tro, lambda c: .010 + .022 * step(knee - .04, knee + .16, c.z) * (1 - step(crotch, waist, c.z)))
simulate(tro, lambda c: 1 if c.z > waist - .02 or c.z < knee - .055 else 0, 28, -.07)
only(tro); tro.modifiers.new('Collision', 'COLLISION'); tro.collision.thickness_outer = .004
# 上衣：腰線以上的外殼 + 往下接出衣襬
jac = cut(tights, 'Jacket', lambda i, c: True); hem = crotch + .075
trim(jac, (0, 0, hem), (0, 0, -1), lambda c: abs(c.x) < .30); trim(jac, (0, 0, hem - .3), (0, 0, -1), lambda c: abs(c.x) < .30)
for s in (1, -1):
    ax = Vector(((P('hand_l').x - P('lowerarm_l').x) * s, P('hand_l').y - P('lowerarm_l').y, P('hand_l').z - P('lowerarm_l').z)).normalized(); w = Vector((P('hand_l').x * s, P('hand_l').y, P('hand_l').z)) + ax * .004
    trim(jac, w, ax, lambda c, s=s: c.x * s > .30)
bm = bmesh.new(); bm.from_mesh(jac.data)
for k in range(4):
    zmin = min(v.co.z for v in bm.verts if abs(v.co.x) < .3); e = [e for e in bm.edges if e.is_boundary and all(v.co.z < zmin + .004 and abs(v.co.x) < .3 for v in e.verts)]
    r = bmesh.ops.extrude_edge_only(bm, edges=e); vs = [x for x in r['geom'] if isinstance(x, bmesh.types.BMVert)]
    c = sum((v.co for v in vs), Vector()) / len(vs)
    for v in vs: d = Vector((v.co.x - c.x, v.co.y - c.y, 0)); v.co += d.normalized() * (.026 if k == 0 else .007); v.co.z = zmin - .034
bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(jac.data); bm.free()
subdiv(jac, 2)
inflate(jac, lambda c: .010 + .012 * step(waist, waist + .15, c.z) * (abs(c.x) < .2) + .008 * step(.2, .34, abs(c.x)) + .010 * (1 - step(hem, waist, c.z)))
def fore(c): return (Vector((abs(c.x), c.y, c.z)) - P('hand_l')).dot((P('hand_l') - P('lowerarm_l')).normalized()) if abs(c.x) > .3 else -1
def jpin(c):
    if c.z > necky - .012 and abs(c.x) < .12: return 1
    if fore(c) > -.018: return 1
    return max(0, 1 - abs(c.z - waist) / .022) if abs(c.x) < .24 else 0
simulate(jac, jpin, 30, -.042)
tro.modifiers.clear()
# 綁腿：緊貼小腿，一圈一圈的布
wr = cut(tights, 'Puttees', lambda i, c: c.z < knee + .08 and abs(c.x) < .34); trim(wr, (0, 0, knee - .035), (0, 0, 1)); trim(wr, (0, 0, ankle - .012), (0, 0, -1)); subdiv(wr, 2)
def spiral(c):
    s = 1 if c.x > 0 else -1; cx = P('calf_l').x * s * .5 + P('foot_l').x * s * .5; cy = P('calf_l').y * .5 + P('foot_l').y * .5
    a = math.atan2(c.y - cy, (c.x - cx) * s) / (2 * math.pi); t = ((c.z / .036) + a) % 1; return .009 + .0065 * t
inflate(wr, spiral); smooth(wr)
for o, m in ((jac, CLOTH), (tro, CLOTH), (wr, WRAP)): o.data.materials.append(m)

# ───── 配件 ─────
from mathutils.geometry import convex_hull_2d
def slice_loop(o, co, no, lim=.23, off=.004, n=96, zcap=9):
    """用平面切身體，取輪廓凸包，回傳均勻一圈的點"""
    bm = bmesh.new(); bm.from_mesh(o.data); r = bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=co, plane_no=no)
    pts = [v.co.copy() for v in r['geom_cut'] if isinstance(v, bmesh.types.BMVert) and abs(v.co.x) < lim and v.co.z < zcap]; bm.free()
    no = Vector(no).normalized(); u = no.cross(Vector((0, 1, 0))); u.normalize(); w = no.cross(u); c = Vector(co)
    p2 = [Vector(((p - c).dot(u), (p - c).dot(w))) for p in pts]; h = [p2[i] for i in convex_hull_2d(p2)]
    m = sum(h, Vector((0, 0))) / len(h); h = [p + (p - m).normalized() * off for p in h]
    L = [(h[(i + 1) % len(h)] - h[i]).length for i in range(len(h))]; tot = sum(L); out = []
    for k in range(n):
        d = tot * k / n; i = 0
        while d > L[i]: d -= L[i]; i += 1
        q = h[i].lerp(h[(i + 1) % len(h)], d / L[i]); out.append(c + u * q.x + w * q.y)
    return out, no, c + u * m.x + w * m.y
def ribbon(name, loop, no, ctr, width, thick, m):
    n = len(loop); v = []; f = []
    for p in loop:
        d = p - ctr; d -= no * d.dot(no); d.normalize()
        for a, t in ((-.5, 0), (-.5, .8), (-.42, 1), (.42, 1), (.5, .8), (.5, 0)): v.append(p + no * a * width + d * thick * t)
    for i in range(n):
        for k in range(5): f.append((i * 6 + k, i * 6 + k + 1, ((i + 1) % n) * 6 + k + 1, ((i + 1) % n) * 6 + k))
    o = new(name, v, f, m); bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(o.data); bm.free(); return o
def box(name, size, mtx, m, bev=.004, seg=2):
    bpy.ops.mesh.primitive_cube_add(size=1); o = bpy.context.object; o.name = name; o.data.transform(Matrix.Diagonal((*size, 1))); q = o.modifiers.new('b', 'BEVEL'); q.width = bev; q.segments = seg; apply_mods(o); o.data.transform(mtx); o.data.materials.append(m); smooth(o); return o
def frame(p, d):
    d = Vector((d.x, d.y, 0)).normalized(); z = Vector((0, 0, 1)); x = z.cross(d) * -1; return Matrix(((x.x, -d.x, z.x, p.x), (x.y, -d.y, z.y, p.y), (x.z, -d.z, z.z, p.z), (0, 0, 0, 1)))
parts = [jac, tro, wr]
loop, no, ctr = slice_loop(jac, (0, 0, waist), (0, 0, 1)); parts.append(ribbon('Belt', loop, no, ctr, .046, .006, LEATHER))
front = min(loop, key=lambda p: p.y); parts.append(box('Buckle', (.052, .008, .05), frame(front + Vector((0, -.008, 0)), Vector((0, -1, 0))), BRASS, .003))
def ring_at(x, back=False):
    c = [p for p in loop if (p.y > ctr.y) == back]; p = min(c, key=lambda q: abs(q.x - x)); return p, (p - ctr)
for x in () if HERO else (-.125, -.072, .072, .125):
    p, d = ring_at(x); d = d.normalized(); M = frame(p + d * .022 - Vector((0, 0, .012)), d); parts.append(box('Pouch', (.05, .036, .078), M, LEATHER, .007, 3)); parts.append(box('Flap', (.053, .040, .030), M @ Matrix.Translation((0, 0, .026)), LEATHER, .006, 3)); parts.append(box('Stud', (.009, .006, .009), M @ Matrix.Translation((0, -.022, .013)) if False else M @ Matrix.Translation((0, .021, .013)), BRASS, .002))
for s in (1,) if HERO else (1, -1):
    co = Vector((0, ctr.y, (waist + necky) / 2 - .02)); nn = Vector((s * .80, 0, .60)) ; lp, n2, c2 = slice_loop(jac, co, nn, lim=.19, off=.003); parts.append(ribbon('Strap', lp, n2, c2, .034 if s > 0 else .028, .005, LEATHER if s > 0 else WRAP))
# 立領
bm = bmesh.new(); bm.from_mesh(jac.data); rim = [v.co.copy() for v in bm.verts if v.is_boundary and v.co.z > necky - .08 and abs(v.co.x) < .14]; bm.free()
cc = sum(rim, Vector()) / len(rim); N = 56; rim.sort(key=lambda p: math.atan2(p.x - cc.x, -(p.y - cc.y))); ang = [math.atan2(p.x - cc.x, -(p.y - cc.y)) for p in rim]
def rimat(a):
    ws = [(math.exp(-((math.atan2(math.sin(a - q), math.cos(a - q))) / .13) ** 2), p) for q, p in zip(ang, rim)]; tot = sum(w for w, _ in ws); return sum((p * w for w, p in ws), Vector()) / tot
v = []; f = []; PR = [(.006, -.012), (.009, .004), (.007, .034), (.004, .037), (.000, .035), (.001, -.010)]
for i in range(N + 1):
    a = -math.pi + .035 + (2 * math.pi - .07) * i / N + math.pi; p = rimat(a); d = Vector((math.sin(a), -math.cos(a), 0))
    for o_, z_ in PR: v.append(p + d * (o_ - .10 * max(0, z_) * .9) + Vector((0, 0, z_)))
for i in range(N):
    for k in range(5): q = i * 6 + k; f.append((q, q + 1, q + 7, q + 6))
o = new('Collar', v, f, CLOTH); bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(o.data); bm.free(); parts.append(o); ztop = min(p.z for p in rim)
# 門襟、鈕扣、口袋
from mathutils.bvhtree import BVHTree
dg = bpy.context.evaluated_depsgraph_get(); bvh = BVHTree.FromObject(jac, dg)
def hit(x, z):
    r = bvh.ray_cast(Vector((x, -1, z)), Vector((0, 1, 0))); return r[0], r[1]
def patch(name, x0, x1, z0, z1, m, thick=.004, nx=10, nz=14, point=0):
    v = []; f = []
    for j in range(nz + 1):
        for i in range(nx + 1):
            x = x0 + (x1 - x0) * i / nx; z = z0 + (z1 - z0) * j / nz
            if j == 0: z -= point * (1 - abs(2 * i / nx - 1))
            p, q = hit(x, z); edge = i in (0, nx) or j in (0, nz); v.append(p + q * (.0005 if edge else thick))
    for j in range(nz):
        for i in range(nx): a = j * (nx + 1) + i; f.append((a, a + 1, a + nx + 2, a + nx + 1))
    o = new(name, v, f, m); parts.append(o); return o
ztop -= .004
patch('Placket', -.004, .034, waist + .03, ztop, CLOTH, .004, 6, 40)
for k in range(5):
    z = waist + .06 + (ztop - waist - .075) * k / 4; p, q = hit(.015, z); bpy.ops.mesh.primitive_uv_sphere_add(segments=12, ring_count=8, radius=.0085); o = bpy.context.object; o.data.transform(Matrix.Translation(p + q * .005) @ q.to_track_quat('Z', 'Y').to_matrix().to_4x4() @ Matrix.Diagonal((1, 1, .5, 1))); o.data.materials.append(BRASS); smooth(o); parts.append(o)
for s in (-1, 1):
    zc = necky - .155; patch('Pocket', *sorted((s * .055, s * .135)), zc - .11, zc, CLOTH, .005, 12, 14); patch('PFlap', *sorted((s * .052, s * .138)), zc - .028, zc + .008, CLOTH, .010, 12, 8, .012)
if HERO: exec(compile(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'hd_hero_parts.py'), encoding='utf8').read(), 'hd_hero_parts.py', 'exec')); sys.exit(0)
# 左臂臂章與領章（各派顏色）
ax = (P('lowerarm_l') - P('upperarm_l')).normalized(); co = P('upperarm_l').lerp(P('lowerarm_l'), .42); bm = bmesh.new(); bm.from_mesh(jac.data); r = bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=co, plane_no=ax); ring = [v.co.copy() for v in r['geom_cut'] if isinstance(v, bmesh.types.BMVert) and (v.co - co).length < .12]; bm.free()
u = ax.cross(Vector((0, 1, 0))).normalized(); w = ax.cross(u); near = sorted(q.x for q in ring); ring = [q for q in ring if (q - co).length < .082]; mid = sum(ring, Vector()) / len(ring); md = sorted((q - mid).length for q in ring)[len(ring) // 2]; ring = [q for q in ring if (q - mid).length < md * 1.3]; print('ARMRING', len(near), len(ring), round(md, 3)); ring.sort(key=lambda q: math.atan2((q - mid).dot(w), (q - mid).dot(u))); an = [math.atan2((q - mid).dot(w), (q - mid).dot(u)) for q in ring]; rad = [(q - mid).length for q in ring]; lp = []
for i in range(36):
    a = -math.pi + 2 * math.pi * i / 36; ws = [(math.exp(-(math.atan2(math.sin(a - q), math.cos(a - q)) / .16) ** 2), s) for q, s in zip(an, rad)]; s = sum(x * y for x, y in ws) / sum(x for x, _ in ws); lp.append(mid + (u * math.cos(a) + w * math.sin(a)) * (s + .006))
parts.append(ribbon('Armband', lp, ax, mid, .075, .004, BAND))
for s in (-1, 1):
    p = rimat(s * .42) + Vector((math.sin(s * .42) * .004, -math.cos(s * .42) * .004, .014)); parts.append(box('Tab', (.034, .004, .022), frame(p, Vector((math.sin(s * .42), -math.cos(s * .42), 0))), BAND, .0015))
# 大盤帽
hz = top - .080
bm = bmesh.new(); bm.from_mesh(hair.data); bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.co.z > hz + .030], context='VERTS'); bm.to_mesh(hair.data); bm.free()
hd = [v.co for v in skin_full.data.vertices if v.co.z > hz] + [v.co for v in hair.data.vertices if v.co.z > hz + .004]; hy = (max(c.y for c in hd) + min(c.y for c in hd)) / 2; rx = max(abs(c.x) for c in hd) + .003; ry = (max(c.y for c in hd) - min(c.y for c in hd)) / 2 + .003
def lathe(name, prof, m, n=48, tilt=0):
    v = []; f = []
    for r, z, y in prof:
        for i in range(n): a = 2 * math.pi * i / n; v.append((math.sin(a) * rx * r, hy + y - math.cos(a) * ry * r, hz + z + tilt * math.cos(a) * r))
    for j in range(len(prof) - 1):
        for i in range(n): f.append((j * n + i, j * n + (i + 1) % n, (j + 1) * n + (i + 1) % n, (j + 1) * n + i))
    o = new(name, v, f, m); parts.append(o); return o
lathe('CapBand', [(.98, -.002, 0), (1.03, 0, 0), (1.035, .036, 0), (1.03, .040, 0)], BAND)
lathe('CapTop', [(1.00, .022, 0), (1.04, .040, 0), (1.12, .053, 0), (1.19, .064, .002), (1.215, .071, .002), (1.19, .078, .002), (1.05, .082, .002), (.7, .083, 0), (.35, .082, 0), (.001, .081, 0)], CLOTH, tilt=.009)
v = []; f = []; N = 24; K = 6
for lay in (0, 1):
    for k in range(K + 1):
        for i in range(N + 1):
            a = math.radians(-62 + 124 * i / N); e = math.cos(a * 90 / 62 * math.pi / 180 * 180 / math.pi) if False else math.cos(a / math.radians(62) * math.pi / 2); d = .050 * (k / K) * e ** .6
            v.append((math.sin(a) * (rx * 1.03 + d * .55), hy - math.cos(a) * (ry * 1.03) - d, hz + .004 - d * .52 - .006 * (math.sin(a) ** 2) * k / K - lay * .003))
R = (N + 1) * (K + 1)
for lay in (0, 1):
    for k in range(K):
        for i in range(N): q = lay * R + k * (N + 1) + i; t = (q, q + 1, q + N + 2, q + N + 1); f.append(t if lay else t[::-1])
for i in range(N): q = K * (N + 1) + i; f.append((q, q + 1, q + 1 + R, q + R))
parts.append(new('Visor', v, f, BOOT))
# 五色星帽徽
SC = [(.7, .05, .04), (.8, .6, .05), (.04, .12, .45), (.8, .8, .78), (.02, .02, .02)]
for k in range(5):
    a = 2 * math.pi * k / 5; c0 = Vector((0, hy - ry * 1.05 - .006, hz + .020)); pt = lambda an, r: c0 + Vector((math.sin(an) * r, 0, math.cos(an) * r))
    parts.append(new('Star', [c0 + Vector((0, -.005, 0)), pt(a, .017), pt(a + math.pi / 5, .007), pt(a - math.pi / 5, .007)], [(0, 2, 1), (0, 1, 3)], mat('Star%d' % k, SC[k], .35, var=.02)))
# 鞋
for o in ([shoes] if shoes else []): o.data.materials.clear(); o.data.materials.append(BOOT); smooth(o); inflate(o, lambda c: .003)

# 皮膚只留頭、頸、手
hx = wrist - .03
bm = bmesh.new(); bm.from_mesh(b.data); keep = body_set
bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.index not in keep or not (v.co.z > necky - .02 and abs(v.co.x) < .14 or abs(v.co.x) > hx)], context='VERTS'); bm.to_mesh(b.data); bm.free(); smooth(b)
for m in list(b.modifiers):
    if m.type == 'MASK': b.modifiers.remove(m)
bpy.data.objects.remove(tights)
# 權重：從完整人體轉到衣服；硬配件整件跟同一塊骨
for o in parts:
    o.vertex_groups.clear(); only(o); d = o.modifiers.new('dt', 'DATA_TRANSFER'); d.object = skin_full; d.use_vert_data = True; d.data_types_verts = {'VGROUP_WEIGHTS'}; d.vert_mapping = 'POLYINTERP_NEAREST'
    bpy.ops.object.datalayout_transfer(modifier='dt'); apply_mods(o)
    for g in [g for g in o.vertex_groups if g.name not in rig.data.bones]: o.vertex_groups.remove(g)
    if o.name.startswith(('Cap', 'Visor', 'Star')): o.vertex_groups.clear(); o.vertex_groups.new(name='head').add(range(len(o.data.vertices)), 1, 'REPLACE')
    if o.name.startswith('Armband'): o.vertex_groups.clear(); o.vertex_groups.new(name='upperarm_l').add(range(len(o.data.vertices)), 1, 'REPLACE')
    if o.name.startswith('Tab'): o.vertex_groups.clear(); o.vertex_groups.new(name='neck_01').add(range(len(o.data.vertices)), .5, 'REPLACE'); o.vertex_groups.new(name='spine_03').add(range(len(o.data.vertices)), .5, 'REPLACE')
    if o.name.startswith(('Pouch', 'Flap', 'Stud', 'Buckle')): o.vertex_groups.clear(); o.vertex_groups.new(name='spine_01').add(range(len(o.data.vertices)), 1, 'REPLACE')
    o.parent = rig; m = o.modifiers.new('Armature', 'ARMATURE'); m.object = rig
skin_full.modifiers.clear(); skin_full.hide_render = True; skin_full.hide_set(True)
print('POLYS', {o.name: len(o.data.polygons) for o in bpy.data.objects if o.type == 'MESH'})
bpy.ops.wm.save_as_mainfile(filepath=OUT + r'\soldier_src.blend')
