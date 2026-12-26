using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

/// <summary>多人連線的對話和馬。對話由房主那邊算，朋友只看到畫面、選選項；雜貨鋪用朋友自己的錢，在自己電腦上算。沒人騎的馬由房主保管，朋友騎走時才交過去。</summary>
public static partial class Coop
{
    // ============================================================ 對話
    static int asked, pageNo; static float askT = -99;
    /// <summary>這些事會改變房主的立場或打開房主的倉庫，朋友不能代談。</summary>
    static readonly string[] HostOnly = { "留下或領回守軍", "打開物品庫", "購買", "管理領地", "防禦工事", "離開部隊", "離開他們", "投靠", "提議", "入伍當兵", "參加", "隨軍出征", "放棄目前任務", "睡覺", "買賣", "領用" };
    /// <summary>朋友：找這個人說話。</summary>
    static Npc askN; public static void Talk(Npc n) { askN = n; int id = puppets.FirstOrDefault(x => x.Value == n).Key; if (id == 0 || Time.realtimeSinceStartup - askT < .4f) return; askT = Time.realtimeSinceStartup; up.Send(Pack(M.Talk, w => { w.Write((ushort)id); w.Write(Game.I.money); })); }

    static bool Near(Link l, Npc n, float r) => n && !n.dead && l.body && !l.body.dead && (n.transform.position - l.body.transform.position).sqrMagnitude < r * r;
    static void HearTalk(Link l, int id)
    {
        var n = ids.FirstOrDefault(x => x.Value == id).Key as Npc; if (!Near(l, n, 9) || n.role == Role.None) { Tell(l, "他走遠了"); return; } if (Game.Hostile(n, Player.I)) { Tell(l, "他不想跟你說話"); return; }
        l.with = n; if (n.role == Role.Stable) Show(l, () => HUD.Menu(n.title, "「朋友的馬都備好了，吹聲哨子就會過來。」", ("告辭", null))); else if (n.role == Role.Dealer) Show(l, () => HUD.Menu(n.title, "「買車是大事，請你們當家的來談。」", ("告辭", null))); else Show(l, () => Game.I.Talk(n));
    }
    static void HearPick(Link l, int no, int i)
    {
        var o = l.page; if (o == null || no != l.pageNo || i >= o.Length) return; l.page = null; if (!Near(l, l.with, 14)) { Tell(l, "他走遠了"); return; } var a = o[i].a; if (a != null) Show(l, a, o[i].t.StartsWith("招募"));
    }
    static void Tell(Link l, string s) => l.Send(Pack(M.Say, w => w.Write(s)));
    /// <summary>在房主這邊算出下一個畫面，但不顯示，改送給朋友。招兵（hire）花朋友自己的錢、兵歸他；其他花的是房主的錢，所以告訴房主一聲。</summary>
    static void Show(Link l, Action a, bool hire = false)
    {
        int m0 = Game.I.money, due = 0; HUD.Sheet g; serving = l.with && l.with.role == Role.Hero ? null : l; if (hire) Game.I.money = l.purse; try { g = HUD.Remote(a); } finally { serving = null; if (hire) { due = Game.I.money - l.purse; Game.I.money = m0; } } l.purse += due; if (Game.I.money < m0) HUD.Toast($"{l.name}用了 {m0 - Game.I.money} 大洋"); l.pageNo = (l.pageNo + 1) % 60000; string text = g.body ?? "";
        if (g.opts != null) { var o = g.opts.Where(x => !HostOnly.Any(k => x.t.StartsWith(k))).ToArray(); if (o.Length < g.opts.Length) text += "\n\n立場、領地和倉庫的事，要由房主來談。"; g.opts = o.Take(60).ToArray(); } l.page = g.opts;
        l.Send(Pack(M.Page, w => { w.Write((ushort)l.pageNo); w.Write(due); w.Write((byte)Mathf.Min(6, g.said.Count)); foreach (var s in g.said.Take(6)) w.Write(s); w.Write((byte)(g.opts?.Length ?? 0)); if (g.opts == null) return; w.Write(g.title ?? ""); w.Write(text); w.Write(g.grouped); foreach (var x in g.opts) { w.Write(x.t); w.Write(x.a != null); } }));
    }
    static string Text(BinaryReader r, int max) { var s = r.ReadString(); s = new string(s.Where(c => c != '<' && c != '>' && (c == '\n' || !char.IsControl(c))).ToArray()); return s.Length > max ? s.Substring(0, max) : s; }
    static void ReadPage(BinaryReader r)
    {
        int no = r.ReadUInt16(), due = Mathf.Clamp(r.ReadInt32(), -99999, 0), k = r.ReadByte(); Game.I.money += due; Cash += due; if (due < 0) Sfx.Play("coin", Player.I.transform.position); for (int i = 0; i < k; i++) HUD.Toast(Text(r, 200)); int n = r.ReadByte(); if (n == 0) return; string t = Text(r, 60), b = Text(r, 3000); bool group = r.ReadBoolean(); var o = new (string, Action)[n];
        var bar = askN; askN = null; for (int i = 0; i < n; i++) { int c = i; string s = Text(r, 300); o[i] = (s, r.ReadBoolean() ? () => { askT = Time.realtimeSinceStartup; up?.Send(Pack(M.Pick, w => { w.Write((ushort)no); w.Write((byte)c); w.Write(Game.I.money); })); } : (Action)null); }
        if (HUD.Modal || Player.I.dead || Time.realtimeSinceStartup - askT > 6) return; if (bar && bar.role == Role.Keeper) o = new[] { ("買賣", (Action)(() => HUD.OpenBag(bar))) }.Concat(o).ToArray(); HUD.Menu(t, b, o); if (group) HUD.Group(o.Select(x => Game.Sort(x.Item1)).ToArray());
    }

    // ============================================================ 朋友在雜貨鋪買賣：用自己的錢，離開時帶回自己的世界
    /// <summary>朋友親手殺敵：經驗和搜到的錢歸他自己。</summary>
    public static void Reward(Npc friend, int xp, int loot) { if (friend.netBack is Link l) l.Send(Pack(M.Reward, w => { w.Write(xp); w.Write(loot); })); }
    public static int Cash, Earned; public static readonly int[] Haul = new int[3], Kept = new int[7];      // 三種補給、四種炸藥
    public static void Deal(int due, IEnumerable<int> got, IEnumerable<int> sold, int[] extra) { Cash += due; foreach (int i in got) Gained.Add(i); foreach (int i in sold) Gone(i); for (int i = 0; i < 3; i++) Kept[i] += extra[i]; }
    public static void Bomb(int k, int n, int cost) { Cash -= cost; Kept[3 + k] += n; }

    // ============================================================ 沒人騎的馬
    static readonly Dictionary<int, Horse> herd = new Dictionary<int, Horse>(); static int horseId; static bool half; static Horse mount; const float HorseSee = 120; const int HorseMost = 24;
    static bool Lend(Horse h) => !h.owned && !h.led && !h.young && Game.I.stray != h;
    static void SendHerd(Link l)
    {
        var at = l.body.transform.position; var near = Horse.All.Where(h => h && !h.dead && !h.rider && !h.Stowed && (h.transform.position - at).sqrMagnitude < HorseSee * HorseSee).OrderBy(h => (h.transform.position - at).sqrMagnitude).Take(HorseMost).ToList();
        l.Send(Pack(M.Herd, w => { w.Write((byte)near.Count); foreach (var h in near) { if (h.netId == 0) h.netId = horseId = horseId % 65000 + 1; w.Write((ushort)h.netId); w.Write((byte)h.coat); w.Write((byte)((Lend(h) ? 1 : 0) | (h.Wild ? 2 : 0) | (h.young ? 4 : 0))); V(w, h.transform.position); w.Write((byte)(Mathf.Repeat(h.transform.eulerAngles.y, 360) / 360 * 255)); w.Write((sbyte)Mathf.Clamp(Mathf.RoundToInt(h.speed * 6), -127, 127)); } }));
    }
    static void ReadHerd(BinaryReader r)
    {
        int n = r.ReadByte(); var have = new HashSet<int>();
        for (int i = 0; i < n; i++)
        {
            int id = r.ReadUInt16(), coat = Mathf.Clamp(r.ReadByte(), 0, 3), f = r.ReadByte(); var p = V(r); float y = r.ReadByte() / 255f * 360, v = r.ReadSByte() / 6f; have.Add(id);
            if (!herd.TryGetValue(id, out var h) || !h) { h = Horse.Make(p, y, false, null, coat); h.Net(id, (f & 2) != 0, (f & 4) != 0); herd[id] = h; } h.free = (f & 1) != 0; h.NetMove(p, y, v);
        }
        foreach (int id in herd.Keys.Where(k => !have.Contains(k)).ToArray()) { if (herd[id]) UnityEngine.Object.Destroy(herd[id].gameObject); herd.Remove(id); }
    }
    /// <summary>朋友要騎這匹馬；0 是吹哨子。</summary>
    public static void AskHorse(int id) { if (Time.realtimeSinceStartup - askT < .4f) return; askT = Time.realtimeSinceStartup; up?.Send(Pack(M.Ride, w => w.Write((ushort)id))); }
    static void HearRide(Link l, int id)
    {
        if (!l.body || l.body.dead || l.body.Mounted) return; var at = l.body.transform.position;
        if (id == 0)
        {
            var spot = at + l.body.transform.right * 3; if (l.pony && !l.pony.dead && !l.pony.rider) { l.pony.JumpTo(spot); Tell(l, "馬來了"); return; } if (Time.realtimeSinceStartup < l.ponyT) { Tell(l, "馬還在路上，等一下再吹"); return; }
            l.ponyT = Time.realtimeSinceStartup + 20; l.pony = Horse.Make(spot, l.body.transform.eulerAngles.y, false); l.pony.friend = l.pony.lent = true; Tell(l, "馬來了"); return;
        }
        var h = Horse.All.FirstOrDefault(x => x && x.netId == id); if (!h || h.dead || h.rider || h.Stowed || !Lend(h) || (h.transform.position - at).sqrMagnitude > 9 * 9) return; if (h == l.pony) l.pony = null;
        l.Send(Pack(M.Steed, w => { V(w, h.transform.position); w.Write(h.transform.eulerAngles.y); w.Write((byte)h.coat); w.Write(h.hp); w.Write(h.maxHp); w.Write(h.top); w.Write(h.tire); })); Horse.All.Remove(h); UnityEngine.Object.Destroy(h.gameObject);
    }
    static void ReadSteed(BinaryReader r)
    {
        var p = V(r); float y = F(r, -720, 720); int coat = Mathf.Clamp(r.ReadByte(), 0, 3); float hp = F(r, 1, 900), max = F(r, 1, 900), top = F(r, 5, 25), tire = F(r, .1f, 3); var me = Player.I;
        var h = Horse.Make(p, y, false, null, coat); h.friend = h.lent = true; h.hp = hp; h.maxHp = max; h.top = top; h.tire = tire; mount = h; if (!me.dead && !me.horse && !me.Driving) me.Ride(h);
    }
    static void MountTick()
    {
        if (!ReferenceEquals(mount, null)) { if (!mount || mount.dead) mount = null; else if (!mount.rider) { var h = mount; mount = null; up.Send(Pack(M.Stay, w => { V(w, h.transform.position); w.Write(h.transform.eulerAngles.y); w.Write((byte)h.coat); w.Write(h.hp); w.Write(h.maxHp); w.Write(h.top); w.Write(h.tire); })); Horse.All.Remove(h); UnityEngine.Object.Destroy(h.gameObject); } }
        var p = Player.I; if (!HUD.Modal && !p.dead && !p.horse && !p.Driving && p.alt == null && Input.GetKeyDown(KeyCode.J)) { Sfx.Play("whistle", p.transform.position); AskHorse(0); }
    }
    /// <summary>朋友下馬了：馬交還給房主保管。</summary>
    static void HearStay(Link l, BinaryReader r)
    {
        var p = V(r); float y = F(r, -720, 720); int coat = Mathf.Clamp(r.ReadByte(), 0, 3); float hp = F(r, 1, 900), max = F(r, 1, 900), top = F(r, 5, 20), tire = F(r, .1f, 3); if (!l.body || Time.realtimeSinceStartup - l.stayT < .3f) return; l.stayT = Time.realtimeSinceStartup; if ((p - l.body.transform.position).sqrMagnitude > 15 * 15) p = l.body.transform.position + l.body.transform.right * 2;
        if (l.pony && !l.pony.rider) Drop(l.pony); var h = l.pony = Horse.Make(p, y, false, null, coat); h.friend = h.lent = true; h.maxHp = max; h.hp = Mathf.Min(hp, max); h.top = top; h.tire = tire;
    }
    static void Drop(Horse h) { if (!h) return; Horse.All.Remove(h); UnityEngine.Object.Destroy(h.gameObject); }
    static void ClearHerd() { foreach (var h in herd.Values) if (h) UnityEngine.Object.Destroy(h.gameObject); herd.Clear(); var m = mount; mount = null; if (m) { if (m.rider) m.rider.Dismount(false); UnityEngine.Object.Destroy(m.gameObject); } }
    static int CoatOf(Actor a) => a is Player p ? p.horse ? p.horse.coat : -1 : a is Npc n ? Array.IndexOf(Horse.Coats, n.netCoat ?? n.Coat ?? "") : -1;
    /// <summary>測試用。</summary>
    public static Horse[] Herd => herd.Values.Where(h => h).ToArray();
}

public partial class HUD
{
    /// <summary>替朋友算的畫面：不碰房主自己的螢幕。</summary>
    public class Sheet { public string title, body; public (string t, Action a)[] opts; public bool grouped; public readonly List<string> said = new List<string>(); }
    static Sheet page2;
    public static Sheet Remote(Action a) { var old = back; var p = page2 = new Sheet(); try { a(); } finally { page2 = null; back = old; } return p; }
}
