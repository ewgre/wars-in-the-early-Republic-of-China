# 武器的付費外觀：把現成的烘焙貼圖改成「雕花銀槍」和「烏木鎏金」。不改模型，只換 A、N、M 三張。
# 用法：python arms_skins.py <HD/Kit 資料夾> <輸出資料夾>
import sys, os, math, numpy as np
from concurrent.futures import ThreadPoolExecutor
from PIL import Image, ImageDraw
from scipy import ndimage as nd
SRC, OUT = sys.argv[1:3]
def scroll(px, width):
    """一塊可以無縫重複的捲草紋（0 到 1）"""
    k = 4; n = px * k; im = Image.new('L', (n * 3, n * 3)); d = ImageDraw.Draw(im); w = max(1, int(width * k))
    def curl(cx, cy, r, a0, s):
        p = [(cx + math.cos(a0 + s * t * .13) * r * (1 - t / 46), cy + math.sin(a0 + s * t * .13) * r * (1 - t / 46)) for t in range(42)]; d.line(p, 255, w, 'curve'); e = p[-1]; d.ellipse([e[0] - w * 1.3, e[1] - w * 1.3, e[0] + w * 1.3, e[1] + w * 1.3], 255)
        for t in (5, 12, 19, 26):      # 葉子
            a = a0 + s * t * .13; x, y = p[t]; L = r * .34; b = a + s * .6; q = (x + math.cos(b) * L, y + math.sin(b) * L); nx, ny = -math.sin(b) * L * .20, math.cos(b) * L * .20; m = ((x + q[0]) / 2, (y + q[1]) / 2); d.polygon([(x, y), (m[0] + nx, m[1] + ny), q, (m[0] - nx, m[1] - ny)], 255)
    for i in range(3):
        for j in range(3):
            x, y = i * n, j * n; curl(x + n * .27, y + n * .27, n * .23, .4, 1); curl(x + n * .76, y + n * .30, n * .21, 2.6, -1); curl(x + n * .28, y + n * .77, n * .21, -2.2, -1); curl(x + n * .76, y + n * .77, n * .23, 3.6, 1); d.line([(x + n * .5, y), (x + n * .46, y + n * .5), (x + n * .5, y + n)], 255, w)
    return np.asarray(im.crop((n, n, 2 * n, 2 * n)).resize((px, px), Image.LANCZOS), 'f') / 255
def tile(t, Z): r = Z // len(t) + 1; return np.tile(t, (r, r))[:Z, :Z]
def lin(c): return np.where(c <= .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4)
def srgb(c): return np.where(c <= .0031308, c * 12.92, 1.055 * np.clip(c, 1e-6, 1) ** (1 / 2.4) - .055)
def line(d, a, b): return np.clip((d - a) / 1.2 + .5, 0, 1) * np.clip((b - d) / 1.2 + .5, 0, 1)
def wide(d, r): return nd.maximum_filter(d, size=r * 2 + 1)
def mix(a, b, k): return a + (b - a) * (k[..., None] if a.ndim == 3 else k)
def work(job):
    name, kind = job; A, M, N = [Image.open(os.path.join(SRC, name + '_' + c + '.png')) for c in 'AMN']; A = np.asarray(A.convert('RGBA'), 'f') / 255; M = np.asarray(M.convert('RGBA'), 'f') / 255; N = np.asarray(N.convert('RGB'), 'f') / 127.5 - 1
    Z = len(A); c = lin(A[..., :3]).astype('f'); l = c @ np.array([.3, .5, .2], 'f'); on = l > .002
    metal = nd.gaussian_filter(((M[..., 0] > .4) & on).astype('f'), .6); wood = nd.gaussian_filter(((M[..., 0] <= .4) & (c[..., 0] > c[..., 2] * 1.9) & on).astype('f'), .6); brass = ((M[..., 0] > .4) & (c[..., 0] > c[..., 2] * 2)).astype('f')
    dm, dw = [nd.distance_transform_edt(q > .5) for q in (metal, wood)]; sm, sw = tile(scroll(64, 2.3), Z), tile(scroll(76, 2.5), Z)
    em = np.maximum(sm * np.clip((dm - 6) / 2, 0, 1), line(dm, 3, 5.2) * (wide(dm, 9) > 7)) * metal; ew = np.maximum(sw * np.clip((dw - 13) / 2, 0, 1) * (wide(dw, 30) > 27), line(dw, 6, 9.5) * (wide(dw, 14) > 11)) * wood
    g = np.clip(.75 + .25 * l / np.maximum(nd.gaussian_filter(l, 24), 1e-3), .6, 1.35)[..., None]; grain = np.clip(.6 + .6 * l / .08, .55, 1.6)[..., None]; C = lambda *v: np.array(v, 'f'); out = c.copy(); R, S = M[..., 0].copy(), M[..., 3].copy(); gold = C(.86, .56, .16)
    if kind == 'Silver':
        out = mix(out, C(.80, .79, .76) * g, metal); out = mix(out, C(.10, .095, .09), em * .82); out = mix(out, C(.78, .56, .24) * g, brass * .9); S = mix(mix(S, .80, metal), .45, em)
        out = mix(out, C(.070, .022, .012) * grain, wood); S = mix(S, .72, wood); inlay = C(.82, .81, .78); h = ew * .5 - em * .9
    else:
        out = mix(out, C(.030, .031, .036) * g, metal); out = mix(out, gold, em); out = mix(out, gold * g, brass); S = mix(mix(S, .70, metal), .78, em)
        out = mix(out, C(.010, .0085, .0080) * grain, wood); S = mix(S, .82, wood); inlay = gold; h = ew * .5 + em * .5
    out = mix(out, inlay, ew); R = np.maximum(R, ew); S = mix(S, .8, ew); gy, gx = np.gradient(nd.gaussian_filter(h, .7)); n = np.stack([N[..., 0] - gx * 1.1, N[..., 1] + gy * 1.1, N[..., 2]], -1); n /= np.linalg.norm(n, axis=-1, keepdims=True) + 1e-6
    def put(a, tag): Image.fromarray((np.clip(a, 0, 1) * 255 + .5).astype('u1')).resize((1024, 1024), Image.BOX).save(os.path.join(OUT, name + kind + '_' + tag + '.png'))
    put(srgb(out), 'A'); put(np.dstack([R, M[..., 1], M[..., 2], S]), 'M'); put(n * .5 + .5, 'N'); print(name, kind, 'metal %.2f wood %.2f' % (metal.mean(), wood.mean()), flush=True)
with ThreadPoolExecutor(3) as ex: list(ex.map(work, [(n, k) for n in ('ArmsRifles', 'ArmsSmall', 'ArmsAutos') for k in ('Silver', 'Ebony')]))
if len(sys.argv) > 3:      # 預覽
    im = Image.new('RGB', (1600, 1200))
    for i, k in enumerate(('Silver', 'Ebony')):
        P = lambda n: Image.open(os.path.join(OUT, n + k + '_A.png')).convert('RGB'); im.paste(P('ArmsRifles').crop((0, 300, 512, 812)).resize((800, 800)), (i * 800, 0)); im.paste(P('ArmsSmall').crop((700, 0, 1024, 162)).resize((800, 400)), (i * 800, 800))
    im.save(sys.argv[3])
