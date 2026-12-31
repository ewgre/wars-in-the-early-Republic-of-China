using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>夥伴當將領：自己帶一隊兵、獨立作戰、鎮守城鎮。昏倒了只會失散，裝備還在身上。</summary>
public partial class Game
{
    /// <summary>夥伴能帶多少兵，等級越高越多。他帶的兵不佔你的名額。</summary>
    public static int CapOf(Hero h) => h.lead + h.level / 2 + h.skill[3] * 2;
    public IEnumerable<Npc> MenOf(Hero h) => party.Where(n => n && !n.dead && n.lead == h);
    public int GuardMen(Site s) => Heroes.Where(h => h.guard == s).Sum(h => h.squad.Count + 1);

    /// <summary>撥 k 名某種士兵給夥伴帶。</summary>
    public int Assign(Hero h, int key, int k)
    {
        int n = 0, room = Mathf.Min(k, CapOf(h) - LedBy(h)); foreach (var m in Men(key).Where(x => x.lead == null).Take(room).ToList()) { m.lead = h; n++; } foreach (var r in rear) if (n < room && r.lead == null && KeyOf(r.u) == key) { r.lead = h; n++; }
        HUD.Toast(n > 0 ? $"撥了 {n} 名{UnitName(key)}給{h.name}" : $"{h.name}帶不了更多人了，讓他多殺敵升級"); return n;
    }

    public void AssignAll()
    {
        var leaders = party.Where(n => n && !n.dead && n.hero != null).Select(n => n.hero).ToList();
        var room = leaders.ToDictionary(h => h, h => CapOf(h) - LedBy(h));
        int count = 0;
        Hero Next() => leaders.Where(h => room[h] > 0).OrderBy(h => CapOf(h) - room[h]).FirstOrDefault();
        foreach (var n in party.Where(n => n && !n.dead && n.unit != null && n.lead == null && n.hero == null))
        {
            var h = Next(); if (h == null) break;
            n.lead = h; room[h]--; count++;
        }
        foreach (var r in rear.Where(r => r.lead == null))
        {
            var h = Next(); if (h == null) break;
            r.lead = h; room[h]--; count++;
        }
        HUD.Toast($"已分派 {count} 名士兵");
    }

    /// <summary>還沒撥給夥伴、直接聽你的士兵。</summary>
    IEnumerable<int[]> Loose => party.Where(n => n && n.unit != null && n.lead == null).Select(n => n.unit).Concat(rear.Where(r => r.lead == null).Select(r => r.u));

    void SquadMenu(Hero h)
    {
        var o = new List<(string, Action)>(); int have = LedBy(h);
        foreach (var g in Loose.GroupBy(KeyOf).OrderByDescending(g => g.Count()).Take(6)) { int key = g.Key; o.Add(($"撥 5 名{UnitName(key)}給他（你有 {g.Count()} 名）", () => { Assign(h, key, 5); SquadMenu(h); })); }
        if (have > 0) o.Add(("把兵全部收回來", () => { foreach (var m in MenOf(h).ToList()) m.lead = null; foreach (var r in rear) if (r.lead == h) r.lead = null; SquadMenu(h); }));
        o.Add(("返回", () => HeroMenu(h))); HUD.Menu($"{h.name}的部隊", $"隊長 {h.name}　帶兵 {have}/{CapOf(h)}　　你自己還有 {Loose.Count()} 名\n他帶的兵跟著他走，不佔你的統帥名額。統帥技能越高帶得越多，每個人的上限不一樣。", o.ToArray()); HUD.back = () => HeroMenu(h);
    }

    void HeroOrders(Hero h, List<(string, Action)> o)
    {
        o.Add(($"讓他帶兵　{LedBy(h)}/{CapOf(h)}", () => SquadMenu(h)));
        o.Add((h.free ? "作戰方式：自己找敵人打" : "作戰方式：聽你號令", () => { h.free = !h.free; HeroMenu(h); }));
        o.Add(h.steed > 0 && ById(h.steed) is Steed k ? ($"坐騎「{k.Name}」{(k.state == Steed.Hurt ? "（休養中）" : "")}：牽回馬廄", () => { TakeSteed(h); HeroMenu(h); }) : ("從馬廄挑一匹馬給他騎", (Action)(() => SteedPick(h))));
        o.Add(("派他去保護城鎮", () => GuardPick(h))); o.Add(("派他帶兵在外巡邏，見到敵將就打", () => SendOut(h)));
    }

    void GuardPick(Hero h)
    {
        var p = Player.I.transform.position; var l = World.Sites.Where(s => s.Capturable && Mine(s)).OrderBy(s => Flat(s.Pos, p)).Take(8).ToList(); if (l.Count == 0) { HUD.Toast("你還沒有自己的城鎮"); return; }
        var o = l.Select(x => { var s = x; string who = string.Join("、", Heroes.Where(k => k.guard == s).Select(k => k.name)); return ($"{s.name}　距離 {Flat(s.Pos, p):0} 公尺{(who != "" ? "　已有" + who + "鎮守" : "")}", (Action)(() => { Station(h, s); HUD.OpenParty(); })); }).ToList();
        o.Add(("返回", () => HeroMenu(h))); HUD.Menu("派去保護哪裡？", $"{h.name}會帶著他的 {LedBy(h)} 名士兵過去駐守，敵人來攻就幫忙守城。\n想叫他回來，隨時可以用「召回」。", o.ToArray()); HUD.back = () => HeroMenu(h);
    }

    /// <summary>帶著自己的兵去鎮守；人不在附近時只留下紀錄，靠近才出現。</summary>
    public void Station(Hero h, Site s)
    {
        h.squad.Clear(); foreach (var m in MenOf(h).ToList()) { h.squad.Add(m.unit); party.Remove(m); Destroy(m.gameObject); } foreach (var r in rear.Where(x => x.lead == h).ToList()) { h.squad.Add(r.u); rear.Remove(r); }
        if (h.npc) { party.Remove(h.npc); Destroy(h.npc.gameObject); } h.npc = null; h.guard = s; HUD.Toast($"{h.name}帶著 {h.squad.Count} 名士兵去鎮守{s.name}"); if (s.live) FillGuard(s);
    }

    void FillGuard(Site s)
    {
        void Put(Npc n) { n.fac = Fac.Player; n.site = n.ward = s; n.follower = false; n.home = s.Pos; n.wander = 16; s.npcs.Add(n); n.Band(); }
        foreach (var h in Heroes)
        {
            if (h.guard != s || h.npc) continue; h.npc = Npc.Make(h.model, Fac.Player, Near(s, 9), h.Held, h.mounted, null, true); h.npc.hero = h; h.npc.title = h.name; h.npc.maxHp = h.npc.hp = 260; Refit(h); Put(h.npc);
            foreach (var u in h.squad) { var n = Raise(u, Near(s, 14)); n.lead = h; n.dmgMul *= gear; Corps(n); Put(n); }
        }
    }

    /// <summary>叫回來：一定要人在那座城。</summary>
    public bool CallBack(Hero h, bool force = false)
    {
        var s = h.guard; if (s == null) return false; if (!force && Flat(s.Pos, Player.I.transform.position) > s.r) { HUD.Toast($"{h.name}在{s.name}鎮守，要到當地才能叫他歸隊"); return false; }
        foreach (var a in Actor.All.ToArray()) if (a is Npc n && n.ward == s && n.lead == h) { s.npcs.Remove(n); Destroy(n.gameObject); }
        if (h.npc) s.npcs.Remove(h.npc); h.guard = null; JoinHero(h); foreach (var u in h.squad) { var n = Raise(u, Player.I.transform.position + new Vector3(Random.Range(-5f, 5f), 0, Random.Range(-5f, 5f))); Enlist(n); n.lead = h; }
        h.squad.Clear(); HUD.Toast($"{h.name}帶兵歸隊"); return true;
    }

    public void GuardMenu(Hero h)
    {
        HUD.Menu(h.name, $"等級 {h.level}　　武器　{h.Held.name}\n正在{h.guard.name}鎮守，手下 {h.squad.Count} 名士兵。", ("叫他歸隊", () => { if (Recall(h)) HUD.OpenParty(); else GuardMenu(h); }), ("在地圖上標出來", () => { SetWaypoint(h.guard.Pos); HUD.Toast($"已標出{h.guard.name}"); }), ("返回部隊", HUD.OpenParty)); HUD.back = HUD.OpenParty;
    }

    /// <summary>夥伴離開崗位（昏倒、失散）：剩下的兵歸給你或留下來守城。</summary>
    void Relieve(Hero h, bool lost = false)
    {
        if (h.roam) { Disband(h, lost); return; } foreach (var m in party) if (m && m.lead == h) m.lead = null; var s = h.guard; h.guard = null; if (s == null) { h.squad.Clear(); return; }
        if (s.live) foreach (var a in Actor.All.ToArray()) { if (!(a is Npc n) || n.dead || n.ward != s || n.lead != h) continue; n.lead = null; n.ward = null; if (lost) { s.npcs.Remove(n); Destroy(n.gameObject); } else s.garrison.Add(n); }
        else if (!lost) s.troops += h.squad.Count; h.squad.Clear();
    }

    /// <summary>城丟了：鎮守的夥伴突圍失散，手下的兵沒了。</summary>
    void GuardsLost(Site s) { foreach (var h in Heroes) if (h.guard == s) { Relieve(h, true); Scatter(h); HUD.Toast($"{s.name}失守，{h.name}突圍後下落不明，可到酒館打聽"); } }

    /// <summary>你不在時有人攻城：守軍打光了，夥伴的兵一個一個頂上；都沒了就守不住。</summary>
    public bool GuardHolds(Site s)
    {
        foreach (var h in Heroes) if (h.guard == s && h.squad.Count > 0) { h.squad.RemoveAt(h.squad.Count - 1); s.troops = 1; return true; } return false;
    }

    int[] LeadState() => party.Where(n => n.hero == null).Select(n => n.lead == null ? -1 : Array.IndexOf(Heroes, n.lead)).Concat(rear.Select(r => r.lead == null ? -1 : Array.IndexOf(Heroes, r.lead))).ToArray();
    void SaveGuards(SaveData d)
    {
        d.lead = LeadState(); d.met = Heroes.Select(h => h.metBefore).ToArray(); d.heroFree = Heroes.Select(h => h.free).ToArray(); d.guard = Heroes.Select(h => h.guard == null ? -1 : World.Sites.IndexOf(h.guard)).ToArray();
        d.roam = Heroes.Select(h => h.roam).ToArray(); d.roamAt = Heroes.Select(h => h.at).ToArray(); d.guardUnits = Flat6(Heroes.SelectMany(h => h.squad)); d.guardN = Heroes.Select(h => h.squad.Count).ToArray();
    }
    void ClearGuards() { foreach (var h in Heroes) { if (h.guard != null || h.roam) { Relieve(h, true); Scatter(h); } h.free = false; } }
    void LoadGuards(SaveData d)
    {
        if (d.met != null && d.met.Length == Heroes.Length) for (int i = 0; i < Heroes.Length; i++) { Heroes[i].metBefore = d.met[i]; Heroes[i].free = d.heroFree[i]; }
        var men = party.Where(n => n.hero == null).ToList(); if (d.lead != null && d.lead.Length == men.Count + rear.Count) for (int i = 0; i < d.lead.Length; i++) if (d.lead[i] >= 0) { var by = Heroes[d.lead[i]]; if (i < men.Count) men[i].lead = by; else rear[i - men.Count].lead = by; }
        if (d.guard == null || d.guard.Length != Heroes.Length) return; int at = 0;
        for (int i = 0; i < Heroes.Length; i++)
        {
            var us = new List<int[]>(); for (int k = 0; k < d.guardN[i]; k++) us.Add(Cut(d.guardUnits, at++)); bool ro = d.roam != null && d.roamAt != null && i < d.roam.Length && d.roam[i]; if (d.guard[i] < 0 && !ro) continue; var h = Heroes[i]; if (h.npc) { party.Remove(h.npc); Destroy(h.npc.gameObject); } h.npc = null; h.joined = true; h.guard = ro ? null : World.Sites[d.guard[i]]; h.squad.Clear(); h.squad.AddRange(us); if (ro) { h.roam = true; h.tired = false; h.at = h.goal = d.roamAt[i]; h.rest = 0; } else if (h.guard.live) FillGuard(h.guard);
        }
    }
}

public partial class Npc
{
    /// <summary>lead：帶這名士兵的夥伴；ward：正在鎮守的地方。</summary>
    public Hero lead; public Site ward;
    int Ord => (hero ?? lead) != null && (hero ?? lead).free ? 2 : Game.I.Carried || Gap(Player.I.transform.position) > 240 ? 0 : Game.I.mode[squadId];

    /// <summary>夥伴自己找敵人，他的兵跟著他；沒事做時回傳 false，照一般隊形走。</summary>
    bool Captain()
    {
        if (lead != null && lead.npc && !lead.npc.dead)
        {
            if (!lead.free && Ord != 0) return false; int k = 0; foreach (var m in Game.I.party) { if (m == this) break; if (m && m.lead == lead) k++; } var t = lead.npc.transform; var at = t.position - t.forward * (2.4f + k / 5 * 2) + t.right * ((k % 5 - 2) * 1.8f); float d = Flat2(at - transform.position);
            if (d > 85) JumpTo(at); else if (d > 1.6f && World.OnNav(at, 4, out var s)) Go(s, d > 12 ? (Mounted ? 12 : 7.5f) : d > 4 ? 5 : 2.6f); else Halt(); return true;
        }
        if (hero == null || !hero.free) return false; Actor best = null; float bd = 110; foreach (var a in All) { if (a.dead || !(a is Npc n) || n.fac == Fac.Civil || n.onWall || !Game.Hostile(this, a)) continue; float d = Flat2(a.transform.position - transform.position); if (d < bd) { bd = d; best = a; } }
        if (!best) return false; Go(best.transform.position, Mounted ? 9 : 5.4f); return true;
    }
}