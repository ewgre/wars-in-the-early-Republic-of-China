"""從遊戲原始碼匯出設計資料：data/*.json 與 10_資料表.md。
用法（在專案根目錄）：python docs/design/make_data.py
"""
import json, os, re

HERE = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.join(HERE, '..', '..', 'MinguoRider', 'Assets', 'Scripts')
OUT = os.path.join(HERE, 'data')
os.makedirs(OUT, exist_ok=True)


def read(name):
    with open(os.path.join(SRC, name), encoding='utf-8-sig') as f:
        return f.read()


def num(s):
    s = s.strip().rstrip('f')
    if s.startswith('.'): s = '0' + s
    if s.startswith('-.'): s = '-0' + s[1:]
    v = float(s)
    return int(v) if v == int(v) else round(v, 4)


def strs(s): return re.findall(r'"([^"]*)"', s)
def pairs(a): return [[a[i], a[i + 1]] for i in range(0, len(a), 2)]
def nums(s): return [num(x) for x in s.replace('\n', ' ').split(',') if x.strip()]


def block(text, start, close='};'):
    i = text.index(start)
    i = text.index('{', i + len(start) - 1)
    return text[i + 1:text.index(close, i)]


def save(name, data):
    with open(os.path.join(OUT, name), 'w', encoding='utf-8', newline='\n') as f:
        json.dump(data, f, ensure_ascii=False, separators=(',', ':') if name == 'map.json' else None, indent=None if name == 'map.json' else 1)


# ---------------------------------------------------------------- 勢力
nat = read('Nations.cs')
codes = [x.strip() for x in re.search(r'enum Fac \{([^}]*)\}', nat).group(1).split(',')]
names = strs(re.search(r'string\[\] Name = \{([^}]*)\}', nat).group(1))
models = strs(re.search(r'string\[\] Model = \{([^}]*)\}', nat).group(1))
colors = [[num(v) for v in m.split(',')] for m in re.findall(r'new Color\(([^)]*)\)', nat)]
nations = [strs(m) for m in re.findall(r'Na\(("[^\n]*)\)', nat)]
FAC = dict(zip(codes, names))

tr = read('Traits.cs')
traits = []
for m in re.finditer(r'^\s+T\("([^"]*)", (.*?), (?:new\[\] \{([^}]*)\}|None), (.*?)\),?$', tr, re.M):
    v = nums(m.group(2)); mix = nums(m.group(4))
    traits.append(dict(note=m.group(1), **dict(zip(['hp', 'damage', 'damageTaken', 'speed', 'spread', 'melee', 'cavalry', 'cost'], v)),
                       shopWeapons=nums(m.group(3)) if m.group(3) else [25, 28], weapons=[dict(id=a, share=b) for a, b in pairs(mix)]))
ace = strs(re.search(r'AceName = \{([^}]*)\}', tr).group(1))
top = nums(re.search(r'int\[\] Top = \{([^}]*)\}', tr).group(1))
assert len(traits) == 20 and len(names) == len(codes) == len(colors) == 22 and len(nations) == 18, (len(traits), len(names), len(colors), len(nations))

factions = []
for i, c in enumerate(codes):
    f = dict(id=i, code=c, name=names[i], model=models[i], color=colors[i])
    if 1 <= i <= 18:
        n = nations[i - 1]
        f.update(ruler=n[0], generals=n[1:3], legend=n[3], motto=n[5] if len(n) > 5 else '')
    if i < 20: f.update(traits=traits[i], topRank=top[i], aceName=ace[i])
    factions.append(f)
save('factions.json', factions)

# ---------------------------------------------------------------- 武器
act = read('Actor.cs')


def weapon(body):
    d = dict(kind=0, tier=0, sweep=2, mag=0, ranged=False, pole=False, auto=False, pellets=1, price=0, dmg=0, reach=0, rate=0, spread=0, reload=0, range=0, name='', model='')
    for k, v in re.findall(r'(\w+) = ("[^"]*"|true|false|[\d.]+f?)', body):
        if k != 'sound': d[k] = v[1:-1] if v[0] == '"' else v == 'true' if v in ('true', 'false') else num(v)
    return d


basic = [weapon(m) for m in re.findall(r'static readonly Weapon \w+ = new Weapon \{([^}]*)\}', act)]
price = nums(re.search(r'WeaponPrice = \{([^}]*)\}', read('Gear.cs')).group(1))
arms = [dict(b) for b in basic]
for b in basic:
    w = dict(b, tier=1, name='精良' + b['name']); w['dmg'] *= 1.3; w['rate'] *= .85; w['spread'] *= .7; arms.append(w)
for i in range(8): arms[i]['price'] = price[i]
for k, n, dmg, rate, sweep, reach, mag in re.findall(r'Epic\((\d), "([^"]*)", ([\d.f]+), ([\d.f]+), (\d+), ([\d.f]+), (\d+)\)', act):
    w = dict(basic[int(k)], tier=2, name=n, sweep=int(sweep)); w['dmg'] *= num(dmg); w['rate'] *= num(rate); w['reach'] += num(reach); w['spread'] *= .4; w['reload'] *= .6
    if int(mag): w['mag'] = int(mag)
    arms.append(w)
arms += [weapon(m) for m in re.findall(r'^\s+new Weapon \{([^}]*)\}', act, re.M)]
assert len(arms) == 30, len(arms)
for i, w in enumerate(arms):
    w['id'] = i
    for k in ('dmg', 'rate', 'spread', 'reach', 'reload'): w[k] = round(w[k], 3)
save('weapons.json', arms)

# ---------------------------------------------------------------- 裝備
SLOT = ['頭部', '身體', '手部', '腳部', '配件']
gear = []
for m in re.findall(r'G\((\d, "[^)]*)\)', read('Gear.cs')):
    p = [x.strip() for x in m.split(',')]
    v = [num(x) for x in p[3:]] + [0] * 6
    gear.append(dict(id=len(gear), slot=SLOT[int(p[0])], name=p[1].strip('"'), price=num(p[2]), guard=v[0], hp=v[1], melee=v[2], speed=v[3], aim=v[4], reload=v[5]))
assert len(gear) == 16, len(gear)
save('gear.json', gear)

# ---------------------------------------------------------------- 歷史
hist = []
for m in re.finditer(r'^\s+(E|Pact)\((\d+), (\d+), "([^"]*)", S\(([^)]*)\), (.*?)\),?$', read('Chronicle.cs'), re.M):
    hist.append(dict(year=int(m.group(2)), month=int(m.group(3)), name=m.group(4), kind='停戰' if m.group(1) == 'Pact' else '開戰',
                     a=re.findall(r'Fac\.(\w+)', m.group(5)), b=re.findall(r'Fac\.(\w+)', m.group(6))))
assert len(hist) == 21, len(hist)
save('history.json', hist)
# ---------------------------------------------------------------- 地圖
cd = read('ChinaData.cs')
prov = strs(re.search(r'string\[\] Prov = \{([^}]*)\}', cd).group(1))
KIND = dict(Town='城', Fort='關隘', Village='村莊')
sites = []
for n, x, z, k, f, p, h in re.findall(r'^\s+S\("([^"]*)", (-?[\d.]+)f?, (-?[\d.]+)f?, SiteKind\.(\w+), Fac\.(\w+), (\d+)(?:, (\d+))?\)', cd, re.M):
    half = int(h or 0)
    sites.append(dict(id=len(sites), name=n, x=num(x), z=num(z), kind=k, owner=f, province=prov[int(p)], half=half, size=('small' if half < 50 else 'large' if half < 75 else 'huge') if k == 'Town' else ''))
assert len(sites) == 149, len(sites)


def flat(name): return nums(re.search(r'float\[\] ' + name + r' = \{([^}]*)\}', cd).group(1))
def nested(name):
    i = cd.index('float[][] ' + name); j = cd.index('};', i)
    return [pairs(nums(m)) for m in re.findall(r'new float\[\] \{([^}]*)\}', cd[i:j + 2])]


highways = int(re.search(r'Highways = (\d+)', cd).group(1))
br = flat('Bridges'); fn = strs(re.search(r'FieldName = \{([^}]*)\}', cd).group(1)); fd = pairs(flat('Fields'))
save('map.json', dict(unit='公尺；x 向東、z 向北', bounds=dict(minX=-2000, maxX=3400, minZ=-2000, maxZ=2000), sites=sites, coast=pairs(flat('Coast')), islands=nested('Islands'), border=pairs(flat('Border')),
                      rivers=nested('Rivers'), highways=nested('Roads')[:highways], bridges=[dict(x=br[i], z=br[i + 1], yaw=br[i + 2]) for i in range(0, len(br), 3)],
                      battlefields=[dict(name=n, x=p[0], z=p[1]) for n, p in zip(fn, fd)]))

# ---------------------------------------------------------------- Markdown 總表
o = ['# 10 資料表', '', '> 由 `docs/design/make_data.py` 從遊戲原始碼自動產生，請勿手動修改。程式要讀的版本在 `data/` 的 JSON 檔。', '']


def table(title, head, rows, note=''):
    o.extend(['## ' + title, ''])
    if note: o.extend([note, ''])
    o.append('| ' + ' | '.join(head) + ' |'); o.append('|' + ' --- |' * len(head))
    o.extend('| ' + ' | '.join(str(c) for c in r) + ' |' for r in rows); o.append('')


KINDS = ['刀', '長兵器', '長槍械', '手槍']; TIER = ['普通', '精良', '傳奇']
WN = [w['name'] for w in arms]
table('武器', ['編號', '名稱', '類別', '等級', '傷害', '彈丸', '連發', '射程／攻擊距離', '攻擊間隔秒', '散布', '彈匣', '換彈秒', '一刀最多砍幾人', '價錢'],
      [[w['id'], w['name'], KINDS[w['kind']], TIER[w['tier']], round(w['dmg'], 1), w['pellets'] if w['ranged'] else '–', '是' if w['auto'] else '–', w['range'] if w['ranged'] else round(w['reach'], 2), round(w['rate'], 2),
        round(w['spread'], 2) if w['ranged'] else '–', w['mag'] or '–', round(w['reload'], 1) if w['ranged'] else '–', '–' if w['ranged'] else w['sweep'], w['price'] or '不賣'] for w in arms],
      '散布是角度，越小越準。傳奇武器只能從傳奇高手身上取得。')
P = lambda v: f'{v * 100:.0f}%' if v else '–'
table('裝備', ['編號', '部位', '名稱', '價錢', '減傷', '生命', '近戰', '腳程', '準度', '換彈加快'],
      [[g['id'], g['slot'], g['name'], g['price'], P(g['guard']), g['hp'] or '–', P(g['melee']), P(g['speed']), P(g['aim']), P(g['reload'])] for g in gear])
table('勢力兵種特色', ['勢力', '說明', '體力', '傷害', '受傷倍率', '腳程', '散布', '近戰', '騎兵比例', '招募價', '王牌稱號', '最高階'],
      [[f['name'], t['note'], t['hp'], t['damage'], t['damageTaken'], t['speed'], t['spread'], t['melee'], P(t['cavalry']), t['cost'], f['aceName'], ['新兵', '老兵', '精銳', '王牌'][f['topRank']]] for f in factions[:20] for t in [f['traits']]],
      '1 是普通水準。「受傷倍率」和「散布」越小越好。')
table('勢力愛用武器', ['勢力', '士兵武器比例', '當地商人特產'], [[f['name'], '、'.join(f"{WN[a['id']]} {a['share'] * 100:.0f}%" for a in f['traits']['weapons']), '、'.join(WN[i] for i in f['traits']['shopWeapons'])] for f in factions[:20]])
table('首領、將領與傳奇高手', ['勢力', '首領', '帶兵將領', '傳奇高手（虛構）'], [[f['name'], f['ruler'], '、'.join(f['generals']), f['legend']] for f in factions[1:19]])
table('各年代的戰事', ['時間', '戰事', '一方', '另一方', '結果'],
      [[f"民國 {e['year']} 年 {e['month']} 月", e['name'], '、'.join(FAC[x] for x in e['a']), '、'.join(FAC[x] for x in e['b']), '停戰' if e['kind'] == '停戰' else '雙方增兵開打，勝負不定'] for e in hist])
SZ = dict(small='小城', large='省城', huge='超大城'); SZ[''] = '–'
table('149 座據點', ['編號', '名稱', '省', '種類', '大小', '開局勢力', '東西 x', '南北 z'], [[s['id'], s['name'], s['province'], KIND[s['kind']], SZ[s['size']], FAC[s['owner']], s['x'], s['z']] for s in sites], '座標單位是公尺，x 越大越東邊，z 越大越北邊。')
table('野外會戰地點', ['名稱', 'x', 'z'], [[n, *p] for n, p in zip(fn, fd)])
with open(os.path.join(HERE, '10_資料表.md'), 'w', encoding='utf-8', newline='\n') as f: f.write('\n'.join(o))
# ---------------------------------------------------------------- 合併成一個檔案，方便只能傳一個附件的時候用
parts = sorted(x for x in os.listdir(HERE) if re.match(r'\d\d_.*\.md$', x))
text = '\n\n---\n\n'.join(open(os.path.join(HERE, x), encoding='utf-8').read().strip() for x in parts)
text = re.sub(r'\]\((\d\d)_[^)]*\.md\)', lambda m: ']', text)
with open(os.path.join(HERE, '民國亂世_完整設計.md'), 'w', encoding='utf-8', newline='\n') as f: f.write(text + '\n')
print('merged', len(parts), 'files', len(text), 'chars')
print('sites', len(sites), 'highways', highways, 'rivers', len(nested('Rivers')), 'bridges', len(br) // 3, 'fields', len(fd))
for x in sorted(os.listdir(OUT)): print(x, os.path.getsize(os.path.join(OUT, x)))
