using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>投靠某一派當領主：打下的城歸那一派、交給你管；也可以帶著封地自立。日軍的好感只能在戰場上幫忙換來。</summary>
public partial class Game
{
    public const int FriendRel = 40; public const float FiefShare = .6f;
    public bool vassal; bool aiding, granting;
    public bool JapanFriend => rel[(int)Fac.Japan] >= FriendRel;
    public int Fiefs => World.Sites.Count(s => s.fief);
    /// <summary>自己有城，或在別人手下當領主：都能收稅、調兵。</summary>
    public bool Lord => Owned > 0 || vassal;
    static bool Mine(Site s) => s.owner == Fac.Player || s.fief;

    /// <summary>戰場上幫了忙才算數的好感；日軍只認這一種。</summary>
    public void Aid(Fac f, float v)
    {
        int i = (int)f; float r = rel[i]; aiding = true; AddRel(f, v); aiding = false; if (f != Fac.Japan) return;
        if (r <= -20 && rel[i] > -20) { declared[i] = false; foreach (var a in Actor.All) if (a is Npc n && n.fac == f && n.battle == null) { n.angry = false; n.target = null; } HUD.Toast("日軍不再對你開火了"); }
        if (r < FriendRel && rel[i] >= FriendRel) HUD.Toast("日軍把你當成朋友：可以招募日軍，也可以投靠他們當領主");
    }

    /// <summary>在日軍附近幫他們打敵人，每倒一個加一點好感。</summary>
    void HelpJapan(Npc n)
    {
        if (n.fac == Fac.Japan || n.fac >= Fac.Civil || !war[(int)Fac.Japan, (int)n.fac]) return; if (n.battle != null && !(n.battle.side == 0 && n.battle.a == Fac.Japan || n.battle.side == 1 && n.battle.b == Fac.Japan)) return;
        if (Actor.All.Any(a => a is Npc j && !j.dead && j.fac == Fac.Japan && Flat(j.transform.position, n.transform.position) < 70)) Aid(Fac.Japan, .5f);
    }

    /// <summary>和日軍翻臉或離開：手下的日軍全部離去。</summary>
    public int JapanGone()
    {
        bool J(int[] u) => u != null && u[0] == (int)Fac.Japan; int k = 0;
        foreach (var n in party.ToArray()) if (n && J(n.unit)) { party.Remove(n); Destroy(n.gameObject); k++; } k += rear.RemoveAll(r => J(r.u));
        foreach (var s in World.Sites) k += s.stash.RemoveAll(J); foreach (var h in Heroes) k += h.squad.RemoveAll(J);
        foreach (var a in Actor.All.ToArray()) if (a is Npc n && !n.dead && J(n.unit) && (n.post != null || n.ward != null)) { n.site?.npcs.Remove(n); Destroy(n.gameObject); }
        if (k > 0) HUD.Toast($"{k} 名日軍士兵離開了你"); return k;
    }

    // ============================================================ 投靠
    /// <summary>當領主的條件：關係夠好、沒在交戰。</summary>
    public bool CanSwear(Fac f) => !defeated[(int)f] && !AtWar(Fac.Player, f) && rel[(int)f] >= FriendRel && !(vassal && allegiance == f);

    void SwearOption(Fac f, List<(string, Action)> o, Action back)
    {
        if (vassal && allegiance == f) { o.Add(("離開他們，自立門戶", () => LeaveMenu(back))); return; }
        string n = Factions.Name[(int)f]; o.Add(CanSwear(f) ? ($"投靠{n}當領主", () => SwearMenu(f, back)) : ($"投靠{n}當領主（關係需達 {FriendRel}，目前 {rel[(int)f]:0}）", () => { HUD.Toast(f == Fac.Japan ? "日軍不收錢，只能在戰場上幫他們打仗換好感" : "多替他們打仗、完成任務，關係就會上升"); back?.Invoke(); }));
    }

    void SwearMenu(Fac f, Action back)
    {
        string n = Factions.Name[(int)f]; var foes = Enumerable.Range(1, (int)Fac.Japan).Where(k => k != (int)f && !defeated[k] && war[k, (int)f]).Select(k => Factions.Name[k]).ToList();
        HUD.Menu($"投靠{n}當領主？", $"・馬上分到一座城當封地，稅收六成歸你\n・可以調{n}的大軍攻城，打下的城歸{n}，由你管理\n・{n}的敵人都會變成你的敵人：{(foes.Count > 0 ? string.Join("、", foes) : "目前沒有")}\n" + (Owned > 0 ? $"・你現有的 {Owned} 座據點會改掛{n}的旗，仍由你管理\n" : "") + (allegiance != Fac.Player && allegiance != f ? $"・你會離開{Factions.Name[(int)allegiance]}，封地還給他們\n" : "") + (f == Fac.Japan ? "・以後離開日軍，手下的日軍士兵會全部離去\n" : ""),
            ("宣誓效忠", () => Swear(f)), ("再想想", back)); HUD.back = back;
    }

    public bool Swear(Fac f)
    {
        if (!CanSwear(f)) return false; if (allegiance != f) { if (allegiance != Fac.Player) Leave(false); service = 0; Join(f); }
        vassal = true; var p = Player.I.transform.position;
        foreach (var s in World.Sites.Where(s => s.Capturable && s.owner == Fac.Player).ToList()) { granting = true; Capture(s, f); granting = false; s.fief = true; }
        if (Fiefs == 0) { var s = World.Sites.Where(k => k.Capturable && k.owner == f).OrderBy(k => (k == Seat(f) ? 100000 : 0) + Flat(k.Pos, p)).FirstOrDefault(); if (s != null) { s.fief = true; HUD.Toast($"{Factions.Name[(int)f]}把{s.name}封給你管理"); } }
        HUD.Toast($"你成為{Rank}（按 L 管理領地）"); Sfx.Play("gong", p); return true;
    }

    /// <summary>替所屬的一派打下城池：城歸他們，交給你管。</summary>
    void Grant(Site s)
    {
        var f = allegiance; var old = s.owner; string before = Rank; granting = true; Capture(s, f); granting = false; s.fief = vassal = true; money += 150; Aid(f, 10); if (Factions.Military(old) && old != f && !AtWar(f, old))
        {
            // 私自攻城只改個人關係，不替效忠勢力改外交。
            rel[(int)old] = Mathf.Min(-20, rel[(int)old]);
            declared[(int)old] = true;
        }
        HUD.Toast($"{Factions.Name[(int)f]}把{s.name}封給你管理，賞金 150 大洋"); if (before != Rank) HUD.Toast($"你的地位提升為「{Rank}」（按 L 管理領地）");
    }

    // ============================================================ 離開
    public void LeaveMenu(Action back)
    {
        var f = allegiance; string n = Factions.Name[(int)f]; var o = new List<(string, Action)>(); int k = Fiefs;
        if (k > 0) o.Add(($"帶著 {k} 座封地獨立，自創一派（會和{n}開戰）", () => Leave(true))); o.Add((k > 0 ? "交還封地，和平離開" : "離開", () => Leave(false))); o.Add(("留下來", back));
        int j = f == Fac.Japan ? Units.Count(u => u[0] == (int)f) : 0; HUD.Menu($"離開{n}？", "離開後你就是自由之身，打下的城都歸你自己。" + (f == Fac.Japan ? $"\n手下的日軍士兵會全部離去（隊伍裡有 {j} 名）。" : ""), o.ToArray()); HUD.back = back;
    }

    public void Leave(bool keep)
    {
        var f = allegiance; if (f == Fac.Player) return; var mine = World.Sites.Where(s => s.fief).ToList(); allegiance = Fac.Player; vassal = false; foreach (var s in mine) s.fief = false;
        if (f == Fac.Japan) JapanGone();
        if (keep && mine.Count > 0) { DeclareWar(f); foreach (var s in mine) if (s.owner == f) Capture(s, Fac.Player); }
        else { foreach (var h in Heroes) if (h.guard != null && mine.Contains(h.guard)) CallBack(h, true); AddRel(f, -8); HUD.Toast($"你離開了{Factions.Name[(int)f]}，重新成為自由之身"); }
    }
}