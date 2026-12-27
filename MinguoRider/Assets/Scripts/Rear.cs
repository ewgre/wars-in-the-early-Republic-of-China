using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>後備：手機記憶體有限，畫面上同時只站得下一部分部下，其餘的只留紀錄跟在後面，前面有人倒下就補上來。
/// 人數、軍餉、升級、名冊和存檔都照樣算他們。電腦上這份名單永遠是空的。</summary>
public partial class Game
{
    public class Rear { public int[] u; public Hero lead; }
    public readonly List<Rear> rear = new List<Rear>(); float rearT;
    /// <summary>測試時可以改；0 是照平台決定。</summary>
    public static int BodyTest; public static int BodyMax => BodyTest > 0 ? BodyTest : Web.Phone ? 24 : Web.On ? 100 : 9999;
    /// <summary>隊伍總人數，含後備。</summary>
    public int Heads => Coop.Squad >= 0 ? Coop.Squad : party.Count + rear.Count;
    /// <summary>自己直接帶的人；將領帶的兵不算在名額裡。</summary>
    public int OwnMen => Coop.Squad >= 0 ? Coop.Squad : party.Count(n => n && n.lead == null) + rear.Count(r => r.lead == null);
    public int LedMen => Heads - OwnMen;
    /// <summary>隊伍裡所有士兵的紀錄，先是在場的，再是後備。</summary>
    public IEnumerable<int[]> Units => party.Where(n => n && n.unit != null).Select(n => n.unit).Concat(rear.Select(r => r.u));
    public int CountOf(int key) => Units.Count(u => KeyOf(u) == key);
    public int LedBy(Hero h) => MenOf(h).Count() + rear.Count(r => r.lead == h);

    public void RearTick(float dt)
    {
        foreach (var r in rear) if (r.lead != null && (!r.lead.joined || r.lead.guard != null || r.lead.roam)) r.lead = null;
        if (party.Count > BodyMax) { Pack(); return; }
        if (InRing || rear.Count == 0 || (rearT -= dt) > 0 || party.Count >= BodyMax || Player.I.boat || Player.I.dead && battle == null) return; rearT = 1;
        var q = rear[0]; rear.RemoveAt(0); var n = Raise(q.u, Behind(Player.I, 26)); Enlist(n); n.lead = q.lead;
    }
    /// <summary>超出上限的人退到後備：先挑離你最遠的，夥伴一定留著。</summary>
    void Pack()
    {
        var p = Player.I.transform.position; foreach (var n in party.Where(x => x && !x.dead && x.unit != null).OrderByDescending(x => Flat(x.transform.position, p)).Take(party.Count - BodyMax).ToList()) { rear.Add(new Rear { u = n.unit, lead = n.lead }); party.Remove(n); Destroy(n.gameObject); }
    }
}