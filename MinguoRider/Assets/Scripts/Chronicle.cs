using System.Linq;
using UnityEngine;

/// <summary>民國紀年與各個年代的戰事。一個晝夜算一個月。到了時間戰事「可能」發生：雙方同樣增兵、接到進攻命令；誰贏誰輸由他們自己打出來。</summary>
public static class Chronicle
{
    public const int Start = 11;      // 民國十一年一月（西元 1922 年）開局
    public const int Span = 12;      // 一場戰事打幾個月
    public const float Boost = 1.25f;      // 戰事期間雙方兵力都乘這個數
    public static float Odds = .75f;      // 到了時間真的打起來的機會
    public class Entry { public int year, month; public string name; public Fac[] a, b; public bool pact; public int At => (year - Start) * 12 + month; public bool Has(Fac f) => a.Contains(f) || b.Contains(f); public bool Pair(Fac x, Fac y) => a.Contains(x) && b.Contains(y) || a.Contains(y) && b.Contains(x); }
    static Entry E(int y, int m, string name, Fac[] a, params Fac[] b) => new Entry { year = y, month = m, name = name, a = a, b = b };
    static Entry Pact(int y, int m, string name, Fac[] a, params Fac[] b) => new Entry { year = y, month = m, name = name, a = a, b = b, pact = true };
    static Fac[] S(params Fac[] f) => f;

    public static readonly Entry[] All =
    {
        E(11, 4, "直奉戰爭", S(Fac.Zhi), Fac.Feng),
        E(13, 9, "江浙戰爭", S(Fac.Su), Fac.Wan),
        E(13, 10, "第二次直奉戰爭", S(Fac.Feng, Fac.Xibei), Fac.Zhi),
        E(14, 10, "浙奉戰爭", S(Fac.Su), Fac.Feng, Fac.Lu),
        E(15, 7, "北伐", S(Fac.Nra, Fac.Gui), Fac.Zhi, Fac.Su),
        E(16, 8, "國共戰爭", S(Fac.Nra), Fac.Red),
        E(17, 4, "二次北伐", S(Fac.Nra, Fac.Xibei, Fac.Jin, Fac.Gui), Fac.Feng, Fac.Lu),
        E(17, 5, "濟南戰事", S(Fac.Japan), Fac.Nra),
        E(18, 3, "蔣桂戰爭", S(Fac.Nra), Fac.Gui),
        E(18, 5, "滇黔戰爭", S(Fac.Dian), Fac.Qian),
        E(19, 5, "中原大戰", S(Fac.Jin, Fac.Xibei, Fac.Gui), Fac.Nra),
        E(20, 9, "東北戰事", S(Fac.Japan), Fac.Feng),
        E(21, 1, "上海戰事", S(Fac.Japan), Fac.Nra),
        E(22, 10, "江西戰事", S(Fac.Nra), Fac.Red),
        E(25, 6, "兩廣戰事", S(Fac.Yue, Fac.Gui), Fac.Nra),
        Pact(25, 12, "停止內戰", S(Fac.Nra), Fac.Red, Fac.Yue, Fac.Gui),
        E(26, 7, "全面抗戰", S(Fac.Japan), Fac.Nra, Fac.Red, Fac.Jin, Fac.Xibei, Fac.Gui, Fac.Chuan, Fac.Feng),
        E(27, 4, "徐州會戰", S(Fac.Japan), Fac.Nra, Fac.Gui, Fac.Chuan, Fac.Dian),
        E(29, 8, "華北戰事", S(Fac.Red), Fac.Japan),
        E(33, 4, "豫湘桂會戰", S(Fac.Japan), Fac.Nra, Fac.Gui),
        E(34, 4, "全面反攻", S(Fac.Nra, Fac.Red), Fac.Japan)
    };
    /// <summary>每場戰事哪一天開打；0 是沒有發生。跟著進度存檔。</summary>
    public static int[] Began = new int[All.Length];
    public static void Load(int[] d) => Began = d != null && d.Length == All.Length ? (int[])d.Clone() : new int[All.Length];

    static readonly string[] Dig = { "", "一", "二", "三", "四", "五", "六", "七", "八", "九" };
    public static string Zh(int n) => n >= 100 ? n.ToString() : (n >= 20 ? Dig[n / 10] : "") + (n >= 10 ? "十" : "") + Dig[n % 10];
    public static int Year(int day) => Start + (day - 1) / 12; public static int Month(int day) => (day - 1) % 12 + 1;
    public static string Date(int day) => $"民國{Zh(Year(day))}年{Zh(Month(day))}月";

    static bool On(int i, int day) => Began[i] > 0 && day >= Began[i] && day - Began[i] < Span;
    /// <summary>這一派正在打的戰事。</summary>
    public static Entry Now(Fac f) { int d = Game.I ? Game.I.day : 1; for (int i = All.Length - 1; i >= 0; i--) if (!All[i].pact && On(i, d) && All[i].Has(f)) return All[i]; return null; }
    /// <summary>這一派的兵現在有多強：平時是 1，戰事期間交戰雙方一樣增強。</summary>
    public static float Era(Fac f) => f == Fac.Japan && JapanWar ? JapanBoost : Now(f) != null ? Boost : 1;
    public const float JapanBoost = 1.6f; public const int JapanArmies = 4;      // 抗戰時期日軍的兵力倍數，以及多派幾支部隊
    static readonly int War = System.Array.FindIndex(All, e => e.name == "全面抗戰"), Back = System.Array.FindIndex(All, e => e.name == "全面反攻");
    /// <summary>全面抗戰開打後、全面反攻之前：日軍大舉進攻，國共停戰。</summary>
    public static bool JapanWar => Began[War] > 0 && Game.I && Game.I.day >= Began[War] && Began[Back] == 0;
    /// <summary>國共合作抗日：從全面抗戰到民國三十五年六月內戰全面爆發為止，兩邊不打仗。</summary>
    public const int TruceTail = 14; public static bool Truce => Began[War] > 0 && Game.I && Game.I.day >= Began[War] && (Began[Back] == 0 || Game.I.day < Began[Back] + TruceTail);
    public static bool Won => Began[Back] > 0 && Game.I && Game.I.day >= Began[Back]; public static bool TruceEnds => Began[Back] > 0 && Game.I.day == Began[Back] + TruceTail; public static bool AtPeace(Fac a, Fac b) => Truce && (a == Fac.Nra && b == Fac.Red || a == Fac.Red && b == Fac.Nra);
    /// <summary>日軍會不會主動打這一派：抗戰前只守不攻，除非正好在打某一場戰事。</summary>
    public static bool Attacks(Fac f) => JapanWar || Front(Fac.Japan, f);
    /// <summary>抗戰與反攻一定會發生，其他戰事看機會。</summary>
    public static bool Sure(int i) => (i == War || i == Back) && Odds > 0;
    /// <summary>兩派是不是正在同一場戰事裡對打。</summary>
    public static bool Front(Fac a, Fac b) { int d = Game.I ? Game.I.day : 1; for (int i = 0; i < All.Length; i++) if (!All[i].pact && On(i, d) && All[i].Pair(a, b)) return true; return false; }
    /// <summary>戰事期間的戰和不會被一般的外交變化推翻。</summary>
    public static bool Fixed(Fac a, Fac b, int day) { for (int i = 0; i < All.Length; i++) if (On(i, day) && All[i].Pair(a, b)) return true; return false; }
}

public partial class Game
{
    /// <summary>每個月初看看有沒有戰事。</summary>
    void HistoryTick() { PacificNews(); LateDispatch(); for (int i = 0; i < Chronicle.All.Length; i++) if (Chronicle.All[i].At == day && (Chronicle.Sure(i) || Random.value < Chronicle.Odds)) Campaign(i); if (Chronicle.Truce) { if (AtWar(Fac.Nra, Fac.Red)) { SetWar(Fac.Nra, Fac.Red, false); HUD.News("國共停止內戰，一致抗日"); } } else if (Chronicle.TruceEnds && !defeated[(int)Fac.Nra] && !defeated[(int)Fac.Red]) { SetWar(Fac.Nra, Fac.Red, true); HUD.Toast("號外！國共內戰全面爆發"); HUD.News("國共內戰全面爆發"); }
        if (Chronicle.JapanWar) { if (armies.Count == ArmyBase) Muster(Chronicle.JapanArmies); } else if (armies.Count > ArmyBase) Muster(0); }

    public const int ArmyBase = 36;
    /// <summary>抗戰時期日軍多出來的部隊；存檔與讀檔時數量要對得上。</summary>
    void Muster(int extra)
    {
        while (armies.Count > ArmyBase + Mathf.Max(0, extra)) { var r = armies[armies.Count - 1]; foreach (var u in r.units) if (u) Destroy(u.gameObject); armies.RemoveAt(armies.Count - 1); }
        var home = World.Sites.Where(s => s.home == Fac.Japan && s.Capturable && s.isle == 0).DefaultIfEmpty(World.Sites.First(s => s.home == Fac.Japan && s.Capturable)).ToList(); string[] name = { "北路軍", "中路軍", "南路軍", "機動部隊" };
        while (armies.Count < ArmyBase + extra) { int k = armies.Count - ArmyBase; var s = home[k % home.Count]; armies.Add(new Army { fac = Fac.Japan, lord = name[k % 4], n = 18, pos = s.Pos + new Vector3(12, 0, -18), target = s, wait = 10 + k * 6 }); }
    }

    /// <summary>戰事開打：雙方交戰、同樣補滿兵力、接到進攻對方的命令。不碰任何一座城的歸屬。</summary>
    public void Campaign(int i)
    {
        var e = Chronicle.All[i]; var a = e.a.Where(f => !defeated[(int)f]).ToArray(); var b = e.b.Where(f => !defeated[(int)f]).ToArray(); if (a.Length == 0 || b.Length == 0) return;
        Chronicle.Began[i] = day; foreach (var x in a) foreach (var y in b) SetWar(x, y, !e.pact); foreach (var side in new[] { a, b }) foreach (var x in side) foreach (var y in side) if (x != y && !e.pact) SetWar(x, y, false);
        string N(Fac[] l) => string.Join("、", l.Select(f => Factions.Name[(int)f])); string s = e.pact ? $"{N(a)}與{N(b)}停戰" : $"{e.name}：{N(a)}與{N(b)}開戰，雙方增兵"; HUD.Toast("號外！" + s); HUD.News(s); Sfx.Play("gong", Player.I.transform.position, .5f); if (e.pact) return;
        foreach (var t in World.Sites) if (e.Has(t.owner) && t.Capturable && !t.live) t.troops = Mathf.Max(t.troops, Mathf.Min(16, t.troops + 4));
        foreach (var r in armies) if (e.Has(r.fac) && !r.live) { if (r.n <= 0) { r.wait = Mathf.Min(r.wait, Random.Range(5, 20)); continue; } r.n = Mathf.Max(r.n, Mathf.RoundToInt(ArmyCap * Chronicle.Boost)); PickTarget(r, false); }
    }
}

public partial class HUD
{
    static string EraText(int f) { var e = Chronicle.Now((Fac)f); if ((Fac)f == Fac.Japan) return Chronicle.JapanWar ? $"全面進攻中，兵力 +{(Chronicle.JapanBoost - 1) * 100:0}%" : e == null ? "目前按兵不動，只防守和巡邏" : $"{e.name}用兵中，兵力 +{(Chronicle.Boost - 1) * 100:0}%"; return e == null ? "" : $"{e.name}用兵中，兵力 +{(Chronicle.Boost - 1) * 100:0}%"; }
}