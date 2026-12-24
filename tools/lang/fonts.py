# 網頁版的日、韓、簡體字型：從 Noto Sans CJK Bold（SIL OFL）抽出常用字。用法：python fonts.py <NotoSansCJK-Bold.ttc>
import sys, os, glob
from fontTools import subset
from fontTools.ttLib import TTFont
H = os.path.dirname(os.path.abspath(__file__)); R = os.path.join(H, '..', '..', 'MinguoRider', 'Assets', 'Resources')
src = ''.join(open(p, encoding='utf-8-sig').read() for p in glob.glob(os.path.join(H, '..', '..', 'MinguoRider', 'Assets', 'Scripts', '*.cs')))
read = lambda n: open(os.path.join(R, 'Lang', n + '.txt'), encoding='utf-8').read()
def table(enc, a, b, lo=0xa1):
    o = ''
    for h in range(a, b):
        for l in range(lo, 0xff):
            try: o += bytes([h, l]).decode(enc)
            except Exception: pass
    return o
base = src + ''.join(map(chr, range(32, 0x250))) + ''.join(map(chr, range(0x400, 0x460))) + ''.join(map(chr, range(0x2010, 0x2040))) + ''.join(map(chr, range(0x3000, 0x3100))) + ''.join(map(chr, range(0xff00, 0xffef))) + '★☆●○▲▼→←↑↓×÷・'
for name, idx, text in (('Ja', 0, read('ja') + table('euc_jp', 0xb0, 0xd0)), ('Ko', 1, read('ko') + table('euc_kr', 0xb0, 0xc9)), ('Cn', 2, read('cn') + table('gb2312', 0xb0, 0xd8))):
    f = TTFont(sys.argv[1], fontNumber=idx); o = subset.Options(); o.hinting = False; o.desubroutinize = True; o.layout_features = []; o.name_IDs = [0, 1, 2, 3, 4, 5, 6, 13, 14]; o.notdef_outline = True
    s = subset.Subsetter(o); s.populate(text=base + text); s.subset(f)
    for t in ('vhea', 'vmtx', 'VORG', 'GSUB', 'GPOS', 'BASE'):
        if t in f: del f[t]
    p = os.path.join(R, 'Web', name + '.otf'); f.save(p); print(name, f['name'].getDebugName(4), len(f.getGlyphOrder()), os.path.getsize(p) // 1024, 'KB')
