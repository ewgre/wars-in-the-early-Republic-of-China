# 聖誕帽（手機版衣櫃）：blender -b -P hd_santa.py -- soldier_src.blend 輸出資料夾
# 頭的大小和位置照 hd_hats.py 量，出來的帽子跟其他帽子同一個座標
import bpy, bmesh, math, sys
import numpy as np
from mathutils import Vector, noise
SRC, OUT = sys.argv[-2:]; bpy.ops.wm.open_mainfile(filepath=SRC); S = bpy.context.scene
col = bpy.data.objects['Collider']; hair = next(o for o in bpy.data.objects if 'short02' in o.name); top = max(v.co.z for v in col.data.vertices); hz = top - .080
hd = [v.co.copy() for v in col.data.vertices if v.co.z > hz] + [v.co.copy() for v in hair.data.vertices if v.co.z > hz + .004]
hy = (max(c.y for c in hd) + min(c.y for c in hd)) / 2; rx = max(abs(c.x) for c in hd) + .004; ry = (max(c.y for c in hd) - min(c.y for c in hd)) / 2 + .004
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
def mat(name, a, b, rough, scale, bump):
    m = bpy.data.materials.new(name); m.use_nodes = True; n = m.node_tree.nodes; L = m.node_tree.links; p = n['Principled BSDF']; p.inputs['Roughness'].default_value = rough
    t = n.new('ShaderNodeTexNoise'); t.inputs['Scale'].default_value = scale; t.inputs['Detail'].default_value = 8; c = n.new('ShaderNodeTexCoord'); L.new(c.outputs['Object'], t.inputs['Vector']); r = n.new('ShaderNodeValToRGB'); r.color_ramp.elements[0].position = .3; r.color_ramp.elements[1].position = .7; r.color_ramp.elements[0].color = (*a, 1); r.color_ramp.elements[1].color = (*b, 1); L.new(t.outputs['Fac'], r.inputs['Fac']); L.new(r.outputs['Color'], p.inputs['Base Color'])
    u = n.new('ShaderNodeBump'); u.inputs['Strength'].default_value = bump; u.inputs['Distance'].default_value = .002; L.new(t.outputs['Fac'], u.inputs['Height']); L.new(u.outputs['Normal'], p.inputs['Normal']); return m
RED = mat('Felt', (.24, .006, .010), (.42, .016, .018), .92, 260, .5); WHITE = mat('Fleece', (.56, .53, .48), (.86, .84, .80), .97, 170, 1)
def grid(name, rows, n, m, box):
    """rows：一圈一圈的點；box 是貼圖上的範圍。圈的接縫共用頂點，所以沒有接痕"""
    R = len(rows); me = bpy.data.meshes.new(name); me.from_pydata([p for r in rows for p in r], [], [(j * n + i, j * n + (i + 1) % n, (j + 1) * n + (i + 1) % n, (j + 1) * n + i) for j in range(R - 1) for i in range(n)]); uv = me.uv_layers.new(name='UV'); x0, y0, x1, y1 = box
    for p in me.polygons:
        p.use_smooth = True; j, i = divmod(p.index, n)
        for li, (a, b) in zip(p.loop_indices, ((i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1))): uv.data[li].uv = (x0 + (x1 - x0) * a / n, y0 + (y1 - y0) * b / (R - 1))
    me.materials.append(m); o = bpy.data.objects.new(name, me); S.collection.objects.link(o); bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(me); bm.free(); return o
# 帽身的中線（x, y, z）和粗細：往上、倒向一邊、垂到耳朵旁
SP = [(0, 0, .010, 1.03), (0, 0, .045, 1.02), (.004, .002, .078, .90), (.024, .006, .112, .70), (.060, .012, .132, .52), (.100, .018, .122, .38), (.128, .024, .088, .28), (.142, .028, .046, .19), (.148, .030, .010, .12)]
def spline(t):
    x = t * (len(SP) - 1); i = min(len(SP) - 2, int(x)); f = x - i; g = lambda k: np.array(SP[max(0, min(len(SP) - 1, k))]); a, b, c, d = g(i - 1), g(i), g(i + 1), g(i + 2); return .5 * (2 * b + (c - a) * f + (2 * a - 5 * b + 4 * c - d) * f * f + (3 * b - a - 3 * c + d) * f ** 3)
def body(R, n, fine):
    rows = []
    for j in range(R + 1):
        t = j / R; q = spline(t); e = spline(min(1, t + .01)) - spline(max(0, t - .01)); tan = Vector(e[:3]).normalized(); fwd = Vector((0, 1, 0)); side = fwd.cross(tan).normalized(); fwd = tan.cross(side); c = Vector((q[0], hy + q[1], hz + q[2])); row = []; bend = math.exp(-((t - .5) / .22) ** 2)
        for i in range(n):
            a = 2 * math.pi * i / n; d = side * math.cos(a) * rx + fwd * math.sin(a) * ry; p = c + d * q[3]; u = d.normalized()
            p += u * (.0045 * bend * math.sin(t * 46 + 1.6 * math.sin(a)) + .006 * noise.noise(p * 22) * min(1, t * 4))
            if fine: p += u * (.0022 * noise.noise(p * 70) + .0006 * noise.noise(p * 260))
            row.append(p)
        rows.append(row)
    return grid('body', rows, n, RED, (.01, .46, .99, .99))
def fuzz(p, u, k, fine): return p + u * (k * .30 * noise.noise(p * 75) + (k * (.16 * noise.noise(p * 190) + .10 * noise.noise(p * 420)) if fine else 0))
def brim(R, n, fine):      # 毛邊：壓扁的圓環，內側貼頭
    rows = []
    for j in range(R + 1):
        b = 2 * math.pi * j / R; row = []
        for i in range(n): a = 2 * math.pi * i / n; o = Vector((math.sin(a) * rx * 1.10, hy - math.cos(a) * ry * 1.10, hz + .016 + .004 * math.cos(a * 2))); d = Vector((math.sin(a), -math.cos(a), 0)); u = (-d * math.cos(b) * .68 + Vector((0, 0, 1)) * math.sin(b)); row.append(fuzz(o + u * .027, u.normalized(), .027, fine))
        rows.append(row)
    return grid('brim', rows, n, WHITE, (.01, .20, .99, .44))
def pom(R, n, fine):
    c = Vector((SP[-1][0], hy + SP[-1][1], hz + SP[-1][2] - .018)); rows = []
    for j in range(R + 1):
        b = math.pi * min(.998, max(.002, j / R)); rows.append([fuzz(c + u * .031, u, .031, fine) for i in range(n) for a in [2 * math.pi * i / n] for u in [Vector((math.sin(b) * math.cos(a), math.sin(b) * math.sin(a), math.cos(b)))]])
    return grid('pom', rows, n, WHITE, (.01, .01, .55, .18))
def join(l, name):
    bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in l]; bpy.context.view_layer.objects.active = l[0]; bpy.ops.object.join(); o = bpy.context.object; o.name = name; return o
HI = join([body(260, 360, True), brim(90, 620, True), pom(150, 220, True)], 'Hi'); LO = join([body(38, 36, False), brim(12, 72, False), pom(14, 22, False)], 'Santa'); Z = 1024
bk = bpy.data.materials.new('Bake'); bk.use_nodes = True; tn = bk.node_tree.nodes.new('ShaderNodeTexImage'); bk.node_tree.nodes.active = tn; LO.data.materials.clear(); LO.data.materials.append(bk); [setattr(p, 'material_index', 0) for p in LO.data.polygons]
S.render.engine = 'CYCLES'; pr = bpy.context.preferences.addons['cycles'].preferences; pr.compute_device_type = 'OPTIX'; pr.get_devices(); [setattr(d, 'use', True) for d in pr.devices]; S.cycles.device = 'GPU'; B = S.render.bake; B.use_selected_to_active = True; B.cage_extrusion = .010; B.max_ray_distance = .022; B.margin = 8
def bake(kind, name, cs, sm, **kw):
    im = bpy.data.images.new(name, Z, Z); im.colorspace_settings.name = cs; tn.image = im; S.cycles.samples = sm; bpy.ops.object.select_all(action='DESELECT'); HI.select_set(True); LO.select_set(True); bpy.context.view_layer.objects.active = LO; bpy.ops.object.bake(type=kind, **kw); return np.array(im.pixels[:], 'f').reshape(-1, 4)
N_ = bake('NORMAL', 'n', 'Non-Color', 16); O_ = bake('AO', 'o', 'Non-Color', 64); A_ = bake('DIFFUSE', 'a', 'sRGB', 8, pass_filter={'COLOR'}); N_[N_[:, 2] < .5] = (.5, .5, 1, 1)
def save(arr, name, cs): i = bpy.data.images.new(name, Z, Z, alpha=True); i.colorspace_settings.name = cs; i.alpha_mode = 'CHANNEL_PACKED'; i.pixels.foreach_set(arr.ravel()); i.filepath_raw = OUT + '\\' + name + '.png'; i.file_format = 'PNG'; i.save()
A_[:, :3] *= .5 + .5 * np.clip(O_[:, :1], 0, 1); A_[:, 3] = N_[:, 3] = 1; Q = np.zeros_like(A_); Q[:, 1] = O_[:, 0]; Q[:, 3] = .06; save(A_, 'Santa_A', 'sRGB'); save(N_, 'Santa_N', 'Non-Color'); save(Q, 'Santa_M', 'Non-Color')
LO.data.calc_loop_triangles(); print('SANTA', len(LO.data.loop_triangles)); bpy.ops.object.select_all(action='DESELECT'); LO.select_set(True); bpy.context.view_layer.objects.active = LO
bpy.ops.export_scene.fbx(filepath=OUT + r'\Santa.fbx', use_selection=True, object_types={'MESH'}, mesh_smooth_type='FACE', axis_forward='-Z', axis_up='Y', apply_scale_options='FBX_SCALE_ALL'); print('DONE')
