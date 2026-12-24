# 第二代石頭（只有電腦版）：把 Poly Haven 掃描的岩石減面成三級，寫成 hd2_arch.py 的壓縮格式。
# 用法: blender -b --factory-startup --python-exit-code 1 --python hd2_rock.py -- <植物石頭資料夾> <Arch 輸出資料夾>
import bpy, sys, os, struct, zlib
import numpy as np
SRC, OUT = sys.argv[sys.argv.index('--') + 1:][:2]
# 名稱: 來源, 目標寬(公尺), 露出地面的高, 拉高倍數, 顏色
JOBS = {'Rock': ('boulder_01', 2.7, 1.45, 1, 'a8a49a'), 'Rock_1': ('namaqualand_boulder_05', 2.8, 1.35, 1, 'b0a698'), 'Rock_2': ('rock_07', 2.5, 1.3, 1, 'a39f96'), 'Rock_3': ('rock_09', 2.6, 1.2, 1, 'a8a296'), 'Yardang': ('boulder_01', 4.6, 4.4, 1, 'cfa878'), 'Yardang_1': ('namaqualand_boulder_05', 5.2, 3.6, 1, 'd4ae80')}
for name, (src, wide, high, _, col) in JOBS.items():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    with bpy.data.libraries.load(os.path.join(SRC, src, src + '.blend')) as (a, b): b.objects = a.objects
    obs = sorted([o for o in b.objects if o and o.type == 'MESH'], key=lambda o: -len(o.data.polygons)); o = obs[0]; bpy.context.collection.objects.link(o); out, tr = b'', []; bpy.context.view_layer.update()
    V = np.array([o.matrix_world @ v.co for v in o.data.vertices]); lo, hi = V.min(0), V.max(0); k = wide / max(hi[0] - lo[0], hi[1] - lo[1]); mid = (lo + hi) / 2; zs = (high + .35) / (hi[2] - lo[2]); base = sum(len(p.vertices) - 2 for p in o.data.polygons)
    for want in (5200, 900, 160):
        m = o.modifiers.new('d', 'DECIMATE'); m.ratio = min(1, want / base); me = o.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh(); me.calc_loop_triangles()
        P = np.array([o.matrix_world @ v.co for v in me.vertices]); T = np.array([t.vertices for t in me.loop_triangles]); o.modifiers.remove(m)
        P = np.stack([(P[:, 0] - mid[0]) * k, (P[:, 1] - mid[1]) * k, (P[:, 2] - lo[2]) * zs - .35], 1)
        P = np.stack([-P[:, 0], P[:, 2], -P[:, 1]], 1); T = T[:, [0, 2, 1]]; fn = np.cross(P[T[:, 1]] - P[T[:, 0]], P[T[:, 2]] - P[T[:, 0]]); vn = np.zeros_like(P); [np.add.at(vn, T[:, i], fn) for i in range(3)]; vn /= np.maximum(np.linalg.norm(vn, axis=1, keepdims=True), 1e-9)
        # 盒狀投影：依面的朝向決定貼圖座標，接縫處把頂點拆開
        ax = np.argmax(np.abs(fn), 1); q = np.repeat(ax, 3); vi = T.reshape(-1); p = P[vi]; uv = np.where((q == 0)[:, None], p[:, [2, 1]], np.where((q == 1)[:, None], p[:, [0, 2]], p[:, [0, 1]])) * .42; tg = np.where((q == 0)[:, None], [[0, 0, 1.]], [[1., 0, 0]])
        a = np.zeros(len(p), np.dtype([('p', '<f4', 3), ('n', 'i1', 4), ('t', 'i1', 4), ('c', 'u1', 4), ('u', '<f4', 2), ('x', 'u1', 4)])); a['p'] = p; a['n'][:, :3] = np.round(vn[vi] * 127); a['t'][:, :3] = tg * 127; a['t'][:, 3] = 127; a['c'] = [int(col[i:i + 2], 16) for i in (0, 2, 4)] + [255]; a['u'] = uv
        a['x'][:, 0] = np.clip((.5 + .5 * np.clip((p[:, 1] + .3) / (high * .6), 0, 1)) * (.8 + .2 * vn[vi][:, 1]) * 255, 0, 255); a['x'][:, 2] = 15
        u, ix = np.unique(a, return_inverse=True); ix = ix.reshape(-1).astype('<i4'); out += struct.pack('<ii', len(u), len(ix)) + u.tobytes() + ix.tobytes(); tr.append(len(T))
    z = zlib.compressobj(9, zlib.DEFLATED, -15); d = z.compress(struct.pack('<i', 3) + out) + z.flush(); open(f'{OUT}/{name}.bytes', 'wb').write(d); print('ROCK', name, src, tr, len(d) // 1024, 'KB', [len(x.data.polygons) for x in obs][:4], flush=True)
f = OUT + '/flora.txt'; have = [l for l in open(f).read().split('\n') if l]; open(f, 'w', newline='\n').write('\n'.join(have + [n for n in JOBS if n not in have]))
