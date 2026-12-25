using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>川軍各部的一次械鬥：a 打 b 的防區。離玩家遠的時候用數字推演。</summary>
public class Feud
{
    public int a, b, na = 14, nb = 14, side = -1, kills; public Site site; public Vector3 pos, dir; public float muster = 70, t, wave; public bool live, asked; public readonly List<Npc> ua = new List<Npc>(), ub = new List<Npc>();
    static int Up(List<Npc> l) => l.Count(n => n && !n.dead && !n.routed); public int A => na + Up(ua); public int B => nb + Up(ub);
    public string Title => $"{Game.ClanName[a]}攻打{Game.ClanName[b]}";
}

public partial class Site { /// <summary>川軍的城歸哪一部：0 劉湘 1 楊森 2 劉文輝。</summary>
    public int clan = -1; }
public partial class Npc { /// <summary>正在械鬥的川軍屬於哪一部；平常是 -1。</summary>
    public int clan = -1; }

/// <summary>川軍不是一家人：劉湘、楊森、劉文輝各有防區，三天兩頭互相打，玩家可以幫其中一方。</summary>
public partial class Game
{
    public static readonly string[] ClanName = { "劉湘", "楊森", "劉文輝" }; static readonly string[][] Turf = { new[] { "重慶", "萬縣", "巴山村" }, new[] { "成都", "劍門關" }, new[] { "瀘州", "打箭爐", "巴塘", "竹溪村" } };
    public Feud feud;
    void InitClans() { for (int c = 0; c < 3; c++) foreach (var n in Turf[c]) SiteOf(n).clan = c; }
    IEnumerable<Site> ClanSites(int c) => World.Sites.Where(s => s.Capturable && s.owner == Fac.Chuan && s.clan == c);
    /// <summary>川軍收回來的城，歸最近的那一部。</summary>
    void AssignClan(Site s) { var near = World.Sites.Where(k => k != s && k.Capturable && k.owner == Fac.Chuan && k.clan >= 0).OrderBy(k => Flat(k.Pos, s.Pos)).FirstOrDefault(); s.clan = near != null ? near.clan : 0; }
    /// <summary>這座城的守將：川軍的城掛各部自己的將領。</summary>
    string OfficerTitle(Site s) => s.owner == Fac.Chuan && s.clan > 0 && s.kind == SiteKind.Town ? ClanName[s.clan] : s.kind == SiteKind.Town ? Factions.Of(s.owner).ruler : Factions.Name[(int)s.owner] + "守將";
    public string Turfs => string.Join("、", Enumerable.Range(0, 3).Where(c => ClanSites(c).Any()).Select(c => $"{ClanName[c]} {ClanSites(c).Count()} 處"));

    void FeudMonth() { foreach (var s in World.Sites) if (s.owner != Fac.Chuan) s.clan = -1; else if (s.clan < 0) AssignClan(s); if (feud == null && !AutoTest.Running && Random.value < .14f * Mathf.Sqrt(3f / Pace)) StartFeud(); }

    /// <summary>找一對相鄰的防區打起來。抗戰開始後各部出川，不再內鬥。</summary>
    public bool StartFeud()
    {
        if (saga == 0 || Chronicle.JapanWar || defeated[(int)Fac.Chuan]) return false; var l = Enumerable.Range(0, 3).Where(c => ClanSites(c).Any()).ToList(); if (l.Count < 2) return false; int a = l[Random.Range(0, l.Count)];
        var from = ClanSites(a).ToList(); var s = World.Sites.Where(k => k.Capturable && k.owner == Fac.Chuan && k.clan >= 0 && k.clan != a && (battle == null || Flat(battle.pos, k.Pos) > 260)).OrderBy(k => from.Min(q => Flat(q.Pos, k.Pos)) * Random.Range(.7f, 1.4f)).FirstOrDefault(); if (s == null) return false;
        var f = feud = new Feud { a = a, b = s.clan, site = s, pos = WildSpot(s, s.r + 50, s.r + 95) }; f.dir = f.pos - s.Pos; f.dir.y = 0; f.dir.Normalize(); string say = $"川軍內鬥：{f.Title}的{s.name}"; HUD.Toast("號外：" + say + "，約一分鐘後開打（按 M 看位置）"); HUD.News(say); return true;
    }

    void FeudTick()
    {
        var f = feud; if (f == null) return; if (f.site.owner != Fac.Chuan || f.site.clan != f.b || Chronicle.JapanWar || battle != null && battle.site == f.site) { EndFeud(-1); return; }
        var p = Player.I; float d = Flat(f.pos, p.transform.position); int most = Web.Phone ? 6 : 10;
        if (d < 190 && !f.live) { f.live = true; f.muster = Mathf.Min(f.muster, 12); } else if (d > 290 && f.live) { f.live = false; f.na += Pull(f.ua); f.nb += Pull(f.ub); }
        if (f.live && (f.wave -= 1) <= 0) { f.wave = 9; Send(f, true, most); Send(f, false, most); }
        if (d < 130 && !f.asked && !p.dead && !HUD.Modal && !AtWar(Fac.Player, Fac.Chuan)) AskFeud(f);
        if (f.muster > 0) { if ((f.muster -= 1) <= 0) { HUD.Toast($"{f.Title}，開打了！"); f.wave = 0; } return; }
        f.t += 1; if (!f.live) { if (Random.value < .32f) f.na--; if (Random.value < .32f) f.nb--; }
        if (f.A <= 1 || f.B <= 1 || f.t > 420) EndFeud(f.A >= f.B ? 0 : 1);
    }
    static int Pull(List<Npc> l) { int n = l.Count(x => x && !x.dead); foreach (var x in l) if (x) Destroy(x.gameObject); l.Clear(); return n; }

    void Send(Feud f, bool A, int most)
    {
        var l = A ? f.ua : f.ub; l.RemoveAll(n => !n || n.dead); int k = Mathf.Min(most - l.Count, A ? f.na : f.nb); var at = f.pos + f.dir * (A ? 30 : -30);
        for (int i = 0; i < k; i++)
        {
            World.OnNav(at + new Vector3(Random.Range(-9f, 9f), 0, Random.Range(-9f, 9f)), 8, out var q); if (q == Vector3.zero) q = at; var n = Soldier(Fac.Chuan, q, null, false); n.squad = true; n.clan = A ? f.a : f.b; n.home = f.pos; Colour(f, n); l.Add(n); if (A) f.na--; else f.nb--;
        }
        foreach (var n in l) if (n && !n.target) n.march = (f.muster > 0 ? at : f.pos) + new Vector3(Random.Range(-8f, 8f), 0, Random.Range(-8f, 8f));
    }
    static void Colour(Feud f, Npc n) { if (f.side < 0) return; bool mine = n.clan == (f.side == 0 ? f.a : f.b); n.ally = mine; n.angry = !mine; }

    void AskFeud(Feud f)
    {
        f.asked = true; HUD.Menu("川軍內鬥", $"{ClanName[f.a]}的人馬（{f.A} 人）正要搶{ClanName[f.b]}的{f.site.name}（{f.B} 人）。\n都是川軍，為了防區打了又和、和了又打。\n\n幫一方打贏可得 180 大洋，每擊倒一人另有 8 大洋。幫哪一邊都不會得罪川軍。",
            ("幫" + ClanName[f.a], () => SideFeud(0)), ("幫" + ClanName[f.b], () => SideFeud(1)), ("在旁觀戰", null));
    }
    public void SideFeud(int k) { var f = feud; if (f == null) return; f.side = k; f.asked = true; foreach (var n in f.ua.Concat(f.ub)) if (n) Colour(f, n); HUD.Toast($"你站在{ClanName[k == 0 ? f.a : f.b]}這一邊"); }

    /// <summary>win：0 攻方贏，1 守方贏，-1 不了了之。</summary>
    void EndFeud(int win)
    {
        var f = feud; feud = null; foreach (var n in f.ua.Concat(f.ub)) if (n) { n.clan = -1; n.angry = false; n.ally = true; n.march = null; n.target = null; if (!n.dead) Destroy(n.gameObject, 14); }
        if (win < 0) return; string who = ClanName[win == 0 ? f.a : f.b], say = win == 0 ? $"{who}奪下{f.site.name}" : $"{who}守住了{f.site.name}";
        if (win == 0)
        {
            f.site.clan = f.a; foreach (var v in World.Sites) if (v.parent == f.site && v.owner == Fac.Chuan) v.clan = f.a;
            foreach (var a in Actor.All.ToArray()) if (a is Npc n && n.role == Role.Officer && n.site == f.site && !n.dead) { n.role = Role.None; Destroy(n.gameObject); } if (f.site.live) EnsureOfficer(f.site);
        }
        HUD.News("川軍內鬥：" + say); if (f.live || f.side >= 0) HUD.Toast(say); if (f.side == win && !Player.I.dead) { int pay = 180 + f.kills * 8; money += pay; AddRel(Fac.Chuan, 8); int k = 0; while (k < 2 && party.Count < PartyMax) { Recruit(Fac.Chuan, 3); k++; } Sfx.Play("coin", Player.I.transform.position); HUD.Toast($"{who}謝你 {pay} 大洋" + (k > 0 ? $"，另撥 {k} 名精兵跟你走" : "")); }
        else if (f.side >= 0) HUD.Toast("你幫的那一方輸了");
        if (Enumerable.Range(0, 3).Count(c => ClanSites(c).Any()) == 1 && World.Sites.Any(s => s.owner == Fac.Chuan)) HUD.News($"{who}統一了四川");
    }
}
