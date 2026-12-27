using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>會戰：在山林野戰或攻城。野戰規模不一，從十幾人的遭遇戰到數百人的決戰。a 是進攻方，b 是防守方。</summary>
public class Battle
{
    public Fac a, b; public Site site; public Vector3 pos, dir; public string name; public int ra, rb, side = -1, kills;   // side：玩家幫 0=a 1=b
    public float muster = 120, wave, shell = 6, t, gateHp = SiegeGate.Full; public bool own, armed, flank; public int inside; public int tanks; public bool live, asked, hard;      // hard：玩家參與進攻，守方會一直補兵，直到城中心被拿下
    public float refill, tail; public float whistle = 14, fought; public int size = 1;      // 野戰規模：0 遭遇戰 1 會戰 2 大會戰 3 決戰
    public static readonly string[] Scale = { "遭遇戰", "會戰", "大會戰", "決戰" }; static readonly int[] MenMin = { 12, 34, 90, 200 }, MenMax = { 24, 60, 160, 320 }; public static readonly int[] Prize = { 120, 250, 450, 800 };
    /// <summary>大多是中小規模；大會戰約兩成，數百人的決戰約一成。</summary>
    public static int RollSize() { float r = Random.value; return r < .3f ? 0 : r < .7f ? 1 : r < .9f ? 2 : 3; }
    /// <summary>一方出多少人：同一場的兩邊差不多，國勢強的多一點。</summary>
    public static int RollMen(int size, float k, float era) => Mathf.Max(8, Mathf.RoundToInt(Mathf.Lerp(MenMin[size], MenMax[size], k) * Random.Range(.85f, 1.15f) * Mathf.Sqrt(era)));
    public readonly List<Npc> ua = new List<Npc>(), ub = new List<Npc>();
    static int Alive(List<Npc> l) => l.Count(n => n && !n.dead && !n.routed);
    public int Garrison => site == null ? 0 : Game.I.GuardMen(site) + Posted; int Posted => site.live ? Alive(site.garrison) : site.troops;
    /// <summary>日軍領地上的地方武裝叫什麼；一般會戰是空的。</summary>
    public string foe; public string Who(bool A) => !A && foe != null ? foe : Factions.Name[(int)(A ? a : b)];
    public Fac aid; public int help;      // 請來的盟友，還有幾人沒到
    public int Na => (own ? Game.I.Raiders(this) + Alive(ua) : ra + Alive(ua)) + (side == 0 ? help : 0); public int Nb => rb + Alive(ub) + Garrison + (side == 1 ? help : 0);
}

public partial class Game
{
    public Battle battle; Site lastSiege; public Site battleSite => battle != null && battle.site != null ? lastSiege = battle.site : lastSiege; float battleCd = 100; const int SideTotal = 40; static int FieldMax => Opt.Scale(Web.Pick(24, 16, 9));

    // ============================================================ 國力平衡：AI 之間會互有勝負，但不會滅國
    float fallCd = 120;
    int Holds(Fac f) => World.Sites.Count(s => s.Capturable && s.owner == f);
    /// <summary>這一派只剩這裡了，連原主也不能收回，否則就滅國了。</summary>
    bool LastStand(Site s) => Holds(s.owner) <= (s.owner == Fac.Bandit ? 2 : 1);
    /// <summary>AI 之間的攻佔限制：不能拿走最後的據點、不能無限擴張、陷落要有間隔。玩家參與的一律不受限。</summary>
    public bool MayTake(Site s, Fac f, bool cooldown = true)
    {
        if (f == Fac.Player || s.owner == Fac.Player || battle != null && battle.site == s && battle.side == 0 && battle.a == f) return true; if (LastStand(s) || cooldown && s.owner == Fac.Japan && Chronicle.JapanWar && Random.value < .8f) return false; if (s.home == f || JoinTakes(s, f) || f == Fac.Japan && Chronicle.JapanWar) return true;      // 抗戰時期日軍不受擴張限制
        if (Holds(f) >= Mathf.Max(4, World.Sites.Count(k => k.Capturable && k.home == f) + 2)) return false;
        return !cooldown || fallCd <= 0;
    }

    /// <summary>失地每隔一陣子有機會被原主收復，不保證成功。</summary>
    void BalanceTick()
    {
        fallCd -= 1;
        foreach (var s in World.Sites)
        {
            if (!s.Capturable || s.owner == s.home || Mine(s) || defeated[(int)s.home] || Allied(s.owner, s.home) || TooEarly(s)) continue;
            if ((s.hold -= 1) > 0 || s.live || (battle != null && battle.site == s)) continue;
            s.hold = Random.Range(180, 420); if (Random.value > (s.owner == Fac.Japan ? Chronicle.JapanWar ? .1f : Chronicle.Won ? .9f : .5f : .5f) || LastStand(s)) continue;      // 抗戰時期淪陷區很難收復，反攻後很快
            Capture(s, s.home); s.troops = 7; HUD.News($"{Factions.Name[(int)s.home]}收復{s.name}");
        }
    }

    // ============================================================ 發起會戰
    void BattleTick()
    {
        HoleTick(); if (battle == null) { if (gates.Count > 0) OpenGates(); if (!AutoTest.Running && (battleCd -= 1) <= 0) { battleCd = 25; PickBattle(); } return; }
        var g = battle; var pl = Player.I; float d = Flat(g.pos, pl.transform.position); g.t += 1;
        if (truce && (g.a == Fac.Nra && g.b == Fac.Red || g.a == Fac.Red && g.b == Fac.Nra)) { FinishBattle(g, -1); return; }
        if (Chronicle.AtPeace(g.a, g.b) || Allied(g.a, g.b)) { FinishBattle(g, -1); return; } if (g.a != Fac.Player && g.b != Fac.Player) SetWar(g.a, g.b, true);      // 打到一半不會談和，否則兩軍會站在一起互相不理
        if ((g.a != Fac.Player && defeated[(int)g.a]) || (g.b != Fac.Player && g.foe == null && defeated[(int)g.b]) || (g.site != null && g.site.owner != g.b)) { FinishBattle(g, -1); return; }
        if (d < 200 + (g.site?.Extra ?? 0) && !g.live) { g.live = true; g.muster = Mathf.Min(g.muster, 14); if (g.site != null) Fortify(g.site); Deploy(g, true, FieldMax); Deploy(g, false, Mathf.Min(FieldMax, g.site != null ? 14 : FieldMax)); CloseGates(g); g.armed = false; ArmBattle(g); if (Shut && g.side != 1) HUD.Toast(g.site.name + "城門緊閉！可以打破城門、架梯子，或用炸藥包炸開城牆"); if (Shut && g.side == 0) HUD.Toast("正門守軍最多；側門守軍少，城門也比較薄"); }
        else if (g.live && g.site == null && g.muster > 0) { int m = Cap(g); foreach (bool A in new[] { true, false }) { int k = (A ? g.ua : g.ub).Count; if (k < m) Deploy(g, A, Mathf.Min(10, m - k), k); } TrenchOrders(g, false); }      // 大軍分批列陣，不會一下子卡住
        else if (g.own && d > 300) { HUD.Toast($"你離開了{g.site.name}，守軍重新開了城門"); FinishBattle(g, -1); return; }
        else if (d > 300 && g.live) { if (MainGate) g.gateHp = MainGate.hp; OpenGates(); g.live = false; g.ra += Recall(g.ua); g.rb += Recall(g.ub); }
        if (d < 170 && !g.asked && !pl.dead && !HUD.Modal) AskSide(g);
        if (g.muster > 0) { if ((g.muster -= 1) <= 0) { Coop.Share($"{g.name}開打！{g.Who(true)}{(g.site != null ? "攻城" : "對陣")}{g.Who(false)}"); HUD.Toast($"{g.name}開打！{g.Who(true)}{(g.site != null ? "攻城" : "對陣")}{g.Who(false)}"); } if (g.muster <= 0 && g.live && g.site == null && World.DigAt(g.pos) != null) HUD.Toast("這是壕溝戰：聽到哨音就是衝鋒，躲在壕溝裡比較不會中彈"); return; }
        if (g.live) LiveBattle(g);
        else
        {
            int hit = Mathf.Max(1, Mathf.Max(g.Na, g.Nb) / 45);      // 人越多，每秒倒下的也越多
            if (Random.value < .45f + (g.site != null && Mine(g.site) ? DefSum(g.site) * .05f : 0)) g.ra = Mathf.Max(0, g.ra - hit);
            if (Random.value < .45f / (g.site != null ? Grip(g.site) : 1)) { if (g.rb > 0) g.rb = Mathf.Max(0, g.rb - hit); else if (g.site != null && (g.site.troops > 0 || !GuardHolds(g.site))) g.site.troops--; }
        }
        if (Mathf.Min(g.own ? 99 : g.Na, g.Nb) <= 3) g.tail++;      // 打到其中一邊輸光；殘兵卡在找不到的地方時，拖久了才判定
        int hold = Mathf.Max(g.Na, g.Nb) >= 8 ? 30 : 90;      // 人數懸殊就不必陪最後幾個人耗
        if (g.Nb <= 0 || g.tail > hold && g.Nb <= 3) FinishBattle(g, 0); else if (g.Na <= 0 || !g.own && g.tail > hold && g.Na <= 3) FinishBattle(g, 1); else if (g.t > (g.hard ? 1800 : 1400 + g.size * 500)) FinishBattle(g, g.Na > g.Nb ? 0 : 1);
    }

    /// <summary>測試用：不等時間，馬上安排下一場。</summary>
    public Battle SimBattle() { battle = null; PickBattle(); return battle; }

    /// <summary>從軍時所屬的部隊總要有仗打：附近沒有敵對的軍閥，就向最近的一派開戰。</summary>
    void FindEnemy()
    {
        var me = allegiance; if (me == Fac.Player || defeated[(int)me]) return; Fac pick = me; float best = 1e9f;
        for (var f = Fac.Zhi; f <= Fac.Japan; f++)
        {
            if (f == me || defeated[(int)f] || !Closest(me, f, out var x, out var y)) continue; float d = Flat(x, y); if (AtWar(me, f) && d < 650) return;
            if (f == Fac.Japan || AtWar(me, f) || Allied(me, f) || me >= Fac.Nra && f >= Fac.Nra || Chronicle.Fixed(me, f, day)) continue; if (d < best) { best = d; pick = f; }
        }
        if (pick == me || Chronicle.AtPeace(me, pick)) return; SetWar(me, pick, true); rel[(int)pick] = Mathf.Min(rel[(int)pick], -30); HUD.Toast($"號外：{Factions.Name[(int)me]}向{Factions.Name[(int)pick]}開戰！");
    }

    void PickBattle()
    {
        if (PickSkirmish()) return; FindEnemy(); bool duty = allegiance != Fac.Player && Random.value < .88f;      // 從軍時大多打自己部隊的仗
        var p = Player.I.transform.position; float best = 1e9f; Battle pick = null;
        for (var a = Fac.Player; a <= Fac.Japan; a++)
        {
            if (a == Fac.Player ? Owned == 0 : defeated[(int)a]) continue;
            for (var b = Fac.Player; b <= Fac.Japan; b++)
            {
                if (a == b || !AtWar(a, b) || (b == Fac.Player ? Owned == 0 : defeated[(int)b]) || (a == Fac.Player && Random.value < .5f)) continue;
                if (!Closest(a, b, out var ca, out var cb) || Flat(ca, cb) > 650) continue;
                bool calm = a == Fac.Japan && !Chronicle.Attacks(b); if (calm && allegiance != Fac.Japan) continue;      // 抗戰前日軍不主動出擊
                bool siege = !calm && Random.value < .5f && a != Fac.Player; Site s = null; Vector3 at;
                if (siege)
                {
                    s = World.Sites.Where(k => k.Capturable && k.owner == b && k.calm <= 0).OrderBy(k => (MayTake(k, a, false) ? 0 : 1000) + Flat(k.Pos, ca) * (k.home == a ? .5f : 1)).FirstOrDefault(); if (s == null) continue; at = s.Pos;
                }
                else at = FieldFor(ca, cb);
                float score = Flat(at, p) * Random.Range(.6f, 1.6f) * (Chronicle.Front(a, b) ? .5f : 1) * (duty && (a == allegiance || b == allegiance) ? .005f : 1); if (score < best) { best = score; pick = new Battle { a = a, b = b, site = s, pos = at }; }
            }
        }
        if (pick != null) StartBattle(pick.a, pick.b, pick.site);
    }

    Vector3 CenterOf(Fac f) { var l = World.Sites.Where(s => s.Capturable && s.owner == f).ToList(); if (l.Count == 0) return Vector3.zero; var v = Vector3.zero; foreach (var s in l) v += s.Pos; return v / l.Count; }
    static Vector3 FieldFor(Vector3 a, Vector3 b) { var f = World.Fields.OrderBy(x => Flat(new Vector3(x.x, 0, x.y), (a + b) / 2)).First(); return World.At(f.x, f.y); }

    /// <summary>野戰時一邊最多同時上場幾人；其餘是後備，隨倒隨補。玩家帶的兵越多，兩軍上場的就少一點，畫面才順。</summary>
    int Cap(Battle g) => g.site != null || g.size < 2 ? FieldMax : Mathf.Min(Opt.Scale(Web.On ? Web.Phone ? 12 : 26 : g.size == 2 ? 46 : 70), Mathf.Max(FieldMax, (300 - party.Count) / 2));

    /// <summary>自己帶兵攻城時，還站著的有幾人。</summary>
    public int Raiders(Battle g) => (Player.I.dead ? 0 : 1) + party.Count(n => n && !n.dead && Flat(n.transform.position, g.pos) < 260) + rear.Count;

    public void StartBattle(Fac a, Fac b, Site site, int size = -1)
    {
        var g = new Battle { a = a, b = b, site = site, ra = SideTotal + (site != null && site.kind == SiteKind.Town ? 16 + (site.Size == 2 ? 12 : 0) : 0), rb = site != null ? SideTotal - 14 : SideTotal }; if (site != null && Mine(site)) g.ra -= 14;
        if (site == null) { g.size = size >= 0 ? size : AutoTest.Running ? 1 : Battle.RollSize(); if (size >= 0 || !AutoTest.Running) { float k = Random.value; g.ra = Battle.RollMen(g.size, k, Chronicle.Era(a)); g.rb = Battle.RollMen(g.size, k, Chronicle.Era(b)); } }
        if (!Closest(a, b, out var ca, out var cb)) { ca = CenterOf(a); cb = CenterOf(b); }
        if (site != null)
        {
            g.pos = site.Pos; g.name = site.name + "攻城戰"; g.dir = World.Sites.Where(k => k.Capturable && k.owner == a && k != site).OrderBy(k => Flat(k.Pos, site.Pos)).Select(k => k.Pos).DefaultIfEmpty(ca).First() - site.Pos; g.dir.y = 0; if (g.dir.sqrMagnitude < 1) g.dir = Vector3.forward; g.dir.Normalize();
            g.dir = LandDir(site, g.dir);
        }
        else
        {
            g.pos = FieldFor(ca, cb); g.name = World.FieldName[Array.FindIndex(World.Fields, f => Mathf.Abs(f.x - g.pos.x) < 1 && Mathf.Abs(f.y - g.pos.z) < 1)] + Battle.Scale[g.size];
            g.dir = ca - cb; g.dir.y = 0; if (g.dir.sqrMagnitude < 1) g.dir = Vector3.right; g.dir.Normalize(); var dg = World.DigAt(g.pos); if (dg != null) g.dir = Vector3.Dot(g.dir, dg.Axis) >= 0 ? dg.Axis : -dg.Axis;      // 兩軍各占一條壕溝
        }
        battle = g; if (a == Fac.Player) g.side = 0; else if (b == Fac.Player) g.side = 1; g.asked = g.side >= 0;
        HUD.Toast($"號外：{g.name}！{Factions.Name[(int)a]}與{Factions.Name[(int)b]}{(g.site != null ? "調集兵馬" : $"擺開陣勢，{g.ra} 人對 {g.rb} 人，地形是{GroundOf(g)}")}，約兩分鐘後開戰（按 M 看位置）");
        if (site != null) { g.gateHp = SiegeGate.Full * GateMul(site); site.pool = PoolOf(site); if (site.works) Unfortify(site); } Harden(g);      // 防線照敵人來的方向重擺
        if (g.side >= 0) { SetWaypoint(g.pos); Sfx.Play("gong", Player.I.transform.position); }
        else if (allegiance != Fac.Player && (a == allegiance || b == allegiance)) { HUD.Toast($"軍令：{Factions.Name[(int)allegiance]}全軍集結{(site != null ? site.name : g.name)}，速往參戰！"); Sfx.Play("gong", Player.I.transform.position, .6f); if (quest == Quest.None && !waypoint.HasValue) SetWaypoint(g.pos); }
    }

    /// <summary>領主花錢調集大軍攻城；沒指定就打最近的敵方據點。</summary>
    public void RaiseArmy(Site t = null)
    {
        var p = Player.I.transform.position; if (t == null) t = World.Sites.Where(s => s.Capturable && s.owner != Fac.Player && s.owner != allegiance && s.owner != Fac.Bandit && AtWar(Fac.Player, s.owner)).OrderBy(s => Flat(s.Pos, p)).FirstOrDefault();
        if (t == null) { HUD.Toast("要先向某一國宣戰"); return; }
        if (battle != null) { HUD.Toast("眼下已有一場大會戰，等它結束再出兵"); return; }
        if (!Pay(300)) return; StartBattle(allegiance, t.owner, t);
        if (allegiance != Fac.Player) { var g = battle; g.side = 0; g.asked = true; Harden(g); SetWaypoint(g.pos); }      // 當領主時調的是主公的軍隊
    }
    void AskSide(Battle g)
    {
        g.asked = true; Coop.Share($"{g.name}：房主正在決定幫哪一方"); string a = g.Who(true), b = g.Who(false);
        HUD.Menu(g.name, $"{a}（{g.Na} 人）正要{(g.site != null ? "進攻" : "迎戰")}{b}（{(g.site != null ? "約 " + Few(g) : g.Nb + "")} 人）。{(g.site == null ? $"戰場是{GroundOf(g)}。" : "")}\n\n帶著部隊加入一方，打贏可得 {Battle.Prize[g.size]} 大洋，每擊倒一人另有 8 大洋。\n炮火不長眼，小心頭上。",
            ($"幫助{a}" + Quit(g.b), () => TakeSide(0)), ($"幫助{b}" + Quit(g.a), () => TakeSide(1)), ("在旁觀戰", null), ("撤退", () => Withdraw(g.pos)));
    }

    string Few(Battle g) { var (x, y) = Round(g.Nb, g.hard ? 0 : Muscle(g.site) + Mathf.Min(40, PoolOf(g.site))); return $"{x}～{y}"; }

    /// <summary>野戰場地的地形，例如巷戰、遺跡、叢林。</summary>
    static string GroundOf(Battle g) { int i = World.FieldAt(g.pos, 5); return i < 0 ? "空地" : World.KindName[(int)World.Kinds[i]]; }

    string Quit(Fac foe) => allegiance != Fac.Player && allegiance == foe ? "（會離開現在的部隊）" : "";

    public void TakeSide(int k)
    {
        var g = battle; if (g == null) return; g.side = k; g.asked = true; var foe = k == 0 ? g.b : g.a;
        if (allegiance == foe) Leave(false); if (g.foe == null || k == 1) AddRel(foe, -8); HUD.Toast($"你加入了{g.Who(k == 0)}的陣營"); Coop.Share($"房主加入了{g.Who(k == 0)}的陣營");
        Harden(g); foreach (var n in g.ua) Flag(g, n, 0); foreach (var n in g.ub) Flag(g, n, 1);
    }

    static void Flag(Battle g, Npc n, int s) { if (!n) return; n.ally = g.side == s && n.fac != Fac.Player; n.angry = g.side >= 0 && g.side != s; }

    // ============================================================ 現場
    static Vector3 Base(Battle g, bool A) => g.site == null ? g.pos + g.dir * (A ? 62 : -62) : g.pos + g.dir * (A ? (g.site.kind == SiteKind.Town ? g.site.half + 44 : 104) : g.site.kind == SiteKind.Town ? g.site.half - 26 : 14);

    void Deploy(Battle g, bool A, int n, int off = 0)
    {
        bool aid = g.help > 0 && g.side == (A ? 0 : 1); var l = A ? g.ua : g.ub; var f = aid ? g.aid : A ? g.a : g.b; bool deep = !A && g.site != null && g.hard && !Shut && g.muster <= 0; var at = aid && A ? Behind(Player.I, 38) : deep ? Inside(g.site, g.dir) : Base(g, A); var fwd = A ? -g.dir : g.dir; var right = Vector3.Cross(Vector3.up, fwd); int wide = g.site != null && !A ? 5 : g.site == null && g.size > 1 ? 10 + g.size * 4 : 10;
        for (int i = 0; i < n; i++)
        {
            if (aid) { if (g.help-- <= 0) { g.help = 0; return; } } else { if ((A ? g.ra : g.rb) <= 0) return; if (A) g.ra--; else g.rb--; }
            var p = at + right * (((i + off) % wide - (wide - 1) / 2f) * 2.4f) - fwd * ((i + off) / wide * 2.6f); p.y = World.H(p.x, p.z); if (deep || aid) World.OnNav(p, 6, out p);
            var u = i + off == 0 && Factions.Warlord(f) ? GuardRider(f, p) : Soldier(f, p, null, i % 8 == 7); if (!A && !aid && g.site != null && Mine(g.site)) Toughen(u, g.site); if (!A && !aid && g.own && Web.Phone) { u.maxHp = u.hp *= 1.5f; u.dmgMul *= 1.4f; } u.squad = true; u.battle = g; u.wander = 3; if (i + off == 0) { u.chief = true; u.title = "帶隊官"; } Flag(g, u, A ? 0 : 1); u.transform.rotation = Quaternion.LookRotation(fwd); l.Add(u);
        }
    }

    static int Recall(List<Npc> l) { int k = 0; foreach (var n in l) if (n && !n.dead) { k++; Destroy(n.gameObject); } l.Clear(); return k; }

    void LiveBattle(Battle g)
    {
        g.ua.RemoveAll(n => !n || n.dead || n.routed); g.ub.RemoveAll(n => !n || n.dead || n.routed);
        if (g.site != null) foreach (var n in g.site.garrison) Flag(g, n, 1);
        InsideTick(g); if ((g.wave -= 1) <= 0)                                                    // 援軍分批上陣，並讓沒目標的人往敵人推進
        {
            int cap = Cap(g), more = cap > FieldMax ? 12 : 6; g.wave = 3; if (g.ua.Count <= cap - more) Deploy(g, true, more); if (g.ub.Count <= (g.hard && g.site.Size == 2 ? HardMax : cap) - more) Deploy(g, false, more);
            if (Shut) SiegeOrders(g); else if (!TrenchOrders(g, true)) {
            Orders(g.ua, g.site == null ? g.ub : g.ub.Concat(g.site.garrison.Where(n => n && !n.dead)).ToList(), Base(g, false), 999); Orders(g.ub, g.own ? party.Where(n => n && !n.dead).ToList() : g.ua, g.own ? g.site.Pos : Base(g, true), g.site != null ? 60 : 999); if (g.hard) for (int i = 0; i < g.ua.Count; i += 2) if (!g.ua[i].target) g.ua[i].march = g.site.Pos; }      // 一半的人直取城中心
        }
        if (g.hard && !g.site.seized && (g.refill -= 1) <= 0) { g.refill = 8; int k = Mathf.Min(g.site.pool, g.site.Size == 2 ? 8 : 4); if (g.rb < 12) { g.rb += k; g.site.pool -= k; } }
        if ((g.shell -= 1) <= 0) { g.shell = Random.Range(3f, 8f) * (Hist ? .6f : 1) / (g.size > 1 ? g.size : 1); var l = g.foe != null || Random.value >= .5f ? g.ub : g.ua; if (l.Count > 0) { var c = Random.insideUnitCircle * 9; Shell(l[Random.Range(0, l.Count)].transform.position + new Vector3(c.x, 0, c.y)); } }
    }

    static void Orders(List<Npc> l, List<Npc> foes, Vector3 fallback, float range)
    {
        foreach (var n in l)
        {
            if (n.target) continue; Npc best = null; float d = range;
            foreach (var f in foes) { float q = Flat(f.transform.position, n.transform.position); if (q < d) { d = q; best = f; } }
            if (best) n.march = best.transform.position; else if (foes.Count == 0) n.march = fallback;
        }
    }

    static void Shell(Vector3 p)
    {
        p.y = World.Ground(p); Sfx.Play("boom", p, .8f);
        Art.Puff(p + Vector3.up, new Color(1, .6f, .2f, .9f), 18, 1.6f, 6, .5f); Art.Puff(p + Vector3.up, new Color(.35f, .3f, .24f, .8f), 26, 2.2f, 5, 1.8f);
        foreach (var a in Actor.All.ToArray()) { if (a.dead) continue; float r = Vector3.Distance(a.transform.position, p); if (r < 5) a.Damage((5 - r) * (a is Player ? 7 : 16), null, a.Chest, Vector3.up); }
    }

    /// <summary>win：0 進攻方勝 1 防守方勝 -1 不了了之。</summary>
    /// <summary>測試用：戰事不分勝負直接結束，城門重開。</summary>
    public void StopBattle() { if (battle != null) FinishBattle(battle, -1); }
    void FinishBattle(Battle g, int win)
    {
        foreach (var n in g.ub) if (n && !n.dead && (n.onWall || n.posting)) n.Unpost(g.dir, Random.value);
        OpenGates(); battle = null; battleCd = allegiance != Fac.Player ? Random.Range(45, 85) : Random.Range(90, 150); if (Down && g.side >= 0 && win >= 0) { verdict = g.side == win ? 1 : -1; downCheck = 0; }
        if (win >= 0)
        {
            string w = g.Who(win == 0), l = g.Who(win != 0);
            if (g.live || g.side >= 0) { HUD.Toast($"{g.name}結束：{w}擊敗{l}"); Coop.Share($"{g.name}結束：{w}擊敗{l}"); } else HUD.News($"{g.name}：{w}擊敗{l}");
            if (g.side == win) { int m = Battle.Prize[g.size] + g.kills * 8; money += m; if ((g.side == 0 ? g.a != Fac.Player : g.b != Fac.Player) && (g.foe == null || g.side == 0)) Aid(win == 0 ? g.a : g.b, 15); HUD.Toast($"戰功封賞 {m} 大洋（擊倒 {g.kills} 人）"); Sfx.Play("gong", Player.I.transform.position, .7f); if (step == 3) step = 4; }
            if (win == 0 && g.site != null)
            {
                if (g.side == 0 || MayTake(g.site, g.a, false)) { int left = g.Na; if (g.side == 0 && g.a == allegiance && g.a != Fac.Player) Grant(g.site); else Capture(g.site, g.a); if (!g.site.live) g.site.troops = Mathf.Clamp(left / 2, 5, 12); }
                else { g.site.troops = Mathf.Max(3, g.site.troops); HUD.News($"{w}攻破{g.site.name}外圍，劫掠後撤兵"); }
            }
        }
        Comrades(g); Aftermath(g, win);
    }
}
