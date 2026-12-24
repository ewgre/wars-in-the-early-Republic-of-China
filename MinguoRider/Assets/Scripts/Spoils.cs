using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>戰後清理戰場：槍聲停了之後先有一段無主時間，之後勝方才一件一件撿走武器、把馬牽走。</summary>
public partial class Game
{
    /// <summary>停火後多久，勝方才開始收；玩家要搶就趁這段時間。</summary>
    public const float FreeTime = 25; const float FightR = 45, LootR = 60;
    float spoilTold = -999, sweepTold = -999;

    static bool Fighting(Npc n) => !n.dead && !n.routed && n.target && !n.target.dead;
    /// <summary>會撿東西的只有各派的士兵：不含玩家的人、巡警、平民、敗方殘兵。</summary>
    static bool Looter(Npc n) => !n.dead && !n.aboard && !n.onWall && !n.follower && !n.routed && !n.errand && n.battle == null && n.role == Role.None && !n.target && n.fac > Fac.Player && n.fac <= Fac.Bandit;

    void SpoilTick()
    {
        var men = Actor.All.OfType<Npc>().Where(n => n.fac <= Fac.Bandit && !n.dead).ToList(); var fights = men.Where(Fighting).Select(n => n.transform.position).ToList();
        if (battle != null && battle.live) fights.Add(battle.pos);
        bool Quiet(Vector3 p) { foreach (var f in fights) if (Flat(f, p) < FightR) return false; return true; }
        Component pick = null; float best = 1e9f; var free = men.Where(Looter).ToList(); Npc who = null;
        void Weigh(Component c, Vector3 p, ref float calm, bool isHorse)
        {
            if (!Quiet(p)) { calm = Mathf.Min(calm, 0); return; }
            if ((calm += 1) <= FreeTime || men.Any(n => n.errand == c)) return;
            foreach (var n in free) { if (isHorse && n.led) continue; float d = Flat(n.transform.position, p); if (d < LootR && d < best) { best = d; pick = c; who = n; } }
        }
        foreach (var k in Pickup.All) if (k.spoils) Weigh(k, k.transform.position, ref k.calm, false);
        foreach (var h in Horse.All) if (h.loose && !h.owned && !h.lent && !h.rider && !h.dead) Weigh(h, h.transform.position, ref h.calm, true);
        if (!pick) return;
        who.errand = pick; who.errandUntil = Time.time + 25;      // 每秒最多派一個人，所以是慢慢收走
        if (Flat(who.transform.position, Player.I.transform.position) < 90 && Time.time - sweepTold > 60) { sweepTold = Time.time; HUD.Toast($"{Factions.Name[(int)who.fac]}開始清理戰場，武器和馬會慢慢被收走"); }
    }

    /// <summary>大會戰結束：勝方留下來清理戰場，敗方撤走。</summary>
    void Aftermath(Battle g, int win)
    {
        foreach (var n in g.ua.Concat(g.ub))
        {
            if (!n || n.dead || n.site != null) continue; bool a = g.ua.Contains(n);
            if (win >= 0 && a == (win == 0)) { n.march = null; n.home = n.transform.position; n.wander = 6; n.leaveAt = Time.time + FreeTime + 50; n.leaveTo = Base(g, a); Destroy(n.gameObject, FreeTime + 95); }
            else { n.routed = true; n.march = Base(g, a); Destroy(n.gameObject, 45); }
        }
        if (win >= 0 && g.live && Flat(g.pos, Player.I.transform.position) < 150 && Time.time - spoilTold > 30) { spoilTold = Time.time; HUD.Toast($"戰場上的武器和馬暫時無主，要搶趁現在（約 {FreeTime:0} 秒）"); }
    }

    /// <summary>士兵走到東西旁邊：武器收進行囊，馬就牽在身後。</summary>
    public void Collect(Npc n)
    {
        if (n.errand is Pickup k && k) { n.haul.Add(k.gear >= 0 ? Item.GearBase + k.gear : k.w.Id); Sfx.Play("step", n.transform.position, .6f); Destroy(k.gameObject); }
        else if (n.errand is Horse h && h && !h.rider && !h.owned && !h.lent && !h.dead) { h.led = n; h.loose = false; n.led = h; }
        n.errand = null;
    }

    /// <summary>標成戰利品；傳奇武器留給玩家，士兵不會撿。</summary>
    public static void Spoil(Pickup k) { if (k.gear >= 0 || k.w.tier < 2) k.spoils = true; }

    /// <summary>收了戰利品的人被打死，東西會掉回地上，牽著的馬也重新無主。</summary>
    void SpillHaul(Npc n)
    {
        foreach (int it in n.haul) { var c = Random.insideUnitCircle * 1.6f; var k = Pickup.DropItem(it, n.transform.position + new Vector3(c.x, 0, c.y)); k.spent = false; Spoil(k); }
        n.haul.Clear(); if (n.led) n.led.Freed();
    }
}
