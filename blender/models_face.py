# 捏臉用的零件：光頭、髮型、鬍子與女性身形。零件名稱就是骨架關節，遊戲裡會換到玩家身上。
_FACE = ["HeadBald", "TorsoF", "Hair1", "Hair2", "Hair3", "Hair4", "Hair5", "Beard1", "Beard2", "Beard3"]
HUMANS |= set(_FACE)


def scalp(h):
    h.tube([((0, .032, 1.6), .072, .068), ((0, .03, 1.64), .082, .082), ((0, .021, 1.7), .088, .092), ((0, .004, 1.752), .084, .1), ((0, .001, 1.784), .064, .077), ((0, .003, 1.806), .02, .025)], HAIR, 18)


def moustache(h, droop=.014):
    for s in (-1, 1):
        h.tube([((s * .003, -.108, 1.622), .004, .005), ((s * .020, -.104, 1.619), .005, .005), ((s * .038, -.092, 1.619 - droop), .0015, .002)], HAIR, 7)


@model
def HeadBald():
    h, = bones("Head")
    head_mesh(h)
    return [h]


@model
def TorsoF():
    return [human(C("2f3b46"), C("3a332c"), LEATHER, None, None, LEATHER, .22, straps=LEATHER, trim=GOLD, scarf=C("9c2d24"), female=True)[0]]


@model
def Hair1():                                                                     # 短髮
    h, = bones("Head")
    scalp(h)
    return [h]


@model
def Hair2():                                                                     # 分頭
    h, = bones("Head")
    scalp(h)
    h.ball((-.026, -.020, 1.784), (.062, .062, .026), HAIR, 14, 8)
    h.ball((.046, -.018, 1.776), (.038, .058, .023), HAIR, 12, 8)
    h.ball((-.056, -.046, 1.764), (.028, .036, .019), HAIR, 10, 6)
    return [h]


@model
def Hair3():                                                                     # 長辮
    h, = bones("Head")
    scalp(h)
    for i in range(11):
        q = i / 10
        h.ball(((.010 if i % 2 else -.010), .112 + .052 * min(1, q * 2.2), 1.64 - .50 * q), (.026 - .010 * q, .022 - .008 * q, .034), HAIR, 9, 6)
    h.ball((0, .164, 1.115), (.014, .014, .012), RED, 8, 5)
    h.ball((0, .164, 1.085), (.011, .011, .026), HAIR, 8, 5)
    return [h]


@model
def Hair4():                                                                     # 髮髻
    h, = bones("Head")
    scalp(h)
    h.ball((0, .118, 1.70), (.054, .046, .052), HAIR, 14, 9)
    h.cyl((-.085, .122, 1.705), (.085, .122, 1.725), .0045, GOLD, seg=6)
    for s in (-1, 1):
        h.ball((s * .078, -.008, 1.70), (.014, .050, .056), HAIR, 9, 7)
        h.ball((s * .034, -.044, 1.774), (.042, .040, .020), HAIR, 10, 6)
    return [h]


@model
def Hair5():                                                                     # 長髮
    h, = bones("Head")
    scalp(h)
    for i in range(15):
        a = math.radians(-112 + 224 * i / 14)
        sx, cy = math.sin(a), math.cos(a)
        h.tube([((sx * .074, .006 + cy * .078, 1.755), .018, .018), ((sx * .092, .010 + cy * .094, 1.66), .021, .021), ((sx * .100, .022 + cy * .104, 1.54), .019, .019), ((sx * .098, .026 + cy * .108, 1.475), .008, .008)], HAIR, 7)
    for s in (-1, 1):
        h.ball((s * .034, -.042, 1.774), (.042, .042, .020), HAIR, 10, 6)
    return [h]


@model
def Beard1():                                                                    # 八字鬍
    h, = bones("Head")
    moustache(h)
    return [h]


@model
def Beard2():                                                                    # 山羊鬍
    h, = bones("Head")
    moustache(h, .018)
    h.ball((0, -.101, 1.572), (.019, .012, .018), HAIR, 10, 7)
    h.ball((0, -.104, 1.545), (.013, .010, .030), HAIR, 10, 7)
    return [h]


@model
def Beard3():                                                                    # 絡腮鬍
    h, = bones("Head")
    moustache(h, .020)
    for i in range(19):
        a = math.pi * i / 18
        k = abs(math.cos(a))
        h.ball((.064 * math.cos(a), -.004 - .097 * math.sin(a), 1.566 + .075 * k ** 2.2), (.015, .013, .027), HAIR, 8, 6)
    return [h]