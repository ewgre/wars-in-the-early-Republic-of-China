# 把 Poly Haven 的實拍材質排成 8x4 的圖集：Surf_A（反照率除以平均色，×.4）與 Surf_N（法線 xy、粗糙度）
# 用法: python make_surface.py <polyhaven/tex 資料夾> <舊 surface.bytes> <輸出資料夾>
import sys, os, json, numpy as np
from PIL import Image
Image.MAX_IMAGE_PIXELS = None
SRC, OLD, OUT = sys.argv[1:4]; Z = 1024
# 0-15 和舊模型的材質編號一樣；'' 沿用舊的程式貼圖
L = ['', 'rough_linen', '', 'brown_leather', 'rusty_metal_04', 'brown_planks_03', 'grey_roof_tiles', 'brick_wall_08', 'grey_plaster_02', 'rock_tile_floor', '', 'reed_roof_04', '', 'leafy_grass', 'dirt', 'rock_face_03',
     'withered_grass', 'rough_wood', 'worn_mossy_plasterwall', 'rough_plaster_broken', 'damaged_plaster', 'cobblestone_floor_08', 'brown_mud_leaves_01', 'dense_sand', 'snow_02', 'wood_planks_grey', 'gravel_ground_01', 'pine_bark', 'bark_brown_02', 'japanese_stone_wall', 'clay_plaster', 'wood_cabinet_worn_long']
raw = np.frombuffer(open(OLD, 'rb').read(), np.uint8); n = int((len(raw) // 64) ** .5); raw = raw.reshape(16, n, n, 4)
lin = lambda a: np.where(a <= .04045, a / 12.92, ((a + .055) / 1.055) ** 2.4)
srgb = lambda a: np.where(a <= .0031308, a * 12.92, 1.055 * np.maximum(a, 1e-9) ** (1 / 2.4) - .055)
A = np.zeros((4 * Z, 8 * Z, 3), np.uint8); N = np.zeros_like(A); info = {}
def im(d, k, mode='RGB'):
    for e in ('jpg', 'png'):
        p = f'{SRC}/{d}/{k}.{e}'
        if os.path.exists(p): return np.asarray(Image.open(p).convert(mode).resize((Z, Z), Image.LANCZOS), np.float32) / 255
    return None
for i, d in enumerate(L):
    y, x = i // 8 * Z, i % 8 * Z
    if d:
        a = lin(im(d, 'Diffuse')); ao = im(d, 'AO', 'L'); nr = im(d, 'nor_gl'); ro = im(d, 'Rough', 'L')
        if ao is not None: a = a * (ao[..., None] ** .8)
        mean = a.mean((0, 1)); info[i] = dict(name=d, mean=[round(float(v), 4) for v in srgb(mean)])
        r = a / mean; lum = r.mean(2, keepdims=True); r = lum + (r - lum) * .85      # 色相變化略收
        ro = np.full((Z, Z), .8, np.float32) if ro is None else ro; nm = np.dstack([nr[..., 0], nr[..., 1], ro])
    else:
        o = np.asarray(Image.fromarray(raw[i][::-1]).resize((Z, Z), Image.BICUBIC), np.float32) / 255
        g = 1 + (o[..., :1] * 2 - 1) * .92; r = np.repeat(g, 3, 2); nm = np.dstack([o[..., 1], o[..., 2], 1 - o[..., 3]]); info[i] = dict(name='old', mean=[1, 1, 1])
    A[y:y + Z, x:x + Z] = (np.clip(srgb(np.clip(r * .4, 0, 1)), 0, 1) * 255 + .5).astype(np.uint8); N[y:y + Z, x:x + Z] = (np.clip(nm, 0, 1) * 255 + .5).astype(np.uint8)
Image.fromarray(A).save(OUT + '/Surf_A.jpg', quality=90, subsampling=0); Image.fromarray(N).save(OUT + '/Surf_N.jpg', quality=91, subsampling=0)
json.dump(info, open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'surface.json'), 'w'), indent=0)
for i, v in info.items(): print(i, v)
