# 壕溝的木板牆、踏板：由 build_models.py 載入。露出來的那面朝 -Y，z = 0 是射擊台。
TR_WOOD, TR_WOOD_D, TR_BAG, TR_BAG_D = C("6b5138"), C("4c3a28"), C("8c8260"), C("787050")


@model
def TrenchWall():
    """一段 3.2 公尺的擋土木板，牆頂一排沙包，射擊台邊緣也釘了板子"""
    p = Part("TrenchWall")
    for i in range(4):
        p.box((0, .02, .1 + i * .2), (3.22, .05, .185), TR_WOOD if i % 2 else TR_WOOD_D)
    for x in (-1.4, -.47, .47, 1.4):
        p.box((x, -.05, .38), (.1, .1, .95), TR_WOOD_D)
    for i in range(4):
        p.box((-1.2 + i * .8, .32, .93), (.76, .36, .17), TR_BAG if i % 2 else TR_BAG_D, (0, 0, (i * 37) % 9 - 4))
    p.box((0, -.76, -.25), (3.22, .05, .44), TR_WOOD)
    p.box((0, -.4, .01), (3.22, .66, .04), TR_WOOD_D)
    return [p]


@model
def TrenchFloor():
    """溝底的踏板"""
    p = Part("TrenchFloor")
    for y in (-.32, .32):
        p.box((0, y, .02), (3.22, .08, .08), TR_WOOD_D)
    for i in range(11):
        p.box((-1.5 + i * .3, 0, .08), (.2, .95, .04), TR_WOOD if i % 3 else TR_WOOD_D, (0, 0, (i * 53) % 7 - 3))
    return [p]