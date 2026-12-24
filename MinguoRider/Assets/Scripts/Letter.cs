using System.Linq;
using UnityEngine;
using UnityEngine.AI;

/// <summary>送信任務：從全地圖走得到的據點隨機挑目的地，越遠報酬越高。</summary>
public partial class Game
{
    public const float LetterMin = 250, LetterFar = 1450;      // 太近的不選；到這個路程就是最高價
    /// <summary>還沒接的委託。from、to 是據點編號，-1 表示沒有。</summary>
    public class Letter { public int from = -1, to = -1, pay, dist, day; }
    public Letter offer = new Letter(); public int lastLetter = -1; int letterTo = -1;
    public int LetterTo => quest == Quest.Letter ? letterTo : -1;

    /// <summary>兩個據點之間實際走路的距離；走不到時回傳 -1。</summary>
    public static float WalkDist(Site a, Site b)
    {
        if (!World.OnNav(a.Pos + Vector3.right * 4, 4, out var p) || !World.OnNav(b.Pos + Vector3.right * 4, 4, out var q)) return -1;
        var path = new NavMeshPath(); if (!NavMesh.CalculatePath(p, q, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) return -1;
        float d = 0; var c = path.corners; for (int i = 0; i + 1 < c.Length; i++) d += Vector3.Distance(c[i], c[i + 1]); return d;
    }

    public static float LetterBase(float dist) => Mathf.Lerp(60, 400, Mathf.InverseLerp(LetterMin, LetterFar, dist));

    /// <summary>這個地方目前的送信委託。同一天重開選單不會重抽，接下或換日後才有新的。</summary>
    public Letter LetterOffer(Site from)
    {
        int f = World.Sites.IndexOf(from);
        if (offer.from == f && offer.day == day && offer.to != lastLetter && offer.to >= 0 && SafeFor(World.Sites[offer.to], from.owner)) return offer;
        offer = new Letter { from = f, day = day };
        foreach (int k in Enumerable.Range(0, World.Sites.Count).Where(i => i != f && i != lastLetter && Flat(World.Sites[i].Pos, from.Pos) < 1250).Where(i => SafeFor(World.Sites[i], from.owner)).OrderBy(_ => Random.value))
        {
            float d = WalkDist(from, World.Sites[k]); if (d < LetterMin) continue;
            offer.to = k; offer.dist = Mathf.RoundToInt(d / 10) * 10; offer.pay = Mathf.RoundToInt(LetterBase(d) * Random.Range(.85f, 1.15f)); break;
        }
        return offer;
    }

    /// <summary>信只送往去得了的地方：不是土匪窩，也不跟你或託付的那一派打仗。</summary>
    static bool SafeFor(Site s, Fac from) => s.owner != Fac.Bandit && !AtWar(Fac.Player, s.owner) && (s.owner == Fac.Player || from == Fac.Player || !AtWar(from, s.owner));
    /// <summary>接下之後對方才變成敵人（或舊存檔就是敵營）：接頭的人改在外圍等，不必闖進去。</summary>
    float LetterReach { get { var s = letterTo >= 0 ? World.Sites[letterTo] : null; return s != null && s.owner != Fac.Player && AtWar(Fac.Player, s.owner) ? s.r + 60 : 14; } }

    string LetterLabel(Letter l)
    {
        var s = World.Sites[l.to];
        return $"任務：送密信到{s.name}（{Factions.Name[(int)s.owner]}，約 {l.dist} 公尺，{l.pay} 大洋）";
    }

    void BeginLetter(Letter l)
    {
        letterTo = lastLetter = l.to; questPos = World.Sites[l.to].Pos; questReward = l.pay;
        questText = $"把密信送到{World.Sites[l.to].name}（{l.pay} 大洋）"; offer = new Letter();
    }

    // 存檔：上次目的地、未接的委託、進行中的送信任務
    int[] LetterState() => new[] { lastLetter, offer.from, offer.to, offer.pay, offer.dist, offer.day, LetterTo, quest == Quest.Letter ? World.Sites.IndexOf(questSite) : -1, questReward, (int)questFac };

    void LoadLetter(int[] d)
    {
        offer = new Letter(); lastLetter = letterTo = -1; int n = World.Sites.Count;
        if (d == null || d.Length != 10) return;      // 舊存檔沒有這一段
        lastLetter = d[0]; if (d[1] >= 0 && d[1] < n && d[2] >= 0 && d[2] < n) offer = new Letter { from = d[1], to = d[2], pay = d[3], dist = d[4], day = d[5] };
        if (d[6] < 0 || d[6] >= n || d[7] < 0 || d[7] >= n) return;
        var keep = offer; quest = Quest.Letter; questSite = World.Sites[d[7]]; questFac = (Fac)d[9]; BeginLetter(new Letter { to = d[6], pay = d[8] }); offer = keep;
    }
}
