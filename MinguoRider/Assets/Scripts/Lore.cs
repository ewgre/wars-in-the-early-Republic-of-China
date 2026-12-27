using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>世界知識：你和各國的好感、各國關係圖、人物關係圖、兵種升級圖。</summary>
public static class Lore
{
    public enum Bond { 盟友, 部屬, 宿敵, 倒戈, 親族 }
    public struct Link { public int a, b; public Bond k; public string t; }
    static Link L(Fac a, Fac b, Bond k, string t) => new Link { a = (int)a, b = (int)b, k = k, t = t };
    /// <summary>各派首領之間的恩怨，依史實簡化。</summary>
    public static readonly Link[] Rulers =
    {
        L(Fac.Zhi, Fac.Feng, Bond.宿敵, "兩次直奉戰爭的對手，後來又聯手對付馮玉祥"), L(Fac.Zhi, Fac.Wan, Bond.宿敵, "直皖戰爭中吳佩孚擊敗段祺瑞"), L(Fac.Zhi, Fac.Xibei, Bond.倒戈, "馮玉祥原是直系，發動北京政變倒戈"),
        L(Fac.Zhi, Fac.Su, Bond.盟友, "孫傳芳出身直系"), L(Fac.Zhi, Fac.Nra, Bond.宿敵, "北伐軍在汀泗橋、賀勝橋擊敗吳佩孚"), L(Fac.Zhi, Fac.Xiang, Bond.盟友, "趙恆惕依附吳佩孚"),
        L(Fac.Feng, Fac.Lu, Bond.部屬, "張宗昌是張作霖的部將"), L(Fac.Feng, Fac.Su, Bond.盟友, "先打過仗，後來一起組成安國軍"), L(Fac.Feng, Fac.Xibei, Bond.宿敵, "先合作推翻直系，隨即翻臉開戰"), L(Fac.Feng, Fac.Jin, Bond.宿敵, "晉奉戰爭的對手"), L(Fac.Feng, Fac.Wan, Bond.盟友, "反直三角同盟"), L(Fac.Feng, Fac.Japan, Bond.盟友, "靠日本撐腰，又處處提防"),
        L(Fac.Wan, Fac.Japan, Bond.盟友, "西原借款：向日本借錢擴軍"), L(Fac.Jin, Fac.Xibei, Bond.盟友, "時戰時和，後來聯手反蔣"), L(Fac.Jin, Fac.Nra, Bond.盟友, "閻錫山響應北伐，後來在中原大戰翻臉"), L(Fac.Xibei, Fac.Nra, Bond.盟友, "馮玉祥與蔣中正結拜，後來在中原大戰翻臉"), L(Fac.Xibei, Fac.Ma, Bond.部屬, "馬家軍一度歸附西北軍"),
        L(Fac.Gui, Fac.Nra, Bond.盟友, "李宗仁與蔣中正結拜，後來爆發蔣桂戰爭"), L(Fac.Gui, Fac.Dian, Bond.宿敵, "滇桂戰爭：唐繼堯進攻廣西失敗"), L(Fac.Gui, Fac.Yue, Bond.盟友, "兩廣聯手反蔣"), L(Fac.Yue, Fac.Nra, Bond.盟友, "陳濟棠名義上聽南京號令，後來反蔣"),
        L(Fac.Su, Fac.Nra, Bond.宿敵, "龍潭之戰，孫傳芳敗給北伐軍"), L(Fac.Lu, Fac.Su, Bond.盟友, "先爭奪江蘇，後來同屬安國軍"), L(Fac.Lu, Fac.Nra, Bond.宿敵, "北伐軍攻入山東，張宗昌敗走"), L(Fac.Dian, Fac.Qian, Bond.宿敵, "滇軍長年插手貴州，周西成死於滇黔之戰"), L(Fac.Chuan, Fac.Nra, Bond.盟友, "劉湘易幟，接受國民政府番號"),
        L(Fac.Nra, Fac.Red, Bond.宿敵, "第一次國共合作破裂後兵戎相見"), L(Fac.Xiang, Fac.Red, Bond.宿敵, "湘軍多次圍攻井岡山"), L(Fac.Yue, Fac.Red, Bond.宿敵, "粵軍參與圍攻江西"), L(Fac.Nra, Fac.Japan, Bond.宿敵, "濟南慘案後兩國關係惡化"), L(Fac.Red, Fac.Japan, Bond.宿敵, "主張抗日")
    };
    static readonly Link none = new Link();
    /// <summary>每一派兩位將領和首領的關係。</summary>
    public static readonly (Bond, string)[][] Lords =
    {
        new[] { (Bond.部屬, "吳佩孚的得力部將，後來不聽調度"), (Bond.部屬, "一直跟著吳佩孚的老部下") }, new[] { (Bond.倒戈, "起兵反奉，要張作霖下野，兵敗身亡"), (Bond.部屬, "張作霖的首席智囊") },
        new[] { (Bond.部屬, "段祺瑞最信任的心腹「小徐」"), (Bond.部屬, "皖系在安徽的支柱") }, new[] { (Bond.盟友, "人稱「李白」，一輩子的搭檔"), (Bond.盟友, "三人並稱新桂系三巨頭") },
        new[] { (Bond.倒戈, "發動二六政變，逼唐繼堯下台"), (Bond.倒戈, "和龍雲一起逼宮，後來兩人又開戰") }, new[] { (Bond.部屬, "晉軍宿將"), (Bond.部屬, "守涿州三個月，一戰成名") },
        new[] { (Bond.部屬, "西北軍元老，馮玉祥最信任的人"), (Bond.部屬, "把溥儀請出紫禁城的人") }, new[] { (Bond.宿敵, "同為川軍，彼此打了好幾年"), (Bond.親族, "劉湘的堂叔，年紀反而比他小，叔侄爭川") },
        new[] { (Bond.倒戈, "後來投向南京，迫使陳濟棠下台"), (Bond.部屬, "陳濟棠手下的軍長") }, new[] { (Bond.盟友, "結拜弟兄，一起打天下"), (Bond.部屬, "渤海艦隊司令，後來被張宗昌的人殺害") },
        new[] { (Bond.部屬, "孫傳芳的主力，鎮守江西"), (Bond.部屬, "鎮守福建") }, new[] { (Bond.倒戈, "逼走趙恆惕，投向北伐軍"), (Bond.部屬, "擁護趙恆惕，和唐生智開戰") },
        new[] { (Bond.部屬, "後來主持貴州"), (Bond.親族, "周西成的表弟，接他的位子") }, new[] { (Bond.親族, "馬麒的兒子，後來人稱「西北王」"), (Bond.親族, "同屬馬家，主要在寧夏帶兵") },
        new[] { (Bond.部屬, "楊增新死後接掌新疆"), (Bond.倒戈, "發動七七政變刺殺楊增新") }, new[] { (Bond.部屬, "黃埔軍校的總教官"), (Bond.部屬, "蔣中正手下的名將") },
        new[] { (Bond.盟友, "在井岡山會師的戰友"), (Bond.盟友, "兩把菜刀鬧革命，南昌起義的戰友") }, new[] { (Bond.部屬, "虛構人物"), (Bond.部屬, "虛構人物") }
    };
    public static string Short(string s) { foreach (var p in new[] { "大帥", "督軍", "總司令", "聯帥", "省長", "鎮守使", "司令官" }) if (s.StartsWith(p)) return s.Substring(p.Length); return s; }
    public static Color Tone(Bond k) => k == Bond.盟友 ? new Color(.4f, .85f, .5f) : k == Bond.部屬 ? new Color(.95f, .8f, .4f) : k == Bond.宿敵 ? new Color(.95f, .32f, .26f) : k == Bond.倒戈 ? new Color(1, .58f, .2f) : new Color(.55f, .75f, 1);
}

public partial class HUD
{
    bool loreOn; int lorePage, loreSel = 1; static readonly string[] LoreTab = { "各國好感", "各國關係圖", "人物關係圖", "兵種升級圖" };
    public static bool LoreOpen => I && I.loreOn;
    public static void OpenLore(int page = 0, int sel = -1) { Shut(); I.loreOn = true; I.lorePage = page; if (sel >= 0) I.loreSel = sel; else I.loreSel = Mathf.Max(1, (int)Game.I.allegiance); }

    void Stroke(Vector2 a, Vector2 b, float w, Color c, bool dash = false)
    {
        var d = b - a; float len = d.magnitude; if (len < 1) return; var m = GUI.matrix; GUI.matrix = m * Matrix4x4.TRS(a, Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg), Vector3.one);
        if (dash) for (float x = 0; x < len; x += 18) Box(x, -w / 2, Mathf.Min(10, len - x), w, c); else Box(0, -w / 2, len, w, c); GUI.matrix = m;
    }
    bool Hit(float x, float y, float w, float h) => GUI.Button(new Rect(x, y, w, h), GUIContent.none, GUIStyle.none);
    static Color RelTone(float r) => r < 0 ? Color.Lerp(new Color(.8f, .75f, .6f), new Color(.92f, .25f, .2f), -r / 60) : Color.Lerp(new Color(.8f, .75f, .6f), new Color(.35f, .85f, .45f), r / 60);
    static string RelWord(float r) => r <= -40 ? "仇恨" : r <= -20 ? "敵視" : r < 15 ? "普通" : r < Game.FriendRel ? "友善" : r < 75 ? "信任" : "至交";
    /// <summary>自己（0）和各派之間、各派彼此之間目前的關係。</summary>
    static int Tie(Game g, int a, int b)      // 1 交戰 2 效力 3 友好 0 沒有
    {
        if (a > b) { int q = a; a = b; b = q; } if (a > 0 && (g.defeated[a] || g.defeated[b]) || a == 0 && g.defeated[b]) return 0;
        if (a == 0) return g.allegiance == (Fac)b ? 2 : Game.AtWar(Fac.Player, (Fac)b) ? 1 : g.rel[b] >= Game.FriendRel ? 3 : 0;
        if (Game.AtWar((Fac)a, (Fac)b)) return 1; return b == (int)Fac.Japan && (a == (int)Fac.Feng || a == (int)Fac.Wan) || a == (int)Fac.Nra && b == (int)Fac.Red || g.Allied((Fac)a, (Fac)b) ? 3 : 0;
    }
    static readonly Color WarC = new Color(.95f, .28f, .22f), PalC = new Color(.4f, .85f, .5f), OwnC = new Color(1, .8f, .35f);

    void LorePanel(Game g)
    {
        float x0 = W / 2 - 830, y0 = 40; Box(0, 0, W, H, new Color(0, 0, 0, .55f)); Box(x0, y0, 1660, 1000, new Color(Ink.r, Ink.g, Ink.b, .97f)); Box(x0, y0, 6, 1000, Red); Label(x0 + 40, y0 + 14, 400, 60, "世界知識", big, Gold);
        for (int i = 0; i < LoreTab.Length; i++) { float x = x0 + 330 + i * 212; if (GUI.Button(new Rect(x, y0 + 22, 200, 46), LoreTab[i], btn)) lorePage = i; if (lorePage == i) Box(x, y0 + 68, 200, 4, Gold); }
        if (GUI.Button(new Rect(x0 + 1500, y0 + 22, 130, 46), "返回", btn)) { g.Codex(); return; }
        if (lorePage == 0) LoreRel(g, x0 + 40, y0 + 100); else if (lorePage == 1) LoreNations(g, x0, y0 + 84); else if (lorePage == 2) LorePeople(g, x0, y0 + 84); else LoreTroops(g, x0 + 40, y0 + 96);
        big.fontSize = 44; big.alignment = TextAnchor.MiddleLeft; center.fontSize = 22; txt.alignment = TextAnchor.UpperLeft;
    }

    // ------------------------------------------------------------ 1 好感
    void LoreRel(Game g, float x0, float y0)
    {
        Label(x0, y0 - 4, 1580, 30, $"綠色是友好，紅色是敵視。到 {Game.FriendRel}（金線）可以投靠他們當領主。點一列可以宣戰、和解或投靠。", small, Paper);
        for (int k = 1; k <= (int)Fac.Japan; k++)
        {
            int c = (k - 1) / 9, r = (k - 1) % 9; float x = x0 + c * 800, y = y0 + 34 + r * 94, v = Mathf.Clamp(g.rel[k], -100, 100); bool gone = g.defeated[k]; var f = (Fac)k;
            Box(x, y, 780, 86, new Color(1, 1, 1, Event.current.mousePosition.x > x && Event.current.mousePosition.x < x + 780 && Event.current.mousePosition.y > y && Event.current.mousePosition.y < y + 86 ? .1f : .045f)); DrawBadge(k, x + 44, y + 43, 58, gone ? .35f : 1);
            Label(x + 86, y + 8, 200, 32, Factions.Name[k], txt, gone ? new Color(1, 1, 1, .4f) : Gold); Label(x + 86, y + 44, 230, 28, Lore.Short(Factions.Nations[k - 1].ruler) + $"　據點 {World.Sites.Count(s => s.Capturable && s.owner == f)}", small, Paper);
            float bx = x + 330, bw = 300, by = y + 48; Box(bx - 2, by - 2, bw + 4, 18, Ink); Box(bx, by, bw, 14, new Color(1, 1, 1, .12f)); float mid = bx + bw / 2, len = v / 100 * bw / 2; Box(len < 0 ? mid + len : mid, by, Mathf.Abs(len), 14, RelTone(v)); Box(mid - 1, by - 4, 2, 22, Paper); Box(mid + Game.FriendRel / 100f * bw / 2 - 1, by - 4, 3, 22, Gold);
            string st = gone ? Game.Gone(k) : g.allegiance == f ? g.vassal ? "你的主公" : "你在此從軍" : Game.AtWar(Fac.Player, f) ? "交戰中" : g.CanSwear(f) ? "可以投靠" : "和平"; Label(bx, y + 10, 300, 30, $"{RelWord(v)}　{v:+0;-0;0}", txt, RelTone(v)); Label(x + 648, y + 28, 130, 30, st, small, gone ? new Color(1, 1, 1, .4f) : st == "交戰中" ? WarC : st == "和平" ? Paper : PalC);
            if (!gone && Hit(x, y, 780, 86)) { g.OpenFaction(f); return; }
        }
    }

    // ------------------------------------------------------------ 2 各國關係
    static Vector2 Ring(Vector2 c, float r, int k) { float a = (k - 1) * Mathf.PI * 2 / 18 - Mathf.PI / 2; return c + new Vector2(Mathf.Cos(a) * r * 1.12f, Mathf.Sin(a) * r); }

    void LoreNations(Game g, float x0, float y0)
    {
        var c = new Vector2(x0 + 560, y0 + 452); const float R = 375; Vector2 At(int k) => k == 0 ? c : Ring(c, R, k); int sel = loreSel;
        for (int pass = 0; pass < 2; pass++) for (int a = 0; a <= (int)Fac.Japan; a++) for (int b = a + 1; b <= (int)Fac.Japan; b++)
                { int t = Tie(g, a, b); bool on = a == sel || b == sel; if (t == 0 || on != (pass == 1)) continue; var k = t == 1 ? WarC : t == 2 ? OwnC : PalC; k.a = on ? .95f : .13f; Stroke(At(a), At(b), on ? 4 : 2, k, t == 3); }
        for (int k = 0; k <= (int)Fac.Japan; k++)
        {
            var q = At(k); bool gone = k > 0 && g.defeated[k], lit = k == sel || Tie(g, k, sel) != 0; if (k == sel) Box(q.x - 38, q.y - 40, 76, 76, new Color(1, .83f, .47f, .35f)); DrawBadge(k, q.x, q.y, k == sel ? 64 : 52, gone ? .25f : lit ? 1 : .6f);
            center.fontSize = 18; Label(q.x - 90, q.y + 28, 180, 26, Factions.Name[k], center, k == sel ? Gold : gone ? new Color(1, 1, 1, .35f) : Paper); if (Hit(q.x - 40, q.y - 40, 80, 96)) loreSel = k;
        }
        center.fontSize = 22; float x = x0 + 1130, y = y0 + 14; Label(x, y, 480, 56, Factions.Name[sel], big, Gold); y += 60;
        string Names2(int t) { var l = Enumerable.Range(0, (int)Fac.Japan + 1).Where(k => k != sel && Tie(g, sel, k) == t).Select(k => Factions.Name[k]).ToList(); return l.Count > 0 ? string.Join("、", l) : "沒有"; }
        void Para(string head, string body2, Color k) { Label(x, y, 480, 30, head, txt, k); y += 32; float h = txt.CalcHeight(new GUIContent(body2), 480); Label(x, y, 480, h + 4, body2, txt, Paper); y += h + 16; }
        if (sel > 0) Para("首領", Factions.Nations[sel - 1].ruler + (g.defeated[sel] ? $"（{Game.Gone(sel)}）" : ""), Gold); Para("據點", $"{World.Sites.Count(s => s.Capturable && (int)s.owner == sel)} 座城與關隘", Gold);
        Para("交戰中", Names2(1), WarC); Para(sel == 0 ? "友好" : "友好、合作", Names2(3), PalC); if (Names2(2) != "沒有") Para(sel == 0 ? "你效力的一派" : "為他們效力", Names2(2), OwnC);
        if (sel > 0) { Para("對你的好感", $"{RelWord(g.rel[sel])}　{g.rel[sel]:+0;-0;0}", RelTone(g.rel[sel])); Para("軍隊特色", Trait.Of((Fac)sel).note + "\n" + EraText(sel), Gold); }
        float ly = y0 + 860; Stroke(new Vector2(x, ly), new Vector2(x + 50, ly), 4, WarC); Label(x + 60, ly - 13, 90, 28, "交戰", small, Paper); Stroke(new Vector2(x + 140, ly), new Vector2(x + 190, ly), 4, PalC, true); Label(x + 200, ly - 13, 90, 28, "友好", small, Paper); Stroke(new Vector2(x + 280, ly), new Vector2(x + 330, ly), 4, OwnC); Label(x + 340, ly - 13, 120, 28, "效力", small, Paper);
        Label(x0 + 40, y0 + 872, 1000, 28, "點一個徽章，看它和誰打仗、和誰友好。戰局會隨時間改變。", small, new Color(1, 1, 1, .65f));
    }

    // ------------------------------------------------------------ 3 人物
    void Card(float cx, float cy, float w, string name, string sub, Color k, float a = 1) { Box(cx - w / 2, cy - 27, w, 54, new Color(.2f, .16f, .12f, a)); Box(cx - w / 2, cy - 27, w, 4, new Color(k.r, k.g, k.b, a)); center.fontSize = 20; Label(cx - w / 2, cy - 25, w, 30, name, center, new Color(Paper.r, Paper.g, Paper.b, a)); center.fontSize = 15; Label(cx - w / 2, cy + 1, w, 24, sub, center, new Color(k.r * .5f + .5f, k.g * .5f + .5f, k.b * .5f + .5f, a)); center.fontSize = 22; }

    void LorePeople(Game g, float x0, float y0)
    {
        var c = new Vector2(x0 + 500, y0 + 448); const float R = 385; Vector2 At(int k) => k == 0 ? c : Ring(c, R, k); int sel = loreSel; bool Linked(int k) => k == sel || Lore.Rulers.Any(l => l.a == k && l.b == sel || l.b == k && l.a == sel);
        for (int pass = 0; pass < 2; pass++) foreach (var l in Lore.Rulers) { bool on = l.a == sel || l.b == sel; if (on != (pass == 1)) continue; var k = Lore.Tone(l.k); k.a = on ? .95f : .16f; Stroke(At(l.a), At(l.b), on ? 4 : 2, k); }
        for (int k = 0; k <= (int)Fac.Japan; k++)
        {
            var q = At(k); if (k == sel) Box(q.x - 69, q.y - 31, 138, 62, new Color(1, .83f, .47f, .8f)); Card(q.x, q.y, 130, k == 0 ? g.Named ? g.heroName : "你" : Lore.Short(Factions.Nations[k - 1].ruler), k == 0 ? "和你的夥伴" : Factions.Name[k], Factions.Color[k], sel == 0 || Linked(k) ? 1 : .6f); if (Hit(q.x - 65, q.y - 30, 130, 60)) loreSel = k;
        }
        float x = x0 + 1020, y = y0 + 40, mid = x + 300;
        if (sel == 0)      // 玩家和六位夥伴
        {
            Card(mid, y, 220, g.Named ? g.heroName : "你", g.Rank, Gold); int i = 0;
            foreach (var h in g.Heroes.Take(Game.HeroBase)) { float hx = x + 150 + i % 2 * 300, hy = y + 150 + i / 2 * 200; var k = h.joined ? PalC : h.metBefore ? OwnC : new Color(.7f, .7f, .7f); Stroke(new Vector2(mid, i < 2 ? y + 27 : hy - 200), new Vector2(mid, hy), 3, new Color(1, 1, 1, .25f)); Stroke(new Vector2(mid, hy), new Vector2(hx + (hx < mid ? 100 : -100), hy), 3, k); i++; }
            i = 0; foreach (var h in g.Heroes.Take(Game.HeroBase)) { float hx = x + 150 + i % 2 * 300, hy = y + 150 + i / 2 * 200; var k = h.joined ? PalC : h.metBefore ? OwnC : new Color(.7f, .7f, .7f); Card(hx, hy, 200, h.name, h.role, k); Label(hx - 140, hy + 32, 280, 28, h.joined ? h.guard != null ? "鎮守" + h.guard.name : h.roam ? "在外巡邏" : "跟著你" : h.metBefore ? "失散，可免費找回" : "還沒加入", Center(small), k); txt.fontSize = 17; Label(hx - 140, hy + 58, 280, 74, h.joined || h.metBefore ? h.forte : h.intro, txt, Paper); txt.fontSize = 22; i++; }
            small.alignment = TextAnchor.UpperLeft;
        }
        else
        {
            var n = Factions.Nations[sel - 1]; var lg = g.legends[sel - 1]; Card(mid, y, 220, Lore.Short(n.ruler), $"{Factions.Name[sel]}首領{(g.defeated[sel] ? $"（{Game.Gone(sel)}）" : "")}", Factions.Color[sel]);
            for (int i = 0; i < 2; i++)
            {
                var (b, t) = Lore.Lords[sel - 1][i]; float hx = x + 140 + i * 320; var k = Lore.Tone(b); Stroke(new Vector2(mid, y + 27), new Vector2(hx, y + 113), 3, k); Card(hx, y + 140, 200, n.lords[i], g.LordNow(sel - 1, i, b), k); txt.fontSize = 17; txt.alignment = TextAnchor.UpperCenter; Label(hx - 145, y + 172, 290, 52, t, txt, Paper);
            }
            Stroke(new Vector2(mid, y + 27), new Vector2(mid, y + 243), 2, new Color(1, 1, 1, .3f), true); Card(mid, y + 270, 220, n.legend, "傳奇高手・虛構", Gold); Label(mid - 280, y + 302, 560, 28, lg.dead ? "已被你打倒" : $"在{lg.site.name}一帶，不聽任何人號令", txt, Paper); txt.alignment = TextAnchor.UpperLeft; txt.fontSize = 22;
            y += 350; Label(x, y, 600, 32, "和其他首領的恩怨", txt, Gold); y += 38; txt.fontSize = 18;
            foreach (var l in Lore.Rulers.Where(l => l.a == sel || l.b == sel)) { int o = l.a == sel ? l.b : l.a; string s = $"{Lore.Short(Factions.Nations[o - 1].ruler)}　{l.k}　{l.t}"; float h = txt.CalcHeight(new GUIContent(s), 585); Box(x, y + 4, 6, h - 6, Lore.Tone(l.k)); Label(x + 16, y, 590, h + 2, s, txt, Paper); y += h + 7; }
            txt.fontSize = 22; if (!Lore.Rulers.Any(l => l.a == sel || l.b == sel)) Label(x, y, 600, 30, "地處偏遠，和各派往來不多。", txt, Paper);
        }
        float lx = x0 + 40, ly = y0 + 890; foreach (Lore.Bond b in Enum.GetValues(typeof(Lore.Bond))) { Stroke(new Vector2(lx, ly), new Vector2(lx + 40, ly), 4, Lore.Tone(b)); Label(lx + 48, ly - 13, 80, 28, b.ToString(), small, Paper); lx += 118; } Label(lx + 10, ly - 13, 400, 28, "點一個人看他的部下和恩怨；依史實簡化", small, new Color(1, 1, 1, .65f));
    }

    // ------------------------------------------------------------ 4 兵種
    void LoreTroops(Game g, float x0, float y0)
    {
        int n = (int)Fac.Bandit; if (loreSel > n) loreSel = 1; int f = loreSel;
        for (int k = 0; k <= n; k++) { float x = x0 + k % 10 * 158, y = y0 + k / 10 * 56; Box(x, y, 152, 50, k == f ? new Color(.48f, .16f, .11f, 1) : new Color(.2f, .16f, .12f, .95f)); DrawBadge(k, x + 24, y + 25, 36, 1); Label(x + 46, y + 12, 110, 28, Factions.Name[k], small, k == f ? Gold : Paper); if (Hit(x, y, 152, 50)) loreSel = k; }
        var t = Trait.Of((Fac)f); float y1 = y0 + 126; Label(x0, y1, 1160, 32, t.note + "　　" + EraText(f), txt, Gold); int top = Trait.TopRank(f);
        for (int kind = 0; kind < 4; kind++)
        {
            float y = y1 + 48 + kind * 166; Label(x0, y + 44, 130, 34, Game.KindOf(kind), txt, Paper);
            for (int r = 0; r <= 3; r++)
            {
                int key = f * 100 + kind * 10 + r; float x = x0 + 130 + r * 262; if (r > top) { if (r == top + 1) Label(x + 6, y + 44, 200, 30, "最高練到這裡", small, new Color(1, 1, 1, .45f)); continue; }
                int mine = g.CountOf(key), m = Trait.Might(key); Box(x, y, 196, 130, new Color(.2f, .16f, .12f, .95f)); Box(x, y, 196, 5, r == top ? Gold : Factions.Color[f]);
                Label(x + 12, y + 12, 180, 30, r == top ? Trait.Ace(f) : Game.RankOf(r), txt, r == top ? Gold : Paper); Label(x + 12, y + 44, 180, 28, $"戰力 {m}", small, Paper); Bar(x + 14, y + 74, 168, 10, m / 1000f, r == top ? Gold : new Color(.75f, .45f, .25f)); Label(x + 12, y + 86, 180, 26, Game.ArmName(key), small, new Color(1, .85f, .55f)); Label(x + 12, y + 105, 180, 26, mine > 0 ? $"你有 {mine} 名" : "", small, PalC);
                if (r < top) { Stroke(new Vector2(x + 198, y + 65), new Vector2(x + 250, y + 65), 4, Gold); var a = new Vector2(x + 254, y + 65); Arrow(a, 18, 90); center.fontSize = 15; Label(x + 190, y + 32, 76, 24, $"經驗 {Game.NextXp(key)}", center, Paper); Label(x + 190, y + 76, 76, 24, $"{Game.UpCost(key)} 大洋", center, Gold); center.fontSize = 22; }
            }
        }
        float sx = x0 + 1200, sy = y1 + 40; Label(sx, sy, 380, 32, "這一派的特色（中線是普通水準）", small, Gold); sy += 44;
        void Stat(string s, float v) { Label(sx, sy, 90, 28, s, small, Paper); Box(sx + 90, sy + 8, 270, 12, new Color(1, 1, 1, .12f)); float q = Mathf.Clamp((v - 1) * 1.4f, -1, 1) * 135; Box(sx + 225 + Mathf.Min(0, q), sy + 8, Mathf.Abs(q), 12, q < 0 ? WarC : PalC); Box(sx + 224, sy + 3, 2, 22, Paper); sy += 40; }
        Stat("體力", t.hp); Stat("傷害", t.dmg); Stat("防禦", 2 - t.armor); Stat("腳程", t.speed); Stat("準度", 2 - t.aim); Stat("近戰", t.melee); Stat("便宜", 2 - t.cost);
        sy += 14; string arms = string.Join("、", t.arms.Select(i => Weapon.All[i].name)); txt.fontSize = 19; Label(sx, sy, 370, 90, "愛用武器　" + arms, txt, Paper); sy += 100; Label(sx, sy, 370, 230, "士兵殺敵得到經驗，經驗夠了再花大洋升級（按 P）。\n\n精兵要到村莊招募，步兵和騎兵在城裡找將領。" + (f == (int)Fac.Japan ? "\n\n日軍要好感 40 以上才招得到。" : f == (int)Fac.Bandit ? "\n\n土匪不會讓你招募。" : ""), txt, new Color(1, 1, 1, .75f)); txt.fontSize = 22;
    }
}

public partial class Game
{
    public static string KindOf(int k) => KindName[k]; public static string RankOf(int r) => RankName[r];
    public void OpenFaction(Fac f) { FactionMenu(f, 0); HUD.back = () => HUD.OpenLore(0); }
}