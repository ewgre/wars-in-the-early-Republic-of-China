# 中國大地圖新增的六派軍服：魯軍、五省聯軍、湘軍、黔軍、馬家軍、新疆軍
HUMANS |= {"Lu", "Su", "Xiang", "Qian", "Majia", "Xinjiang"}


@model
def Lu():                                                                        # 魯軍：深灰棉軍服、黃銅扣
    return human(C("5c5a50"), C("4a483f"), BLACK, "peaked", C("5c5a50"), LEATHER, .22, puttee=C("38362f"), straps=LEATHER, trim=GOLD, collar=C("7a2a20"))


@model
def Su():                                                                        # 五省聯軍：淺藍灰新式軍服
    return human(C("8a99a5"), C("8a99a5"), LEATHER, "peaked", C("76848f"), LEATHER, .16, puttee=C("d8d2c0"), straps=LEATHER, trim=GOLD)


@model
def Xiang():                                                                     # 湘軍：靛藍短衣、斗笠
    return human(C("3a5164"), C("33465a"), C("8a6f45"), "straw", C("bfa262"), RED, .14, puttee=C("b9ad90"), collar=C("7c2f28"))


@model
def Qian():                                                                      # 黔軍：蠟染深藍布衣、包頭
    return human(C("2e3b5a"), C("2a3044"), C("7a5f3c"), "skull", C("2b3558"), C("8c2f2a"), .26, puttee=C("4c587a"), scarf=C("c9c2ae"))


@model
def Majia():                                                                     # 馬家軍：羊皮黑袍、白帽
    return human(C("2d2c2a"), C("3a342c"), LEATHER, "skull", C("ece6d6"), LEATHER, .42, puttee=C("5a4a36"), straps=LEATHER)


@model
def Xinjiang():                                                                  # 新疆軍：駝色長袍、皮帽
    return human(C("9a7b52"), C("6b5638"), LEATHER, "field", C("5b4028"), C("7c2a22"), .46, puttee=C("6b5638"), straps=LEATHER, collar=C("5b4028"))
