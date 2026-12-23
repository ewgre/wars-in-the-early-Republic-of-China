# 第二步：做步槍、減面分三級、烘焙貼圖。blender -b -P hd_bake.py -- 工作資料夾
import bpy, bmesh, math, sys, os
from mathutils import Vector, Matrix
OUT = sys.argv[-1]; bpy.ops.wm.open_mainfile(filepath=OUT + r'\soldier_src.blend'); S = bpy.context.scene
rig = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
def only(*os_):
    bpy.ops.object.select_all(action='DESELECT')
    for o in os_: o.hide_set(False); o.select_set(True)
    bpy.context.view_layer.objects.active = os_[-1]
def mat(name, col, rough, metal=0, grain=0):
    m = bpy.data.materials.new(name); m.use_nodes = True; n = m.node_tree.nodes; l = m.node_tree.links; b = n['Principled BSDF']; b.inputs['Roughness'].default_value = rough; b.inputs['Metallic'].default_value = metal
    tc = n.new('ShaderNodeTexCoord'); mp = n.new('ShaderNodeMapping'); mp.inputs['Scale'].default_value = (60, 5, 60) if grain else (30, 30, 30); nz = n.new('ShaderNodeTexNoise'); nz.inputs['Detail'].default_value = 8; r = n.new('ShaderNodeValToRGB')
    r.color_ramp.elements[0].color = (*[c * .5 for c in col], 1); r.color_ramp.elements[1].color = (*[c * 1.4 for c in col], 1); l.new(tc.outputs['Object'], mp.inputs[0]); l.new(mp.outputs[0], nz.inputs['Vector']); l.new(nz.outputs['Fac'], r.inputs[0]); l.new(r.outputs[0], b.inputs['Base Color']); return m
WOOD = mat('Wood', (.20, .085, .032), .5, 0, 1); STEEL = mat('Steel', (.10, .105, .115), .38, .85)
# ── 漢陽造步槍：槍口朝 -Y，原點在右手握把
def loft(sec, m, n=14):
    v = []; f = []
    for y, w, h, z in sec:
        for i in range(n): a = 2 * math.pi * i / n; c, s = math.cos(a), math.sin(a); v.append((math.copysign(abs(c) ** .75, c) * w / 2, y, z + math.copysign(abs(s) ** .75, s) * h / 2))
    for j in range(len(sec) - 1):
        for i in range(n): f.append((j * n + i, j * n + (i + 1) % n, (j + 1) * n + (i + 1) % n, (j + 1) * n + i))
    f += [tuple(range(n))[::-1], tuple(range((len(sec) - 1) * n, len(sec) * n))]
    me = bpy.data.meshes.new('g'); me.from_pydata(v, [], f); me.materials.append(m); o = bpy.data.objects.new('g', me); S.collection.objects.link(o)
    bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(me); bm.free()
    for p in me.polygons: p.use_smooth = len(p.vertices) < 5
    return o
gun = [loft([(.352, .036, .118, -.052), (.345, .043, .128, -.052), (.20, .040, .092, -.030), (.09, .034, .058, -.004), (.03, .033, .046, .010), (-.03, .040, .048, .022), (-.10, .046, .054, .026), (-.28, .044, .050, .027), (-.60, .036, .040, .030), (-.76, .030, .034, .032)], WOOD),
 loft([(-.06, .024, .024, .050), (-.22, .023, .023, .050), (-.30, .019, .019, .049), (-.88, .015, .015, .048)], STEEL), loft([(.055, .024, .026, .046), (.03, .029, .030, .047), (-.10, .030, .030, .048)], STEEL),
 loft([(-.055, .026, .060, -.012), (-.125, .026, .062, -.014)], STEEL), loft([(.356, .038, .120, -.052), (.350, .046, .131, -.052)], STEEL), loft([(-.42, .045, .049, .030), (-.44, .045, .049, .030)], STEEL), loft([(-.735, .036, .042, .034), (-.765, .035, .041, .034)], STEEL),
 loft([(-.862, .004, .020, .062), (-.872, .004, .020, .062)], STEEL), loft([(-.16, .016, .016, .066), (-.21, .016, .010, .062)], STEEL)]
b = loft([(0, .010, .010, 0), (.045, .009, .009, 0), (.050, .017, .017, 0), (.062, .017, .017, 0)], STEEL); b.data.transform(Matrix.Translation((-.012, -.045, .050)) @ Matrix.Rotation(math.radians(90), 4, 'Z') @ Matrix.Rotation(math.radians(-12), 4, 'X')); gun.append(b)
v = []; f = []; N = 14
for i in range(N + 1):
    a = math.pi * i / N; c = Vector((0, -.008 - math.cos(a) * .042, -.004 - math.sin(a) * .032))
    for dx, dr in ((-.006, 0), (.006, 0), (.006, .003), (-.006, .003)): v.append(c + Vector((dx, -math.cos(a) * dr, -math.sin(a) * dr)))
for i in range(N):
    for k in range(4): f.append((i * 4 + k, i * 4 + (k + 1) % 4, i * 4 + 4 + (k + 1) % 4, i * 4 + 4 + k))
me = bpy.data.meshes.new('guard'); me.from_pydata(v, [], f); me.materials.append(STEEL); o = bpy.data.objects.new('guard', me); S.collection.objects.link(o); gun.append(o)
only(*gun); bpy.ops.object.join(); gun = bpy.context.object; gun.name = 'Rifle'
# 武器骨：右掌心，靜止時槍口朝前
hb = rig.data.bones; H = hb['hand_r'].head_local; M1 = hb['middle_01_r'].head_local; idx = hb['index_01_r'].head_local; pk = hb['pinky_01_r'].head_local
d = (M1 - H).normalized(); pn = d.cross((pk - idx).normalized()); pn = pn if pn.z < 0 else -pn; palm = H.lerp(M1, .88) + pn * .040
only(rig); bpy.ops.object.mode_set(mode='EDIT'); e = rig.data.edit_bones.new('weapon'); e.head = palm; e.tail = palm + Vector((0, -.2, 0)); e.parent = rig.data.edit_bones['hand_r']; bpy.ops.object.mode_set(mode='OBJECT')
gun.data.transform(Matrix.Translation(palm)); gun.vertex_groups.new(name='weapon').add(range(len(gun.data.vertices)), 1, 'REPLACE'); gun.parent = rig; gun.modifiers.new('Armature', 'ARMATURE').object = rig

meshes = [o for o in bpy.data.objects if o.type == 'MESH' and o.parent == rig and o.name != 'Collider']
brow = next(o for o in meshes if 'eyebrow' in o.name)
hi = [o for o in meshes if o != brow and not o.name.startswith(('Cap', 'Visor', 'Star'))]
for o in hi:
    for m in list(o.modifiers):
        if m.type != 'ARMATURE': only(o); bpy.ops.object.modifier_apply(modifier=m.name)
# 頭髮改成不透明，方便烘在同一張圖
for ms in {s.material for o in hi for s in o.material_slots if s.material}:
    b = next((n for n in ms.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'), None)
    if b: 
        for l in list(b.inputs['Alpha'].links): ms.node_tree.links.remove(l)
        b.inputs['Alpha'].default_value = 1
RATE = {'Jacket': .11, 'Trousers': .10, 'Puttees': .12, 'Belt': .35, 'Strap': .35, 'Collar': .6, 'Cap': .5, 'Visor': .6, 'Rifle': .6, 'Placket': .4, 'Pocket': .5, 'PFlap': .6, 'Sphere': .3, 'Pouch': .5, 'Flap': .5, 'Stud': .4, 'Buckle': .6}
def dup(o, ratio, tag):
    c = o.copy(); c.data = o.data.copy(); S.collection.objects.link(c); c.modifiers.clear()
    if ratio < 1: only(c); m = c.modifiers.new('d', 'DECIMATE'); m.ratio = ratio; bpy.ops.object.modifier_apply(modifier='d')
    return c
low = []
for o in hi:
    k = next((v for p, v in RATE.items() if o.name.startswith(p)), 1)
    if o.name.startswith('Human') and k == 1: k = .5 if o.name == 'Human' else .6 if 'low-poly' not in o.name else 1
    c = dup(o, k, 'l'); c['part'] = o.name; low.append(c)
for c in low:
    while c.data.uv_layers: c.data.uv_layers.remove(c.data.uv_layers[0])
    c.data.uv_layers.new(name='UV')
    for v in c.data.vertices: pass
    # 臉放大：展開前依部位縮放島的面積
only(*low); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.smart_project(angle_limit=math.radians(62), island_margin=0, area_weight=.4); bpy.ops.uv.select_all(action='SELECT'); bpy.ops.uv.average_islands_scale(); bpy.ops.object.mode_set(mode='OBJECT')
for c in low:
    k = 2.0 if c['part'] == 'Human' else 1.6 if 'low-poly' in c['part'] or c['part'].startswith(('Star', 'Cap')) else .55 if c['part'].startswith('Trousers') else 1
    for l in c.data.uv_layers[0].data: l.uv *= k
only(*low); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.select_all(action='SELECT'); bpy.ops.uv.pack_islands(margin=.0025, rotate=True); bpy.ops.object.mode_set(mode='OBJECT')
only(*low); bpy.ops.object.join(); L0 = bpy.context.object; L0.name = 'Soldier_LOD0'
# 高模合併
only(*hi); bpy.ops.object.join(); HI = bpy.context.object; HI.name = 'High'
Z = 2048; bm_ = bpy.data.materials.new('Bake'); bm_.use_nodes = True; tn = bm_.node_tree.nodes.new('ShaderNodeTexImage'); bm_.node_tree.nodes.active = tn; L0.data.materials.clear(); L0.data.materials.append(bm_)
for p in L0.data.polygons: p.material_index = 0
S.render.engine = 'CYCLES'; S.cycles.samples = 8
p = bpy.context.preferences.addons['cycles'].preferences; p.compute_device_type = 'OPTIX'; p.get_devices(); [setattr(d_, 'use', True) for d_ in p.devices]; S.cycles.device = 'GPU'
B = S.render.bake; B.use_selected_to_active = True; B.cage_extrusion = .006; B.max_ray_distance = .014; B.margin = 8
for o in bpy.data.objects:
    if o.type == 'MESH' and o not in (HI, L0): o.hide_render = True
def away(o, x):
    """烘焙時把槍移開，手和槍才不會互相染色"""
    g = o.vertex_groups['weapon'].index
    for v in o.data.vertices:
        if any(e.group == g and e.weight > .9 for e in v.groups): v.co.x += x
away(HI, 2); away(L0, 2)
def bake(kind, name, cs, **kw):
    im = bpy.data.images.new(name, Z, Z); im.colorspace_settings.name = cs; tn.image = im; only(HI, L0); bpy.ops.object.bake(type=kind, **kw); im.filepath_raw = OUT + '\\' + name + '.png'; im.file_format = 'PNG'; im.save(); return im
bake('NORMAL', 'Soldier_N', 'Non-Color'); r = bake('ROUGHNESS', 'r', 'Non-Color')
# 基本色與金屬：金屬度先歸零再烘顏色
prin = [n for m in {s.material for s in HI.material_slots if s.material} for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED']; met = [n.inputs['Metallic'].default_value for n in prin]
for n in prin:
    for i in ('Metallic', 'Sheen Weight', 'Transmission Weight', 'Subsurface Weight'):
        for l in list(n.inputs[i].links): n.id_data.links.remove(l)
        n.inputs[i].default_value = 0
a = bake('DIFFUSE', 'a', 'sRGB', pass_filter={'COLOR'})
for n, m in zip(prin, met): n.inputs['Emission Color'].default_value = (m, m, m, 1); n.inputs['Emission Strength'].default_value = 1
mt = bake('EMIT', 'm', 'Non-Color')
MK = {'Cloth': (1, 0, 0, 1), 'Band': (0, 1, 0, 1), 'Wrap': (0, 0, 1, 1)}
for n in prin: n.inputs['Emission Color'].default_value = MK.get(n.id_data.name if n.id_data.name in MK else next((m.name for m in bpy.data.materials if m.node_tree == n.id_data), ''), (0, 0, 0, 1))
bake('EMIT', 'Soldier_C', 'Non-Color'); S.cycles.samples = 48
ao = bake('AO', 'o', 'Non-Color')
import numpy as np
px = lambda i: np.array(i.pixels[:], 'f').reshape(-1, 4)
A, R, M, O = px(a), px(r), px(mt), px(ao)
o_ = .35 + .65 * np.clip(O[:, :1], 0, 1); A[:, :3] *= o_; A[:, 3] = 1
i = bpy.data.images.new('Soldier_A', Z, Z); i.pixels.foreach_set(A.ravel()); i.filepath_raw = OUT + r'\Soldier_A.png'; i.file_format = 'PNG'; i.save()
Q = np.zeros_like(A); Q[:, 0] = M[:, 0]; Q[:, 1] = O[:, 0]; Q[:, 3] = 1 - R[:, 0]
i = bpy.data.images.new('Soldier_M', Z, Z, alpha=True); i.colorspace_settings.name = 'Non-Color'; i.alpha_mode = 'CHANNEL_PACKED'; i.pixels.foreach_set(Q.ravel()); i.filepath_raw = OUT + r'\Soldier_M.png'; i.file_format = 'PNG'; i.save()
# 分級
bpy.data.objects.remove(HI); away(L0, -2)
L1 = dup(L0, .32, ''); L1.name = 'Soldier_LOD1'; L2 = dup(L0, .075, ''); L2.name = 'Soldier_LOD2'
for m in list(brow.modifiers):
    if m.type != 'ARMATURE': only(brow); bpy.ops.object.modifier_apply(modifier=m.name)
brow.name = 'Brow'
for n in brow.active_material.node_tree.nodes:
    if n.type == 'TEX_IMAGE' and n.image: print('BROW', bpy.path.abspath(n.image.filepath))
for o in (L0, L1, L2):
    if not any(m.type == 'ARMATURE' for m in o.modifiers): o.modifiers.new('Armature', 'ARMATURE').object = rig
    o.parent = rig; me = o.data; me.calc_loop_triangles(); print('LOD', o.name, len(me.loop_triangles), [m.type for m in o.modifiers])
for o in list(bpy.data.objects):
    if o not in (rig, L0, L1, L2, brow): bpy.data.objects.remove(o)
bpy.ops.wm.save_as_mainfile(filepath=OUT + r'\soldier_baked.blend')
