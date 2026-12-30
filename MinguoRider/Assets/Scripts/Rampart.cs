using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>帶著弟兄上城牆：你站上牆頂，跟隨或衝鋒中的步兵就從最近的石階走上來，在你左右排開往下打；你下去，他們也下來。</summary>
public partial class Game
{
    public static int WallCrew => Web.Pick(14, 10, 6); public Site rampSite; public Vector3 rampDir; float rampAt = -99, rampO, rampTick; readonly List<float> rampSpots = new List<float>(); readonly List<Npc> rampMen = new List<Npc>(); bool rampTold;
    /// <summary>玩家正在城牆上（剛下來一兩秒內也算，免得一走到樓梯口大家就往下跑）。</summary>
    public bool OnTop => rampSite != null && Time.time - rampAt < 1.5f; public float TopO => rampO;
    public static float Along(Site s, Vector3 dir, Vector3 p) => Vector3.Dot(p - s.Pos, Vector3.Cross(Vector3.up, dir));
    public static bool Within(Site s, Vector3 p) => Mathf.Max(Mathf.Abs(p.x - s.c.x), Mathf.Abs(p.z - s.c.y)) < s.half - 1;

    void RampTick()
    {
        if ((rampTick -= Time.deltaTime) > 0) return; rampTick = .4f; var p = Player.I; var at = p.transform.position;
        if (!p.dead && !p.horse && !p.car && OnRampart(at))
        {
            var s = World.Sites.Where(q => q.kind == SiteKind.Town).OrderBy(q => (new Vector2(at.x, at.z) - q.c).sqrMagnitude).First(); var d = at - s.Pos; var dir = Mathf.Abs(d.x) > Mathf.Abs(d.z) ? new Vector3(Mathf.Sign(d.x), 0, 0) : new Vector3(0, 0, Mathf.Sign(d.z));
            if (dir != Vector3.back) { if (s != rampSite || dir != rampDir) rampTold = false; rampSite = s; rampDir = dir; rampO = Along(s, dir, at); rampAt = Time.time; }      // 後面那道牆沒有石階
        }
        rampMen.Clear(); if (!OnTop) { rampTold = false; return; }
        foreach (var n in party) if (n && n.CanClimb) rampMen.Add(n); rampMen.Sort((a, b) => (a.w.ranged ? 0 : 1) != (b.w.ranged ? 0 : 1) ? (a.w.ranged ? -1 : 1) : (b.onWall ? 1 : 0) - (a.onWall ? 1 : 0)); if (rampMen.Count > WallCrew) rampMen.RemoveRange(WallCrew, rampMen.Count - WallCrew);
        rampSpots.Clear(); var taken = Actor.All.OfType<Npc>().Where(n => n.onWall && !n.dead && !n.follower && Flat(n.transform.position, at) < 60).Select(n => Along(rampSite, rampDir, n.transform.position)).ToList();
        for (int i = 1; i < 60 && rampSpots.Count < rampMen.Count; i++) { float o = rampO + (i % 2 == 0 ? 1 : -1) * (1 + i / 2 * 1.9f); if (Mathf.Abs(o) < 9.8f || Mathf.Abs(o) > rampSite.half - 6 || WallGap(rampSite, rampDir, o, rampO) || WallGap(rampSite, rampDir, o, o > 0 ? StairAt[0] : StairAt[1]) || taken.Any(q => Mathf.Abs(q - o) < 1.2f)) continue; rampSpots.Add(o); }
        if (!rampTold && rampMen.Count > 0) { rampTold = true; HUD.Toast(Shut && battle.site == rampSite && rampMen.All(n => !n.onWall && !Within(rampSite, n.transform.position)) ? "城門關著，弟兄們在城外上不來" : "弟兄們跟著你上城牆"); }
    }
    /// <summary>輪到這個人上牆的話，回傳他在牆上的橫向位置。</summary>
    public float? WallSpot(Npc n) { int k = OnTop ? rampMen.IndexOf(n) : -1; return k >= 0 && k < rampSpots.Count ? rampSpots[k] : (float?)null; }
    /// <summary>牆頂上某個橫向位置的實際座標。</summary>
    public static Vector3 TopPoint(Site s, Vector3 dir, float o) { if (WallTop(s, dir, o, out var p) && p.y - s.Pos.y < 6.3f) return p; p = s.Pos + dir * (s.half - .1f) + Vector3.Cross(Vector3.up, dir) * o; p.y = s.Pos.y + 5.4f; return p; }
}

public partial class Npc
{
    Site wallSite; float wallTry, wallBan, wallLeft; bool Crew => follower && wallSite != null; Site PostSite => wallSite ?? Game.I.battleSite;
    public bool CanClimb => follower && !dead && w != null && !w.flame && !aboard && !gun && !routed && !Game.I.IsCarrier(this) && (Ord == Game.Follow || Ord == Game.Charge) && Time.time > wallBan;

    /// <summary>跟著玩家上下城牆；true 表示這一輪已經決定好要做什麼。</summary>
    bool WallThink()
    {
        if (!follower) return false; var g = Game.I; var spot = g.WallSpot(this);
        if (onWall)
        {
            if (Vector3.Distance(Player.I.transform.position, transform.position) > 90) { OffWall(); return false; }      // 你走遠了（搭車、傳送），直接跟上
            if (climb.Count > 0) return true;
            if (!spot.HasValue || g.rampSite != wallSite || g.rampDir != postDir) { if (wallLeft == 0) wallLeft = Time.time; if (Time.time - wallLeft > 1.2f) { wallLeft = 0; Unpost(postDir, Random.value * .5f); } return true; }
            wallLeft = 0; float me = Lateral(transform.position), o = spot.Value;
            if (Game.WallGap(wallSite, postDir, me, o)) { OffWall(); return false; }
            if (Mathf.Abs(me - g.TopO) > 15 && Mathf.Abs(me - o) > 2) { target = null; int n = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(o - me) / 3)); for (int i = 1; i <= n; i++) climb.Add(Game.TopPoint(wallSite, postDir, Mathf.Lerp(me, o, i / (float)n))); postAt = climb[n - 1]; climbWait = 0; return true; }
            return false;
        }
        if (!spot.HasValue || Vector3.Distance(Player.I.transform.position, transform.position) > 90) return false;
        if (g.Shut && g.battleSite == g.rampSite && !Game.Within(g.rampSite, transform.position)) return false;      // 城門關著，人在外面
        wallSite = g.rampSite; postDir = g.rampDir; postAt = Game.TopPoint(wallSite, postDir, spot.Value); march = null; errand = null; posting = true; wallTry = Time.time; GoPost(); return true;
    }
    Transform parked; float parkedHp;
    /// <summary>騎兵上牆：馬拴在石階下面，下來再騎上去。</summary>
    void Park()
    {
        parked = horseBody; parkedHp = horseHp; parked.SetParent(null); if (World.OnNav(transform.position + new Vector3(Random.Range(-3f, 3f), 0, Random.Range(-3f, 3f)) - postDir * 4, 5, out var p)) parked.position = p;
        horse = null; horseBody = null; seated = false; hitbox.height = 1.85f; hitbox.center = Vector3.up * .93f; hitbox.radius = .36f; body.localPosition = Vector3.zero; ag.radius = .4f; ag.acceleration = 14; rends = GetComponentsInChildren<Renderer>();
    }
    void Saddle()
    {
        if (!parked) return; horseBody = parked; parked = null; horseBody.SetParent(transform); horseBody.localPosition = Vector3.zero; horseBody.localRotation = Quaternion.identity; horse = new HorseRig(horseBody); horseHp = parkedHp; seated = true;
        hitbox.height = 2.7f; hitbox.center = Vector3.up * 1.35f; hitbox.radius = .5f; ag.radius = .7f; ag.acceleration = 7; body.localPosition = Vector3.up * .62f; rends = GetComponentsInChildren<Renderer>();
    }
    protected override void OnDestroy() { base.OnDestroy(); if (parked) Destroy(parked.gameObject); }
    void OffWall() { climb.Clear(); onWall = posting = down = false; wallSite = null; wallLeft = 0; ag.enabled = true; if (World.OnNav(Player.I.transform.position, 12, out var p)) ag.Warp(p); Saddle(); }
}
