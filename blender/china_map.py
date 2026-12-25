# 產生中國大地圖的資料：海岸、河流、據點、道路、橋、會戰地點。
# 用法：python china_map.py <輸出 ChinaData.cs> [預覽圖 png]
# 座標單位是公尺，x 向東、z 向北，地圖範圍 x -1600～2700、z ±1600。位置照真實地理的相對方位，沿海人口稠密的地方拉開一些。
import math, struct, sys, zlib

K = 1.25                                                                          # 下面的座標都是原始尺寸，輸出時整張地圖放大 K 倍；城鎮大小不變
HALF, X0, X1 = 2000, -2000, 3400
R = {"F": 42, "V": 36}
# 城牆半寬：自古以來的大城最大，偏遠的省城最小
BIG = "北京 南京 西安 洛陽 廣州 成都 武漢 上海 東京 大阪".split()
SMALL = "瑞金 大理 喀什 西寧 涼州 汕頭 大同 南寧 貴陽 銀川 長春 旅順 青島 迪化 合肥 天津 保定 開封 張家口 歸綏 承德 吉林 齊齊哈爾 錦州 揚州 蚌埠 安慶 宜昌 衡陽 常德 柳州 遵義 萬縣 瀘州 漢中 天水 甘州 伊犁 和闐 蒙自 廈門".split()
def half(n): return 90 if n in BIG else 40 if n in SMALL else 60
def rad(s): return half(s[0]) + 32 if s[3] == "T" else R[s[3]]

# 派系代號對應 Nations.cs 的 Fac
P = """
Zhi T 北京 540 840
Zhi T 洛陽 260 224
Zhi F 居庸關 370 1020
Zhi F 虎牢關 430 400
Zhi V 青石村 345 740
Zhi V 白馬寺村 350 44
Feng T 瀋陽 1090 900
Feng T 長春 1190 1170
Feng T 哈爾濱 1290 1415
Feng F 山海關 800 895
Feng V 榆樹屯 985 1075
Feng V 松花屯 1010 1370
Wan T 合肥 530 -75
Lu T 徐州 690 260
Wan T 蚌埠 600 85
Wan V 柳家莊 480 200
Gui T 桂林 70 -900
Gui T 南寧 -150 -1190
Gui F 鎮南關 -390 -1250
Gui V 石橋村 60 -1160
Dian T 昆明 -620 -920
Dian T 大理 -920 -740
Dian F 騰衝 -1130 -900
Dian V 茶花寨 -790 -1130
Jin T 太原 170 645
Jin T 大同 160 930
Jin F 雁門關 -30 800
Jin V 杏花村 130 470
Xibei T 西安 -190 250
Xibei T 蘭州 -520 350
Xibei T 銀川 -290 740
Xibei F 潼關 30 230
Xibei V 沙棗村 -310 500
Chuan T 成都 -560 -240
Chuan T 重慶 -240 -400
Chuan F 劍門關 -420 -20
Chuan F 打箭爐 -820 -330
Chuan V 竹溪村 -740 -430
Chuan V 巴山村 -190 -120
Yue T 廣州 318 -1190
Yue T 汕頭 740 -980
Yue F 虎門 580 -1290
Yue V 荔灣村 157 -1302
Yue V 梅縣村 560 -960
Lu T 濟南 655 522
Lu T 青島 1050 400
Lu F 泰山 850 380
Lu V 梁山屯 470 600
Su T 杭州 900 -375
Su T 福州 880 -735
Su F 仙霞關 740 -510
Su V 富春村 1020 -520
Xiang T 長沙 210 -640
Xiang F 岳陽 150 -420
Xiang V 湘潭村 10 -640
Qian T 貴陽 -260 -720
Qian F 婁山關 -110 -540
Qian V 苗嶺寨 -430 -810
Ma T 西寧 -800 280
Ma T 涼州 -640 590
Ma F 嘉峪關 -930 690
Ma V 湟水村 -1010 420
Xin T 迪化 -1240 1000
Xin T 喀什 -1390 600
Xin F 哈密 -1010 920
Xin V 吐魯番村 -1180 760
Nra T 南京 834 -124
Nra T 上海 1100 -190
Nra T 武漢 290 -185
Nra T 南昌 570 -440
Nra F 鐘山 740 -302
Nra V 河口村 1000 90
Nra V 赤壁村 350 -480
Red T 瑞金 610 -720
Red F 井岡山 430 -650
Red F 延安 -80 540
Red V 梨樹坪 410 -850
Japan T 旅順 1190 640
Japan F 安東 1340 870
Japan V 漁港村 1390 1060
Bandit F 黑風寨 40 -20
Bandit F 野狼窩 640 1090
Bandit F 斷魂谷 -470 -590
Bandit F 亂石崗 -660 50
Bandit F 大漠寨 -600 860
Zhi V 塘沽漁村 775 735
Feng V 葫蘆島漁村 905 825
Lu V 石島漁村 1240 420
Nra V 連雲港漁村 1033 212
Su V 寧波漁村 1083 -407
Su V 泉州漁村 928 -924
Yue V 湛江漁村 60 -1362
Japan T 台北 1455 -745
Japan F 台南 1440 -1035
Japan V 鹿港漁村 1350 -893
Japan V 安平漁村 1354 -1127
Japan T 福岡 1685 -30
Japan F 鹿兒島 1700 -300
Japan V 長崎漁港 1613 -187
Japan F 廣島 1946 90
Japan T 大阪 2145 125
Japan T 東京 2420 300
Japan F 仙台 2425 560
Japan V 橫濱漁港 2398 106
Japan V 新潟漁港 2262 520
Japan V 高知漁港 1990 -150
Japan F 札幌 2440 1170
Japan V 函館漁港 2360 1010
Zhi T 天津 665 690
Zhi T 保定 470 655
Zhi T 開封 540 300
Zhi T 宜昌 105 -160
Zhi F 襄陽 160 60
Xibei T 張家口 260 1100
Jin T 歸綏 -50 1060
Xibei F 包頭 -260 1050
Jin F 娘子關 290 610
Feng T 承德 700 1000
Feng T 吉林 1350 1180
Feng T 齊齊哈爾 1120 1430
Feng T 錦州 945 950
Nra T 揚州 880 178
Lu F 臨沂 905 300
Su T 廈門 800 -860
Su F 延平 750 -700
Wan T 安慶 590 -205
Nra F 九江 440 -470
Xiang T 衡陽 230 -810
Xiang T 常德 20 -480
Gui T 柳州 -100 -920
Yue F 韶關 330 -920
Dian F 曲靖 -470 -900
Dian T 蒙自 -600 -1190
Dian F 麗江 -960 -600
Qian T 遵義 -250 -560
Chuan T 萬縣 -50 -190
Chuan T 瀘州 -390 -550
Chuan F 巴塘 -1050 -330
Xibei T 漢中 -290 80
Xibei T 天水 -530 80
Ma T 甘州 -800 630
Ma F 玉樹 -1080 40
Ma V 敦煌村 -1060 620
Xin T 伊犁 -1380 850
Xin T 和闐 -1330 390
Xin F 塔城 -1260 1110
Japan T 京城 1580 580
Japan F 釜山 1590 430
Japan F 平壤 1540 780
Bandit F 抱犢崮 795 300
Bandit F 魯山寨 225 130
Bandit F 鳳翔寨 -345 185
"""
OLD = 108                                                                         # 前 108 個據點的順序不能動，舊存檔靠它對照；新據點一律加在後面
PROV = {p: n.split() for p, n in {
    "直隸": "北京 居庸關 青石村 塘沽漁村 天津 保定", "河南": "洛陽 虎牢關 白馬寺村 開封 柳家莊 魯山寨", "山西": "太原 大同 雁門關 杏花村 娘子關", "察哈爾": "張家口", "綏遠": "歸綏 包頭", "熱河": "承德 野狼窩",
    "奉天": "瀋陽 山海關 榆樹屯 葫蘆島漁村 錦州 安東", "吉林": "長春 吉林", "黑龍江": "哈爾濱 松花屯 齊齊哈爾", "關東州": "旅順 漁港村", "山東": "濟南 青島 泰山 梁山屯 石島漁村 臨沂 抱犢崮", "江蘇": "南京 上海 鐘山 河口村 連雲港漁村 揚州 徐州",
    "安徽": "合肥 蚌埠 安慶", "浙江": "杭州 仙霞關 富春村 寧波漁村", "福建": "福州 泉州漁村 廈門 延平", "江西": "南昌 瑞金 井岡山 梨樹坪 九江", "湖北": "武漢 赤壁村 宜昌 襄陽 黑風寨", "湖南": "長沙 岳陽 湘潭村 衡陽 常德",
    "廣東": "廣州 汕頭 虎門 荔灣村 梅縣村 湛江漁村 韶關", "廣西": "桂林 南寧 鎮南關 石橋村 柳州", "雲南": "昆明 大理 騰衝 茶花寨 曲靖 蒙自 麗江", "貴州": "貴陽 婁山關 苗嶺寨 遵義", "四川": "成都 重慶 劍門關 竹溪村 巴山村 萬縣 瀘州 斷魂谷",
    "川邊": "打箭爐 巴塘", "陝西": "西安 潼關 延安 漢中 鳳翔寨", "甘肅": "蘭州 涼州 嘉峪關 天水 甘州 敦煌村 亂石崗", "寧夏": "銀川 沙棗村 大漠寨", "青海": "西寧 湟水村 玉樹", "新疆": "迪化 喀什 哈密 吐魯番村 伊犁 和闐 塔城",
    "台灣": "台北 台南 鹿港漁村 安平漁村", "朝鮮": "京城 釜山 平壤", "日本": "福岡 鹿兒島 長崎漁港 廣島 大阪 東京 仙台 橫濱漁港 新潟漁港 高知漁港 札幌 函館漁港"}.items()}
PROVS = list(PROV); prov = {n: PROVS.index(p) for p, l in PROV.items() for n in l}
SITES = [(l.split()[2], float(l.split()[3]), float(l.split()[4]), l.split()[1], l.split()[0]) for l in P.strip().splitlines()]

SITES = [(n, round(x * K), round(z * K), k, f) for n, x, z, k, f in SITES]

# 陸地輪廓（順時針，從西南角沿海岸往北）；地圖外的陸地一直延伸到邊界
COAST = [(-1700, -1700), (-560, -1700), (-560, -1430), (-420, -1385), (-200, -1370), (-60, -1420), (20, -1470), (90, -1430), (120, -1385), (330, -1420), (480, -1400), (640, -1400), (760, -1300), (840, -1130), (930, -1040),
         (1000, -900), (1040, -740), (1130, -600), (1150, -430), (1110, -340), (1230, -270), (1270, -150), (1210, -40), (1160, 90), (1090, 220), (1060, 285), (1190, 300), (1330, 360), (1340, 430), (1220, 480),
         (1060, 520), (950, 520), (850, 590), (810, 680), (850, 760), (960, 780), (1040, 760), (1070, 660), (1080, 560), (1150, 500), (1290, 540), (1330, 660), (1420, 760), (1480, 690), (1470, 560), (1500, 420), (1580, 340), (1680, 400), (1690, 540), (1630, 720), (1600, 860), (1700, 1010), (1820, 1150), (1910, 1300), (1950, 1460), (1980, 1700), (-1700, 1700)]
ISLANDS = {"台灣": [(1400, -640), (1480, -600), (1565, -650), (1580, -800), (1550, -960), (1490, -1120), (1425, -1260), (1370, -1240), (1290, -1130), (1280, -980), (1295, -840), (1335, -710)],
           "海南": [(-10, -1540), (60, -1510), (130, -1530), (110, -1590), (30, -1600)],
           "九州": [(1600, 65), (1690, 95), (1785, 55), (1815, -80), (1800, -230), (1755, -370), (1690, -430), (1625, -365), (1583, -250), (1540, -150), (1555, -30)],
           "本州": [(1860, 80), (1900, 170), (1990, 215), (2090, 285), (2180, 370), (2200, 480), (2230, 590), (2300, 680), (2310, 780), (2360, 870), (2450, 880), (2510, 800), (2530, 640), (2535, 480), (2580, 330), (2550, 190), (2460, 60), (2340, 50), (2270, 0), (2200, -70), (2110, -40), (2030, 10), (1950, 5), (1880, 15)],
           "四國": [(1890, -90), (1990, -70), (2080, -120), (2090, -200), (2010, -215), (1930, -220), (1890, -170)],
           "北海道": [(2290, 1000), (2300, 1100), (2340, 1230), (2420, 1340), (2540, 1260), (2630, 1130), (2540, 1030), (2450, 1010), (2400, 950), (2320, 940)]}
# 民國時期的疆界，只用在地圖著色
BORDER = [(-1480, 480), (-1530, 640), (-1480, 780), (-1400, 900), (-1420, 1040), (-1300, 1200), (-1120, 1290), (-900, 1330), (-700, 1430), (-400, 1400), (-150, 1330), (150, 1300), (420, 1360), (600, 1450), (800, 1400), (900, 1530),
          (1080, 1570), (1230, 1560), (1420, 1500), (1500, 1330), (1470, 1180), (1500, 1010), (1430, 930), (1420, 800), (1330, 660), (1290, 540), (1150, 500), (1080, 560), (1070, 660), (1040, 760), (960, 780), (850, 760), (810, 680), (850, 590),
          (950, 520), (1060, 520), (1220, 480), (1340, 430), (1330, 360), (1190, 300), (1060, 285), (1090, 220), (1160, 90), (1210, -40), (1270, -150), (1230, -270), (1110, -340), (1150, -430), (1130, -600), (1040, -740), (1000, -900), (930, -1040),
          (840, -1130), (760, -1300), (640, -1400), (480, -1400), (330, -1420), (120, -1385), (90, -1430), (20, -1470), (-60, -1420), (-200, -1370), (-420, -1385), (-520, -1300), (-700, -1290), (-880, -1330), (-960, -1180), (-1180, -1090), (-1230, -880),
          (-1150, -650), (-1250, -520), (-1400, -420), (-1480, -200), (-1540, 60), (-1520, 300)]
RIVERS = [("黃河", [(-1130, 130), (-960, 150), (-760, 130), (-600, 200), (-500, 190), (-390, 210), (-370, 420), (-430, 620), (-440, 820), (-330, 910), (-150, 900), (-110, 800), (-130, 660), (-190, 560), (-180, 430), (-60, 390), (60, 340), (140, 390), (300, 390), (330, 480), (480, 500), (580, 400), (740, 400), (770, 480), (830, 570), (850, 640)]),
          ("長江", [(-1100, -100), (-960, -240), (-930, -480), (-780, -560), (-560, -440), (-420, -420), (-340, -220), (-180, -250), (-60, -330), (40, -290), (170, -300), (260, -380), (460, -365), (580, -330), (680, -260), (695, -130), (705, -20), (720, 60), (860, 90), (990, -30), (1130, -20), (1250, -60)]),
          ("珠江", [(-560, -1080), (-330, -1010), (-30, -1050), (190, -1030), (300, -1000), (480, -1010), (520, -1170), (430, -1300), (430, -1420)])]
# 會戰地點的名稱與大概位置；會自動移到附近的空地
FIELDS = [("長辛店", 620, 700), ("南口", 480, 1130), ("四平街", 1000, 1000), ("嫩江橋", 1130, 1300), ("蘭封", 560, 330), ("汀泗橋", 400, -700), ("賀勝橋", 260, -520), ("松坎", -350, -550), ("衡寶", 200, -780), ("惠州", 560, -1080), ("曲靖", -480, -980), ("雪山口", -1000, -550), ("固關", -350, 330), ("大散關", -300, 80), ("五原", -120, 1020), ("星星峽", -820, 850), ("戈壁灘", -1250, 420), ("建甌", 740, -640), ("青松嶺", 270, 760)]

_k = lambda l: [(x * K, z * K) for x, z in l]
COAST, BORDER, ISLANDS = _k(COAST), _k(BORDER), {n: _k(l) for n, l in ISLANDS.items()}
RIVERS = [(n, _k(l)) for n, l in RIVERS]
FIELDS = [(n, x * K, z * K) for n, x, z in FIELDS]


def seg(p, a, b):
    dx, dz = b[0] - a[0], b[1] - a[1]
    t = max(0, min(1, ((p[0] - a[0]) * dx + (p[1] - a[1]) * dz) / (dx * dx + dz * dz)))
    return math.hypot(p[0] - a[0] - dx * t, p[1] - a[1] - dz * t)


def line(p, l, close=False):
    n = len(l)
    return min(seg(p, l[i], l[(i + 1) % n]) for i in range(n if close else n - 1))


def inside(p, poly):
    c = False
    for i in range(len(poly)):
        a, b = poly[i], poly[i - 1]
        if (a[1] > p[1]) != (b[1] > p[1]) and p[0] < (b[0] - a[0]) * (p[1] - a[1]) / (b[1] - a[1]) + a[0]:
            c = not c
    return c


def smooth(l, n=3):                                                               # 切角讓河道和海岸圓滑
    for _ in range(n):
        o = [l[0]]
        for a, b in zip(l, l[1:]):
            o += [(a[0] * .75 + b[0] * .25, a[1] * .75 + b[1] * .25), (a[0] * .25 + b[0] * .75, a[1] * .25 + b[1] * .75)]
        l = o + [l[-1]]
    return l


RIV = [smooth(r) for _, r in RIVERS]
LAND = [COAST, *ISLANDS.values()]
shore = lambda p: max(line(p, l, True) * (1 if inside(p, l) else -1) for l in LAND)
mass = lambda p: next((i for i, l in enumerate(LAND) if inside(p, l)), -1)
riv = lambda p: min(line(p, r) for r in RIV)
def dockside(s):                                                                    # 放大後漁村離海變遠，沿著最近的海岸方向移回碼頭搆得到的距離
    n, x, z, k, f = s
    if k != "V" or not n.endswith(("漁村", "漁港")): return s
    while shore((x, z)) > 60:
        x, z = min(((x + math.cos(a * .1963) * 3, z + math.sin(a * .1963) * 3) for a in range(32)), key=shore)
    return (n, round(x), round(z), k, f)
SITES = [dockside(s) for s in SITES]
def fits(s, others, slack=8):                                                       # 離河、離海、離其他據點都夠遠
    n, x, z, k, f = s; rr = rad(s)
    if abs(z) > HALF - 90 - rr or x < X0 + 90 + rr or x > X1 - 70 - rr: return False
    for o in others:
        if math.hypot(x - o[1], z - o[2]) < rad(o) + rr + (30 if k + o[3] == "TT" else 36 if "T" in k + o[3] else 41) + slack: return False
    return riv((x, z)) >= {"T": rr + 35, "F": 85, "V": 78}[k] + slack and shore((x, z)) >= rr + 10 + slack and mass((x, z)) == mass(s[1:3])
def settle(s, others):                                                              # 新據點從理想位置往外找最近的空位
    for r in range(0, 260, 5):
        for a in range(max(1, r // 4)):
            t = 6.2832 * a / max(1, r // 4); p = (s[0], round(s[1] + math.cos(t) * r), round(s[2] + math.sin(t) * r), s[3], s[4])
            if fits(p, others):
                if r > 60: print(f"  {s[0]} 移了 {r}")
                return p
    print("  放不下", s[0]); return s
for i in range(OLD, len(SITES)): SITES[i] = settle(SITES[i], SITES[:i])
_ns = {}
def near_sea(p):                                                                    # 100 公尺一格先粗略判斷
    c = (round(p[0] / 100), round(p[1] / 100))
    if c not in _ns: _ns[c] = shore((c[0] * 100, c[1] * 100)) < 105
    return _ns[c]


bad = []
for i, (n, x, z, k, f) in enumerate(SITES):
    rr = rad((n, x, z, k, f)); need = {"T": rr + 35, "F": 85, "V": 78}[k]
    if riv((x, z)) < need: bad.append(f"{n} 離河 {riv((x, z)):.0f} < {need}")
    if k == "V" and n.endswith(("漁村", "漁港")) and not 46 <= shore((x, z)) <= 72: bad.append(f"{n} 碼頭離海 {shore((x, z)):.0f}")
    if shore((x, z)) < rr + 10: bad.append(f"{n} 離海 {shore((x, z)):.0f}")
    if abs(z) > HALF - 90 - rr or x < X0 + 90 + rr or x > X1 - 70 - rr: bad.append(f"{n} 太靠邊界")
    for o in SITES[:i]:
        m, a, b, q, _ = o
        d, w = math.hypot(x - a, z - b), rad(o) + rr + (30 if k + q == "TT" else 36 if "T" in k + q else 41)
        if d < w: bad.append(f"{n}-{m} 相距 {d:.0f} < {w}")

# ------------------------------------------------------------ 道路：相鄰據點互通


def cross(a, b, c, d):
    r, s = (b[0] - a[0], b[1] - a[1]), (d[0] - c[0], d[1] - c[1])
    q = r[0] * s[1] - r[1] * s[0]
    if abs(q) < 1e-9: return None
    t = ((c[0] - a[0]) * s[1] - (c[1] - a[1]) * s[0]) / q
    u = ((c[0] - a[0]) * r[1] - (c[1] - a[1]) * r[0]) / q
    return (t, (a[0] + r[0] * t, a[1] + r[1] * t), s) if 0 <= t <= 1 and 0 <= u < 1 else None


def attach(s, to):
    """從據點往某個方向出去的路。縣城只有北、東、西三座門，往南要從側門繞出去。"""
    n, x, z, k, f = s
    if k != "T": return [(x, z)]
    dx, dz, h = to[0] - x, to[1] - z, half(n)
    if dz > abs(dx) * 1.1: return [(x, z + h), (x, z + h + 36)]
    e = 1 if dx >= 0 else -1
    if -dz > abs(dx) * .9: return [(x + e * h, z), (x + e * (h + 28), z), (x + e * (h + 44), z - 34), (x + e * (h + 36), z - h - 36)]
    return [(x + e * h, z), (x + e * (h + 36), z)]


def build(i, j):
    """兩個據點之間的路；穿過別的據點、入海或不能架橋時回傳 None。"""
    A, B = SITES[i], SITES[j]
    a, b = attach(A, B[1:3]), attach(B, A[1:3])
    p, q = a[-1], b[-1]
    pts, br, hits = [p], [], []
    for r in RIV:
        for c, d in zip(r, r[1:]):
            h = cross(p, q, c, d)
            if h: hits.append(h)
    hits.sort(key=lambda h: h[0])
    if len(hits) > 2: return None
    L = math.hypot(q[0] - p[0], q[1] - p[1])
    u = ((q[0] - p[0]) / L, (q[1] - p[1]) / L)
    for t, c, s in hits:
        m = math.hypot(*s)
        n = (-s[1] / m, s[0] / m)
        if n[0] * u[0] + n[1] * u[1] < 0: n = (-n[0], -n[1])
        if n[0] * u[0] + n[1] * u[1] < .5: return None
        for g in (-34, 34):
            w = (c[0] + n[0] * g, c[1] + n[1] * g)
            if riv(w) < 27: return None
            pts.append(w)
        br.append((c[0], c[1], math.degrees(math.atan2(n[0], n[1]))))
    pts.append(q)
    if len(br) == 2 and math.hypot(br[0][0] - br[1][0], br[0][1] - br[1][1]) < 90: return None
    full = a + pts[1:-1] + b[::-1]
    for c, d in zip(pts, pts[1:]):
        m = max(1, int(math.hypot(d[0] - c[0], d[1] - c[1]) / 10))
        for e in range(m + 1):
            w = (c[0] + (d[0] - c[0]) * e / m, c[1] + (d[1] - c[1]) * e / m)
            if riv(w) < 24 and all(math.hypot(w[0] - x, w[1] - z) > 36 for x, z, _ in br): return None
            for k, s in enumerate(SITES):
                if k in (i, j):
                    if s[3] == "T" and max(abs(w[0] - s[1]), abs(w[1] - s[2])) < half(s[0]) + 6: return None
                elif math.hypot(w[0] - s[1], w[1] - s[2]) < rad(s) + 14: return None
            if near_sea(w) and shore(w) < 30: return None
    return full, br, sum(math.hypot(d[0] - c[0], d[1] - c[1]) for c, d in zip(full, full[1:]))


N = len(SITES)
cand = []
for i in range(N):
    for j in range(i + 1, N):
        d = math.hypot(SITES[i][1] - SITES[j][1], SITES[i][2] - SITES[j][2])
        if d > 620 * K or mass(SITES[i][1:3]) != mass(SITES[j][1:3]): continue
        b = build(i, j)
        if b: cand.append((b[2], i, j, b[0], b[1]))
cand.sort(key=lambda c: c[0])
par = list(range(N))
def root(a):
    while par[a] != a: a = par[a]
    return a
used, deg = [], [0] * N
adj = [dict() for _ in range(N)]
def route(a, b):                                                                  # 目前路網上的最短距離
    dist, todo = {a: 0}, [a]
    while todo:
        u = min(todo, key=dist.get); todo.remove(u)
        if u == b: return dist[u]
        for v, w in adj[u].items():
            if dist[u] + w < dist.get(v, 1e9):
                if v not in dist: todo.append(v)
                dist[v] = dist[u] + w
    return 1e9
def meets(p, q):
    for a, b in zip(p, p[1:]):
        for c, d in zip(q, q[1:]):
            h = cross(a, b, c, d)
            if h and all(math.hypot(h[1][0] - s[1], h[1][1] - s[2]) > rad(s) + 20 for s in SITES): return True
    return False
def add(c):
    used.append(c); deg[c[1]] += 1; deg[c[2]] += 1; adj[c[1]][c[2]] = adj[c[2]][c[1]] = c[0]
for c in cand:                                                                    # 先連成一張網，再補上能少繞路的近路
    a, b = root(c[1]), root(c[2])
    if a != b and not any(meets(c[3], u[3]) for u in used): par[a] = b; add(c)
for c in cand:
    if c in used or route(c[1], c[2]) < c[0] * 1.75: continue
    lim = {"T": 6, "F": 4, "V": 3}
    if deg[c[1]] >= lim[SITES[c[1]][3]] or deg[c[2]] >= lim[SITES[c[2]][3]] or any(meets(c[3], u[3]) for u in used): continue
    add(c)
groups = {}
for i in range(N): groups.setdefault(root(i), []).append(SITES[i][0])
if len(groups) > len({mass(s[1:3]) for s in SITES}): bad.append("路網沒有全部相連：" + " / ".join(",".join(g) for g in sorted(groups.values(), key=len)[:-1]))

roads = [u[3] for u in used]
bridges = [b for u in used for b in u[4]]
for n, x, z, k, f in SITES:                                                       # 縣城裡的十字大街
    if k == "T": h = half(n); roads += [[(x - h, z), (x + h, z)], [(x, z - h + 22), (x, z + h)]]

fields = []
for n, x, z in FIELDS:
    best = None
    for a in range(0, 24):
        for r in range(0, 260, 10):
            p = (x + math.cos(a * .2618) * r, z + math.sin(a * .2618) * r)
            if best and r >= best[0]: break
            if shore(p) < 120 or riv(p) < 100 or max(map(abs, p)) > 1420 * K or any(math.hypot(p[0] - s[1], p[1] - s[2]) < rad(s) + 72 for s in SITES) or any(math.hypot(p[0] - f[1], p[1] - f[2]) < 230 for f in fields): continue
            best = (r, p)
    if best: fields.append((n, *best[1]))
    else: bad.append("會戰地點放不下：" + n)

print("據點", N, {k: sum(s[3] == k for s in SITES) for k in "TFV"}, "道路", len(used), f"共 {sum(u[0] for u in used):.0f} 公尺", "橋", len(bridges), "會戰地點", len(fields))
print("\n".join(bad) if bad else "檢查通過")

# ------------------------------------------------------------ 輸出
v = lambda l: ", ".join(f"{a:.0f}, {b:.0f}" for a, b in l)
kind = {"T": "Town", "F": "Fort", "V": "Village"}
o = ["// 由 blender/china_map.py 產生，不要手動修改。", "using UnityEngine;", "", "/// <summary>中國大地圖的資料：據點、海岸、河流、道路、橋、會戰地點。</summary>", "public static class ChinaData", "{",
     "    public struct Place { public string name; public float x, z, half; public SiteKind kind; public Fac fac; public int prov; }",
     "    static Place S(string n, float x, float z, SiteKind k, Fac f, int prov, float half = 0) => new Place { name = n, x = x, z = z, kind = k, fac = f, half = half, prov = prov };", "    /// <summary>省份；Place.prov 是這裡的編號。</summary>", "    public static readonly string[] Prov = { " + ", ".join(f'"{p}"' for p in PROVS) + " };", '    /// <summary>改成鋼筋混凝土碉堡的據點：關隘、要塞、江防與日軍據點。</summary>', '    public static readonly System.Collections.Generic.HashSet<string> Pill = new System.Collections.Generic.HashSet<string> { "雁門關", "娘子關", "九江", "鐘山", "山海關", "潼關", "虎門", "岳陽", "安東", "釜山", "平壤", "台南" };', "    public static readonly Place[] Places =", "    {"]
o += [f'        S("{n}", {x:.0f}, {z:.0f}, SiteKind.{kind[k]}, Fac.{f}, {prov[n]}{", " + str(half(n)) if k == "T" else ""}),' for n, x, z, k, f in SITES] + ["    };"]
o += [f"    public static readonly float[] Coast = {{ {v(COAST)} }};", f"    public static readonly float[][] Islands = {{ {', '.join('new float[] { ' + v(i) + ' }' for i in ISLANDS.values())} }};", f"    public static readonly float[] Border = {{ {v(BORDER)} }};"]
o += ["    public static readonly float[][] Rivers =", "    {"] + [f"        new float[] {{ {v(r)} }}," for r in RIV] + ["    };"]
o += [f"    /// <summary>前 {len(used)} 條是城外的公路，其餘是縣城裡的大街。</summary>", f"    public const int Highways = {len(used)};", "    public static readonly float[][] Roads =", "    {"] + [f"        new float[] {{ {v(r)} }}," for r in roads] + ["    };"]
o += ["    /// <summary>x, z, 方向</summary>", "    public static readonly float[] Bridges = { " + ", ".join(f"{a:.1f}f, {b:.1f}f, {c:.1f}f" for a, b, c in bridges) + " };"]
o += ["    public static readonly string[] FieldName = { " + ", ".join(f'"{f[0]}"' for f in fields) + " };", f"    public static readonly float[] Fields = {{ {v([f[1:] for f in fields])} }};", "}", ""]
if not bad or "--force" in sys.argv: open(sys.argv[1], "w", encoding="utf-8", newline="\n").write("\n".join(o)); print("已寫入", sys.argv[1])

if len(sys.argv) > 2 and sys.argv[2].endswith(".png"):
    W, WW = 800, 800 * (X1 - X0) // (2 * HALF)
    px = bytearray(W * WW * 3)
    def put(x, z, c, r=0):
        i, j = int((x - X0) / (2 * HALF) * W), int((HALF - z) / (2 * HALF) * W)
        for a in range(i - r, i + r + 1):
            for b in range(j - r, j + r + 1):
                if 0 <= a < WW and 0 <= b < W: px[(b * WW + a) * 3:(b * WW + a) * 3 + 3] = bytes(c)
    def spans(poly, z):
        xs = sorted((b[0] - a[0]) * (z - a[1]) / (b[1] - a[1]) + a[0] for a, b in zip(poly, poly[1:] + poly[:1]) if (a[1] > z) != (b[1] > z))
        return list(zip(xs[::2], xs[1::2]))
    for j in range(W):
        z = HALF - (j + .5) * 2 * HALF / W
        sp = [spans(p, z) for p in [COAST, BORDER, *ISLANDS.values()]]
        for i in range(WW):
            x = (i + .5) * 2 * HALF / W + X0
            c = [any(a <= x <= b for a, b in s) for s in sp]
            px[(j * WW + i) * 3:(j * WW + i) * 3 + 3] = bytes((196, 205, 150) if c[1] else (222, 218, 205) if c[0] or any(c[2:]) else (140, 180, 205))
    def draw(l, c, r):
        for a, b in zip(l, l[1:]):
            m = int(math.hypot(b[0] - a[0], b[1] - a[1]) / 3) + 1
            for k in range(m + 1): put(a[0] + (b[0] - a[0]) * k / m, a[1] + (b[1] - a[1]) * k / m, c, r)
    for r in RIV: draw(r, (60, 110, 190), 2)
    for r in roads: draw(r, (120, 85, 50), 0)
    for x, z, _ in bridges: put(x, z, (255, 255, 255), 2)
    for f in fields: put(f[1], f[2], (30, 120, 30), 4)
    col = {}
    for n, x, z, k, f in SITES:
        h = list(dict.fromkeys(s[4] for s in SITES)).index(f) * 47 % 360 / 60
        q = 1 - abs(h % 2 - 1); c = [(1, q, 0), (q, 1, 0), (0, 1, q), (0, q, 1), (q, 0, 1), (1, 0, q)][int(h)]
        put(x, z, (0, 0, 0), {"T": 7, "F": 5, "V": 3}[k]); put(x, z, tuple(int(e * 220) for e in c), {"T": 6, "F": 4, "V": 2}[k])
    raw = b"".join(b"\0" + bytes(px[j * WW * 3:(j + 1) * WW * 3]) for j in range(W))
    ch = lambda t, d: struct.pack(">I", len(d)) + t + d + struct.pack(">I", zlib.crc32(t + d))
    open(sys.argv[2], "wb").write(b"\x89PNG\r\n\x1a\n" + ch(b"IHDR", struct.pack(">IIBBBBB", WW, W, 8, 2, 0, 0, 0)) + ch(b"IDAT", zlib.compress(raw, 6)) + ch(b"IEND", b""))
