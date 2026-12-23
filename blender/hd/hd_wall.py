# 高畫質城牆：一塊塊石頭烘成材質 + 立體垛口。blender -b -P hd_wall.py -- 工作資料夾 輸出資料夾
import bpy, bmesh, math, os, sys, random
import numpy as np
from mathutils import Vector, Matrix, noise
W, OUT = sys.argv[-2:]; os.makedirs(W, exist_ok=True); os.makedirs(OUT, exist_ok=True)
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
S = bpy.context.scene; T = 4.0; Z = 2048; random.seed(11)
def link(name, v, f, m=None, smooth=True):
    me = bpy.data.meshes.new(name); me.from_pydata(v, [], f); me.update(); o = bpy.data.objects.new(name, me); S.collection.objects.link(o)
    if m: me.materials.append(m)
    for p in me.polygons: p.use_smooth = smooth
    return o
# ── 石牆材質：4×4 公尺，左右上下可無縫接續 ──
m = bpy.data.materials.new('Stone'); m.use_nodes = True; n = m.node_tree.nodes; l = m.node_tree.links; b = n['Principled BSDF']; b.inputs['Roughness'].default_value = .88
at = n.new('ShaderNodeAttribute'); at.attribute_name = 'Col'; tc = n.new('ShaderNodeAttribute'); tc.attribute_name = 'Loc'
def nz(sc, det, ro=.6): x = n.new('ShaderNodeTexNoise'); x.inputs['Scale'].default_value = sc; x.inputs['Detail'].default_value = det; x.inputs['Roughness'].default_value = ro; l.new(tc.outputs['Vector'], x.inputs['Vector']); return x
a, c = nz(5, 9), nz(38, 6, .7); r = n.new('ShaderNodeValToRGB'); r.color_ramp.elements[0].position = .32; r.color_ramp.elements[0].color = (.62, .60, .58, 1); r.color_ramp.elements[1].position = .7; r.color_ramp.elements[1].color = (1.18, 1.16, 1.12, 1); l.new(a.outputs['Fac'], r.inputs[0])
mx = n.new('ShaderNodeMix'); mx.data_type = 'RGBA'; mx.blend_type = 'MULTIPLY'; mx.inputs['Factor'].default_value = 1; l.new(at.outputs['Color'], mx.inputs['A']); l.new(r.outputs[0], mx.inputs['B']); l.new(mx.outputs['Result'], b.inputs['Base Color'])
bp = n.new('ShaderNodeBump'); bp.inputs['Strength'].default_value = .55; bp.inputs['Distance'].default_value = .012; l.new(c.outputs['Fac'], bp.inputs['Height']); l.new(bp.outputs[0], b.inputs['Normal'])
V, F, Cc, Lc = [], [], [], []; STONES = []
def stone(x, z, w, h, wrap):
    """牆面座標 (x,z) 為左下角；正面朝 -Y"""
    if 0 < x and x + w < T: STONES.append((x + .045, z + .045, w - .09, h - .09))
    g = .011 + random.random() * .007; w -= g * 2; h -= g * 2; x += g; z += g; dep = random.uniform(.015, .062); tilt = Vector((random.uniform(-.03, .03), random.uniform(-.04, .04))); sd = Vector((random.uniform(0, 99), random.uniform(0, 99), random.uniform(0, 99)))
    k = random.random(); base = Vector((.50, .385, .235)).lerp(Vector((.375, .325, .255)), random.random()); base = base * random.uniform(.60, 1.22)
    if k < .08: base = Vector((.31, .28, .245))
    elif k < .15: base = Vector((.60, .53, .42))
    nx, ny = max(5, int(w / .035)), max(5, int(h / .035)); rr = random.uniform(.03, .055)
    for dx, dz in wrap:
        o = len(V)
        for j in range(ny + 1):
            for i in range(nx + 1):
                u, v = i / nx, j / ny; px, pz = u * w, v * h; e = min(px, w - px) ; q = min(pz, h - pz); ex = max(0, rr - e) / rr; ez = max(0, rr - q) / rr; edge = min(1, math.hypot(ex, ez))
                s = Vector((px, pz, 0)) + sd; big = noise.noise(s * 3.2) * .020 + noise.noise(s * 9) * .009 + noise.noise(s * 26) * .004
                chip = max(0, noise.noise(s * 6 + Vector((7, 3, 1))) - .28) * .09 * edge
                y = -(dep + big + (px - w / 2) * tilt.x + (pz - h / 2) * tilt.y - (1 - math.sqrt(max(0, 1 - edge * edge))) * .045 - chip)
                ox = noise.noise(s * 5 + Vector((31, 0, 0))) * .010 * (edge > 0); oz = noise.noise(s * 5 + Vector((0, 47, 0))) * .010 * (edge > 0)
                V.append((x + px + ox + dx, y, z + pz + oz + dz)); Cc.append((*base, 1)); Lc.append((px + sd.x, pz + sd.y, sd.z))
        for j in range(ny):
            for i in range(nx): p = o + j * (nx + 1) + i; F.append((p, p + 1, p + nx + 2, p + nx + 1))
hs = [random.uniform(.30, .52) for _ in range(10)]; sc_ = T / sum(hs); z = 0
for h in hs:
    h *= sc_; ws = []
    while sum(ws) < T - .4: ws.append(random.uniform(.38, 1.05) * (1.15 if h > .42 else .9))
    q = T / sum(ws); x = random.uniform(-.5, .5)
    for w in ws:
        w *= q; wr = [(dx, dz) for dx in (-T, 0, T) for dz in (-T, 0, T) if x + dx < T + .15 and x + w + dx > -.15 and z + dz < T + .15 and z + h + dz > -.15]
        if h > .40 and random.random() < .22:
            k = random.uniform(.38, .62); stone(x, z, w, h * k, wr); stone(x, z + h * k, w, h * (1 - k), wr)
        else: stone(x, z, w, h, wr)
        x += w
    z += h
hi = link('Hi', V, F, m)
for nme, dat in (('Col', Cc),): a_ = hi.data.attributes.new(nme, 'FLOAT_COLOR', 'POINT'); a_.data.foreach_set('color', np.array(dat, 'f').ravel())
a_ = hi.data.attributes.new('Loc', 'FLOAT_VECTOR', 'POINT'); a_.data.foreach_set('vector', np.array(Lc, 'f').ravel())
mm = bpy.data.materials.new('Mortar'); mm.use_nodes = True; mm.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (.17, .14, .105, 1); mm.node_tree.nodes['Principled BSDF'].inputs['Roughness'].default_value = 1
q = 5; back = link('Mortar', [(-1, .012, -1), (q, .012, -1), (q, .012, q), (-1, .012, q)], [(0, 1, 2, 3)], mm)
pl = link('Plane', [(0, 0, 0), (T, 0, 0), (T, 0, T), (0, 0, T)], [(0, 1, 2, 3)]); uv = pl.data.uv_layers.new(name='UV')
for i, k in enumerate(((0, 0), (1, 0), (1, 1), (0, 1))): uv.data[i].uv = k
bm_ = bpy.data.materials.new('Bake'); bm_.use_nodes = True; tn = bm_.node_tree.nodes.new('ShaderNodeTexImage'); bm_.node_tree.nodes.active = tn; pl.data.materials.append(bm_)
S.render.engine = 'CYCLES'; p = bpy.context.preferences.addons['cycles'].preferences; p.compute_device_type = 'OPTIX'; p.get_devices(); [setattr(d, 'use', True) for d in p.devices]; S.cycles.device = 'GPU'
B = S.render.bake; B.use_selected_to_active = True; B.cage_extrusion = .3; B.max_ray_distance = .5; B.margin = 0; pl.hide_render = False
def bake(kind, cs, sm, **kw):
    im = bpy.data.images.new(kind, Z, Z, float_buffer=kind == 'EMIT'); im.colorspace_settings.name = cs; tn.image = im; S.cycles.samples = sm; bpy.ops.object.select_all(action='DESELECT'); hi.select_set(True); back.select_set(True); pl.select_set(True); bpy.context.view_layer.objects.active = pl
    bpy.ops.object.bake(type=kind, **kw); return np.array(im.pixels[:], 'f').reshape(Z, Z, 4), im
N, im = bake('NORMAL', 'Non-Color', 8); im.filepath_raw = OUT + r'\Stone_N.png'; im.file_format = 'PNG'; im.save()
A, _ = bake('DIFFUSE', 'sRGB', 4, pass_filter={'COLOR'}); O, _ = bake('AO', 'Non-Color', 64)
for ms in (m, mm):   # 高度
    nn = ms.node_tree.nodes; ll = ms.node_tree.links; ge = nn.new('ShaderNodeNewGeometry'); sx = nn.new('ShaderNodeSeparateXYZ'); mr = nn.new('ShaderNodeMapRange'); mr.inputs['From Min'].default_value = .012; mr.inputs['From Max'].default_value = -.10; ll.new(ge.outputs['Position'], sx.inputs[0]); ll.new(sx.outputs['Y'], mr.inputs[0]); em = nn.new('ShaderNodeEmission'); ll.new(mr.outputs[0], em.inputs[0]); ll.new(em.outputs[0], next(x for x in nn if x.type == 'OUTPUT_MATERIAL').inputs['Surface'])
H, _ = bake('EMIT', 'Non-Color', 4)
def save(name, arr, cs):
    i = bpy.data.images.new(name, Z, Z, alpha=True); i.colorspace_settings.name = cs; i.alpha_mode = 'CHANNEL_PACKED'; i.pixels.foreach_set(arr.astype('f').ravel()); i.filepath_raw = OUT + '\\' + name + '.png'; i.file_format = 'PNG'; i.save()
ao = np.clip(O[:, :, :1], 0, 1); A[:, :, :3] *= .45 + .55 * ao; A[:, :, 3] = np.clip(H[:, :, 0], 0, 1); save('Stone_A', A, 'sRGB'); print('TEX', A[:, :, :3].mean((0, 1)), H[:, :, 0].min(), H[:, :, 0].max())
for o in list(bpy.data.objects): bpy.data.objects.remove(o)

# ── 牆體 ──
SM = bpy.data.materials.new('S')
class M:
    def __init__(s): s.v = []; s.f = []; s.u = []; s.sm = []
    def grid(s, P, nx, ny, uvf, smooth=False):
        o = len(s.v)
        for j in range(ny + 1):
            for i in range(nx + 1): s.v.append(P(i / nx, j / ny))
        for j in range(ny):
            for i in range(nx):
                q = (o + j * (nx + 1) + i, o + j * (nx + 1) + i + 1, o + (j + 1) * (nx + 1) + i + 1, o + (j + 1) * (nx + 1) + i); s.f.append(q); s.u.append([uvf(Vector(s.v[k])) for k in q]); s.sm.append(smooth)
    def side(s, a, b, za, zb, ta, tb, wob=.02, u0=0, step=.7):
        """直立牆面：下緣 a→b，上緣 ta→tb（外側在前進方向右邊）"""
        a, b, ta, tb = map(Vector, (a, b, ta, tb)); L = (b - a).length; nx, ny = max(1, round(L / step)), max(1, round((zb - za) / step)); d = (b - a).normalized(); nr = Vector((d.y, -d.x))
        def P(i, j):
            p = a.lerp(b, i).lerp(ta.lerp(tb, i), j); z = za + (zb - za) * j; w = noise.noise(Vector((p.x * .9, p.y * .9, z * .9 + u0))) * wob if 0 < i < 1 and 0 < j < 1 else 0; return (p.x + nr.x * w, p.y + nr.y * w, z)
        s.grid(P, nx, ny, lambda q: ((Vector((q.x, q.y)) - a).dot(d) / T + u0, q.z / T))
    def box(s, c, sz, top=(1, 1), wob=.02, u0=0, cap=True, step=.7):
        x, y, z = c; a, b = sz[0] / 2, sz[1] / 2; k, q = top; z0, z1 = z - sz[2] / 2, z + sz[2] / 2; cs = [(-a, -b), (a, -b), (a, b), (-a, b)]
        for i in range(4):
            p, r = cs[i], cs[(i + 1) % 4]; s.side((x + p[0], y + p[1]), (x + r[0], y + r[1]), z0, z1, (x + p[0] * k, y + p[1] * q), (x + r[0] * k, y + r[1] * q), wob, u0 + i * .37, step)
        if cap: s.grid(lambda i, j: (x + (i * 2 - 1) * a * k, y + (j * 2 - 1) * b * q, z1), 1, 1, lambda p: (p.x / T, p.y / T))
    def rock(s, c, sz, yaw=0, rnd=.35, amp=.035, seed=0, seg=5, dome=0, one=True):
        """不規則的大石塊；dome 讓上方變圓"""
        rg = random.Random(seed * 7.13 + c[0] * 3.7 + c[1] * 1.9 + c[2]); asp = max(sz[0], sz[1]) / sz[2]; st = sorted(STONES, key=lambda q: abs(math.log(q[2] / q[3] / asp)) + rg.random() * .9)[0]
        R = Matrix.Rotation(yaw, 3, 'Z'); c = Vector(c); c0 = c.copy(); hx, hy, hz = [q / 2 for q in sz]; sd = Vector((seed * 1.7, seed * 3.1, seed))
        for ax in range(3):
            for sg in (-1, 1):
                if ax == 2 and sg < 0: continue
                def P(i, j, ax=ax, sg=sg):
                    a, b = i * 2 - 1, j * 2 - 1; q = [0, 0, 0]; q[ax] = sg; e1, e2 = (ax + 1) % 3, (ax + 2) % 3; q[e1] = a * sg; q[e2] = b; q = Vector(q); L = q.length; r = q / L; k = rnd * (1 if q.z > -.5 else .2); q = q.lerp(r * 1.12, k)
                    p = Vector((q.x * hx, q.y * hy, q.z * hz)); 
                    if dome and q.z > 0: p.z -= dome * (abs(q.x) ** 2.2) * q.z
                    p += r * (noise.noise(p * 2.6 + sd) * amp + noise.noise(p * 7 + sd) * amp * .4); return tuple(c + R @ p)
                def uvs(q, ax=ax):
                    if not one: return ((q.y if ax == 0 else q.x) / T + seed * .13, (q.y if ax == 2 else q.z) / T + seed * .29)
                    g = R.inverted() @ (Vector(q) - c0); a = (g.y / hy if ax == 0 else g.x / hx) * .46 + .5; b = (g.y / hy if ax == 2 else g.z / hz) * .46 + .5; return ((st[0] + st[2] * min(1, max(0, a))) / T, (st[1] + st[3] * min(1, max(0, b))) / T)
                s.grid(P, seg, seg, uvs, True)
    def out(s, name):
        o = link(name, s.v, s.f, SM); uv = o.data.uv_layers.new(name='UV')
        for p, us, sm in zip(o.data.polygons, s.u, s.sm):
            p.use_smooth = sm
            for li, q in zip(p.loop_indices, us): uv.data[li].uv = q
        bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=.0005); bm.to_mesh(o.data); bm.free(); o.data.calc_loop_triangles(); print('MESH', name, len(o.data.loop_triangles)); return o
R = random.Random(5)
def crest(m, xs, y, z, w, d, h, yaw=0, lost=0, seed=0):
    for i, x in enumerate(xs):
        k = R.random(); hh = h * R.uniform(.9, 1.08)
        if k < lost: hh *= R.uniform(.35, .6)
        c = (x, y) if yaw == 0 else (y, x); m.rock((c[0], c[1], z + hh / 2), (w * R.uniform(.94, 1.06), d * R.uniform(.95, 1.1), hh), yaw, .34, .05, seed + i, 6, .16 * hh, False)
def studs(m, n, x0, x1, z0, z1, yf, seed):
    for i in range(n):
        x, z = R.uniform(x0, x1), R.uniform(z0, z1); m.rock((x, yf(z), z), (R.uniform(.5, .95), .20, R.uniform(.28, .42)), 0, .2, .028, seed + i * 3, 3)
def quoins(m, x, y, z0, z1, sx, sy, seed, sh=lambda z: 1):
    z = z0; i = 0
    while z < z1:
        h = R.uniform(.38, .5); k = sh(z + h / 2); a, b = (.75, .46) if i % 2 else (.46, .75); m.rock((x * k - sx * (a / 2 - .06), y * k - sy * (b / 2 - .06), z + h / 2), (a, b, h * .97), 0, .13, .018, seed + i, 3); z += h; i += 1
obs = []
for var in range(3):
    m = M(); u = var * .31; m.box((0, 0, 2.4), (10.05, 2.4, 5.8), (1, .82), .045, u, True)
    m.box((0, -.02, .05), (10.08, 2.78, 1.1), (1, .94), .03, u + .5)
    for i in range(12): m.rock((-4.6 + i * .836, -1.34, .28 + R.uniform(-.1, .1)), (R.uniform(.75, .95), .34, R.uniform(.55, .85)), 0, .22, .03, var * 40 + i, 4)
    for i in range(11): m.rock((-4.57 + i * .914, -1.03, 5.16), (.93, .34, .24), 0, .15, .018, var * 50 + i, 3)      # 挑出的石線
    m.box((0, -.92, 5.42), (10.05, .42, .34), (1, 1), .01, u)
    crest(m, [-4.2 + i * 1.68 for i in range(6)], -.94, 5.42, 1.14, .46, 1.12, 0, (.0, .12, .3)[var], var * 70)
    m.box((0, 1.0, 5.6), (10.05, .3, .56), (1, 1), .01, u + .2); studs(m, 13, -4.6, 4.6, 1.1, 4.7, lambda z: -1.2 + (z + .5) / 5.8 * .216 + .055, var * 90)
    for x in (-2.52, 2.52): m.rock((x, -1.32, 4.86), (.26, .62, .2), 0, .15, .012, var + 3, 3)      # 出水口
    obs.append(m.out('Wall%d' % (var + 1)))
m = M(); k = lambda z: 1 - .18 * (z + .3) / 9; m.box((0, 0, 4.2), (4.6, 4.6, 9.0), (.82, .82), .05, .1); m.box((0, 0, .2), (5.0, 5.0, 1.3), (.95, .95), .03, .6); m.box((0, 0, 8.8), (5.0, 5.0, .36), (1, 1), .01, .3)
for sx in (-1, 1):
    for sy in (-1, 1): quoins(m, sx * 2.3, sy * 2.3, .85, 8.5, sx, sy, 7 + sx * 3 + sy, k)
for s in (-1, 1):
    for i in range(7): m.rock((-2.1 + i * .7, s * 2.18, 8.42), (.24, .62, .46), 0, .2, .015, i, 3); m.rock((s * 2.18, -2.1 + i * .7, 8.42), (.62, .24, .46), 0, .2, .015, i + 9, 3)
    crest(m, [-1.95, -.65, .65, 1.95], s * 2.3, 8.95, .92, .42, 1.1, 0, 0, 20 + s); crest(m, [-.65, .65], s * 2.3, 8.95, .92, .42, 1.1, math.pi / 2, 0, 30 + s)
obs.append(m.out('Tower'))
def arch(m, hw, y0, y1, sp, rise, top, x1, u=0):
    """門洞上方的牆體：兩面 + 拱腹"""
    N = 14; pts = [(-hw * math.cos(math.pi * i / N), sp + rise * math.sin(math.pi * i / N)) for i in range(N + 1)]
    for sd in (-1, 1): m.box((sd * (hw + .3), (y0 + y1) / 2, (sp + top) / 2), (.62, y1 - y0 - .02, top - sp), (1, 1), 0, u, False)
    for y, fl in ((y0, 0), (y1, 1)):
        for i in range(N):
            (xa, za), (xb, zb) = pts[i], pts[i + 1]; q = [(xa, y, za), (xb, y, zb), (xb, y, top), (xa, y, top)]; q = q[::-1] if fl else q; o = len(m.v); m.v += q; m.f.append((o, o + 1, o + 2, o + 3)); m.u.append([(p[0] / T + u, p[2] / T) for p in q]); m.sm.append(False)
            a = math.pi * (i + .5) / N; e = (hw + .2, rise + .2); m.rock((-e[0] * math.cos(a), y + (-.04 if not fl else .04), sp + e[1] * math.sin(a)), (.44, .34, .60 if 2 < i < 11 else .5), 0, .15, .018, i + fl * 20, 3)      # 拱石
    L = 0
    for i in range(N):
        (xa, za), (xb, zb) = pts[i], pts[i + 1]; d = math.hypot(xb - xa, zb - za); q = [(xa, y1, za), (xb, y1, zb), (xb, y0, zb), (xa, y0, za)]; o = len(m.v); m.v += q; m.f.append((o, o + 1, o + 2, o + 3)); m.u.append([(L / T, y1 / T), ((L + d) / T, y1 / T), ((L + d) / T, y0 / T), (L / T, y0 / T)]); m.sm.append(True); L += d
m = M()
for s in (-1, 1):
    m.box((s * 5.1, 0, 3.3), (4.6, 5.4, 7.6), (.94, .9), .045, s * .2); m.box((s * 5.1, 0, .2), (4.95, 5.8, 1.2), (.96, .95), .03, s * .4)
    for sy in (-1, 1): quoins(m, 7.4, sy * 2.7, .8, 6.9, 1, sy, 11 + sy, lambda z: 1) if s > 0 else quoins(m, -7.4, sy * 2.7, .8, 6.9, -1, sy, 14 + sy, lambda z: 1)
    for sy in (-1, 1): quoins(m, s * 2.86, sy * 2.62, .8, 3.7, -s, sy, 40 + s + sy, lambda z: 1)
arch(m, 2.9, -2.5, 2.5, 3.6, 1.9, 7.0, 0); m.box((0, 0, 7.1), (14.7, 5.5, .32), (1, 1), .01, .1)
for y in (-2.6, 2.6): crest(m, [-6.8 + i * 1.7 for i in range(9)], y, 7.24, 1.1, .42, 1.05, 0, .05, 60 + y)
obs.append(m.out('Gate'))
m = M()
for s in (-1, 1):
    cx = s * 5.35; pr = [(-.4, 2.85), (.9, 2.70), (3.2, 2.58), (5.8, 2.47), (8.0, 2.38), (8.32, 2.62), (8.72, 2.62)]; N = 28
    for (z0, r0), (z1, r1) in zip(pr, pr[1:]): m.grid(lambda i, j, z0=z0, r0=r0, z1=z1, r1=r1: (cx + math.cos(i * 2 * math.pi) * (r0 + (r1 - r0) * j), math.sin(i * 2 * math.pi) * (r0 + (r1 - r0) * j), z0 + (z1 - z0) * j), N, 1, lambda q: (0, 0), True)
    k = len(m.f) - N * 6
    for q in range(k, len(m.f)): i = (q - k) % N; vs = [m.v[x][2] for x in m.f[q]]; m.u[q] = [(i / N * 4, vs[0] / T), ((i + 1) / N * 4, vs[1] / T), ((i + 1) / N * 4, vs[2] / T), (i / N * 4, vs[3] / T)]
    m.grid(lambda i, j: (cx + (i * 2 - 1) * 2.0, (j * 2 - 1) * 2.0, 8.70), 1, 1, lambda q: (q.x / T, q.y / T))
    for i in range(18): a = 2 * math.pi * i / 18; m.rock((cx + 2.46 * math.cos(a), 2.46 * math.sin(a), 8.12), (.52, .24, .42), a, .2, .012, i, 3); m.rock((cx + 2.72 * math.cos(a + .1), 2.72 * math.sin(a + .1), .35), (.36, .9, .75), a + .1, .2, .03, i + 50, 3)
    for i in range(10): a = 2 * math.pi * i / 10; m.rock((cx + 2.36 * math.cos(a), 2.36 * math.sin(a), 9.24), (.48, 1.0, 1.1), a, .34, .045, i + 20, 5, .14, False)
arch(m, 2.93, -1.9, 1.9, 3.5, 1.75, 7.6, 0, .3); m.box((0, 0, 7.66), (6.6, 3.8, .14), (1, 1), 0, .1)
for y in (-1.7, 1.7): crest(m, [-2.1 + i * 1.4 for i in range(4)], y, 7.7, .92, .4, .95, 0, 0, 80 + y)
obs.append(m.out('GateFort'))
m = M(); m.box((0, 2.2, 2.7), (2.4, 2.3, 6.4), (1, 1), .02, .1); m.box((0, .72, 5.55), (1.7, .42, .24), (1, 1), 0)
for i in range(19):
    z = 5.92 - (i + 1) * .296; x = 1.2 + (i + .5) * .44; m.box((x, 2.2, z / 2 - .25), (.46, 2.2, z + .5), (1, 1), 0, 0); m.rock((x - .02, 2.2, z - .04), (.52, 2.36, .13), 0, .06, .012, i, 4)
obs.append(m.out('Stair'))
for o in obs: o.select_set(True)
bpy.ops.export_scene.fbx(filepath=OUT + r'\Walls.fbx', use_selection=True, object_types={'MESH'}, bake_space_transform=True, mesh_smooth_type='FACE', axis_forward='-Z', axis_up='Y', apply_scale_options='FBX_SCALE_ALL')
# 預覽
pm = SM; pm.use_nodes = True; n = pm.node_tree.nodes; l = pm.node_tree.links; b = n['Principled BSDF']; t = n.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(OUT + r'\Stone_A.png'); t.image.alpha_mode = 'CHANNEL_PACKED'; l.new(t.outputs[0], b.inputs['Base Color']); t = n.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(OUT + r'\Stone_N.png'); t.image.colorspace_settings.name = 'Non-Color'; q = n.new('ShaderNodeNormalMap'); l.new(t.outputs[0], q.inputs['Color']); l.new(q.outputs[0], b.inputs['Normal']); b.inputs['Roughness'].default_value = .9
D = {o.name: o for o in obs}; D['Wall1'].location = (0, 0, 0); D['Wall2'].location = (10, 0, 0); D['Tower'].location = (-6.5, 0, 0); D['Wall3'].location = (20, 0, 0); D['Gate'].location = (32.3, 0, 0); D['GateFort'].location = (50, 0, 0); D['Stair'].location = (64, 0, 0)
bpy.ops.mesh.primitive_plane_add(size=300); w = bpy.data.worlds.new('w'); S.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.5, .6, .72, 1); d = bpy.data.lights.new('l', 'SUN'); d.energy = 3.5; d.angle = .01; o = bpy.data.objects.new('l', d); o.rotation_euler = (math.radians(48), 0, math.radians(-42)); S.collection.objects.link(o)
c = bpy.data.cameras.new('c'); co = bpy.data.objects.new('c', c); S.collection.objects.link(co); S.camera = co; S.cycles.samples = 24; S.cycles.use_denoising = True; S.view_settings.view_transform = 'AgX'; S.render.resolution_x = 1500; S.render.resolution_y = 640
for nme, P, G, L in (('w1', (-6, -11, 2.2), (3, 0, 3.6), 28), ('w2', (40, -26, 6), (41, 0, 4), 26)):
    co.location = P; co.rotation_euler = (Vector(G) - Vector(P)).to_track_quat('-Z', 'Y').to_euler(); c.lens = L; S.render.filepath = W + '\\' + nme + '.png'; bpy.ops.render.render(write_still=True)
