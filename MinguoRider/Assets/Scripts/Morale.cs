using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>士氣：身邊倒人、隊長陣亡、側背挨打、寡不敵眾都會讓人動搖；垮了就潰逃，要有人去收攏。</summary>
public partial class Game
{
    public const float NerveBase = 70; float moraleT, routAt = -99, rallyAt = -99; int routFoe, routMine; public int Routs, RoutsMine;
    public static bool Morale => I && !Coop.Guest;
    /// <summary>三隊和會戰兩方的平均士氣，給畫面用。</summary>
    public readonly float[] squadNerve = { NerveBase, NerveBase, NerveBase }, sideNerve = { NerveBase, NerveBase };
    public static string NerveWord(float v) => v >= 76 ? "高昂" : v >= 50 ? "穩定" : v >= 28 ? "動搖" : "快垮了";
    public static Color NerveColor(float v) => v >= 76 ? new Color(.6f, 1, .5f) : v >= 50 ? new Color(.95f, .85f, .4f) : v >= 28 ? new Color(1, .6f, .25f) : new Color(1, .3f, .22f);
    static bool SameSide(Npc a, Npc b) => a.fac == b.fac && a.clan == b.clan || (a.follower || a.ally) && (b.follower || b.ally);
    /// <summary>這一帶的頭：隊長、帶隊官、敵將、夥伴。</summary>
    static bool Chief(Npc n) => n.chief || n.hero != null || IsCaptain(n) || n.army != null && n.title == n.army.lord;

    /// <summary>有人倒下，附近看到的人都受影響。</summary>
    void Shock(Npc n)
    {
        if (!Morale || n.fac > Fac.Bandit) return; bool lead = Chief(n); float r = lead ? 34 : 15; var p = n.transform.position;
        foreach (var a in Actor.All) { if (a == n || !(a is Npc m) || m.dead || m.fac > Fac.Bandit) continue; float d = Flat(m.transform.position, p); if (d > r) continue; if (SameSide(m, n)) m.Spook(lead ? 24 : d < 7 ? 8 : 5); else if (Hostile(m, n) || m.fac == Fac.Player) m.nerve = Mathf.Min(100, m.nerve + (lead ? 12 : 2.5f)); }
        if (lead && !n.follower && (n.ally || Hostile(n, Player.I)) && Flat(p, Player.I.transform.position) < 70) HUD.Toast(n.ally ? "友軍的帶隊官倒下了，陣腳開始亂" : "敵方帶隊官倒下了，他們開始動搖！");
    }

    static readonly bool[,] foeOf = new bool[Factions.N, Factions.N]; readonly Dictionary<long, int[]> cells = new Dictionary<long, int[]>(); readonly Stack<int[]> idleCells = new Stack<int[]>();
    /// <summary>每秒一次：看身邊敵我人數，慢慢回穩或更慌。</summary>
    void MoraleTick()
    {
        if (!Morale) return; const float C = 14; foreach (var c in cells.Values) { System.Array.Clear(c, 0, c.Length); idleCells.Push(c); } cells.Clear(); long Key(int x, int z) => (long)x << 32 ^ (uint)z;
        for (int a = 0; a < Factions.N; a++) for (int b = 0; b < Factions.N; b++) foeOf[a, b] = AtWar((Fac)a, (Fac)b); var pl = Player.I; var at = pl.transform.position; bool calm = true;
        foreach (var a in Actor.All) { if (!(a is Npc n) || n.dead || n.w == null || n.fac > Fac.Bandit) continue; if (n.target || n.Fleeing) calm = false; if (n.Fleeing) continue; long k = Key(Mathf.FloorToInt(n.transform.position.x / C), Mathf.FloorToInt(n.transform.position.z / C)); if (!cells.TryGetValue(k, out var c)) cells[k] = c = idleCells.Count > 0 ? idleCells.Pop() : new int[Factions.N]; c[(int)n.fac]++; }
        float floor = NerveBase + Spirit; var sum = new float[3]; var cnt = new int[3]; var ss = new float[2]; var sc = new int[2];
        foreach (var a in Actor.All)
        {
            if (!(a is Npc n) || n.dead || n.fac > Fac.Bandit) continue; if (!n.Steady && !n.Fleeing)
            {
                float rest = n.follower ? floor + (Captains > 0 ? 6 : 0) : NerveBase, v = 3;
                if (!calm && n.target)
                {
                    int f = 0, e = 0, x = Mathf.FloorToInt(n.transform.position.x / C), z = Mathf.FloorToInt(n.transform.position.z / C), me = (int)n.fac; for (int i = -1; i < 2; i++) for (int j = -1; j < 2; j++) if (cells.TryGetValue(Key(x + i, z + j), out var c)) for (int q = 0; q < c.Length; q++) if (c[q] > 0) { if (q == me) f += c[q]; else if (foeOf[me, q]) e += c[q]; }
                    v = e > f * 2 + 2 ? -3 : e * 3 > f * 4 ? -1 : 1.5f; if (n.follower) v += Down ? -1.5f : Flat(at, n.transform.position) < 25 ? 1 : 0;
                }
                n.nerve = n.nerve < rest ? Mathf.Min(rest, n.nerve + Mathf.Max(v, -4)) : v < 0 ? n.nerve + v : Mathf.Max(rest, n.nerve - .5f); if (n.nerve < 12) n.Spook(0);
            }
            if (n.follower) { sum[n.squadId] += n.Fleeing ? 0 : n.nerve; cnt[n.squadId]++; } if (battle != null && n.battle == battle) { int s = n.fac == battle.a ? 0 : 1; ss[s] += n.Fleeing ? 0 : n.nerve; sc[s]++; }
        }
        for (int i = 0; i < 3; i++) squadNerve[i] = cnt[i] > 0 ? sum[i] / cnt[i] : floor; for (int i = 0; i < 2; i++) sideNerve[i] = sc[i] > 0 ? ss[i] / sc[i] : NerveBase;
    }

    /// <summary>有人撐不住跑了：人一多就提醒玩家。</summary>
    public void Broke(Npc n)
    {
        Routs++; bool own = n.follower; if (own) RoutsMine++; if (Time.time - routAt > 7) { routAt = Time.time; routFoe = routMine = 0; } if (Flat(n.transform.position, Player.I.transform.position) > 90) return;
        if (own) { if (++routMine == 3) HUD.Toast(Web.Phone ? "弟兄們撐不住往後跑了！打開指揮按「隨我來」把人收攏" : "弟兄們撐不住往後跑了！按 F2 把人收攏"); } else if (!n.ally && Hostile(n, Player.I) && ++routFoe == 4) { HUD.Toast("敵人撐不住，開始潰逃了！"); foreach (var m in party) if (m) m.nerve = Mathf.Min(100, m.nerve + 8); }
        if (Random.value < .5f) HUD.Say(n, Cry(n, 1)); Sfx.Play("shout", n.transform.position, .45f);
    }
    /// <summary>主將把跑散的弟兄叫回來：六十公尺內聽得到。</summary>
    public int Rally()
    {
        int k = 0; foreach (var n in party) if (n && !n.dead && Flat(n.transform.position, Player.I.transform.position) < 60) { if (n.Fleeing) k++; n.Steel(Time.time - rallyAt > 20 ? 14 : 0); } rallyAt = Time.time; if (k > 0) HUD.Toast($"{k} 名弟兄停下腳步，回到你身邊"); return k;
    }

    // ============================================================ 兩道新命令：繞後、佔高地
    readonly float[] flankT = new float[3]; readonly int[] flankOn = new int[3];
    /// <summary>繞到敵人側後方，到了就衝進去。沒指定隊伍時只派騎兵。</summary>
    public bool Flank(int mask)
    {
        Regroup(true); if (mask == 7 && squadN[2] > 0) mask = 4; bool any = false;
        for (int i = 0; i < 3; i++)
        {
            if ((mask >> i & 1) == 0 || squadN[i] == 0 || !foeAt[i].HasValue) continue; var f = foeAt[i].Value; var mid = Vector3.zero; int k = 0; foreach (var a in Actor.All) if (a is Npc e && !e.dead && !e.follower && e.w != null && Flat(e.transform.position, f) < 30 && Hostile(e, Player.I)) { mid += e.transform.position; k++; } if (k > 0) f = mid / k;
            var d = f - squadAt[i]; d.y = 0; if (d.sqrMagnitude < 1) continue; d.Normalize(); var side = Vector3.Cross(Vector3.up, d); float best = -1e9f; Vector3 go = default; foreach (int s in new[] { -1, 1 }) foreach (float r in new[] { 42f, 30f }) { var p = f + side * s * r + d * 14; if (!World.OnNav(World.At(p.x, p.z), 8, out var q)) continue; float v = r - Flat(q, squadAt[i]) * .3f; if (v > best) { best = v; go = q; } }
            if (best < -1e8f) continue; mode[i] = GoTo; spot[i] = go; var face = f - go; face.y = 0; spotDir[i] = face.normalized; flankOn[i] = 1; flankT[i] = Time.time + 25; any = true;
        }
        if (!any) { HUD.Toast("附近沒有敵人可以繞"); return false; } foreach (var n in party) if (n) n.Rethink(); HUD.Toast($"{Who(mask)}：繞到側面，再衝進去！"); Sfx.Play("whistle", Player.I.transform.position, .4f); return true;
    }
    /// <summary>到附近最高、看得到敵人的地方架槍。沒指定隊伍時只派槍兵。</summary>
    public bool HighGround(int mask)
    {
        Regroup(true); if (mask == 7 && squadN[1] > 0) mask = 2; bool any = false; float up = 0;
        for (int i = 0; i < 3; i++)
        {
            if ((mask >> i & 1) == 0 || squadN[i] == 0) continue; var c = squadAt[i]; float h0 = World.H(c.x, c.z), best = .3f; Vector3 go = default; for (int x = -7; x <= 7; x++) for (int z = -7; z <= 7; z++)
            {
                var p = World.At(c.x + x * 8, c.z + z * 8); float far = Flat(p, c); if (far > 58) continue; float v = p.y - h0 - far * .02f; if (foeAt[i].HasValue) { float e = Flat(p, foeAt[i].Value); if (e < 22) continue; v -= Mathf.Max(0, e - 60) * .05f; } if (v <= best || !World.OnNav(p, 3, out var q) || Physics.CheckSphere(q + Vector3.up * 1.6f, .7f, Art.StaticMask)) continue; best = v; go = q;
            }
            if (best <= .3f) continue; mode[i] = GoTo; flankOn[i] = 0; spot[i] = go; var d = foeAt[i].HasValue ? foeAt[i].Value - go : Ahead; d.y = 0; spotDir[i] = d.normalized; up = Mathf.Max(up, go.y - h0); any = true;
        }
        if (!any) { HUD.Toast("附近沒有更高的地方"); return false; } foreach (var n in party) if (n) n.Rethink(); HUD.Toast($"{Who(mask)}：佔住高地架槍！（高出 {up:0.0} 公尺）"); Sfx.Play("whistle", Player.I.transform.position, .4f); return true;
    }
    void FlankTick()
    {
        for (int i = 0; i < 3; i++) { if (flankOn[i] == 0) continue; if (mode[i] != GoTo || squadN[i] == 0) { flankOn[i] = 0; continue; } if (Flat(squadAt[i], spot[i]) > 13 && Time.time < flankT[i]) continue; flankOn[i] = 0; mode[i] = Charge; foreach (var n in party) if (n && n.squadId == i) { n.nerve = Mathf.Min(100, n.nerve + 10); n.Rethink(); } HUD.Toast($"{SquadName[i]}：從側面衝進去了！"); var who = party.FirstOrDefault(n => n && !n.dead && n.squadId == i); if (who) HUD.Say(who, Cry(who, 0)); Sfx.Play("shout", squadAt[i], .8f); }
    }
}

public partial class Npc
{
    /// <summary>nerve：士氣 0～100。chief：帶隊的人，倒下時全隊動搖。</summary>
    public float nerve = Game.NerveBase; public bool chief; float runTill = -1; int broke; Vector3 runFrom;
    public bool Fleeing => Time.time < runTill;
    /// <summary>不會潰逃的人：高手、夥伴、比武的、有職務的、牆上和碉堡裡的。</summary>
    public bool Steady => legend || hero != null || duel || net || captive > 0 || role != Role.None || fac > Fac.Bandit || neutral || w == null || chief;
    bool Rooted => onWall || posting || Climbing || aboard || dug.HasValue || gun != null || bunker != null || lad || gate && Game.I.Shut || Game.I.IsCarrier(this);
    /// <summary>越老練越穩得住。</summary>
    float Grit => (unit != null ? unit[2] == 0 ? 1.1f : unit[2] == 1 ? .85f : unit[2] == 2 ? .65f : .45f : 1) * (elite ? .7f : 1) * (origin == Fac.Japan || fac == Fac.Japan ? .7f : fac == Fac.Bandit ? 1.25f : 1) * (Game.IsCaptain(this) ? .4f : 1);
    public void Spook(float v) { if (!Game.Morale || Steady || dead) return; nerve = Mathf.Clamp(nerve - v * Grit, 0, 100); if (nerve < 12 && !Fleeing && !Rooted) Break(); }
    void Break()
    {
        broke++; if (target) runFrom = target.transform.position; else { float b = 90; runFrom = transform.position + transform.forward; foreach (var a in All) if (a != this && !a.dead && Game.Hostile(this, a)) { float q = Flat2(a.transform.position - transform.position); if (q < b) { b = q; runFrom = a.transform.position; } } } runTill = Time.time + Random.Range(8f, 13f); nerve = 30; target = null; errand = null; think = 0; fresh = true;
        if (battle != null && battle.site == null && !follower && (broke > 1 || Random.value < .4f)) { routed = true; runTill = Time.time + 60; Destroy(gameObject, 38); }      // 野戰裡有些人一跑就不回來了
        Game.I.Broke(this);
    }
    /// <summary>被叫住：停下來，士氣補一點。</summary>
    public void Steel(float v) { if (Fleeing && !routed) { runTill = -1; nerve = Mathf.Max(nerve, 48); think = 0; } else nerve = Mathf.Min(100, nerve + v); }
    bool fresh;
    bool RoutThink()
    {
        if (!Fleeing) return false; if (Rooted) { runTill = -1; return false; } target = null; aiming = blocking = false; wind = -1; if (!fresh && ag.isOnNavMesh && ag.hasPath && ag.remainingDistance > 5) return true; fresh = false; var d = transform.position - runFrom; d.y = 0; if (d.sqrMagnitude < .1f) d = -transform.forward;
        foreach (float a in new[] { 0f, 40, -40, 85, -85 }) if (World.OnNav(transform.position + Quaternion.Euler(0, a + Random.Range(-12f, 12f), 0) * d.normalized * 24, 6, out var p)) { Go(p, Mounted ? 10 : 5.8f); break; } return true;
    }
    /// <summary>挨打：從側面、背後來的特別嚇人。</summary>
    void Flanked(Actor from) { if (from == null || from == this || dead) return; float a = Vector3.Angle(transform.forward, from.transform.position - transform.position); Spook(a > 115 ? 13 : a > 65 ? 7 : 3); }
    /// <summary>心慌的人打不準；站得高打得準。</summary>
    float AimMood => (nerve < 40 ? 1.35f : 1) * (target && !onWall && transform.position.y - target.transform.position.y > 2.5f ? .78f : 1);
}
