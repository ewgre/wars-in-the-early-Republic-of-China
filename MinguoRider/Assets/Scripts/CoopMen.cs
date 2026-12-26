using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

/// <summary>多人連線：朋友自己帶的兵、同步給朋友的會戰、隊友的位置，以及會戰中倒下只能觀戰。兵由房主的電腦算，朋友只下命令；離開時把活著的帶回自己的世界。</summary>
public static partial class Coop
{
    // ============================================================ 朋友的兵：房主這邊
    /// <summary>朋友的統帥技能決定能帶幾名；整個房間另有總量，人多時大家平分，畫面才不會卡。</summary>
    static int MenMax(Link l) => Mathf.Min(l.lead, Mathf.Max(6, Web.Pick(180, 60, 18) / Mathf.Max(1, links.Count(x => x.ready))));
    static int toldLead; static float leadT;
    /// <summary>朋友這邊：把自己的統帥人數告訴房主，升級後也會更新。</summary>
    static void TellLead(Link l) { int k = Mathf.Min(60, Game.I.BaseMax); if (k == toldLead && Time.realtimeSinceStartup < leadT) return; toldLead = k; leadT = Time.realtimeSinceStartup + 5; l.Send(Pack(M.Lead, w => w.Write((byte)k))); }
    static Link serving; static float menT, mateT;
    /// <summary>正在替朋友算招募的畫面；null 是房主自己。</summary>
    public static bool Serving => serving != null;
    /// <summary>隊伍人數和上限：替朋友算畫面或人在朋友的世界時，用朋友那一隊的數字；-1 是照平常。</summary>
    public static int Squad => serving != null ? serving.men.Count : Guest ? Men.Count : -1;
    public static int SquadMax => serving != null ? MenMax(serving) : menCap;
    public static Vector3 ServeAt => serving.body.transform.position;
    public static void Take(Npc n) { var l = serving; l.units.Add(n.unit); Attach(l, n); menT = 0; }
    static void Attach(Link l, Npc n)
    {
        n.fac = Fac.Player; n.site = null; n.follower = false; n.role = Role.None; n.angry = false; n.target = null; n.title = null; n.pal = l.body; n.palRank = l.men.Count; n.palMode = l.mode; n.palSpot = l.spot; l.men.Add(n); n.Band();
    }
    /// <summary>朋友的兵陣亡：從他的名單拿掉，不算房主的傷亡。</summary>
    public static void Fallen(Npc n) { foreach (var l in links) if (l.men.Remove(n)) { l.units.Remove(n.unit); if (l.ready) Tell(l, "你的一名部下陣亡了"); } n.unit = null; menT = 0; }
    /// <summary>朋友的兵殺敵：士兵自己長經驗，帶兵的朋友分四分之一。</summary>
    public static void MenKill(Npc n, int xp) { if (n.unit != null) n.unit[3] += xp; Reward(n.pal, Mathf.Max(1, xp / 4), 0); }
    static void DropMen(Link l) { foreach (var n in l.men) if (n) UnityEngine.Object.Destroy(n.gameObject); l.men.Clear(); }
    /// <summary>房主讀檔後，朋友的兵照名單重新做出來。</summary>
    static void RaiseMen(Link l) { DropMen(l); int i = 0; foreach (var u in l.units) Attach(l, Game.I.RaiseFor(u, l.body.transform.position + new Vector3(i % 4 * 1.6f - 2.4f, 0, -2 - i++ / 4 * 1.6f))); }
    static void HearOrder(Link l, int mode, Vector3 at)
    {
        if (!l.body || mode != Game.Follow && mode != Game.Hold && mode != Game.Charge && mode != Game.GoTo) return; if (mode == Game.GoTo && (at - l.body.transform.position).sqrMagnitude > 300 * 300) return;
        l.mode = mode; l.spot = at; foreach (var n in l.men) if (n) { n.palMode = mode; n.palSpot = at; n.target = mode == Game.Charge ? n.target : null; n.Rethink(); } menT = 0;
    }
    static void MenTick(float dt)
    {
        if ((mateT -= dt) <= 0) { mateT = .3f; foreach (var l in links) if (l.ready && l.body) { SendMates(l); SendTask(l); } }
        if ((menT -= dt) > 0) return; menT = 1;
        foreach (var l in links)
        {
            if (!l.ready || !l.body) continue; l.men.RemoveAll(n => !n || n.dead); l.units.Clear(); l.units.AddRange(l.men.Where(n => n.unit != null).Select(n => n.unit)); for (int i = 0; i < l.men.Count; i++) l.men[i].palRank = i;
            l.Send(Pack(M.Men, w => { w.Write((byte)MenMax(l)); w.Write((byte)l.mode); w.Write((byte)l.units.Count); foreach (var u in l.units) for (int i = 0; i < Game.UnitLen; i++) w.Write(u[i]); }));
        }
    }

    // ============================================================ 會戰和隊友位置
    static void SendMates(Link l)
    {
        var p = Player.I; var o = links.Where(x => x != l && x.ready && x.body).ToList();
        l.Send(Pack(M.Mates, w => { w.Write((byte)(1 + o.Count)); w.Write(MyName); V(w, p.transform.position); w.Write(p.dead); foreach (var x in o) { w.Write(x.name); V(w, x.body.transform.position); w.Write(x.body.dead); } }));
        var g = Game.I.battle; l.Send(Pack(M.War, w =>
        {
            w.Write(g != null); if (g == null) return; w.Write(g.name); w.Write((byte)g.a); w.Write((byte)g.b); V(w, g.pos); w.Write(g.muster); w.Write((ushort)Mathf.Clamp(g.Na, 0, 60000)); w.Write((ushort)Mathf.Clamp(g.Nb, 0, 60000));
            w.Write((sbyte)g.side); w.Write((byte)g.size); w.Write((byte)(g.site != null ? World.Sites.IndexOf(g.site) : 255)); w.Write(g.live); foreach (float x in Game.I.sideNerve) w.Write(x); w.Write(g.foe ?? "");
        }));
    }
    static void ReadWar(BinaryReader r)
    {
        var g = Game.I; if (!r.ReadBoolean()) { g.battle = null; return; } string name = S(r, 40); int a = r.ReadByte(), b = r.ReadByte(); var pos = V(r); float muster = F(r, 0, 999); int na = r.ReadUInt16(), nb = r.ReadUInt16(), side = r.ReadSByte(), size = Mathf.Clamp(r.ReadByte(), 0, 3), at = r.ReadByte(); bool live = r.ReadBoolean(); float n0 = F(r, 0, 100), n1 = F(r, 0, 100); string foe = r.BaseStream.Position < r.BaseStream.Length ? S(r, 40) : "";
        if (a >= Factions.N || b >= Factions.N) return; var t = g.battle; if (t == null || t.name != name || (int)t.a != a || (int)t.b != b) t = g.battle = new Battle { name = name, a = (Fac)a, b = (Fac)b, asked = true };
        t.foe = foe == "" ? null : foe; t.pos = pos; t.muster = muster; t.side = side; t.size = size; t.live = live; t.site = at < World.Sites.Count ? World.Sites[at] : null; t.ra = na; t.rb = nb - t.Garrison; g.sideNerve[0] = n0; g.sideNerve[1] = n1;
    }
    public struct Mate { public string name; public Vector3 at; public bool down; }
    static readonly List<Mate> mates = new List<Mate>();
    /// <summary>一起玩的其他人，地圖上要標出來。</summary>
    public static IEnumerable<Mate> Mates => Host ? links.Where(l => l.ready && l.body).Select(l => new Mate { name = l.name, at = l.body.transform.position, down = l.body.dead }) : Guest ? mates : Enumerable.Empty<Mate>();
    static void ReadMates(BinaryReader r) { mates.Clear(); int n = Mathf.Min(4, r.ReadByte()); for (int i = 0; i < n; i++) mates.Add(new Mate { name = S(r, 12), at = V(r), down = r.ReadBoolean() }); }
    /// <summary>只告訴朋友，房主自己的畫面已經有了。</summary>
    public static void Share(string s) { foreach (var l in links) if (l.ready) Tell(l, s); }

    // ============================================================ 朋友這邊
    /// <summary>自己在這裡帶的兵，離開時跟著回去。</summary>
    public static readonly List<int[]> Men = new List<int[]>(); static int menCap = 20, menMode;
    static void ReadMen(BinaryReader r)
    {
        menCap = r.ReadByte(); menMode = Mathf.Clamp(r.ReadByte(), 0, 3); int n = Mathf.Min(60, r.ReadByte()); Men.Clear();
        for (int i = 0; i < n; i++) { var u = new int[Game.UnitLen]; for (int k = 0; k < u.Length; k++) u[k] = r.ReadInt32(); if (u[0] < 0 || u[0] > (int)Fac.Japan || u[1] < 0 || u[1] > 3 || u[2] < 0 || u[2] > Game.RankMax || u[4] < 0 || u[4] >= Weapon.All.Length) continue; u[3] = Mathf.Clamp(u[3], 0, 99999); u[5] = u[5] == 1 ? 1 : 0; Men.Add(u); }
    }
    public static void Order(int mode)
    {
        if (Men.Count == 0) { HUD.Toast("你還沒有部下可以指揮"); return; } var at = Player.I.transform.position; if (mode == Game.GoTo && !Game.AimSpot(out at)) { HUD.Toast("那裡走不過去"); return; }
        menMode = mode; up.Send(Pack(M.Order, w => { w.Write((byte)mode); V(w, at); })); HUD.Toast($"全軍：{Game.OrderName[mode]}！"); Sfx.Play("whistle", Player.I.transform.position, .4f);
    }
    /// <summary>朋友的部隊畫面：手下有誰、下命令。</summary>
    public static void MenMenu()
    {
        string s = Men.Count == 0 ? "你還沒有部下。找村長、軍官或酒館掌櫃招募，花你自己的大洋。" : string.Join("\n", Men.GroupBy(Game.KeyOf).Select(g => $"{Game.UnitName(g.Key)}　{g.Count()} 人")) + $"\n\n現在的命令：{Game.OrderName[menMode]}\n離開房間時，活著的部下會跟你回去。";
        var o = new List<(string, Action)>(); if (Men.Count > 0) foreach (int m in new[] { Game.Follow, Game.Charge, Game.Hold, Game.GoTo }) { int k = m; o.Add((Game.OrderName[k], () => Order(k))); } o.Add(("返回", null)); HUD.Menu($"我的部下　{Men.Count}/{menCap}", s, o.ToArray());
    }

    /// <summary>會戰中倒下：等這場打完才回來。</summary>
    public static bool Sitting; static float sitT;
    static bool InBattle { get { var g = Game.I.battle; return g != null && g.live && g.side >= 0 && g.muster <= 0 && (g.pos - Player.I.transform.position).sqrMagnitude < 260 * 260; } }
    public static void Fell() { Sitting = InBattle; DownFor = Sitting ? 0 : 5; sitT = 0; HUD.Toast(Sitting ? "你倒下了，這場會戰打完才能回來" : "你倒下了，等一下就回到房主身邊"); }
    static void SquadTick(float dt)
    {
        var p = Player.I; var g = Game.I;
        if (p.dead && Sitting)
        {
            if (g.battle == null || !g.battle.live) { Sitting = false; DownFor = 3; g.downList.Clear(); }
            else if ((sitT -= dt) <= 0) { sitT = .5f; g.downList.Clear(); g.downList.AddRange(puppets.Values.Where(n => n && !n.dead && n.netSide == 2).OrderBy(n => n.mine ? 0 : n.netLook != null ? 1 : 2)); }
            return;
        }
        if (Sitting) { Sitting = false; g.downList.Clear(); }
        if (p.dead || HUD.Modal) return; if (Input.GetKeyDown(KeyCode.F2)) Order(Game.Follow); if (Input.GetKeyDown(KeyCode.F3)) Order(Game.Charge); if (Input.GetKeyDown(KeyCode.F6)) Order(Game.Hold); if (Input.GetKeyDown(KeyCode.F4) || Input.GetKeyDown(KeyCode.B)) Order(Game.GoTo);
    }
    static void ClearSquad() { NoTask(); toldLead = 0; Men.Clear(); mates.Clear(); menMode = 0; Sitting = false; Game.I.battle = null; Game.I.downList.Clear(); }
    /// <summary>測試用。</summary>
    public static Npc[] FriendMen => links.SelectMany(l => l.men).Where(n => n && !n.dead).ToArray(); public static int MenMode => menMode; public static int FriendMode => links.Count > 0 ? links[0].mode : -1;
}

public partial class Npc
{
    // 朋友的兵：跟著哪個朋友、第幾個、他下的命令
    public Npc pal; public int palRank, palMode; public Vector3 palSpot; public bool mine;
    float PalRange => palMode == Game.Charge ? 70 : palMode == Game.Follow && !pal.dead ? 26 : 45;
    Vector3 PalSlot(Transform t) => t.position - t.forward * (3 + palRank / 5 * 2.2f) + t.right * ((palRank % 5 - 2) * 2);
    /// <summary>離朋友太遠或還沒走到指定位置：先趕路，只理會衝到面前的敵人。</summary>
    bool PalMarch()
    {
        var at = palMode == Game.GoTo ? palSpot : pal.transform.position; if (palMode == Game.Hold || palMode == Game.Charge || pal.dead && palMode == Game.Follow || Gap(at) < (palMode == Game.GoTo ? 9 : 60)) return false;
        target = Search(9); if (target) return true; PalMove(); return true;
    }
    void PalMove()
    {
        if (palMode == Game.Hold) { Halt(); return; } if (palMode == Game.GoTo) { ToPost(palSpot + new Vector3((palRank % 5 - 2) * 1.8f, 0, palRank / 5 * 1.8f)); return; }
        if (palMode == Game.Charge) { Npc foe = null; float best = 220; foreach (var a in All) if (a is Npc e && !e.dead && e.w != null && Game.Hostile(this, e)) { float q = Gap(e.transform.position); if (q < best) { best = q; foe = e; } } if (foe) { Go(foe.transform.position, Mounted ? 9 : 5.2f); return; } }
        if (pal.dead) { Halt(); return; } var s = PalSlot(pal.transform); float d = Gap(s); if (d > 85 && World.OnNav(pal.transform.position - pal.transform.forward * 12, 10, out var tp)) { ag.Warp(tp); return; }
        if (d > 1.6f && World.OnNav(s, 4, out var k)) Go(k, d > 14 ? (Mounted ? 13 : 7.5f) : d > 5 ? 5 : 2.6f); else Halt();
    }
}

public partial class Game
{
    public Npc RaiseFor(int[] u, Vector3 p) => Raise(u, p);
    /// <summary>在朋友的世界招的兵，活著的跟自己回來。</summary>
    public bool BringMen(List<int[]> men) { if (men.Count == 0) return false; int i = 0; foreach (var u in men) Enlist(Raise(u, Player.I.transform.position + new Vector3(i % 5 * 1.6f - 3.2f, 0, -2 - i++ / 5 * 1.6f))); HUD.Toast($"{men.Count} 名部下跟你回來了"); return true; }
}
