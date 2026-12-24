using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>玩家昏倒後，隊友把他扛起來往最近的友好城池逃；扛的人倒了就換人接手，沒人接手才會被俘。</summary>
public partial class Game
{
    public Npc carrier; public bool lifted; public Site refuge; Vector3 downAt; float swapT, rescueAt, smokeUntil = -1, smokePuff; Vector3 smokeAt; public static int Smokes; readonly HashSet<Npc> hunters = new HashSet<Npc>();
    public bool Carried => Down && lifted && carrier && !carrier.dead;
    public bool IsCarrier(Npc n) => Down && carrier == n;
    /// <summary>追兵全部倒下或潰逃，才算打贏；只是甩掉不算。</summary>
    bool HuntersGone => hunters.All(n => !n || n.dead || n.routed);

    void CarryReset() { smokeUntil = -1; swapT = 0; carrier = null; lifted = false; refuge = null; hunters.Clear(); downAt = Player.I.transform.position; }

    /// <summary>最近的友好城池；附近一座都沒有就找村莊。</summary>
    Site FindRefuge()
    {
        var at = Player.I.transform.position; int isle = World.Isle(at.x, at.z);
        return World.Sites.Where(s => s.isle == isle && Shelter(s)).OrderBy(s => Flat(s.Pos, at) + (s.Capturable ? 0 : 600) + (FoeNear(s.Pos) ? 4000 : 0) + (battle != null && Flat(s.Pos, battle.pos) < 200 ? 3000 : 0)).FirstOrDefault();
    }

    void CarryTick()
    {
        var p = Player.I; if (carrier && !carrier.dead && !carrier.routed && (lifted || Time.time - rescueAt < 14)) { if (refuge == null || !Shelter(refuge)) refuge = FindRefuge(); return; }
        var late = carrier; bool again = lifted; if (lifted) p.LieDown(); lifted = false; var at = p.transform.position;
        carrier = downList.Where(n => n && !n.dead && !n.onWall && !n.posting && !n.Climbing && !n.aboard && !n.routed && n.site == null && Flat(n.transform.position, at) < 80).OrderBy(n => (n.fac == Fac.Player ? 0 : 60) + Flat(n.transform.position, at) / (n.Mounted ? 1.5f : 1) + (1 - n.hp / Mathf.Max(1, n.maxHp)) * 25 + (n == late ? 40 : 0)).FirstOrDefault(); rescueAt = Time.time;
        if (!carrier) return; refuge = FindRefuge(); p.watch = carrier; if (again) HUD.Toast($"{NameOf(carrier)}接手把你扛起來");
    }

    static string NameOf(Npc n) => n.hero != null ? n.hero.name : n.title ?? "一名弟兄";
    public void LiftUp(Npc n) { if (lifted || carrier != n) return; lifted = true; Player.I.watch = n; HUD.Toast($"{NameOf(n)}把你扛了起來" + (refuge != null ? $"，往{refuge.name}撤退！" : "，撤退！")); Sfx.Play("whistle", n.transform.position, .5f); if (Time.time > smokeUntil + 6) { smokeUntil = Time.time + 9; smokeAt = n.transform.position; Smokes++; } }
    /// <summary>煙幕裡的人很難瞄準。</summary>
    public bool Smoked(Actor a) => Time.time < smokeUntil && Flat(a.transform.position, smokeAt) < 11;
    void SmokeTick() { if (Time.time > smokeUntil - 3 || smokeUntil < 0) return; for (int i = 0; i < 2; i++) { var c = Random.insideUnitCircle * 5; Art.Puff(World.At(smokeAt.x + c.x, smokeAt.z + c.y) + Vector3.up * .7f, new Color(.74f, .73f, .70f, .42f), 3, 2.6f, 1.1f, 3.4f); } }

    void Escape()
    {
        string who = carrier ? NameOf(carrier) : "弟兄們"; Rescue(refuge ?? FindRefuge(), who);
    }
}

public partial class Npc
{
    void CarryThink()
    {
        target = null; errand = null; aiming = blocking = false; var g = Game.I; var pl = Player.I.transform.position;
        if (!g.lifted) { float far = Flat2(pl - transform.position); if (far < (Mounted ? 3.4f : 2.4f) || far < 7 && ag.enabled && ag.isOnNavMesh && ag.hasPath && ag.remainingDistance < .8f) g.LiftUp(this); else if (World.OnNav(pl, 5, out var a)) Dash(a, Mounted ? 11 : 8.4f); return; }
        if (Time.time < hopUntil && Flat2(hop - transform.position) > 3) { Dash(hop, Mounted ? 9.5f : 6.8f); return; }
        if (Crowded(13) && FleeSpot(out hop)) { hopUntil = Time.time + 2; Dash(hop, Mounted ? 9.5f : 6.8f); return; }      // 先離開敵人堆，再往城裡跑
        if (g.refuge != null && World.OnNav(g.refuge.Pos + Vector3.right * 4, 12, out var b)) Dash(b, Mounted ? 9.5f : 6.8f); else if (FleeSpot(out var c)) Dash(c, Mounted ? 9.5f : 6.8f);
    }
    static UnityEngine.AI.NavMeshPath way; Vector3 hop; float hopUntil = -1; bool dashing; UnityEngine.AI.ObstacleAvoidanceType keepAvoid;
    void DashEnd() { if (!dashing) return; dashing = false; ag.obstacleAvoidanceType = keepAvoid; }
    bool Crowded(float r) { foreach (var a in All) if (a is Npc && !a.dead && Flat2(a.transform.position - transform.position) < r && Game.Hostile(this, a)) return true; return false; }
    /// <summary>馬上算好路、馬上跑。會戰時幾百人排隊等算路，用一般的方式會站在原地等上好幾秒。</summary>
    void Dash(Vector3 p, float speed)
    {
        if (!ag.enabled || !ag.isOnNavMesh) return; ag.speed = speed * speedMul; ag.isStopped = false; if (!dashing) { dashing = true; keepAvoid = ag.obstacleAvoidanceType; ag.obstacleAvoidanceType = UnityEngine.AI.ObstacleAvoidanceType.NoObstacleAvoidance; } if ((goal - p).sqrMagnitude < .6f && ag.hasPath && ag.remainingDistance > 2.5f) return;
        way ??= new UnityEngine.AI.NavMeshPath(); if (UnityEngine.AI.NavMesh.CalculatePath(transform.position, p, UnityEngine.AI.NavMesh.AllAreas, way) && way.corners.Length > 1) { goal = p; ag.SetPath(way); } else Go(p, speed);
    }
    /// <summary>附近沒有可以去的城：往敵人最少的方向跑。</summary>
    bool FleeSpot(out Vector3 o)
    {
        var me = transform.position; var away = Vector3.zero; foreach (var a in All) if (a is Npc && !a.dead && Game.Hostile(this, a)) { var d = me - a.transform.position; d.y = 0; if (d.sqrMagnitude < 90 * 90) away += d / Mathf.Max(4, d.sqrMagnitude); } if (away.sqrMagnitude < 1e-6f) away = transform.forward; away = away.normalized; var rf = Game.I.refuge; if (rf != null) { var t = rf.Pos - me; t.y = 0; t = t.normalized; if (Vector3.Dot(t, away) > -.5f) away += t * .6f; } return World.OnNav(me + away.normalized * 24, 12, out o);
    }
    /// <summary>肩膀（或馬背）的位置。</summary>
    public Vector3 Shoulder => transform.position + Vector3.up * (Mounted ? 1.5f : 1.42f) + (Mounted ? transform.forward * .55f : Vector3.zero);
}

public partial class Player
{
    /// <summary>橫趴在隊友肩上，跟著他走。</summary>
    void CarryPose()
    {
        if (!Game.I.Carried) return; var c = Game.I.carrier; cc.enabled = false; var r = Quaternion.Euler(0, c.transform.eulerAngles.y + 90, 0);
        transform.SetPositionAndRotation(c.Shoulder + r * Vector3.forward * .95f, r);
    }
    public void LieDown() { var p = transform.position; if (World.OnNav(new Vector3(p.x, World.H(p.x, p.z), p.z), 6, out var q)) p = q; transform.position = p; }
}