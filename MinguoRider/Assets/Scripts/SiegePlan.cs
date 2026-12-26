using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>攻城前的盤算：大概要面對多少人、找盟友幫忙、或者撤退；以及守軍從城裡哪裡冒出來。</summary>
public partial class Game
{
    /// <summary>攻這座城大概會遇到多少守軍，含後面補上來的。army：調集大軍去打，還是只帶自己的人。</summary>
    public (int lo, int hi) Guess(Site s, bool army)
    {
        int z = s.Size, men = (s.live && !s.filling ? s.garrison.Count(n => n && !n.dead) : s.troops + (z == 2 ? 8 : 0)) + GuardMen(s); if (s.kind == SiteKind.Town) men += army ? SideTotal - 14 : OwnGuard(s); else if (army) men += SideTotal - 14; if (army || s.kind == SiteKind.Town) men += Muscle(s);
        return Round(men, Mathf.Min(40, PoolOf(s)));
    }
    static (int, int) Round(int men, int more) => (Mathf.Max(5, Mathf.FloorToInt(men * .9f / 10) * 10), Mathf.CeilToInt((men + more) * 1.05f / 10) * 10);
    static int OwnGuard(Site s) => s.Size == 2 ? 66 : s.Size == 1 ? 56 : 48; static int Muscle(Site s) => s.Size == 2 ? 60 : s.Size == 1 ? 24 : 12;
    public string GuessText(Site s, bool army) { var (a, b) = Guess(s, army); return $"守軍約 {a}～{b} 人"; }

    Site asked; float askTill; public bool testAsk;
    /// <summary>逼近敵城時先問一聲：現在打、找盟友，還是撤。不回答又繼續往前走就當作要打。</summary>
    void AskAssault(Site s)
    {
        asked = s; askTill = Time.time + 40; var o = new List<(string, Action)> { ("攻城", () => Assault(s)) };
        foreach (var f in Helpers(s.owner)) { var x = f; o.Add(($"請{Factions.Name[(int)f]}出兵相助　{OddsWord(AidOdds(f, s.owner))}", () => { if (Assault(s)) CallAlly(x); })); } if (HasInside(s) && !Night) o.Add(("等天黑再打，內應會開門", () => WaitNight(s))); o.Add(("撤退", () => Withdraw(s.Pos)));
        HUD.Menu(s.name, $"{s.name}的守軍發現你們了，正要關城門。\n\n{GuessText(s, false)}\n我方　{Heads + 1} 人\n" + (HasInside(s) ? Night ? "\n城裡有內應，開打後會替你開門。" : "\n城裡有內應，但要等天黑才能開門。" : "") + (Player.I.bombs[3] > 0 ? $"\n你有 {Player.I.bombs[3]} 個炸藥包，這座城的牆要 {WallNeed(s):0} 個才炸得開。" : "") + (s.Size == 2 ? "\n這是大城，援兵不斷，要攻進城中心才會停。" : ""), o.ToArray());
    }

    /// <summary>帶著全隊退到遠處。自己發動的攻城就此結束，幫別人打的就退出。</summary>
    public void Withdraw(Vector3 from)
    {
        var p = Player.I; var g = battle; if (g != null && Flat(g.pos, from) < 60) { if (g.a == Fac.Player) FinishBattle(g, -1); else { if (g.side >= 0 && g.b != Fac.Player) { AddRel(g.side == 0 ? g.a : g.b, -4); g.side = -1; } g.asked = true; } }
        var d = p.transform.position - from; d.y = 0; if (d.sqrMagnitude < 1) d = Vector3.back; d.Normalize(); var to = p.transform.position; float best = -1e9f;
        for (int i = 0; i < 24; i++) { var q = from + Quaternion.Euler(0, (i % 2 == 0 ? 1 : -1) * (i / 4) * 18, 0) * d * (235 + i % 4 * 18); if (World.Shore(q.x, q.z) < 20 || World.RiverDist(q.x, q.z) < 14 || !World.OnNav(World.At(q.x, q.z), 8, out q)) continue; float v = -(i / 4) * 6 - (FoeNear(q, 90) ? 200 : 0) - (World.Sites.Any(s => s.Capturable && Enemy(s.owner) && Flat(s.Pos, q) < s.r + 70) ? 150 : 0); if (v > best) { best = v; to = q; } }
        var h = p.horse; p.Teleport(to); if (h) { h.JumpTo(to); p.Ride(h); } int k = 0; foreach (var n in party) if (n && !n.dead) { float a = k++ * 2.4f; n.target = null; n.JumpTo(to + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (3 + Mathf.Sqrt(k) * 1.2f)); } order = Follow; lastLocal = null; asked = null; HUD.Toast("全隊撤退，暫時甩開了敵人"); Sfx.Play("whistle", to, .5f);
    }

    /// <summary>守軍補人的位置：一律在城裡，挑離攻方遠、玩家看不到的地方。</summary>
    public Vector3 Inside(Site s, Vector3 dir)
    {
        float R = s.kind == SiteKind.Town ? s.half - 14 : 22; var pl = Player.I.transform.position; var cam = Camera.main; var best = s.Pos; float top = -1e9f; dir.y = 0; dir.Normalize();
        for (int i = 0; i < 25; i++)
        {
            var o = i == 0 ? Vector3.zero : Quaternion.Euler(0, (i - 1) % 8 * 45, 0) * Vector3.forward * R * new[] { .35f, .65f, .95f }[(i - 1) / 8]; if (!World.OnNav(World.At(s.c.x + o.x, s.c.y + o.z), 4, out var q)) continue; if (Mathf.Max(Mathf.Abs(q.x - s.c.x), Mathf.Abs(q.z - s.c.y)) > R + 3 || Mathf.Abs(q.y - s.Pos.y) > 3) continue;
            float d = Flat(q, pl); var v = cam.WorldToViewportPoint(q + Vector3.up); bool seen = v.z > 0 && v.x > -.05f && v.x < 1.05f && v.y > -.1f && v.y < 1.1f && !Physics.Linecast(cam.transform.position, q + Vector3.up * 1.4f, Art.StaticMask); float w = -Vector3.Dot(q - s.Pos, dir) * .8f - Flat(q, s.Pos) * .25f - (d < 26 ? 200 - d : 0) - (seen ? 90 : 0) + Random.value * 8; if (w > top) { top = w; best = q; }
        }
        return best;
    }

    /// <summary>城打起來時，附近同一派的部隊進城幫忙守，不會從攻城的人背後冒出來。</summary>
    bool Relieved(Army a)
    {
        var s = battle != null && battle.hard && battle.site.owner == a.fac ? battle.site : World.Sites.FirstOrDefault(x => x.fight > 0 && x.owner == a.fac); if (s == null || Flat(a.pos, s.Pos) > 330) return false;
        if (s.pool < 10000) s.pool += a.n; HUD.Toast($"{Factions.Name[(int)a.fac]}{a.lord}帶 {a.n} 人進城，幫忙守{s.name}"); a.n = 0; a.wait = 150; return true;
    }
}
