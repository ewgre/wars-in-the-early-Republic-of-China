using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>攻城木梯：有人扛到牆下立起來，一個接一個爬上去；守軍會把它推倒。</summary>
public partial class Ladder : MonoBehaviour
{
    public const float Long = 8, Lean = 2.3f; public static readonly List<Ladder> All = new List<Ladder>(); public static int Scaled, Topped;      // Topped：真的站上城牆的人次
    public Site site; public Vector3 dir; public float o; public Actor carrier; public bool held; public float ready, nextUp;
    public Vector3 Foot, Edge, Top; float turn, spin, shove = 3; int state; const int Lying = 0, Carried = 1, Rising = 2, Standing = 3, Falling = 4;
    public bool Up => state == Standing; public bool Down => state == Lying; public bool Moving => state == Carried;

    public static Ladder Lay(Site s, Vector3 dir, float o)
    {
        var go = Art.Spawn("Ladder", Vector3.zero); var l = go.AddComponent<Ladder>(); l.site = s; l.dir = dir; if (!l.Fit(o)) { Destroy(go); return null; }
        var p = s.Pos + dir * (s.half + 34) + Vector3.Cross(Vector3.up, dir) * o; l.Rest(p, Vector3.Cross(Vector3.up, dir)); All.Add(l); return l;
    }
    void OnDestroy() => All.Remove(this);

    /// <summary>算出靠在牆上這個橫向位置時的梯腳、牆邊與牆頂；城樓那種架不上去的地方回傳 false。</summary>
    public bool Fit(float x)
    {
        if (Mathf.Abs(x) < 9.5f || Mathf.Abs(x) > site.half - 7 || !Game.WallTop(site, dir, x, out var top) || top.y - site.Pos.y > 6.3f) return false; var side = Vector3.Cross(Vector3.up, dir);
        var from = site.Pos + dir * (site.half + 9) + side * x + Vector3.up * 3.8f; if (!Physics.Raycast(from, -dir, out var h, 12, Art.StaticMask)) return false;
        o = x; Foot = h.point + dir * Lean; Foot.y = World.H(Foot.x, Foot.z); var up = Lay(1); Edge = Foot + up * (Long - .7f); Top = top; return true;
    }
    Quaternion Turn(float k) => Quaternion.LookRotation(dir) * Quaternion.Euler(Mathf.Lerp(90, -Mathf.Asin(Lean / Long) * Mathf.Rad2Deg, k), 0, 0);
    Vector3 Lay(float k) => Turn(k) * Vector3.up;

    void Rest(Vector3 p, Vector3 along) { state = Lying; held = false; carrier = null; var q = p + along * Long; p.y = World.H(p.x, p.z) + .16f; q.y = World.H(q.x, q.z) + .16f; var m = (p + q) / 2; p.y += Mathf.Max(0, World.H(m.x, m.z) + .1f - m.y); transform.SetPositionAndRotation(p, Quaternion.LookRotation(Vector3.down, (q - p).normalized)); }
    public void Lift(Actor a) { carrier = a; held = true; state = Carried; }
    public void Drop() { var a = carrier ? carrier.transform : transform; var f = carrier ? a.forward : dir; Rest(a.position - f * 4, f); ready = Time.time + 1; }
    public void Raise() { state = Rising; held = false; carrier = null; turn = 0; transform.SetPositionAndRotation(Foot, Turn(0)); Sfx.Play("thud", Foot, .7f); }
    public void Topple()
    {
        if (state != Standing) return; state = Falling; turn = 1; spin = .25f; Sfx.Play("thud", Edge, .8f); if (Player.I.rung == this) Player.I.LetGo();
        foreach (var a in Actor.All.ToArray()) if (a is Npc n && n.storm == this) n.OffLadder();
    }
    public bool Climbed => Actor.All.Any(a => a is Npc n && n.storm == this && n.Climbing);

    void Update()
    {
        if (net) { NetTick(); return; } float dt = Time.deltaTime;
        if (carrier && (carrier.dead || carrier is Npc c && c.lad != this)) { if (held) Drop(); else carrier = null; }
        switch (state)
        {
            case Carried: if (!carrier) { Drop(); break; } var t = carrier.transform; transform.SetPositionAndRotation(t.position + Vector3.up * 1.42f - t.forward * 4 + t.right * .42f, Quaternion.LookRotation(Vector3.down, t.forward)); break;
            case Rising: turn = Mathf.Min(1, turn + dt / 1.8f); transform.rotation = Turn(Mathf.SmoothStep(0, 1, turn)); if (turn >= 1) { state = Standing; shove = 6; nextUp = Time.time + .4f; Sfx.Play("hit", Edge, .8f); Art.Puff(Edge, new Color(.6f, .55f, .45f, .6f), 6, .4f, 1.5f, .7f); } break;
            case Falling: spin += dt * 2.4f; turn -= spin * dt; transform.rotation = Turn(Mathf.Max(0, turn)); if (turn <= 0) { state = Lying; ready = Time.time + 9; transform.position = Foot + Vector3.up * .1f; Sfx.Play("thud", Foot, 1); Art.Puff(Foot + dir * 4, new Color(.55f, .48f, .38f, .7f), 14, 1.2f, 3, 1.2f); } break;
            case Standing: if ((shove -= dt) > 0) break; shove = 2.5f; if (Random.value < .05f && Actor.All.Any(a => a is Npc n && n.onWall && !n.dead && !n.Climbing && n.storm == null && n.fac == site.owner && !n.follower && (n.transform.position - Top).sqrMagnitude < 9)) Topple(); break;
        }
    }
}

public partial class Game
{
    readonly List<Npc> ladderMen = new List<Npc>(); bool brokeIn;
    /// <summary>城門一關就把梯子擺在城外；只有正在攻打的那一面有。</summary>
    void LayLadders(Battle g)
    {
        ClearLadders(); brokeIn = false; int n = 0, max = Web.Pick(4, 3, 2); foreach (float o in new[] { 17f, -18, 29, -30, 38, -39 }) if (n < max && Ladder.Lay(g.site, g.dir, o)) n++;
    }
    void ClearLadders() { foreach (var l in Ladder.All.ToArray()) { if (Player.I.rung == l) Player.I.LetGo(); if (Player.I.hauling == l) Player.I.hauling = null; Destroy(l.gameObject); } Ladder.All.Clear(); }

    /// <summary>派人扛梯子、派人爬；已經翻進城的去裡面把城門打開。</summary>
    void LadderOrders(Battle g, List<Npc> men)
    {
        int inside = 0; ladderMen.Clear(); var gate = MainGate; var by = gate.transform.position - g.dir * 6;
        foreach (var n in men)
        {
            if (n.onWall || n.Climbing) { n.gate = null; continue; }
            if (Within(g.site, n.transform.position)) { n.gate = null; n.lad = null; if (Flat(n.transform.position, by) < 9) inside++; else if (!n.follower && !n.target) n.march = by; continue; }
            if (!n.lad && n.sap == null && !n.Mounted && n.w != null && !n.w.flame && !n.w.lob) ladderMen.Add(n);
        }
        if (inside > 0) { if (!brokeIn) { brokeIn = true; HUD.Toast("有人翻進城裡，正從裡面開城門！"); } gate.Hit(inside * 170, by + Vector3.up * 1.5f); if (gate.Broken) return; }
        int busy = men.Count(n => n.lad); foreach (var l in Ladder.All)
        {
            int want = l.Up ? 5 - men.Count(n => n.lad == l) : l.Down && !l.carrier && Time.time > l.ready ? 1 : 0; var at = l.Up ? l.Foot : l.transform.position;
            while (want-- > 0 && ladderMen.Count > 0 && busy < Mathf.Max(2, men.Count * .55f)) { var n = ladderMen.OrderBy(q => Flat(q.transform.position, at) + (q.w.ranged ? 12 : 0)).First(); ladderMen.Remove(n); n.lad = l; busy++; if (l.Down) l.carrier = n; }
        }
    }
}

public partial class Npc
{
    public Ladder lad, storm; float stormAt;
    /// <summary>輪到這個人扛梯子或爬梯子。</summary>
    bool LadWork(float dt)
    {
        if (!Game.I.Shut || onWall) { lad = null; return false; } aiming = blocking = false; wind = -1;
        if (lad.carrier == this)
        {
            var to = lad.held ? lad.Foot : lad.transform.position; if (velocity.sqrMagnitude > .1f) Face(velocity, dt);
            if (Flat2(to - transform.position) > 1.8f) { Go(to, lad.held ? 3.8f : 5); return true; }
            if (!lad.held) lad.Lift(this); else { lad.Raise(); lad = null; } return true;
        }
        if (!lad.Up) { lad = null; return false; }
        if (Flat2(lad.Foot - transform.position) > 1.6f) { Go(lad.Foot, 4.8f); if (velocity.sqrMagnitude > .1f) Face(velocity, dt); return true; }
        Halt(); Face(-lad.dir, dt); if (Time.time < lad.nextUp) return true; lad.nextUp = Time.time + .9f; Storm(lad); return true;
    }
    public void Storm(Ladder l)
    {
        storm = l; lad = null; target = null; gate = null; postDir = l.dir; postAt = l.Top; if (follower) wallSite = l.site; posting = false; onWall = true; down = false; ag.baseOffset = 0; ag.enabled = false; climb.Clear(); climb.Add(l.Foot); climb.Add(l.Edge); climb.Add(l.Top); climbWait = 0; stormAt = Time.time + 4 + Random.Range(3, 6f); Ladder.Scaled++; counted = false;
    }
    /// <summary>站上牆頂打一陣子，就從石階衝進城。</summary>
    bool counted; bool StormThink() { if (!storm || !onWall || climb.Count > 0) return false; if (!counted) { counted = true; Ladder.Topped++; } if (Time.time < stormAt && target) return false; storm = null; Unpost(postDir, 0); return true; }
    /// <summary>梯子倒了：還在梯子上的人摔下來。</summary>
    public void OffLadder()
    {
        storm = null; if (climb.Count < 2 || dead) return; var foot = transform.position; climb.Clear(); onWall = false; wallSite = null; ag.enabled = true; float fall = transform.position.y - World.H(foot.x, foot.z); if (World.OnNav(foot, 6, out var p)) ag.Warp(p); if (fall > 1.5f) Damage(fall * 22, null, Chest, Vector3.down);
    }

    // ------------------------------------------------------------ 飛出去、從高處掉下來
    Vector3 fly; bool flying, fell;
    public void Fling(Vector3 v) { if (Mounted) return; fly = v; flying = true; fell = true; push = Vector3.zero; }
    void FlyTick(float dt)
    {
        if (!fell) { fell = true; if (onWall && (climb.Count > 0 && storm || Random.value < .5f)) Fling(postDir * Random.Range(1.6f, 3) + Vector3.up * 1.4f); }
        if (!flying) return; fly.y -= 15 * dt; var p = transform.position; var flat = new Vector3(fly.x, 0, fly.z); if (flat.sqrMagnitude > .1f && Physics.Raycast(p + Vector3.up * .5f, flat.normalized, .5f, Art.StaticMask)) { fly.x *= -.2f; fly.z *= -.2f; }
        p += fly * dt; float y = World.H(p.x, p.z); if (Physics.Raycast(p + Vector3.up * 1.2f, Vector3.down, out var h, 3, Art.StaticMask)) y = Mathf.Max(y, h.point.y);
        if (fly.y < 0 && p.y <= y) { p.y = y; if (fly.y < -6) { fly = new Vector3(fly.x * .4f, -fly.y * .22f, fly.z * .4f); Sfx.Play("thud", p, .6f); Art.Puff(p, new Color(.5f, .43f, .33f, .6f), 6, .7f, 1.6f, .8f); } else { flying = false; push = new Vector3(fly.x, 0, fly.z) * .5f; } }
        transform.position = p;
    }
}

public partial class Player
{
    public Ladder rung, hauling; float rungT;
    /// <summary>梯子的互動；true 表示已經有提示。</summary>
    bool LadderUse(Vector3 me)
    {
        if (hauling && (!hauling.Moving || hauling.carrier != this)) hauling = null;
        if (hauling)
        {
            var l = hauling; float x = Game.Along(l.site, l.dir, me), off = Vector3.Dot(me - l.site.Pos, l.dir) - l.site.half; bool near = off > 0 && off < 11 && Mathf.Abs(x) < l.site.half;
            prompt = near ? "[F] 架起梯子" : "[F] 放下梯子"; use = () => { if (near && l.Fit(x)) { hauling = null; l.Raise(); } else if (near) HUD.Toast("這裡架不上去，往旁邊一點"); else { hauling = null; l.Drop(); } }; return true;
        }
        foreach (var k in Ladder.All)
        {
            var l = k; if (l.net && !l.Up) continue; if (l.Down && !l.carrier && (Vector3.Cross(l.transform.up, me - l.transform.position).magnitude < 1.8f && Vector3.Dot(me - l.transform.position, l.transform.up) is var z && z > -1 && z < Ladder.Long + 1)) { prompt = "[F] 扛起梯子"; use = () => { l.Lift(this); hauling = l; }; return true; }
            if (!l.Up) continue;
            if ((me - l.Foot).sqrMagnitude < 6) { prompt = "[F] 爬上梯子"; use = () => Grab(l, 0); return true; }
            if ((me - l.Top).sqrMagnitude < 7) { bool mine = l.net || Game.I.battle != null && Game.I.battle.side == 0; prompt = mine ? "[F] 爬下梯子" : "[F] 推倒梯子"; use = () => { if (mine) Grab(l, 1); else l.Topple(); }; return true; }
        }
        return false;
    }
    void Grab(Ladder l, float t) { rung = l; rungT = t; cc.enabled = false; velocity = Vector3.zero; vy = 0; }
    public void LetGo() { if (!rung) return; rung = null; cc.enabled = !dead; high = true; ledge = transform.position; peak = transform.position.y; vy = 0; }
    void Climb(float z, bool jump, float dt)
    {
        var l = rung; if (!l.Up || jump) { LetGo(); return; } rungT += z * 2.5f / Ladder.Long * dt; velocity = Vector3.up * z * 2.5f;
        if (rungT >= 1) { rung = null; Place(l.Top); velocity = Vector3.zero; return; } if (rungT <= -.01f) { rung = null; Place(l.Foot + l.dir * .3f); return; }
        transform.SetPositionAndRotation(Vector3.Lerp(l.Foot, l.Edge, rungT) + l.dir * .12f, Quaternion.LookRotation(-l.dir));
    }
}