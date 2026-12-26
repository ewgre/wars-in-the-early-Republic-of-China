# 把程式裡會顯示出來的中文句子抽出來，做成翻譯清單。
# 用法：python extract.py            → 寫出 keys.txt（一行一句，換行寫成 \n，變動的地方寫成 {0} {1}）
#       python extract.py check      → 列出每個語言還沒翻的句子
import re, sys, glob, os
HERE = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.join(HERE, '..', '..', 'MinguoRider', 'Assets', 'Scripts')
OUT = os.path.join(HERE, '..', '..', 'MinguoRider', 'Assets', 'Resources', 'Lang')
SKIP = {'AutoTest.cs', 'AutoTestSaga.cs', 'AutoTestPlan.cs', 'Film.cs', 'Film2.cs', 'Film3.cs', 'Film4.cs', 'Film5.cs', 'Film6.cs', 'AutoTestAlarm.cs'}
ZH = re.compile('[\u4e00-\u9fff]')
ESC = {'n': '\n', 't': '\t', '"': '"', '\\': '\\', "'": "'", '0': '\0'}

STR = re.compile(r'(\$@|@\$|\$|@)?"'); TOK = re.compile(r'[A-Za-z_]\w*|\d[\w.]*|==|!=|&&|\|\||=>|\?\?|\?\.|\+=|\+\+|<=|>=|.')

def tokens(s):
    """C# 切成 (種類, 內容, 位置)；內插字串的內容是 [文字或程式碼] 的清單。"""
    i, n, out = 0, len(s), []
    while i < n:
        c = s[i]
        if c.isspace(): i += 1; continue
        if s.startswith('//', i): i = s.find('\n', i); i = n if i < 0 else i; continue
        if s.startswith('/*', i): i = s.find('*/', i) + 2; continue
        if c == '#' and s[s.rfind('\n', 0, i) + 1:i].strip() == '': i = s.find('\n', i); i = n if i < 0 else i; continue
        if c == "'":
            j = i + 1
            while s[j] != "'": j += 2 if s[j] == '\\' else 1
            out.append(('chr', s[i:j + 1], i)); i = j + 1; continue
        m = STR.match(s, i)
        if m:
            pre = m.group(1) or ''; at = i; i = m.end(); parts, buf = [], ''
            while True:
                c = s[i]
                if c == '"':
                    if '@' in pre and s[i + 1] == '"': buf += '"'; i += 2; continue
                    i += 1; break
                if c == '\\' and '@' not in pre:
                    if s[i + 1] == 'u': buf += chr(int(s[i + 2:i + 6], 16)); i += 6
                    else: buf += ESC.get(s[i + 1], s[i + 1]); i += 2
                    continue
                if '$' in pre and c == '{':
                    if s[i + 1] == '{': buf += '{'; i += 2; continue
                    d, j, q = 1, i + 1, False
                    while d:
                        if s[j] == '"': q = not q
                        elif s[j] == '\\' and q: j += 1
                        elif not q and s[j] in '{': d += 1
                        elif not q and s[j] in '}': d -= 1
                        j += 1
                    parts += [buf, ('code', s[i + 1:j - 1])]; buf = ''; i = j; continue
                if '$' in pre and c == '}' and s[i + 1] == '}': buf += '}'; i += 2; continue
                buf += c; i += 1
            out.append(('str', parts + [buf], at)); continue
        m = TOK.match(s, i)
        out.append(('t', m.group(0), i)); i = m.end()
    return out

STOP = {',', ';', '?', ':', '==', '!=', '&&', '||', '=>', '??', '=', '+=', 'return', '<', '>', '<=', '>=', 'case', 'in'}
keys, where = {}, {}
def add(parts, f):
    s, k = '', 0
    for p in parts:
        if isinstance(p, tuple): s += '{%d}' % k; k += 1
        else: s += p
    # 前後與中間的 {n}{m} 併成一個
    s = re.sub(r'(\{\d+\})(\{\d+\})+', r'\1', s)
    s = re.sub(r'^\{\d+\}(?=[\s　]*$)', '', s)
    if not ZH.search(s): return
    n = {}; s = re.sub(r'\{(\d+)\}', lambda m: '{%d}' % n.setdefault(m.group(1), len(n)), s)
    if s not in keys: keys[s] = len(keys); where[s] = f

def scan(src, f):
    tk = tokens(src); used = set(); n = len(tk)
    for i, t in enumerate(tk):
        if t[0] != 'str': continue
        for p in t[1]:
            if isinstance(p, tuple): scan(p[1], f)
        if i in used: continue
        used.add(i); parts = list(t[1])
        # 往左：x + "字"
        j = i
        if j and tk[j - 1][1] == '+' and tk[j - 1][0] == 't': parts = [('code', '')] + parts
        # 往右
        j = i + 1
        while j < n and tk[j][1] == '+' and tk[j][0] == 't':
            j += 1
            if j < n and tk[j][0] == 'str' and (j + 1 >= n or tk[j + 1][1] in STOP | {'+', ')', ']', '}'}):
                parts += tk[j][1]; used.add(j); j += 1; continue
            d = 0
            while j < n:
                a = tk[j][1] if tk[j][0] == 't' else None
                if a in ('(', '[', '{'): d += 1
                elif a in (')', ']', '}'):
                    if d == 0: break
                    d -= 1
                elif d == 0 and (a == '+' or a in STOP): break
                j += 1
            parts.append(('code', ''))
        add(parts, f)

def esc(s): return s.replace('\\', '\\\\').replace('\n', '\\n').replace('\t', '\\t')
def load():
    for p in sorted(glob.glob(os.path.join(SRC, '*.cs'))):
        f = os.path.basename(p)
        if f in SKIP: continue
        scan(open(p, encoding='utf-8-sig').read(), f)
if __name__ == '__main__':
    load()
    have = {}
    for p in glob.glob(os.path.join(OUT, '*.txt')):
        have[os.path.basename(p)[:-4]] = {l.split('\t')[0] for l in open(p, encoding='utf-8') if '\t' in l}
    if len(sys.argv) > 1:
        for k, v in have.items():
            miss = [s for s in keys if esc(s) not in v]; print(k, 'missing', len(miss)); [print('   ', where[s], esc(s)) for s in miss]
    else:
        last = ''
        with open(os.path.join(HERE, 'keys.txt'), 'w', encoding='utf-8') as o:
            for s in keys:
                if where[s] != last: last = where[s]; o.write('## ' + last + '\n')
                o.write(esc(s) + '\n')
        print(len(keys), 'keys', sum(len(s) for s in keys), 'chars')
