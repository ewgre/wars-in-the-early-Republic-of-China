using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>敵軍走到有人在的城前面，就變成一場攻城戰：守軍關城門、上城牆，不會讓他們直接走進來。還有：城都丟光的勢力就算覆滅。</summary>
public partial class Game
{
    // ============================================================ 覆滅
    int fellIn = 20; public bool testFell, testStorm;
    /// <summary>村莊跟著所屬的城；原本的主人已經覆滅，就歸最近的城。</summary>
    void Hamlets()
    {
        foreach (var v in World.Sites)
        {
            if (v.Capturable) continue; var by = v.parent; if (by == null) { if (!Factions.Military(v.owner) || Asleep(v.owner) || Holds(v.owner) > 0) continue; by = World.Sites.Where(s => s.Capturable).OrderBy(s => (s.isle == v.isle ? 0 : 1e5f) + Flat(s.Pos, v.Pos)).First(); }
            if (v.owner == by.owner) continue; v.owner = by.owner; v.clan = by.clan; World.SetFlag(v);
        }
    }
    /// <summary>舊進度裡可能有只剩村莊的勢力：每隔一陣子清點一次。</summary>
    void FellTick()
    {
        if (AutoTest.Running && !testFell || (fellIn -= 1) > 0 || HUD.Modal) return; fellIn = 20; Hamlets();
        for (var f = Fac.Zhi; f <= Fac.Japan; f++) if (Factions.Military(f) && !defeated[(int)f] && !Asleep(f) && Holds(f) == 0) { Fell(f, World.Sites.Any(s => s.home == f && s.Capturable && s.owner == Fac.Player)); CheckUnified(); return; }
    }

    // ============================================================ 敵軍來攻，關城門
    /// <summary>每秒：敵軍逼近你或朋友看得到的城，就地開打攻城戰。</summary>
    void StormTick()
    {
        if (AutoTest.Running && !testStorm) return;
        foreach (var a in armies)
        {
            var s = a.target; if (a.n <= 0 || s == null || !s.Capturable || !s.live || s.filling || defeated[(int)a.fac] || !AtWar(a.fac, s.owner)) continue;
            float edge = s.kind == SiteKind.Town ? s.half : 30; if (Flat(a.pos, s.Pos) > edge + 95) continue;
            if (battle != null && battle.site == s) { if (battle.a == a.fac) Join(battle, a); else HoldOff(a); continue; }
            if (battle != null) { if (battle.live || battle.side >= 0) { HoldOff(a); continue; } FinishBattle(battle, -1); }
            Storm(a, s); return;
        }
    }
    /// <summary>眼下已經有別的大戰：先退回去，等打完再來。</summary>
    void HoldOff(Army a) { PickTarget(a, true); a.wait = 60; foreach (var u in a.units) if (u) { u.march = Spot(a.target); u.home = a.target.Pos; } }

    /// <summary>這支部隊的人原地編入攻城的一方。</summary>
    void Join(Battle g, Army a)
    {
        if (a.live) { a.units.RemoveAll(u => !u || u.dead); foreach (var u in a.units) { if (u.title != a.lord) u.army = null; u.battle = g; u.squad = true; u.wander = 3; u.march = Base(g, true) + new Vector3(Random.Range(-9f, 9f), 0, Random.Range(-9f, 9f)); u.home = u.march.Value; Flag(g, u, 0); g.ua.Add(u); } }
        else g.ra += a.n; a.units.Clear(); a.n = 0; a.live = false; a.wait = 500;
    }
    public void Storm(Army a, Site s)
    {
        var want = a.pos - s.Pos; want.y = 0; if (want.sqrMagnitude < 1) want = Vector3.forward; want.Normalize(); bool mine = Mine(s); int n = a.n;
        var g = new Battle { a = a.fac, b = s.owner, site = s, pos = s.Pos, dir = LandDir(s, want), name = s.name + "攻城戰", muster = 12, side = mine ? 1 : -1, asked = mine, ra = 0, rb = Mathf.Clamp(Mathf.RoundToInt(n * .7f), 6, 14), gateHp = SiegeGate.Full * GateMul(s) };
        s.pool = PoolOf(s); battle = g; toldFight = g; Join(g, a); if (s.works) Unfortify(s);
        if (!mine) { HUD.Toast($"{Factions.Name[(int)g.a]}{a.lord}率軍攻打{s.name}，守軍關上城門！"); return; }
        Warn(s, $"{Factions.Name[(int)g.a]}{a.lord}攻打{s.name}", s.kind == SiteKind.Town ? $"敵軍 {n} 人　守軍 {g.Nb} 人　城門已經關上" : $"敵軍 {n} 人　守軍 {g.Nb} 人");
    }
}
