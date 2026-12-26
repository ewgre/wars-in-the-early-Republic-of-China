using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>全面抗戰以前，日軍不主動攻城，但自己的領地並不平靜：朝鮮獨立軍、原住民抗日隊、馬賊和義勇軍會在城外和駐軍打野戰。只打野外，不影響任何據點。</summary>
public partial class Game
{
    /// <summary>這塊日軍領地上，和駐軍打仗的是誰；日本本土沒有。</summary>
    public string RebelsAt(Site s) => s.owner != Fac.Japan || !s.Capturable || s.East == 1 ? null : s.East == 3 ? "朝鮮獨立軍" : s.East == 2 ? "原住民抗日隊" : Chronicle.JapanWar || Chronicle.Now(Fac.Japan) != null || Chronicle.Year(day) >= 21 ? "抗日義勇軍" : "馬賊";

    /// <summary>輪到安排會戰時先問這裡。替日軍打仗的人大多會接到這種仗；其他人只有人在日軍領地附近才會碰到。</summary>
    bool PickSkirmish()
    {
        if (Chronicle.JapanWar || defeated[(int)Fac.Japan]) return false; bool serve = allegiance == Fac.Japan; if (allegiance != Fac.Player && !serve) return false; var p = Player.I.transform.position;
        var near = World.Sites.Where(s => RebelsAt(s) != null).OrderBy(s => Flat(s.Pos, p)).FirstOrDefault(); if (near == null || !serve && Flat(near.Pos, p) > 420) return false;
        return Random.value < (!serve ? .4f : Chronicle.Now(Fac.Japan) != null ? .4f : .85f) && StartSkirmish();
    }

    /// <summary>在離玩家最近的幾處日軍據點裡挑一處，城外找一塊擺得開的平地開打。</summary>
    public bool StartSkirmish(int size = -1)
    {
        var p = Player.I.transform.position; int isle = World.Isle(p.x, p.z);
        foreach (var s in World.Sites.Where(k => RebelsAt(k) != null).OrderBy(k => (Flat(k.Pos, p) + (k.isle == isle ? 0 : 3000)) * Random.Range(.7f, 1.4f)).Take(4))
        {
            if (!OpenGround(s, out var at, out var dir)) continue; if (size < 0) { float r = Random.value; size = r < .45f ? 0 : r < .85f ? 1 : 2; }
            float k = Random.value; var g = battle = new Battle { a = Fac.Japan, b = Fac.Bandit, foe = RebelsAt(s), pos = at, dir = dir, size = size, muster = 90, ra = Battle.RollMen(size, k, 1), rb = Battle.RollMen(size, k, 1), name = $"{s.name}郊外{Battle.Scale[size]}" };
            HUD.Toast($"號外：{g.name}！{g.Who(true)}與{g.Who(false)}擺開陣勢，{g.ra} 人對 {g.rb} 人，一分半後開戰（按 M 看位置）"); HUD.News($"{g.foe}在{s.name}郊外和日軍對峙");
            if (allegiance == Fac.Japan) { HUD.Toast($"軍令：速往{s.name}郊外參戰！"); Sfx.Play("gong", p, .6f); if (quest == Quest.None && !waypoint.HasValue) SetWaypoint(g.pos); }
            return true;
        }
        return false;
    }

    /// <summary>兩軍相距一百多公尺都要站在平地上，不能壓到河、海和別的據點，而且走得過去。</summary>
    static bool OpenGround(Site s, out Vector3 at, out Vector3 dir)
    {
        at = dir = Vector3.zero;
        for (int i = 0; i < 160; i++)
        {
            float a = Random.value * 6.28f, r = s.r + Random.Range(90f, 230f); var c = new Vector2(s.c.x + Mathf.Cos(a) * r, s.c.y + Mathf.Sin(a) * r); float b = Random.value * 6.28f; var d = new Vector2(Mathf.Cos(b), Mathf.Sin(b)); bool ok = true; float lo = 1e9f, hi = -1e9f;
            for (int k = -2; k <= 2 && ok; k++) { var q = c + d * (k * 36); float h = World.H(q.x, q.y); lo = Mathf.Min(lo, h); hi = Mathf.Max(hi, h); ok = World.Isle(q.x, q.y) == s.isle && World.Shore(q.x, q.y) > 24 && World.RiverDist(q.x, q.y) > 22 && hi - lo < 9 && !World.Sites.Any(w => Vector2.Distance(w.c, q) < w.r + 34); }
            if (!ok) continue; dir = new Vector3(d.x, 0, d.y); at = World.At(c.x, c.y); if (Reach(at + dir * 62, at - dir * 62) && Reach(at + dir * 62, s.Pos + Vector3.right * 4)) return true;
        }
        return false;
    }
}
