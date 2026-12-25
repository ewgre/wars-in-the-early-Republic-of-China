using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>派系之間的史實關係：魯軍跟著奉系、孫傳芳跟著直系，同進退；史實模式裡，還沒出現的勢力要到那一年才登場。</summary>
public partial class Game
{
    /// <summary>0 是這次改版以前的舊進度：主從、川軍內鬥、登場年份都不啟用，局勢照舊。</summary>
    public int saga = 1; int dormant;
    /// <summary>民國某年某月是遊戲裡的第幾個月。</summary>
    public static int Moon(int y, int m) => (y - Chronicle.Start) * 12 + m;
    static readonly int SuFree = Moon(14, 10), YueFree = Moon(25, 5), FlagDay = Moon(17, 12);
    /// <summary>史實模式到民國十七年十二月東北易幟，各地換掛青天白日滿地紅旗。</summary>
    void Colors() => Banner.Turn(Hist && day >= FlagDay);
    /// <summary>還沒登場的勢力。</summary>
    public bool Asleep(Fac f) => (dormant >> (int)f & 1) == 1;
    public static string Gone(int f) => I.Asleep((Fac)f) ? "尚未登場" : "已覆滅";

    // ============================================================ 主從
    /// <summary>這一派聽誰的；自立的就是自己。</summary>
    Fac Patron(Fac f)
    {
        if (saga == 0) return f; Fac p = f == Fac.Lu ? Fac.Feng : f == Fac.Su && day < SuFree ? Fac.Zhi : f == Fac.Yue && Hist && day < YueFree && !Asleep(Fac.Nra) ? Fac.Nra : f;
        return p != f && defeated[(int)p] ? f : p;
    }
    /// <summary>同一個陣營，不會互相打。</summary>
    public bool Allied(Fac a, Fac b) => a != b && Patron(a) == Patron(b);
    static void War1(int a, int b, bool v) => war[a, b] = war[b, a] = v;
    /// <summary>一派開戰或議和，整個陣營跟著走。</summary>
    static void SetWar(Fac a, Fac b, bool v)
    {
        if (I.saga == 0) { War1((int)a, (int)b, v); return; } Fac p = I.Patron(a), q = I.Patron(b); if (p == q) { War1((int)a, (int)b, false); return; }
        for (int x = 0; x < Factions.N; x++) if (I.Patron((Fac)x) == p) for (int y = 0; y < Factions.N; y++) if (I.Patron((Fac)y) == q) War1(x, y, v);
    }
    /// <summary>把部屬的戰和對齊主子。</summary>
    void Bind()
    {
        if (saga == 0) return; for (int x = 0; x < Factions.N; x++) { var p = Patron((Fac)x); if (p == (Fac)x) continue; for (int y = 0; y < Factions.N; y++) if (y != x) War1(x, y, Patron((Fac)y) != p && war[(int)p, (int)Patron((Fac)y)]); }
    }

    /// <summary>孫傳芳要到民國十四年十月才自任五省聯軍總司令，在那之前只是直系的一支。</summary>
    void Titles() { Colors(); bool own = saga == 0 || day >= SuFree; Factions.Name[(int)Fac.Su] = own ? "東南聯軍" : "孫傳芳部"; Factions.Of(Fac.Su).ruler = own ? "聯帥孫傳芳" : "督軍孫傳芳"; }

    // ============================================================ 登場
    class Rise { public Fac f; public int at; public string[] own; public string say; }
    static readonly Rise[] Rises =
    {
        new Rise { f = Fac.Su, at = Moon(12, 3), own = new[] { "福州", "延平", "廈門" }, say = "孫傳芳率軍入閩，督理福建軍務" },
        new Rise { f = Fac.Lu, at = Moon(14, 4), own = new[] { "濟南", "青島", "泰山", "臨沂", "徐州" }, say = "張宗昌在奉系支持下督辦山東軍務" },
        new Rise { f = Fac.Nra, at = Moon(14, 7), own = new[] { "廣州", "虎門" }, say = "國民政府在廣州成立，所屬各軍改稱國民革命軍" },
        new Rise { f = Fac.Red, at = Moon(16, 8), own = new[] { "瑞金", "井岡山" }, say = "共產黨人起義，在江西山區建立自己的軍隊" }
    };

    /// <summary>史實模式開局：那一年還不存在的勢力先不出現，城池歸當時的主人。</summary>
    void StartHist()
    {
        dormant = 0; foreach (var r in Rises) { dormant |= 1 << (int)r.f; defeated[(int)r.f] = true; }
        foreach (var s in World.Sites.Where(s => s.Capturable && Asleep(s.home)))
        {
            if (s.live) Unload(s); s.owner = s.name == "延安" ? Fac.Xibei : s.name == "上海" || s.home == Fac.Su ? Fac.Wan : Fac.Zhi; World.SetFlag(s);
        }
        foreach (var v in World.Sites) if (v.kind == SiteKind.Village && v.parent != null && v.owner != v.parent.owner) { if (v.live) Unload(v); v.owner = v.parent.owner; World.SetFlag(v); }
        foreach (var a in armies) if (Asleep(a.fac)) a.n = 0; Bind(); Titles();
    }

    /// <summary>每個月初：該自立的自立，該登場的登場。沒有空出來的城就下個月再看。</summary>
    void SagaMonth()
    {
        Colors(); if (Hist && day == FlagDay) Herald("東北易幟，各地改掛青天白日滿地紅旗");
        if (saga == 0) return; if (day == SuFree) { Titles(); if (!defeated[(int)Fac.Su]) Herald("孫傳芳自任五省聯軍總司令，不再聽直系號令"); } if (Hist && day == YueFree && !defeated[(int)Fac.Yue]) Herald("粵系與南京分道揚鑣");
        if (dormant != 0) foreach (var r in Rises) if (Asleep(r.f) && day >= r.at) Debut(r);
        FeudMonth();
    }
    static void Herald(string s) { HUD.Toast("號外！" + s); HUD.News(s); Sfx.Play("gong", Player.I.transform.position, .5f); }

    void Debut(Rise r)
    {
        var got = new List<Site>(); foreach (var n in r.own)
        {
            var s = SiteOf(n); if (s.owner == Fac.Player || s.fief || s.live || battle != null && battle.site == s || Factions.Military(s.owner) && LastStand(s)) continue;
            if (got.Count == 0) { dormant &= ~(1 << (int)r.f); defeated[(int)r.f] = false; } Capture(s, r.f); s.troops = 10; got.Add(s);
        }
        if (got.Count == 0) return; if (r.f == Fac.Nra) for (int x = 0; x < Factions.N; x++) if (x != (int)Fac.Nra && Patron((Fac)x) != Fac.Nra) War1((int)Fac.Nra, x, war[(int)Fac.Yue, x]);
        Bind(); if (r.f == Fac.Red && !defeated[(int)Fac.Nra] && !Chronicle.Truce) SetWar(Fac.Nra, Fac.Red, true);
        int k = 0; foreach (var a in armies.Where(a => a.fac == r.f)) { var s = got[k++ % got.Count]; a.n = 10; a.live = false; a.units.Clear(); a.pos = s.Pos + new Vector3(12, 0, -18); a.target = s; a.wait = Random.Range(20, 80); } Herald(r.say);
    }

    /// <summary>史實模式：這座城還不到被原主收回的年份。</summary>
    bool TooEarly(Site s) => saga > 0 && Hist && (s.home == Fac.Nra && day < Moon(15, 7) || s.home == Fac.Su && s.name != "福州" && s.name != "延平" && s.name != "廈門" && day < Moon(13, 9) || s.name == "延安" && day < Moon(24, 10));

    // ============================================================ 存檔
    void SaveSaga(SaveData d) { d.saga = saga; d.dormant = dormant; d.clans = World.Sites.Select(s => s.clan).ToArray(); d.chiefs = chiefsDown; d.trainDone = trainDone; }
    void LoadSaga(SaveData d)
    {
        saga = d.saga; dormant = d.dormant; chiefsDown = d.chiefs; trainDone = d.trainDone; bool ok = d.clans != null && d.clans.Length == World.Sites.Count; for (int i = 0; i < World.Sites.Count; i++) World.Sites[i].clan = ok ? d.clans[i] : -1; Bind(); Titles();
    }
}
