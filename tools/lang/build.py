# 把 t\*.txt 的翻譯組成遊戲讀的檔案：Resources/Lang/<語言>.txt（原文 TAB 譯文），以及簡體字對照 cn.txt。
# 用法：python build.py      順便檢查 {0} 有沒有漏、哪些句子還沒翻
import re, os, glob, ctypes, extract as X
HERE = X.HERE; LANGS = ['en', 'ja', 'ko', 'ru', 'es', 'pt', 'de', 'fr']
base = open(os.path.join(HERE, 'base.txt'), encoding='utf-8').read().split('\n')
tr = {}; bad = 0
def put(key, cols, where):
    global bad
    want = set(re.findall(r'\{\d+\}', key)); en = cols[0]
    if not en: print('沒有英文', where); bad += 1
    row = []
    for i in range(len(LANGS)):
        v = cols[i] if i < len(cols) and cols[i] else en
        got = set(re.findall(r'\{\d+\}', v))
        if got != want: print('變數不合', where, LANGS[i], sorted(want ^ got), v[:60]); bad += 1
        if LANGS[i] != 'ja' and X.ZH.search(v): print('還有中文', where, LANGS[i], v[:60]); bad += 1
        row.append(v)
    tr[key] = row
for n in range(1, 6):
    for ln, l in enumerate(open(os.path.join(HERE, 't', '%d.txt' % n), encoding='utf-8'), 1):
        l = l.rstrip('\n')
        if not l: continue
        c = l.split('|'); put(base[int(c[0]) - 1], c[1:], '%d.txt:%d' % (n, ln))
for ln, l in enumerate(open(os.path.join(HERE, 't', 'extra.txt'), encoding='utf-8'), 1):      # 後來新增的句子：直接寫原文
    l = l.rstrip('\n')
    if l: c = l.split('|'); put(c[0], c[1:], 'extra.txt:%d' % ln)
os.makedirs(X.OUT, exist_ok=True)
for i, g in enumerate(LANGS):
    with open(os.path.join(X.OUT, g + '.txt'), 'w', encoding='utf-8', newline='\n') as o:
        for k, v in tr.items(): o.write(k + '\t' + v[i] + '\n')
# 簡體：Windows 內建的逐字對照
def simp(s):
    b = ctypes.create_unicode_buffer(len(s) + 1); ctypes.windll.kernel32.LCMapStringEx('zh-CN', 0x02000000, s, len(s), b, len(s) + 1, None, None, 0); return b.value
a = [chr(c) for c in range(0x4e00, 0xa000)]; z = simp(''.join(a)); pair = [(p, q) for p, q in zip(a, z) if p != q]
pair = [(p, q) for p, q in pair if p not in '乾著'] + [('著', '着'), ('後', '后'), ('夥', '伙')]
open(os.path.join(X.OUT, 'cn.txt'), 'w', encoding='utf-8', newline='\n').write(''.join(p for p, q in pair) + '\n' + ''.join(q for p, q in pair))
X.load(); miss = [k for k in X.keys if X.esc(k) not in tr]
print(len(tr), '句', '錯誤', bad, '簡體字', len(pair), '還沒翻', len(miss)); open(os.path.join(HERE, 'miss.txt'), 'w', encoding='utf-8').write('\n'.join(X.where[k] + '  ' + X.esc(k) for k in miss))
