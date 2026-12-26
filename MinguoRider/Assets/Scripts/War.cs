using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>大地圖上的將領部隊。遠離玩家時以數字推演，靠近時才變成真人（騎馬與砍殺的部隊概念，但沒有切換場景）。</summary>
public class Army
{
    public Fac fac; public string lord; public int n; public Vector3 pos; public Site target; public bool live; public float wait, clash = -99; public Site told, join; public float joinTill; public bool joinNear; public bool hit; public bool Fighting => Time.time - clash < 4; public readonly List<Npc> units = new List<Npc>();
}

public class LegendInfo { public string name, model; public int weapon; public Site site; public bool dead; public Npc npc; }

public partial class Game
{
    public readonly List<Army> armies = new List<Army>(); public readonly List<LegendInfo> legends = new List<LegendInfo>();
    static float LoadR => Web.Phone ? 170 : 230; static float DropR => LoadR + 70; const int ArmyCap = 14;
    static float Flat(Vector3 a, Vector3 b) { a.y = b.y = 0; return Vector3.Distance(a, b); }

    /// <summary>一派的首府：名單上的第一座城。</summary>
    public static Site Seat(Fac f) => World.Sites.First(s => s.home == f && s.kind == SiteKind.Town);

    /// <summary>奉系背後有日本支持，皖系向日本借款擴軍，開局都不和日軍打。</summary>
    void JapanFriends() { SetWar(Fac.Feng, Fac.Japan, false); SetWar(Fac.Wan, Fac.Japan, false); }

    void InitNations()
    {
        for (var f = Fac.Zhi; f <= Fac.Japan; f++)
        {
            var na = Factions.Of(f); var mine = World.Sites.Where(s => s.owner == f).ToList(); var cap = mine.First(s => s.kind == SiteKind.Town);
            for (int i = 0; i < 2; i++) { var from = mine[i]; armies.Add(new Army { fac = f, lord = na.lords[i], n = Random.Range(8, 13), pos = from.Pos + new Vector3(12, 0, -18), target = from, wait = Random.Range(20, 120) }); }
            legends.Add(new LegendInfo { name = na.legend, model = na.legendModel, weapon = 8 + ((int)f - 1) % 12, site = (int)f % 2 == 0 ? cap : mine.FirstOrDefault(s => s.kind == SiteKind.Village) ?? cap });
        }
        // 各國初始外交：日軍與所有人為敵、國共內戰，其餘鄰國互有戰和
        for (var a = Fac.Zhi; a <= Fac.Red; a++)
        {
            SetWar(a, Fac.Japan, true); SetWar(a, Fac.Bandit, true);
            for (var b = a + 1; b <= Fac.Red; b++) { bool v = Vector2.Distance(Seat(a).c, Seat(b).c) < 775 && Random.value < .5f; if (Patron(a) == a && Patron(b) == b) SetWar(a, b, v); }
        }
        SetWar(Fac.Nra, Fac.Red, true); SetWar(Fac.Zhi, Fac.Wan, true); JapanFriends();
        SetWar(Fac.Bandit, Fac.Japan, true); SetWar(Fac.Bandit, Fac.Civil, true); SetWar(Fac.Japan, Fac.Civil, true);
    }

    // ============================================================ 據點人口串流：靠近才生成
    void StreamTick()
    {
        var p = Player.I.transform.position;
        foreach (var s in World.Sites)
        {
            float d = Flat(s.Pos, p); foreach (var q in Coop.Friends) d = Mathf.Min(d, Flat(s.Pos, q));      // 朋友在的地方也要有人
            if (!s.live && d < LoadR) Load(s, false); else if (s.live && d > DropR) Unload(s);
            if (!s.live && s.Capturable && (s.nextSpawn -= 1) < 0) { s.nextSpawn = 40; if (s.troops < TroopCap(s)) s.troops++; } if (s.calm > 0) s.calm -= 1;
        }
        foreach (var v in Vehicle.All.ToArray()) if (v.traffic && Flat(v.transform.position, p) > 340) Destroy(v.gameObject);
    }

    public void Load(Site s, bool now)
    {
        if (s.live) return;
        s.live = s.filling = true; s.fight = s.seize = 0; s.seized = false; if (s.Capturable && s.owner != Fac.Player && AtWar(Fac.Player, s.owner)) Fortify(s); int g = ++s.gen; var e = Fill(s);
        if (now) { while (e.MoveNext()) { } s.filling = false; } else StartCoroutine(Stream(s, e, g));
    }

    /// <summary>分批生成；中途離開或重新載入時，舊的那一批就停手。</summary>
    IEnumerator Stream(Site s, IEnumerator e, int g)
    {
        while (s.live && s.gen == g && e.MoveNext()) yield return e.Current;
        if (s.gen == g) s.filling = false;
    }

    public void Unload(Site s)
    {
        s.live = s.pal = false; s.garrison.RemoveAll(n => !n || n.dead); Unfortify(s); if (!s.filling) s.troops = Mathf.Min(TroopCap(s) + 2, s.garrison.Count); s.filling = false; s.garrison.Clear();
        foreach (var n in s.npcs) if (n && !n.follower && !n.dead) Destroy(n.gameObject);
        foreach (var h in s.horses) if (h && !h.owned && !h.rider) Destroy(h.gameObject);
        foreach (var v in s.cars) if (v && !v.driver && !v.cargo && !v.used) Destroy(v.gameObject);
        s.npcs.Clear(); s.horses.Clear(); s.cars.Clear();
    }

    Vector3 Near(Site s, float r) => World.At(s.c.x + Random.Range(-r, r), s.c.y + Random.Range(-r, r));
    Vector3 Loc(Site s, float x, float z) => World.At(s.c.x + x, s.c.y + z);

    IEnumerator Fill(Site s)
    {
        int made = 0; bool Step() => ++made % 3 == 0;
        if (s.tavern != null) Special("CivMan", Fac.Civil, s, s.tavern.Value, Role.Keeper, s.name + "酒館掌櫃");
        foreach (var h in Heroes) if (!h.joined && h.tavern == s) PlaceHero(h);
        foreach (var l in legends) if (!l.dead && l.site == s) PlaceLegend(l);
        yield return null;
        if (s.kind == SiteKind.Village)
        {
            Special("Farmer", Fac.Civil, s, Loc(s, 3, 5), Role.Elder, s.name + "村長");
            FillStash(s); yield return null;
            foreach (var k in new[] { "Farmer", "CivWoman", "Farmer", "CivMan", "CivWoman" })
            {
                if (!s.live) yield break;
                Civ(s, k, Near(s, 12), k == "Farmer" && Random.value < .5f ? Weapon.Spear : null, 16); if (Step()) yield return null;
            }
            AddHorse(s, -6, -9);
            if (s.owner != Fac.Bandit) Cop(s, Near(s, 9), Weapon.Pistol);
            yield break;
        }
        EnsureOfficer(s); FillGuard(s); if (s.owner == Fac.Bandit) PlaceChief(s);
        for (int i = 0; i < s.troops + (s.Size == 2 ? 8 : 0); i++) { if (!s.live) yield break; Soldier(s.owner, Near(s, 16), s); if (Step()) yield return null; } if (s.Pill) Bunker.Garrison(s);
        float B = s.half; int cops = s.owner == Fac.Bandit ? 0 : s.kind == SiteKind.Town ? 4 + s.Size * 2 : 2;
        for (int i = 0; i < cops; i++) { if (!s.live) yield break; Cop(s, s.kind == SiteKind.Town ? (i % 2 == 0 ? Loc(s, Random.Range(15 - B, B - 15), 5) : Loc(s, 5, Random.Range(30 - B, B - 15))) : Near(s, 12), Weapon.Pistol); if (Step()) yield return null; }
        if (s.kind != SiteKind.Town) { AddHorse(s, 9, -12); yield break; }
        Special("CivMan", Fac.Civil, s, Loc(s, 22, -21), Role.Merchant, "雜貨鋪掌櫃"); Special("Farmer", Fac.Civil, s, Loc(s, -21, -20), Role.Stable, "馬販子");
        if (s.owner != Fac.Bandit) Special("Police", Fac.Police, s, Loc(s, -21, 21), Role.Chief, "巡警局長");
        Special("CivGent", Fac.Civil, s, Loc(s, B - 21, 9), Role.Dealer, "車行老闆"); if (Factions.Military(s.owner)) Special("CivMan", Fac.Civil, s, Loc(s, 8.5f, B - 9), Role.Porter, "守門官"); AddHorse(s, -24, -20); AddHorse(s, -20, -24); yield return null;
        string[] civ = { "CivMan", "CivGent", "CivWoman", "Farmer" };
        for (int i = 0; i < 12 + s.Size * 8; i++)
        {
            if (!s.live) yield break;
            bool x = Random.value < .5f; float a = Random.Range(20 - B, B - 10), b = Random.Range(-6f, 6f);
            Civ(s, civ[i % 4], x ? Loc(s, a, b) : Loc(s, b, Mathf.Max(a, 30 - B)), Random.value < .25f ? (Random.value < .5f ? Weapon.Dadao : Weapon.Pistol) : null, 26); if (Step()) yield return null;
        }
        if (Factions.Warlord(s.owner)) for (int i = 0; i < 2 + s.Size * 2; i++) { if (!s.live) yield break; var g = GuardRider(s.owner, Loc(s, -6 + i * 4, 14)); g.site = s; g.wander = 24; s.garrison.Add(g); s.npcs.Add(g); yield return null; }
        for (int i = 0; i < 2; i++) { var v = Vehicle.Make("Car", new Vector3(s.c.x + (i == 0 ? 27 - B : B - 24), 0, s.c.y + 5.2f), i == 0 ? 90 : -90, false); s.cars.Add(v); }
    }

    void AddHorse(Site s, float x, float z) { var h = Horse.Make(Loc(s, x, z), Random.value * 360, false); s.horses.Add(h); }
    void Civ(Site s, string m, Vector3 p, Weapon w, float wander) { var n = Npc.Make(m, Fac.Civil, p, w); n.wander = wander; s.npcs.Add(n); }

    void PlaceLegend(LegendInfo l)
    {
        var n = Npc.Make(l.model, Fac.Civil, l.site.Pos + new Vector3(-9, 0, 4), Weapon.All[l.weapon], false, null, true); n.Become(l.name); l.npc = n; l.site.npcs.Add(n);
        n.legend = true; n.title = l.name; n.maxHp = n.hp = 1500; n.armor = .2f; n.dmgMul = n.w.ranged ? .6f : .8f; n.wander = 20; if (n.w.lob) MakeBoss(n);
    }

    // ============================================================ 將領部隊
    public void SimTick() { ArmyTick(); foreach (var s in World.Sites) if (!s.live && s.Capturable && (s.nextSpawn -= 1) < 0) { s.nextSpawn = 40; s.troops = Mathf.Min(TroopCap(s), s.troops + 1); } } public void SimNews() => WorldNews();
    /// <summary>推演時的傷亡：k 是對方比自己強多少，強的一方多打掉一些。</summary>
    static int Loss(int max, float k) { float v = Random.Range(0, max) * k; int i = (int)v; return Random.value < v - i ? i + 1 : i; }
    void ArmyTick()
    {
        BalanceTick(); JoinTick(); var pl = Player.I.transform.position;
        foreach (var a in armies)
        {
            if (defeated[(int)a.fac]) { if (a.live) { foreach (var u in a.units) if (u) u.army = null; a.units.Clear(); a.live = false; } a.n = 0; continue; }
            if (a.live) { LiveArmy(a, pl); continue; }
            if (a.n <= 0)
            {
                if ((a.wait -= 1) > 0) continue;
                var home = World.Sites.Where(s => s.owner == a.fac && s.Capturable && Flat(s.Pos, pl) > LoadR).OrderBy(_ => Random.value).FirstOrDefault();
                if (home == null) { a.wait = 30; continue; }
                bool sweep = a.fac == Fac.Japan && Chronicle.JapanWar; a.n = Mathf.RoundToInt((sweep ? 11 : 8) * Chronicle.Era(a.fac)); a.pos = home.Pos + new Vector3(12, 0, -18); a.target = home; a.wait = 60; continue;
            }
            if (Relieved(a)) continue; if (Flat(a.pos, pl) < 190 && World.Shore(a.pos.x, a.pos.z) > 24) { Materialize(a); continue; }      // 在海上的部隊等靠岸才現身
            Army foe = null; float near = 170; foreach (var b in armies) if (b != a && !b.live && b.n > 0 && AtWar(a.fac, b.fac)) { float q = Flat(a.pos, b.pos); if (q < near) { near = q; foe = b; } }
            if (foe != null && near >= 25 && a.n >= 6 && (a.fac != Fac.Japan || near < 70 || Chronicle.Attacks(foe.fac)) && !World.OverSea(new Vector2(a.pos.x, a.pos.z), new Vector2(foe.pos.x, foe.pos.z))) { a.pos = Vector3.MoveTowards(a.pos, foe.pos, 6); continue; }      // 看到敵軍就迎上去
            if (foe != null && near < 25)
            {
                if (Time.time - Mathf.Max(a.clash, foe.clash) > 30) HUD.News($"{Factions.Name[(int)a.fac]}{a.lord}與{Factions.Name[(int)foe.fac]}{foe.lord}在{World.Sites.OrderBy(s => Flat(s.Pos, a.pos)).First().name}附近交戰");
                a.clash = foe.clash = Time.time; if (Random.value > .25f) continue;      // 慢慢打，讓人趕得到
                float q = Chronicle.Era(a.fac) / Chronicle.Era(foe.fac); a.n -= Loss(3, 1 / q); foe.n -= Loss(3, q);
                foreach (var d in new[] { a, foe }) if (d.n <= 0) { d.n = 0; d.wait = 100; HUD.News($"{Factions.Name[(int)d.fac]}{d.lord}的部隊被{(d == a ? foe : a).lord}擊潰"); }
                continue;
            }
            if (Flat(a.pos, a.target.Pos) > 24) { a.pos = Vector3.MoveTowards(a.pos, new Vector3(a.target.c.x, a.pos.y, a.target.c.y), 6); continue; }
            var t = a.target;
            if (AtWar(a.fac, t.owner) && t.Capturable)
            {
                if (t.live) continue;
                float q = Chronicle.Era(a.fac) / Chronicle.Era(t.owner); if (Random.value < .3f + (Mine(t) ? DefSum(t) * .05f : 0)) a.n -= Loss(2, 1 / q); if (Random.value < (Mine(t) ? .4f : .3f)) t.troops -= Mine(t) ? Loss(2, q / Grip(t)) : Loss(3, q);      // 自己的城有城牆擋著，倒得慢
                if (t.troops <= 0 && GuardHolds(t)) { a.n -= Random.Range(0, 2); if (a.n <= 3) { a.wait = 0; PickTarget(a, true); } continue; }
                if (t.troops <= 0 && !MayTake(t, a.fac)) { t.troops = 2; PickTarget(a, true); }
                else if (t.troops <= 0) { Capture(t, a.fac); bool hold = a.fac == Fac.Japan && Chronicle.JapanWar; t.troops = Mathf.Max(hold ? 11 : 3, a.n / 2); a.n -= a.n / (hold ? 5 : 3); a.wait = 60; }
                else if (a.n <= 3) { a.wait = 0; PickTarget(a, true); }
                continue;
            }
            if ((a.wait -= 1) > 0) { float era = Chronicle.Era(a.fac); if (Random.value < .1f * era * era && a.n < ArmyCap * era) a.n++; continue; }
            PickTarget(a, false);
        }
    }

    void PickTarget(Army a, bool retreat)
    {
        var own = World.Sites.Where(s => s.owner == a.fac).ToList(); if (own.Count == 0) return;
        var foe = World.Sites.Where(s => s.Capturable && s.calm <= 0 && AtWar(a.fac, s.owner) && (a.fac != Fac.Japan || Chronicle.Attacks(s.owner)) && MayTake(s, a.fac, false)).OrderBy(s => Flat(s.Pos, a.pos) * Random.Range(.7f, 1.4f) + (Chronicle.Front(a.fac, s.owner) ? 0 : 1e5f)).FirstOrDefault();
        bool order = foe != null && Chronicle.Front(a.fac, foe.owner);      // 戰事期間優先打對手
        if (!retreat && a.n >= 8 && foe != null && (order || a.fac == Fac.Japan && Chronicle.JapanWar || Random.value < .85f))
        { a.target = foe; HUD.News($"{Factions.Name[(int)a.fac]}{a.lord}率 {a.n} 人進軍{foe.name}"); }
        else a.target = own.OrderBy(s => Flat(s.Pos, a.pos) * (retreat ? 1 : Random.Range(.3f, 2))).First();
        a.wait = Random.Range(25, 60); if (a.fac == Fac.Japan && Chronicle.JapanWar) a.wait /= 2;
    }

    public void Materialize(Army a)
    {
        a.live = true; a.units.Clear(); a.pos.y = World.H(a.pos.x, a.pos.z); int isle = World.Isle(a.pos.x, a.pos.z); if (a.target.isle != isle) a.target = World.Sites.Where(s => s.isle == isle).OrderBy(s => (s.owner == a.fac ? 0 : 2000) + Flat(s.Pos, a.pos)).FirstOrDefault() ?? a.target;      // 現身後走不過海
        for (int i = 0; i < a.n; i++)
        {
            var s = i == 0 ? (Factions.Warlord(a.fac) ? GuardRider(a.fac, a.pos) : Soldier(a.fac, a.pos, null, true)) : Soldier(a.fac, a.pos + new Vector3(i % 4 * 2 - 3, 0, -(i / 4) * 2 - 2), null);
            s.squad = true; s.army = a; s.home = a.target.Pos; if (i == 0) { s.title = a.lord; s.maxHp = s.hp = 260; s.dmgMul = 1.3f; }
            s.march = Spot(a.target); a.units.Add(s);
        }
    }

    Vector3 Spot(Site s) => s.Pos + new Vector3(Random.Range(-9f, 9f), 0, Random.Range(-9f, 9f));

    void LiveArmy(Army a, Vector3 pl)
    {
        a.units.RemoveAll(u => !u || u.dead); a.n = a.units.Count;
        if (a.n == 0) { a.live = false; a.wait = 100; return; }
        a.pos = a.units[0].transform.position;
        if (Flat(a.pos, pl) > 270) { foreach (var u in a.units) Destroy(u.gameObject); a.units.Clear(); a.live = false; return; }
        if (Flat(a.pos, a.target.Pos) > 28 || (AtWar(a.fac, a.target.owner) && a.target.Capturable) || (a.wait -= 1) > 0) return;
        PickTarget(a, false); if (a.target.isle != World.Isle(a.pos.x, a.pos.z)) a.target = World.Sites.Where(s => s.owner == a.fac && s.isle == World.Isle(a.pos.x, a.pos.z)).OrderBy(_ => Random.value).FirstOrDefault() ?? a.target; foreach (var u in a.units) { u.march = Spot(a.target); u.home = a.target.Pos; }
    }

    /// <summary>俘虜或擊殺敵將：領取贖金。</summary>
    void LordDown(Npc n, Actor from)
    {
        if (n.army == null || n.title != n.army.lord || from == null || from.fac != Fac.Player) return;
        money += 200; HUD.Toast($"擒獲敵將{n.title}！換得贖金 200 大洋"); Sfx.Play("gong", Player.I.transform.position, .6f);
    }

    // ============================================================ 國際局勢每天變化
    void WorldNews()
    {
        for (int i = 0; i < 2; i++)
        {
            var a = (Fac)Random.Range((int)Fac.Zhi, (int)Fac.Red + 1); var b = (Fac)Random.Range((int)Fac.Zhi, (int)Fac.Red + 1);
            if (a == b || Allied(a, b) || defeated[(int)a] || defeated[(int)b] || (a >= Fac.Nra && b >= Fac.Nra) || Chronicle.Fixed(a, b, day) || Joined(a, b) || Random.value < .4f) continue;
            bool w = !war[(int)a, (int)b]; SetWar(a, b, w); HUD.Toast($"號外：{Factions.Name[(int)a]}與{Factions.Name[(int)b]}{(w ? "開戰" : "議和")}");
        }
    }

    // ============================================================ 街上的車流：只在玩家附近的公路上出現
    void TrafficTick()
    {
        var p = Player.I.transform.position; var cam = Camera.main; bool fight = battle != null && battle.live;
        foreach (var v in Vehicle.All.ToArray())      // 走遠的、卡住又沒人看見的車清掉，路上才會一直有車
        {
            if (!v.traffic || v.driver) continue; float d = Flat(v.transform.position, p); var s = cam.WorldToViewportPoint(v.transform.position + Vector3.up);
            bool seen = d < 170 && s.z > 0 && s.x > -.05f && s.x < 1.05f && s.y > -.05f && s.y < 1.05f;
            if (d > 280 || (v.Still > 20 || fight) && !seen) Destroy(v.gameObject);
        }
        if (fight || Vehicle.All.Count(v => v.traffic) >= 4) return;      // 附近在打仗，沒有車敢來
        int road = -1, at0 = 0, seenN = 0;      // 附近公路上每一點都有同樣機會出車
        for (int k = 0; k < ChinaData.Highways; k++)
        {
            var l = World.Roads[k]; bool close = false; for (int i = 0; i + 1 < l.Length && !close; i++) { var e = l[i + 1] - l[i]; var q0 = new Vector2(p.x, p.z); close = (q0 - l[i] - e * Mathf.Clamp01(Vector2.Dot(q0 - l[i], e) / e.sqrMagnitude)).sqrMagnitude < 170 * 170; }
            if (!close) continue; var r = Vehicle.Route(k);
            for (int i = 0; i < r.Length; i++) { float q = Vector2.Distance(r[i], new Vector2(p.x, p.z)); if (q > 70 && q < 170 && Random.Range(0, ++seenN) == 0) { road = k; at0 = i; } }
        }
        if (road < 0) return; var pt = Vehicle.Route(road)[at0]; var at = new Vector3(pt.x, 0, pt.y);
        if (Vehicle.All.Any(v => Flat(v.transform.position, at) < 14) || Actor.All.Any(a => Flat(a.transform.position, at) < 4)) return;
        Vehicle.Traffic(Random.value < .3f ? "Truck" : "Car", road, at0);
    }
}
