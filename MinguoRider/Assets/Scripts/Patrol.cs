using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>夥伴帶兵在外巡邏：和敵將一樣在大地圖上走動，遠處用數字推演，靠近你時變成真人；自己遇到敵軍就打，打贏了把敵將放走。</summary>
public partial class Game
{
    public const int RoamMin = 4; const float Spot0 = 180, Lose0 = 270; static int BandMax => Web.Pick(40, 16, 8);
    static Hero RoamerOf(Actor a) => a is Npc n ? n.hero != null && n.hero.roam ? n.hero : n.lead != null && n.lead.roam ? n.lead : null : null;

    public void SendOut(Hero h)
    {
        if (LedBy(h) < RoamMin) { HUD.Toast($"先撥至少 {RoamMin} 名士兵給{h.name}帶"); HeroMenu(h); return; }
        h.squad.Clear(); foreach (var m in MenOf(h).ToList()) { h.squad.Add(m.unit); party.Remove(m); Destroy(m.gameObject); } foreach (var r in rear.Where(x => x.lead == h).ToList()) { h.squad.Add(r.u); rear.Remove(r); }
        var p = Player.I.transform.position; if (h.npc) { party.Remove(h.npc); Destroy(h.npc.gameObject); } h.npc = null; h.band.Clear(); h.roam = true; h.tired = false; h.at = p + Player.I.transform.right * 8; h.goal = h.at; h.rest = 0; h.clash = -99;
        HUD.Toast($"{h.name}帶著 {h.squad.Count} 名士兵出去巡邏了"); HUD.OpenParty();
    }

    void RoamTick() { foreach (var h in Heroes) if (h.roam) Roam(h); }
    void Roam(Hero h)
    {
        var pl = Player.I.transform.position; if (h.npc) { h.band.RemoveAll(x => !x || x.dead); h.at = h.npc.transform.position; if (Flat(h.at, pl) > Lose0) Fold(h); else TopUp(h); }
        else if (Flat(h.at, pl) < Spot0 && !InRing && World.Shore(h.at.x, h.at.z) > 20) Unfold(h);
        int men = h.squad.Count + 1, isle = World.Isle(h.at.x, h.at.z);
        if (!h.tired && men <= RoamMin) { h.tired = true; var s = Rest(h, isle); if (s != null) { h.goal = s.Pos; HUD.Toast($"{h.name}只剩 {h.squad.Count} 名士兵，先退回{s.name}附近。想補兵就用「召回」叫他回來"); } March(h); }
        Army foe = null; float near = 420; foreach (var a in armies)
        {
            if (a.n <= 0 || !AtWar(Fac.Player, a.fac) || World.Isle(a.pos.x, a.pos.z) != isle) continue; float q = Flat(a.pos, h.at); if (q >= near || h.tired && !h.npc || q > 25 && (h.tired || a.n > men * 1.5f || World.OverSea(new Vector2(a.pos.x, a.pos.z), new Vector2(h.at.x, h.at.z)))) continue; near = q; foe = a;
        }
        if (foe != null)
        {
            if (h.npc) { if (!foe.live && near < 60) Materialize(foe); h.goal = foe.live && foe.units.Count > 0 && foe.units[0] ? foe.units[0].transform.position : foe.pos; March(h); return; }
            if (foe.live) { if (near < 70) Unfold(h); else h.at = Vector3.MoveTowards(h.at, foe.pos, 6); return; }
            if (near >= 25) { h.at = Vector3.MoveTowards(h.at, foe.pos, 6); return; }
            Clash(h, foe); return;
        }
        if (Flat(h.at, h.goal) < 20) { if ((h.rest -= 1) > 0) return; h.rest = Random.Range(12f, 30f); if (h.tired) return; h.goal = NextGoal(h, isle); March(h); return; }
        if (!h.npc) h.at = Vector3.MoveTowards(h.at, new Vector3(h.goal.x, h.at.y, h.goal.z), 6); else if (Random.value < .1f) March(h);
    }
    Site Rest(Hero h, int isle) => World.Sites.Where(s => s.isle == isle && !AtWar(Fac.Player, s.owner)).OrderBy(s => (Mine(s) ? 0 : 1500) + Flat(s.Pos, h.at)).FirstOrDefault();
    /// <summary>在自己的地盤之間走動；還沒有地盤，就在你附近不敵對的地方轉。</summary>
    Vector3 NextGoal(Hero h, int isle)
    {
        var l = World.Sites.Where(s => s.isle == isle && Mine(s) && Flat(s.Pos, h.at) > 40 && !World.OverSea(s.c, new Vector2(h.at.x, h.at.z))).OrderBy(s => Flat(s.Pos, h.at)).Take(5).ToList(); if (l.Count == 0) l = World.Sites.Where(s => s.isle == isle && !AtWar(Fac.Player, s.owner) && Flat(s.Pos, h.at) > 40 && !World.OverSea(s.c, new Vector2(h.at.x, h.at.z))).OrderBy(s => Flat(s.Pos, Player.I.transform.position)).Take(4).ToList();
        if (l.Count == 0) return h.at; var k = l[Random.Range(0, l.Count)]; var off = h.at - k.Pos; off.y = 0; return k.Pos + off.normalized * (k.r + 14);
    }

    /// <summary>離你遠的時候，兩支部隊用數字對打。</summary>
    internal float PatrolOdds(int level, Army a) => (1 + level * .03f) * CorpsPower / LocalStrength(a.fac,a.pos);
    void Clash(Hero h, Army a)
    {
        if (Time.time - Mathf.Max(h.clash, a.clash) > 30) HUD.News($"{h.name}與{Factions.Name[(int)a.fac]}{a.lord}在{World.Sites.OrderBy(s => Flat(s.Pos, h.at)).First().name}附近交戰");
        h.clash = a.clash = a.duel = Time.time; if (Random.value > .25f) return;
        float k = PatrolOdds(h.level,a); int hit = Mathf.Min(a.n, Loss(3, k)), lost = Mathf.Min(h.squad.Count, Loss(3, 1 / k)); a.n -= hit; if (hit > 0) { HeroXp(h, hit * 22); foreach (var u in h.squad) u[3] += hit * 5; }
        for (int i = 0; i < lost; i++) { var u = h.squad[Random.Range(0, h.squad.Count)]; h.squad.Remove(u); mates.Remove(u); }
        if (a.n <= 0) { a.n = 0; a.wait = 100; string t = $"{h.name}打退了{Factions.Name[(int)a.fac]}{a.lord}的部隊，把他放了回去"; HUD.Toast(t); HUD.News(t); }
        else if (h.squad.Count == 0) { string t = $"{h.name}的部隊被{a.lord}打散了，可以用「召回」叫他回來"; HUD.Toast(t); HUD.News(t); Scatter(h); }
    }

    // ------------------------------------------------------------ 靠近時變成真人
    void Unfold(Hero h)
    {
        if (h.npc || Coop.Guest) return; if (!World.OnNav(World.At(h.at.x, h.at.z), 30, out var p)) return; h.at = p; h.npc = Npc.Make(h.model, Fac.Player, p, h.Held, h.mounted, null, true); var n = h.npc; n.hero = h; n.title = h.name; n.maxHp = n.hp = 260; Refit(h); Out(n, p); h.band.Clear(); for (int i = 0; i < BandMax; i++) TopUp(h); March(h);
    }
    void Out(Npc n, Vector3 p) { n.fac = Fac.Player; n.site = null; n.follower = false; n.squad = true; n.home = p; n.wander = 8; n.Band(); }
    void TopUp(Hero h)
    {
        if (h.band.Count >= Mathf.Min(BandMax, h.squad.Count)) return; var u = h.squad.FirstOrDefault(x => !h.band.Any(b => b && b.unit == x)); if (u == null) return; int i = h.band.Count; var p = h.npc.transform.position + new Vector3(i % 5 * 1.8f - 3.6f, 0, -2 - i / 5 * 1.8f); if (!World.OnNav(p, 6, out p)) p = h.npc.transform.position;
        var n = Raise(u, p); n.lead = h; n.dmgMul *= gear; Corps(n); Out(n, p); n.march = h.npc.march; h.band.Add(n);
    }
    void Fold(Hero h) { foreach (var b in h.band) if (b && !b.dead) Destroy(b.gameObject); h.band.Clear(); if (h.npc) { h.at = h.npc.transform.position; if (!h.npc.dead) Destroy(h.npc.gameObject); } h.npc = null; }
    void March(Hero h) { if (!h.npc) return; foreach (var n in h.band.Append(h.npc)) if (n && !n.dead && !n.target) { var q = h.goal + new Vector3(Random.Range(-5f, 5f), 0, Random.Range(-5f, 5f)); n.march = q; n.home = q; } }
    /// <summary>不再巡邏：剩下的兵回到你身邊；離太遠就進最近的城當守軍。</summary>
    void Disband(Hero h, bool lost)
    {
        bool near = Flat(h.at, Player.I.transform.position) < 200; var left = h.squad.ToList(); Fold2(h); h.roam = h.tired = false; h.squad.Clear(); if (lost) return; int k = 0;
        foreach (var u in left) if (near && OwnMen < PartyMax) Enlist(Raise(u, Player.I.transform.position + new Vector3(Random.Range(-5f, 5f), 0, Random.Range(-5f, 5f)))); else { mates.Remove(u); k++; }
        if (k > 0) { var s = World.Sites.Where(x => x.Capturable && Mine(x) && !x.live).OrderBy(x => Flat(x.Pos, h.at)).FirstOrDefault(); if (s != null) s.troops += k; }
    }
    void Fold2(Hero h) { foreach (var b in h.band) if (b && !b.dead) Destroy(b.gameObject); h.band.Clear(); }

    public void RoamMenu(Hero h)
    {
        var s = World.Sites.OrderBy(x => Flat(x.Pos, h.at)).First(); HUD.Menu(h.name, $"等級 {h.level}　　武器　{h.Held.name}\n正在{s.name}附近巡邏，手下 {h.squad.Count} 名士兵。\n他會自己找敵將打，打贏了會把人放走。",
            ("叫他歸隊", () => { if (Recall(h)) HUD.OpenParty(); else RoamMenu(h); }), ("在地圖上標出來", () => { SetWaypoint(h.at); HUD.Toast("已標出他現在的位置"); }), ("返回部隊", HUD.OpenParty)); HUD.back = HUD.OpenParty;
    }

    // ============================================================ 召回：夥伴、馬、車一鍵回到身邊
    public bool CanRecall => !Coop.Guest && (auto != null || steeds.Any(k => k.Adult) || Heroes.Any(h => h.joined || h.metBefore));
    /// <summary>現在能不能叫人過來；可以就回傳 null。</summary>
    string NoRecall() { var p = Player.I; return Coop.Guest ? "在朋友的世界裡叫不過來" : p.dead ? "你還昏迷著" : p.boat ? "人在海上，等靠岸再叫" : InRing ? "比武中不能叫人" : battle != null && battle.live && Flat(battle.pos, p.transform.position) < 300 || FoeNear(p.transform.position, 50) ? "附近在打仗，他們過不來" : null; }
    Vector3 Beside(int i) { var p = Player.I.transform.position; for (int k = 0; k < 10; k++) { float a = (i * 47 + k * 36) * Mathf.Deg2Rad; if (World.OnNav(p + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * (4 + i % 3), 3, out var q)) return q; } return p; }

    public bool Recall(Hero h, bool quiet = false)
    {
        string no = NoRecall(); if (no != null) { HUD.Toast(no); return false; }
        if (h.guard != null) return CallBack(h, true);
        if (h.roam) { var us = h.squad.ToList(); Fold(h); h.roam = h.tired = false; h.squad.Clear(); JoinHero(h); foreach (var u in us) { var n = Raise(u, Beside(Random.Range(0, 8))); Enlist(n); n.lead = h; } HUD.Toast($"{h.name}帶著 {us.Count} 名士兵回來了"); return true; }
        if (h.joined) { if (h.npc) { h.npc.JumpTo(Beside(1)); foreach (var m in MenOf(h).ToList()) m.JumpTo(Beside(Random.Range(0, 8))); if (!quiet) HUD.Toast($"{h.name}回到你身邊了"); } return true; }
        if (!h.metBefore) return false; if (h.npc) { h.tavern?.npcs.Remove(h.npc); Destroy(h.npc.gameObject); h.npc = null; } JoinHero(h); HUD.Toast($"{h.name}回到你身邊了"); return true;
    }
    public bool Recall(Steed k)
    {
        string no = NoRecall() ?? (Holder(k) != null ? $"「{k.Name}」現在由{Holder(k).name}騎著" : k.state != Steed.Home && k.state != Steed.Out ? $"「{k.Name}」{StateText(k)}" : null); if (no != null) { HUD.Toast(no); return false; } if (Player.I.horse && Player.I.horse == k.obj) return true;
        var at = Beside(3 + k.id); if (k.obj) k.obj.JumpTo(at); else Bring(k, at); k.state = Steed.Out; if (calling == k.id) callAt = -1; HUD.Toast($"「{k.Name}」來到你身邊了"); return true;
    }
    public bool RecallCar()
    {
        string no = NoRecall() ?? (auto == null ? "你還沒有車，到城裡找車行老闆買一輛" : auto.until > Clock ? $"車還在修，再等 {Hours(auto.until - Clock)}" : null); if (no != null) { HUD.Toast(no); return false; } if (Player.I.car && Player.I.car == auto.obj) return true;
        carAt = -1; PutCar(Beside(9) + (Beside(9) - Player.I.transform.position).normalized * 2); HUD.Toast("你的車來了"); return true;
    }
    public void RecallAll()
    {
        string no = NoRecall(); if (no != null) { HUD.Toast(no); return; } foreach (var h in Heroes.ToArray()) if (h.joined || h.metBefore) Recall(h, true);
        var k = ById(marked); if (k != null && k.Adult && Holder(k) == null && (k.state == Steed.Home || k.state == Steed.Out)) Recall(k); if (auto != null && auto.until <= Clock) RecallCar(); HUD.Toast("能來的都回到你身邊了");
    }
    public void RecallMenu()
    {
        var p = Player.I.transform.position; var o = new List<(string, Action)> { ("全部叫到身邊（夥伴、哨子叫的馬、車）", () => { RecallAll(); RecallMenu(); }) };
        foreach (var x in Heroes.Where(h => h.joined || h.metBefore)) { var h = x; string at = h.guard != null ? $"鎮守{h.guard.name}" : h.roam ? $"在外巡邏，帶 {h.squad.Count} 人" : !h.joined ? $"失散了，在{h.tavern.name}的酒館" : h.npc && Flat(h.npc.transform.position, p) > 40 ? $"離你 {Flat(h.npc.transform.position, p):0} 公尺" : "在你身邊"; o.Add(($"{h.name}　{at}", () => { Recall(h); RecallMenu(); })); }
        foreach (var x in steeds.Where(k => k.Adult)) { var k = x; string at = k.state == Steed.Out && Holder(k) == null && k.obj ? Flat(k.obj.transform.position, p) < 40 ? "在你身邊" : $"離你 {Flat(k.obj.transform.position, p):0} 公尺" : StateText(k); o.Add(($"「{k.Name}」　{Steed.Grades[k.Grade]}　{at}", () => { Recall(k); RecallMenu(); })); }
        if (auto != null) o.Add(($"{AutoName[auto.kind]}　{(auto.until > Clock ? $"在修，再等 {Hours(auto.until - Clock)}" : "")}", () => { RecallCar(); RecallMenu(); }));
        o.Add(("返回", () => Codex())); HUD.Menu("召回", "點一下，就會回到你身邊。\n被打倒而失散的夥伴也能直接叫回來。附近在打仗的時候叫不動。", o.ToArray()); HUD.back = () => Codex();
    }

    // ============================================================ 強化自己的兵：多的技能點可以花在這裡
    public static readonly string[] CorpsName = { "體格", "火力", "護甲" }; static readonly string[] CorpsNote = { "生命 +3%", "傷害 +3%", "減傷 +2%" }; public const int CorpsMax = 5; public readonly int[] corps = new int[3];
    public static int CorpsCost(int n) => 2 + n; public bool CorpsOpen => allegiance == Fac.Player && Owned > 0; float CorpsPower => 1 + (corps[0] + corps[1] + corps[2]) * .025f;
    static float CorpsMul(int i, int n) => i == 2 ? 1 - n * .02f : 1 + n * .03f;
    /// <summary>把還沒算進去的等級補到這名士兵身上；重複叫也不會疊加。</summary>
    void Corps(Npc n)
    {
        if (!n || n.hero != null || n.net) return; for (int i = 0; i < 3; i++) { if (n.corps[i] == corps[i]) continue; float q = CorpsMul(i, corps[i]) / CorpsMul(i, n.corps[i]); n.corps[i] = corps[i]; if (i == 0) { n.maxHp *= q; n.hp *= q; } else if (i == 1) n.dmgMul *= q; else n.armor *= q; }
    }
    public bool LearnCorps(int i)
    {
        if (!CorpsOpen || corps[i] >= CorpsMax || points < CorpsCost(corps[i])) return false; points -= CorpsCost(corps[i]); corps[i]++; Sfx.Play("coin", Player.I.transform.position);
        foreach (var a in Actor.All) if (a is Npc n && !n.dead && n.fac == Fac.Player && n.netBack == null && n.pal == null && (n.unit != null || n.site != null && Mine(n.site))) Corps(n); return true;
    }
    public void CorpsMenu()
    {
        var o = new List<(string, Action)>(); for (int i = 0; i < 3; i++) { int k = i, c = CorpsCost(corps[i]); bool full = corps[i] >= CorpsMax; o.Add(($"{CorpsName[i]}　{corps[i]}/{CorpsMax}　{(full ? "已練滿" : $"升一級要 {c} 點：{CorpsNote[i]}")}", () => { if (!LearnCorps(k)) HUD.Toast(full ? CorpsName[k] + "已經練滿了" : !CorpsOpen ? "要先有自己的地盤，而且沒有投靠別人" : $"技能點不夠，要 {c} 點，多殺敵升級"); CorpsMenu(); })); }
        o.Add(("返回", SkillMenu)); HUD.Menu("強化自己的兵", $"可用技能點 {points}\n\n你帶的兵、夥伴帶的兵和自己城裡的守軍都會變強，以後招的也算。", o.ToArray()); HUD.back = SkillMenu;
    }
}

public partial class Npc { public readonly int[] corps = new int[3]; }
