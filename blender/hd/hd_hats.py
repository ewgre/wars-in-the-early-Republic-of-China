# 各派帽子（十一種）：blender -b -P hd_hats.py -- 工作資料夾 輸出資料夾
import bpy, bmesh, math, sys
import numpy as np
from mathutils import Vector, Matrix, noise
from mathutils.bvhtree import BVHTree
W, OUT = sys.argv[-2:]; bpy.ops.wm.open_mainfile(filepath=W + r'\soldier_src.blend'); S = bpy.context.scene
col = bpy.data.objects['Collider']; hair = next(o for o in bpy.data.objects if 'short02' in o.name); top = max(v.co.z for v in col.data.vertices); hz = top - .080
hd = [v.co.copy() for v in col.data.vertices if v.co.z > hz] + [v.co.copy() for v in hair.data.vertices if v.co.z > hz + .004]
hy = (max(c.y for c in hd) + min(c.y for c in hd)) / 2; rx = max(abs(c.x) for c in hd) + .004; ry = (max(c.y for c in hd) - min(c.y for c in hd)) / 2 + .004
def clone(name, col_, rough, bump=.4, metal=0):
    m = bpy.data.materials['Cloth'].copy(); m.name = name; m.use_fake_user = True; n = m.node_tree.nodes
    r = next(x for x in n if x.type == 'VALTORGB'); r.color_ramp.elements[0].color = (*[c * .72 for c in col_], 1); r.color_ramp.elements[1].color = (*[min(1, c * 1.25) for c in col_], 1); b = n['Principled BSDF']; b.inputs['Roughness'].default_value = rough; b.inputs['Metallic'].default_value = metal; b.inputs['Sheen Weight'].default_value = 0
    for x in n:
        if x.type == 'BUMP': x.inputs['Strength'].default_value = bump
    return m
CL, BD, LE, BR = (bpy.data.materials[k] for k in ('Cloth', 'Band', 'Boot', 'Brass')); FUR = clone('Fur', (.085, .052, .030), .95, 1); STEEL = clone('Helmet', (.095, .105, .080), .55, .25); STRAW = clone('Straw', (.42, .30, .13), .8, .6); WHITE = clone('White', (.62, .59, .53), .9); FELT = clone('Felt', (.090, .058, .036), .92, .5); HIDE = clone('Hide', (.150, .068, .028), .5, 1)
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
HATS = [[] for _ in range(13)]; K = 0
def add(name, v, f, m, smooth=True):
    me = bpy.data.meshes.new(name); me.from_pydata(v, [], f); me.materials.append(m); o = bpy.data.objects.new(name, me); S.collection.objects.link(o)
    bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=.0004); bm.to_mesh(me); bm.free()
    for p in me.polygons: p.use_smooth = smooth
    HATS[K].append(o); return o
def lathe(prof, m, n=48, rf=None, zf=None, amp=0, fr=9, tilt=0, sd=0):
    v = []; f = []
    for r, z, *y in prof:
        for i in range(n):
            a = 2 * math.pi * i / n; k = r * (rf(a, z) if rf else 1); p = Vector((math.sin(a) * rx * k, hy + (y[0] if y else 0) - math.cos(a) * ry * k, hz + z + (zf(a, r) if zf else 0) + tilt * math.cos(a) * r))
            if amp: d = Vector((p.x, p.y - hy, p.z - hz)).normalized(); p += d * noise.noise(p * fr + Vector((sd, sd * 2, 0))) * amp
            v.append(tuple(p))
    for j in range(len(prof) - 1):
        for i in range(n): f.append((j * n + i, j * n + (i + 1) % n, (j + 1) * n + (i + 1) % n, (j + 1) * n + i))
    return add('p', v, f, m)
def visor(m, reach=.050, deg=62, drop=.52, z0=.004, r0=1.03):
    v = []; f = []; N, L = 24, 6; A = math.radians(deg)
    for lay in (0, 1):
        for k in range(L + 1):
            for i in range(N + 1): a = -A + 2 * A * i / N; e = max(0, math.cos(a / A * math.pi / 2)); d = reach * (k / L) * e ** .6; v.append((math.sin(a) * (rx * r0 + d * .55), hy - math.cos(a) * ry * r0 - d, hz + z0 - d * drop - .006 * (math.sin(a) ** 2) * k / L - lay * .003))
    R = (N + 1) * (L + 1)
    for lay in (0, 1):
        for k in range(L):
            for i in range(N): q = lay * R + k * (N + 1) + i; t = (q, q + 1, q + N + 2, q + N + 1); f.append(t if lay else t[::-1])
    for i in range(N): q = L * (N + 1) + i; f.append((q, q + 1, q + 1 + R, q + R))
    return add('v', v, f, m)
def button(a, z, m=BR, r=.007, r0=1.06):
    p = Vector((math.sin(a) * rx * r0, hy - math.cos(a) * ry * r0, hz + z)); n = Vector((math.sin(a), -math.cos(a), 0)); bpy.ops.mesh.primitive_uv_sphere_add(segments=10, ring_count=6, radius=r); o = bpy.context.object; o.data.transform(Matrix.Translation(p) @ n.to_track_quat('Z', 'Y').to_matrix().to_4x4() @ Matrix.Diagonal((1, 1, .5, 1))); o.data.materials.clear(); o.data.materials.append(m); HATS[K].append(o)
    for q in o.data.polygons: q.use_smooth = True
dome = lambda z0, h, r=1.0, n=7: [(r * math.cos(math.pi / 2 * i / n) + .0005, z0 + h * math.sin(math.pi / 2 * i / n)) for i in range(n + 1)]
# 0 大盤帽
lathe([(.98, -.002), (1.03, 0), (1.035, .036), (1.03, .040)], BD); lathe([(1.0, .022), (1.04, .040), (1.12, .053), (1.19, .064), (1.215, .071), (1.19, .078), (1.05, .082), (.7, .083), (.35, .082), (.001, .081)], CL, tilt=.009, amp=.004); visor(LE)
for s in (-1, 1): button(s * 1.05, .008, r0=1.045)
# 1 皮帽（奉系、新疆）
K = 1; lathe([(1.0, .02)] + [(r * 1.02, z) for r, z in dome(.045, .058)], CL, amp=.004)
lathe([(1.0, -.012), (1.10, -.020), (1.21, .004), (1.235, .035), (1.20, .066), (1.08, .078), (.98, .066)], FUR, 72, amp=.016, fr=62, zf=lambda a, r: .012 * math.cos(a * 2) - (.018 if abs(math.sin(a)) > .8 else 0))
# 2 德式鋼盔
K = 2; fl = lambda a: .5 - .5 * math.cos(a)
lathe([(1.02, .000), (1.10, .006), (1.13, .018), (1.115, .040), (1.05, .070), (.86, .097), (.5, .112), (.2, .116), (.001, .117)], STEEL, 56)
lathe([(1.13, .019), (1.20, -.004), (1.27, -.022), (1.265, -.027), (1.10, .000)], STEEL, 56, rf=lambda a, z: 1 + (.06 * max(0, math.cos(a)) ** 2 if z < 0 else 0), zf=lambda a, r: -(.030 * fl(a)) * max(0, min(1, (r - 1.12) / .12)))
for s in (-1, 1): button(s * 1.45, .045, STEEL, .006, 1.115)
# 3 軟軍帽（國民黨式前身：西北軍、湘軍）
K = 3; lathe([(1.0, -.004), (1.045, .000), (1.05, .052), (1.04, .060)], CL, amp=.003); lathe([(1.02, .054), (1.06, .062), (1.05, .076), (.92, .086), (.6, .088), (.3, .086), (.001, .085)], CL, amp=.012, fr=22, tilt=-.006); visor(CL, .046, 56, .42)
lathe([(1.052, .012), (1.07, .013), (1.068, .046), (1.05, .047)], CL, rf=lambda a, z: 1, zf=lambda a, r: -.010 * max(0, math.cos(a)) ** 6); button(-.10, .012, BR, .0055, 1.08); button(.10, .012, BR, .0055, 1.08)
# 4 八角帽（共軍）
K = 4; oc = lambda a, z: (1 if z < .045 else 1 / math.cos(((a + math.pi / 8) % (math.pi / 4)) - math.pi / 8) * .97)
lathe([(1.0, -.003), (1.04, .000), (1.045, .034), (1.035, .038)], CL, amp=.002); lathe([(1.0, .030), (1.05, .040), (1.17, .062), (1.21, .070), (1.18, .077), (.9, .084), (.45, .088), (.001, .088)], CL, 64, rf=oc, amp=.005, fr=18); visor(CL, .048, 58, .5)
# 5 日軍戰鬥帽＋帽垂
K = 5; lathe([(1.0, -.003), (1.04, .000), (1.04, .050), (1.0, .072), (.86, .088), (.5, .094), (.001, .095)], CL, amp=.005, fr=20); visor(LE, .046, 56, .5); lathe([(1.045, .004), (1.055, .005), (1.055, .014), (1.045, .015)], LE)
v = []; f = []; N = 30; L = 8
for j in range(L + 1):
    for i in range(N + 1):
        a = math.pi * (.50 + 1.0 * i / N); g = 1.05 + .16 * j / L + .035 * (j / L) * math.sin(i * 1.45); v.append((math.sin(a) * rx * g, hy - math.cos(a) * ry * g, hz + .004 - .155 * j / L))
for j in range(L):
    for i in range(N): q = j * (N + 1) + i; f.append((q, q + 1, q + N + 2, q + N + 1))
o = add('flap', v, f, CL); q = o.modifiers.new('s', 'SOLIDIFY'); q.thickness = .004; bpy.context.view_layer.objects.active = o; o.select_set(True); bpy.ops.object.modifier_apply(modifier='s')
# 6 斗笠
K = 6; lathe([(1.0, .012), (2.35, -.036), (2.40, -.034), (2.38, -.029), (1.7, .012), (1.1, .054), (.6, .092), (.25, .118), (.08, .128), (.001, .130)], STRAW, 60, amp=.004, fr=40, rf=lambda a, z: 1 + .006 * math.sin(a * 30)); lathe([(1.0, -.004), (1.04, .0), (1.05, .030), (1.0, .034)], BD)
# 7 白帽（馬家軍）
K = 7; lathe([(1.0, .004), (1.025, .006), (1.03, .036), (1.0, .052)] + [(r * .98, z) for r, z in dome(.054, .038)[1:]], WHITE, amp=.003); lathe([(1.032, .008), (1.04, .009), (1.04, .017), (1.032, .018)], BD)
# 8 纏頭布（義軍、川軍）
K = 8; lathe([(1.0, -.006), (1.05, -.004), (1.07, .02), (1.0, .03)] + [(r * 1.0, z) for r, z in dome(.03, .064)], CL, amp=.004, fr=25)
for j, (z, r, q, t) in enumerate(((.008, 1.07, .012, .007), (.026, 1.10, .017, -.012), (.046, 1.07, .015, .014), (.062, .98, .013, -.010))):
    lathe([(r + (q / rx) * math.cos(w), z + q * .95 * math.sin(w)) for w in [2 * math.pi * i / 10 for i in range(11)]], CL, 48, zf=lambda a, r, t=t: t * math.sin(a), amp=.006, fr=30, sd=j)
# 9 法式圓筒帽（滇軍）
K = 9; lathe([(1.0, -.002), (1.04, .0), (1.035, .034), (1.0, .036)], BD); lathe([(1.03, .032), (1.0, .075), (.95, .098), (.91, .102), (.6, .098), (.001, .097)], CL, tilt=-.012, amp=.003); visor(LE, .046, 58, .62); lathe([(1.045, .030), (1.05, .032), (1.045, .036)], BR)
# 10 英式鋼盔（粵軍）
K = 10; lathe([(1.02, .012), (1.42, -.006), (1.50, -.012), (1.51, -.008), (1.42, .000), (1.16, .018), (1.10, .040), (1.0, .070), (.78, .093), (.42, .106), (.001, .109)], STEEL, 56)
# 11 呢帽（主角）
K = 11; pin = lambda a, r: -.016 * max(0, math.cos(a)) ** 2 * (1 if r < .8 else 0) - (.010 * abs(math.cos(a)) if r < .3 else 0)
lathe([(1.0, .000), (1.03, .002), (1.05, .030), (1.02, .070), (.95, .100), (.80, .112), (.50, .108), (.25, .100), (.001, .098)], FELT, 56, zf=pin, amp=.003, rf=lambda a, z: 1 - (.07 * abs(math.sin(a)) ** 4 * max(0, math.cos(a) + .3) if z > .06 else 0))
lathe([(1.02, .004), (1.40, -.004), (1.68, .004), (1.72, .010), (1.69, .013), (1.38, .003), (1.02, .010)], FELT, 56, zf=lambda a, r: (.022 * math.sin(a) ** 2 - .010 * max(0, math.cos(a))) * max(0, r - 1.05) * 1.6); lathe([(1.045, .006), (1.062, .008), (1.066, .030), (1.050, .032)], LE)
# 12 牛皮帽
K = 12; lathe([(1.0, -.012), (1.05, -.008), (1.055, .030)] + [(r * 1.05, z) for r, z in dome(.034, .060)], HIDE, amp=.004, fr=14); lathe([(1.055, -.004), (1.085, -.002), (1.085, .022), (1.055, .024)], HIDE); visor(HIDE, .034, 58, .45, .002, 1.06)
v = []; f = []; N = 30; L = 6
for j in range(L + 1):
    for i in range(N + 1): a = math.pi * (.42 + 1.16 * i / N); g = 1.045 + .03 * j / L; v.append((math.sin(a) * rx * g, hy - math.cos(a) * ry * g, hz - .006 - .075 * j / L * (.45 + .55 * abs(math.sin(a)))))
for j in range(L):
    for i in range(N): q = j * (N + 1) + i; f.append((q, q + 1, q + N + 2, q + N + 1))
o = add('flap', v, f, HIDE); q = o.modifiers.new('s', 'SOLIDIFY'); q.thickness = .005; bpy.context.view_layer.objects.active = o; o.select_set(True); bpy.ops.object.modifier_apply(modifier='s'); [button(x, .010, BR, .006, 1.085) for x in (-1.2, 1.2)]
# 帽徽：貼著帽子正面的小圓面
BZ = [(.020, .021), (.044, .024), (.052, .020), (.031, .018), (.019, .021), (.036, .018), (.022, .021), (.030, .017), (.034, .020), (.058, .020), (.052, .020), (.05, .02), (.03, .02)]; out = []
for k, ps in enumerate(HATS):
    bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in ps]; bpy.context.view_layer.objects.active = ps[0]
    if len(ps) > 1: bpy.ops.object.join()
    o = bpy.context.object; o.name = 'Hat%d' % k; bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(o.data); bm.free(); out.append(o)
    t = BVHTree.FromObject(o, bpy.context.evaluated_depsgraph_get()); z0, s = BZ[k]; v = []; uv = []; f = []; n = 8
    for j in range(n + 1):
        for i in range(n + 1):
            x, z = (i / n * 2 - 1) * s, (j / n * 2 - 1) * s; h, nr, *_ = t.ray_cast(Vector((x, -2, hz + z0 + z)), Vector((0, 1, 0))); y = h.y if h else -9; v.append([x, y, hz + z0 + z]); uv.append((i / n, j / n))
    c = v[len(v) // 2][1]
    for q in v: q[1] = (c if q[1] < -8 or abs(q[1] - c) > (.08 if k == 6 else .02) else q[1]) - .0035
    for j in range(n):
        for i in range(n): a = j * (n + 1) + i; f.append((a, a + 1, a + n + 2, a + n + 1))
    me = bpy.data.meshes.new('Badge%d' % k); me.from_pydata([tuple(q) for q in v], [], f); u = me.uv_layers.new(name='UV')
    for p in me.polygons:
        p.use_smooth = True
        for li, vi in zip(p.loop_indices, p.vertices): u.data[li].uv = uv[vi]
    b = bpy.data.objects.new('Badge%d' % k, me); S.collection.objects.link(b); out.append(b)
hats = [o for o in out if o.name.startswith('Hat')]; Z = 2048
bpy.ops.object.select_all(action='DESELECT')
for i, o in enumerate(hats): 
    while o.data.uv_layers: o.data.uv_layers.remove(o.data.uv_layers[0])
    o.data.uv_layers.new(name='UV'); o.location.x = i * 2; o.select_set(True)
bpy.context.view_layer.objects.active = hats[0]; bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=.002); bpy.ops.uv.average_islands_scale(); bpy.ops.uv.pack_islands(margin=.002); bpy.ops.object.mode_set(mode='OBJECT')
S.render.engine = 'CYCLES'; p = bpy.context.preferences.addons['cycles'].preferences; p.compute_device_type = 'OPTIX'; p.get_devices(); [setattr(d, 'use', True) for d in p.devices]; S.cycles.device = 'GPU'; S.render.bake.use_selected_to_active = False; S.render.bake.margin = 6
mats = {s.material for o in hats for s in o.material_slots}; tn = {}; pr = {}
for m in mats: t = m.node_tree.nodes.new('ShaderNodeTexImage'); m.node_tree.nodes.active = t; tn[m] = t; pr[m] = m.node_tree.nodes['Principled BSDF']; pr[m].inputs['Sheen Weight'].default_value = 0
def bake(kind, name, cs, sm, **kw):
    im = bpy.data.images.new(name, Z, Z); im.colorspace_settings.name = cs; S.cycles.samples = sm
    for t in tn.values(): t.image = im
    bpy.ops.object.bake(type=kind, **kw); im.filepath_raw = OUT + '\\' + name + '.png'; im.file_format = 'PNG'; return im
bake('NORMAL', 'Hats_N', 'Non-Color', 8).save(); px = lambda i: np.array(i.pixels[:], 'f').reshape(-1, 4); R = px(bake('ROUGHNESS', 'r', 'Non-Color', 4)); O = px(bake('AO', 'o', 'Non-Color', 48)); met = {m: pr[m].inputs['Metallic'].default_value for m in mats}
for m in mats: pr[m].inputs['Metallic'].default_value = 0
A = px(bake('DIFFUSE', 'a', 'sRGB', 4, pass_filter={'COLOR'}))
for m in mats: pr[m].inputs['Emission Strength'].default_value = 1; pr[m].inputs['Emission Color'].default_value = (1 if m == CL else 0, 1 if m == BD else 0, met[m], 1)
C = bake('EMIT', 'Hats_C', 'Non-Color', 4); Cp = px(C); M_ = Cp[:, 2].copy(); Cp[:, 2] = 0; Cp[:, 3] = 1; C.pixels.foreach_set(Cp.ravel()); C.save()
A[:, :3] *= .35 + .65 * np.clip(O[:, :1], 0, 1); A[:, 3] = 1; Q = np.zeros_like(A); Q[:, 0] = M_; Q[:, 1] = O[:, 0]; Q[:, 3] = 1 - R[:, 0]
for nme, arr, cs in (('Hats_A', A, 'sRGB'), ('Hats_M', Q, 'Non-Color')): i = bpy.data.images.new(nme + '_', Z, Z, alpha=True); i.colorspace_settings.name = cs; i.alpha_mode = 'CHANNEL_PACKED'; i.pixels.foreach_set(arr.ravel()); i.filepath_raw = OUT + '\\' + nme + '.png'; i.file_format = 'PNG'; i.save()
for o in hats: o.location.x = 0
one = bpy.data.materials.new('One')
for o in list(hats):
    k = o.name[3:]; c = o.copy(); c.data = o.data.copy(); c.name = 'HatFar' + k; S.collection.objects.link(c); bpy.context.view_layer.objects.active = c; m = c.modifiers.new('d', 'DECIMATE'); m.ratio = .16; bpy.ops.object.select_all(action='DESELECT'); c.select_set(True); bpy.ops.object.modifier_apply(modifier='d'); out.append(c); o.data.calc_loop_triangles(); c.data.calc_loop_triangles(); print('HAT', k, len(o.data.loop_triangles), len(c.data.loop_triangles))
bpy.ops.object.select_all(action='DESELECT')
for o in out: o.data.materials.clear(); o.data.materials.append(one); [setattr(p, 'material_index', 0) for p in o.data.polygons]; o.select_set(True)
bpy.ops.export_scene.fbx(filepath=OUT + r'\Hats.fbx', use_selection=True, object_types={'MESH'}, mesh_smooth_type='FACE', axis_forward='-Z', axis_up='Y', apply_scale_options='FBX_SCALE_ALL')
print('DONE')