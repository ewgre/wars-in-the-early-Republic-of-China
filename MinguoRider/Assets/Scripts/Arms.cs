using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using Random = UnityEngine.Random;

/// <summary>爆炸：越近傷越重，躲在牆後面只受一點傷。piercing 是對戰車的傷害。</summary>
public static class Boom
{
    public static void Blast(Vector3 p, float r, float dmg, float piercing, Actor from, Func<Actor, bool> spare = null)
    {
        Sfx.Play("boom", p, .9f); Game.Noise(p); Ripples.Splash(p, r); Art.Puff(p, new Color(1, .6f, .2f, .9f), 16, 1.3f, 6, .45f); Art.Puff(p, new Color(.35f, .3f, .24f, .8f), 22, 1.9f, 5, 1.5f);
        foreach (var a in Actor.All.ToArray())
        {
            if (a.dead) continue; float d = Vector3.Distance(a.transform.position + Vector3.up * .8f, p); if (d > r || spare != null && spare(a)) continue;
            if (from != null && a != from && from.fac == Fac.Player && (a.fac == Fac.Player || a is Npc al && al.ally)) continue;      // 不會炸到自己的弟兄
            float k = dmg * Mathf.Clamp01(1.15f - d / r); if (a == from) k *= .5f; if (Physics.Linecast(p + Vector3.up * .4f, a.Chest, Art.StaticMask)) k *= .25f; a.Damage(k, from, a.Chest, (a.transform.position - p).normalized + Vector3.up);
            if (a is Npc body) { var away = a.transform.position - p; away.y = 0; float f = Mathf.Clamp01(1.2f - d / r); if (a.dead) body.Fling(away.normalized * (2 + 6 * f) + Vector3.up * (3 + 5 * f)); else body.Shove(away.normalized * 7 * f, .5f * f); }      // 炸死的人會飛出去，沒死的被震開
        }
        foreach (var v in Vehicle.All.ToArray()) { float d = Vector3.Distance(v.transform.position + Vector3.up * .8f, p); if (d > r + 1.5f) continue; if (v.tank) v.Shelled(piercing * Mathf.Clamp01(1.25f - Mathf.Max(0, d - 2) / r), from); else v.Damage(dmg * (1 - d / (r + 1.6f)), from); }
        Bunker.Shock(p, r, piercing, from); Game.I.WallShock(p, r, piercing, from);
        foreach (var g in Game.I.gates) if (g && !g.Broken && (from == null || Game.I.MayBreach(from)) && Vector3.Distance(g.transform.position + Vector3.up * 1.5f, p) < r) g.Hit(dmg + piercing, p);
    }
}

/// <summary>丟出去的手榴彈：會彈跳，三秒爆炸；反坦克手雷碰到東西就炸。</summary>
public class Bomb : MonoBehaviour
{
    public static int Thrown; Vector3 v; float fuse, shell; bool anti; Actor from;
    /// <summary>榴彈槍：打得又快又平，碰到人或東西就炸。</summary>
    public static void Shell(Actor who, Vector3 to, float dmg)
    {
        var o = who.Chest + Vector3.up * .2f + (to - who.Chest).normalized * .9f; var d = to - o; float t = Mathf.Max(.05f, d.magnitude / 46); var go = Art.Spawn("Grenade", o, 0); var b = go.AddComponent<Bomb>(); b.v = ShellVelocity(d,t); b.from = who; b.fuse = 4; b.shell = dmg; Thrown++; Sfx.Play("rifle", o, .9f); Art.Puff(o, new Color(.8f, .78f, .7f, .7f), 10, .5f, 3, .6f);
    }
    internal static Vector3 ShellVelocity(Vector3 d,float t) => (d+Vector3.up*(4.9f*t*t))/t;
    internal static Vector3 Advance(ref Vector3 velocity,float dt,bool shellRound)
    {
        velocity += Vector3.down * 9.8f * dt;
        return velocity * dt + (shellRound ? Vector3.up * (4.9f * dt * dt) : Vector3.zero);
    }
    bool Strike(Vector3 a, Vector3 step, out Vector3 at)
    {
        at = a; float len = Mathf.Max(.01f, step.magnitude); var dir = step / len; foreach (var x in Actor.All) { if (x == from || x.dead || from && !(from is Player ? x.fac != Fac.Player : Game.Hostile(from, x))) continue; var c = x.Chest - a; float k = Mathf.Clamp(Vector3.Dot(c, dir), 0, len); if ((c - dir * k).sqrMagnitude < .5f) { at = a + dir * k; return true; } } return false;
    }
    /// <summary>從 a 丟到 to 的初速。</summary>
    static Vector3 Arc(Vector3 a, Vector3 to) { var d = to - a; float t = Mathf.Clamp(new Vector2(d.x, d.z).magnitude / 13, .45f, 1.9f); return (d + Vector3.up * (4.9f * t * t)) / t; }
    public static void Throw(Actor who, Vector3 to, bool anti) { who.Toss(); Launch(who, who.Chest + Vector3.up * .45f, Arc(who.Chest + Vector3.up * .45f, to), anti); }
    public static void Launch(Actor who, Vector3 at, Vector3 v, bool anti)
    {
        var go = Art.Spawn(anti ? "AtGrenade" : "Grenade", at, Random.value * 360); go.transform.localScale *= 1.5f; var b = go.AddComponent<Bomb>(); b.v = v; b.anti = anti; b.from = who; b.fuse = anti ? 5 : 2.8f; Thrown++; Sfx.Play("swing", at, .5f);
    }
    void Update()
    {
        float dt = Time.deltaTime; if (dt <= 0) return; fuse -= dt; var p = transform.position; var step = Advance(ref v,dt,shell>0);
        // 榴彈初速用連續重力公式，位移也要用這一幀的平均速度。
        
        if (shell > 0 && Strike(p, step, out var hitAt)) { transform.position = hitAt; Pop(); return; } transform.Rotate(540 * dt * Mathf.Min(1, v.magnitude / 5), 0, 0, Space.Self);
        if (Physics.Raycast(p, step.normalized, out var h, step.magnitude + .08f, Art.StaticMask | 1 << Art.VehicleLayer)) { transform.position = h.point + h.normal * .07f; if (anti || shell > 0) { Pop(); return; } v = Vector3.Reflect(v, h.normal) * .2f; } else transform.position = p + step;
        if (fuse <= 0 || p.y < -20) Pop();
    }
    void Pop() { if (shell > 0) { var w = from; Boom.Blast(transform.position, 5.2f, shell, 230, w ? w : null, x => x == w && !(w is Player) || w is Npc && x && !Game.Hostile(w, x)); Destroy(gameObject); return; } Boom.Blast(transform.position, anti ? 3.4f : 6.2f, anti ? 70 : 170, anti ? 340 : 95, from ? from : null); Destroy(gameObject); }
}

/// <summary>反坦克砲：旁邊有砲手才會自己開火；玩家也可以親自操作。</summary>
public class AtGun : MonoBehaviour
{
    public static readonly List<AtGun> All = new List<AtGun>(); public static int Shots;
    public Fac fac; public Battle battle; public Site site; float load, look, spare; Vehicle target;
    public Vector3 Seat(int k) => transform.TransformPoint(k == 0 ? -.5f : .5f, 0, -1.1f);
    public static AtGun Place(Vector3 p, Vector3 dir, Fac f, Battle b, Site s)
    {
        var go = Art.Spawn("AtGun", p, Quaternion.LookRotation(dir).eulerAngles.y); Art.SetLayer(go, Art.VehicleLayer); var c = go.AddComponent<BoxCollider>(); c.center = new Vector3(0, .65f, 0); c.size = new Vector3(1.6f, 1.2f, .7f); var g = go.AddComponent<AtGun>(); g.fac = f; g.battle = b; g.site = s; All.Add(g);
        for (int k = 0; k < 2; k++) { var n = Game.I.Soldier(f, g.Seat(k), null); n.JumpTo(g.Seat(k)); n.Arm(Weapon.Rifle); n.gun = g; n.home = g.Seat(k); n.wander = 1; n.squad = true; if (b != null) { bool A = f == b.a; n.battle = b; (A ? b.ua : b.ub).Add(n); Game.FlagPublic(b, n, A ? 0 : 1); } }
        return g;
    }
    void OnDestroy() { All.Remove(this); foreach (var a in Actor.All.ToArray()) if (a is Npc n && n.gun == this) n.gun = null; }
    /// <summary>收起砲位；不是會戰的砲手跟著解散。</summary>
    public void Retire() { if (battle == null) foreach (var a in Actor.All.ToArray()) if (a is Npc n && n.gun == this && !n.follower && n.site == null) Destroy(n.gameObject); Destroy(gameObject); }
    bool Crew { get { foreach (var a in Actor.All) if (a is Npc n && n.gun == this && !n.dead && (n.transform.position - transform.position).sqrMagnitude < 16) return true; return false; } }
    public bool Ready => load <= 0;

    void Update()
    {
        float dt = Time.deltaTime; load -= dt; if (battle != null && Game.I.battle != battle || battle == null && site != null && !site.works) { if ((spare += dt) > 15) Retire(); return; }
        if ((look -= dt) <= 0)
        {
            look = .5f; target = null; if (!Crew) { foreach (var a in Actor.All) if (a is Npc n && !n.dead && n.fac == fac && n.gun == null && !n.onWall && !n.Mounted && !n.follower && !n.charge && (n.transform.position - transform.position).sqrMagnitude < 500 && Random.value < .15f) { n.gun = this; break; } return; }
            float best = 150; foreach (var v in Vehicle.All) if (v.tank && !v.wreck && (v.crew || v.driver)) { float d = Vector3.Distance(v.transform.position, transform.position); if (d < best && !Physics.Linecast(Muzzle, v.transform.position + Vector3.up * 1.3f, Art.StaticMask)) { best = d; target = v; } }
        }
        if (!target || target.wreck) return; var to = target.transform.position - transform.position; to.y = 0; transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(to), 38 * dt);
        if (load > 0 || Vector3.Angle(transform.forward, to) > 2.5f) return; bool hit = Random.value < .75f; Shoot(target.transform.position + Vector3.up * 1.1f + (hit ? Vector3.zero : Random.onUnitSphere * 5), null);
    }
    Vector3 Muzzle => transform.TransformPoint(0, .95f, 1.95f);
    public void Shoot(Vector3 at, Actor from)
    {
        load = from ? 3 : 5; Shots++; if (from) { var f = at - transform.position; f.y = 0; transform.rotation = Quaternion.LookRotation(f); } var m = Muzzle; Sfx.Play("rifle", m, 1); Art.Puff(m, new Color(.8f, .75f, .65f, .7f), 14, .7f, 3, .8f); Art.Tracer(m, at); Boom.Blast(at, 3, 80, 270, from, from ? null : (Func<Actor, bool>)(a => a.fac == fac || a is Npc n && n.battle != null && n.battle == battle && !Game.AtWar(a.fac, fac)));
    }
}

// ============================================================ 戰車
public partial class Vehicle
{
    public const float TankHp = 900; public bool tank, crew, mine; static bool pierce; Transform turret, barrel; Quaternion turretRest, barrelRest; Actor foe; float planT, gunT = 3, mgT, turretYaw, jam, back; Vector3 want; bool go; public int Fired; public Battle battle; public int left;
    /// <summary>日軍戰車。crew：由日軍駕駛；mine：玩家當日軍時領用的。</summary>
    public static Vehicle Panzer(Vector3 p, float yaw, bool crew)
    {
        var v = Make("Tank", p, yaw, false); v.crew = crew; v.mine = !crew; v.used = true; v.turret = Art.Find(v.body, "Turret"); v.barrel = Art.Find(v.body, "Barrel"); v.barrel.SetParent(v.turret, true); v.turretRest = Quaternion.Inverse(v.transform.rotation) * v.turret.rotation; v.want = p; v.Tracks(); return v;
    }
    Vector3 TurretDir => transform.rotation * Quaternion.Euler(0, turretYaw, 0) * Vector3.forward;
    Vector3 Muzzle => transform.TransformPoint(new Vector3(0, 1.95f, 0)) + TurretDir * 2.2f;
    /// <summary>只有爆炸物傷得了戰車。</summary>
    public void Shelled(float d, Actor from) { if (wreck || d < 5) return; pierce = true; try { Damage(d, from); } finally { pierce = false; } Art.Puff(transform.position + Vector3.up * 1.4f, new Color(1, .75f, .35f, 1), 12, .2f, 5, .4f); if (from is Player) HUD.Toast(wreck ? "擊毀日軍戰車！" : $"戰車受創，還剩 {hp / TankHp * 100:0}%"); }

    void Aim(Vector3 at, float dt)
    {
        var d = transform.InverseTransformDirection(at - transform.TransformPoint(new Vector3(0, 1.95f, 0))); turretYaw = Mathf.MoveTowardsAngle(turretYaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 55 * dt); turret.rotation = transform.rotation * Quaternion.Euler(0, turretYaw, 0) * turretRest;
    }
    bool OnTarget(Vector3 at) { var d = at - transform.position; d.y = 0; var t = TurretDir; t.y = 0; return Vector3.Angle(t, d) < 4; }
    /// <summary>主砲。玩家開的時候 from 是玩家，不傷自己人；日軍開的不傷日軍。</summary>
    public bool Cannon(Vector3 at, Actor from)
    {
        if (gunT > 0 || wreck || !OnTarget(at)) return false; gunT = from ? 3.6f : Random.Range(5, 7.5f); Fired++; var m = Muzzle; Sfx.Play("boom", m, .7f); Art.Puff(m, new Color(.85f, .8f, .7f, .8f), 18, .9f, 4, .9f); Art.Tracer(m, at);
        if (from == null && Game.I.gates.Any(g => g && !g.Broken && Vector3.Distance(g.transform.position, at) < 5)) { foreach (var g in Game.I.gates) if (g && !g.Broken && Vector3.Distance(g.transform.position, at) < 5) g.Hit(320, at); }
        Boom.Blast(at, 5, 120, 240, from, from ? null : (Func<Actor, bool>)(a => !Game.TankFoe(a))); return true;
    }
    /// <summary>車頭機槍，一次一發。</summary>
    public void Rattle(Vector3 at, Actor from)
    {
        if (mgT > 0 || wreck) return; mgT = .13f; var o = Muzzle; var dir = (at - o).normalized; dir = Quaternion.Euler(Random.insideUnitCircle * 1.6f) * dir; var end = o + dir * 110; if (Fired++ % 2 == 0) Sfx.Play("rifle", o, .5f);
        foreach (var h in Physics.RaycastAll(o, dir, 110).OrderBy(k => k.distance)) { if (h.collider.GetComponentInParent<Vehicle>() == this) continue; var a = h.collider.GetComponentInParent<Actor>(); if (a) { if (a.dead || !(from ? Game.Hostile(from, a) : Game.TankFoe(a))) continue; a.Damage(17, from, h.point, dir); } end = h.point; break; }
        Art.Tracer(o, end);
    }

    void TankTick(float dt)
    {
        TrackTick(dt); gunT -= dt; mgT -= dt; if (wreck || !crew) return;
        if ((planT -= dt) <= 0)
        {
            planT = .7f; foe = null; float best = 100; var eye = transform.position + Vector3.up * 2; foreach (var a in Actor.All) { if (!Game.TankFoe(a)) continue; float d = Vector3.Distance(a.transform.position, transform.position); if (d < best && !Physics.Linecast(eye, a.Chest, Art.StaticMask)) { best = d; foe = a; } }
            var g = Game.I.battle; Vector3? goal = foe ? foe.transform.position : (Vector3?)null; if (!foe && g != null) goal = Game.I.Shut ? Game.I.MainGate.transform.position + g.dir * 30 : g.site != null ? g.pos : g.pos + g.dir * (g.a == Fac.Japan ? -50 : 50);
            go = goal.HasValue && !(foe && best < 34) && (goal.Value - transform.position).magnitude > 8 && (g == null || g.muster <= 0); if (go) { var np = new NavMeshPath(); if (World.OnNav(transform.position, 6, out var a0) && World.OnNav(goal.Value, 8, out var b0) && NavMesh.CalculatePath(a0, b0, -1, np) && np.corners.Length > 1) { want = np.corners[1]; for (int i = 2; i < np.corners.Length && (want - transform.position).magnitude < 4; i++) want = np.corners[i]; } else go = false; }
        }
        if (foe && !foe.dead) { var at = foe.Chest; Aim(at, dt); if (OnTarget(at)) { if (gunT <= 0 && Vector3.Distance(at, transform.position) > 9) Cannon(foe.transform.position + new Vector3(Random.Range(-2.2f, 2.2f), .3f, Random.Range(-2.2f, 2.2f)), null); else if (Mathf.Repeat(Time.time, 3.2f) < 1.1f) Rattle(at, null); } }
        else if (Game.I.Shut && Game.I.battle != null && Game.I.battle.a == Fac.Japan) { var at = Game.I.MainGate.transform.position + Vector3.up * 2; if (Vector3.Distance(at, transform.position) < 60) { Aim(at, dt); Cannon(at, null); } }
        if (!go) { Input(0, 0, true); return; }
        var to = want - transform.position; to.y = 0; float ang = Vector3.SignedAngle(new Vector3(transform.forward.x, 0, transform.forward.z), to, Vector3.up); bool block = false; foreach (var a in Actor.All) if (!a.dead && !Game.TankFoe(a) && Ahead(a.transform.position, 5.5f, 1.5f, 1)) { block = true; break; }
        if (back > 0) { back -= dt; Input(-.7f, -Mathf.Sign(ang), false); return; } jam = !block && Mathf.Abs(Speed) < .4f && Mathf.Abs(ang) < 40 ? jam + dt : 0; if (jam > 3) { jam = 0; back = 1.6f; }
        Input(block || Mathf.Abs(ang) > 50 ? 0 : Mathf.Clamp((4.5f - Speed) * .6f, -1, 1), Mathf.Clamp(ang / 25, -1, 1), false);
    }

    /// <summary>玩家開日軍戰車：滑鼠轉砲塔，左鍵主砲，右鍵機槍。</summary>
    public void PlayerGun(Player p, Vector3 at, bool fire, bool mg, float dt) { Aim(at, dt); if (fire) Cannon(at, p); else if (mg) Rattle(at, p); }
}

public partial class Player
{
    /// <summary>0 手榴彈 1 反坦克手雷 2 反坦克地雷 3 炸藥包</summary>
    public int[] bombs = { 2, 0, 0, 0 }; public int bombSel; float bombT; [NonSerialized] public Vector3? testAim; public static readonly string[] BombName = { "手榴彈", "反坦克手雷", "反坦克地雷", "炸藥包" }; public static readonly int[] BombPrice = { 25, 90, 120, 160 };
    void BombKeys()
    {
        if (Input.GetKeyDown(KeyCode.Z)) { for (int i = 1; i <= 4; i++) { int k = (bombSel + i) % 4; if (bombs[k] > 0 || i == 4) { bombSel = k; break; } } HUD.Toast($"改用{BombName[bombSel]}（{bombs[bombSel]}）"); }
        if (Driving) { BombOff(); return; } if (Input.GetKeyDown(KeyCode.Q)) { if (bombSel > 1 || bombs[bombSel] <= 0 || Time.time < bombT) UseBomb(); else { AimBomb = tossUp = true; tossHold = 0; } }
        if (!AimBomb) return; if (Input.GetKey(KeyCode.Q) && bombs[bombSel] > 0 && bombSel < 2) { BombArc(); return; } BombOff(); UseBomb();
    }

    // ------------------------------------------------------------ 瞄準手榴彈：按住看落點，放開丟出去
    public bool AimBomb { get; private set; } LineRenderer arc, ringLine; readonly List<Vector3> arcAt = new List<Vector3>(); public int ArcPoints => arc && arc.enabled ? arcAt.Count : 0; public Vector3 ArcEnd => arcAt.Count > 0 ? arcAt[arcAt.Count - 1] : transform.position;
    Vector3 BombFrom => Chest + Vector3.up * .5f + CamForward * .4f; Vector3 BombV => Quaternion.Euler(pitch - 14, yaw, 0) * Vector3.forward * 16 + velocity * .5f;
    void BombOff() { AimBomb = tossUp = false; if (arc) arc.enabled = ringLine.enabled = false; }
    static LineRenderer Stroke(string name, float w, Color a, Color b) { var l = new GameObject(name).AddComponent<LineRenderer>(); l.sharedMaterial = Art.Line; l.startWidth = l.endWidth = w; l.startColor = a; l.endColor = b; l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; l.receiveShadows = false; l.useWorldSpace = true; return l; }
    void BombArc()
    {
        if (!arc) { arc = Stroke("BombArc", .07f, new Color(1, .92f, .6f, .25f), new Color(1, .55f, .2f, .95f)); ringLine = Stroke("BombRing", .1f, new Color(1, .4f, .15f, .9f), new Color(1, .4f, .15f, .9f)); ringLine.loop = true; ringLine.positionCount = 40; }
        arcAt.Clear(); Vector3 p = BombFrom, v = BombV; arcAt.Add(p); const float dt = .05f; for (float t = 0; t < (bombSel == 1 ? 5 : 2.8f); t += dt) { v += Vector3.down * 9.8f * dt; var s = v * dt; if (Physics.Raycast(p, s.normalized, out var h, s.magnitude + .08f, Art.StaticMask | 1 << Art.VehicleLayer)) { arcAt.Add(h.point + h.normal * .07f); break; } p += s; arcAt.Add(p); if (p.y < -20) break; }
        arc.enabled = ringLine.enabled = true; arc.positionCount = arcAt.Count; for (int i = 0; i < arcAt.Count; i++) arc.SetPosition(i, arcAt[i]);
        float r = bombSel == 1 ? 3.4f : 6.2f; for (int i = 0; i < 40; i++) { float a = i * Mathf.PI / 20; var q = ArcEnd + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r); q.y = Mathf.Max(ArcEnd.y, World.Ground(q)) + .12f; ringLine.SetPosition(i, q); }
    }
    public bool UseBomb(Vector3? at = null)
    {
        if (Time.time < bombT) return false; if (bombs[bombSel] <= 0) { HUD.Toast($"沒有{BombName[bombSel]}了，城裡的雜貨鋪有賣（Z 換一種）"); return false; }
        if (bombSel == 3) { if (!Game.I.SendSapper()) return false; bombs[3]--; bombT = Time.time + 1; return true; }
        if (bombSel == 2) { bombs[2]--; bombT = Time.time + 1; var q = transform.position + CamForward * 1.2f; Trap.Lay(Art.Spawn("AtMine", World.At(q.x, q.z), 0), null, Trap.AntiTank, Vector3.right, this); HUD.Toast("埋好反坦克地雷，只有戰車壓到才會炸"); return true; }
        bombs[bombSel]--; bombT = Time.time + 1.1f; Toss(); if (at.HasValue) Bomb.Throw(this, at.Value, bombSel == 1); else Bomb.Launch(this, BombFrom, BombV, bombSel == 1); return true;
    }
    void TankKeys(bool ui, float dt) { if (car && car.tank) car.PlayerGun(this, testAim ?? TankAim(), testAim.HasValue || !ui && Input.GetMouseButton(0), !ui && Input.GetMouseButton(1), dt); }
    Vector3 TankAim() { var r = new Ray(cam.transform.position, cam.transform.forward); float best = 160; foreach (var h in Physics.RaycastAll(r, 160)) if (h.distance > 8 && h.distance < best && h.collider.GetComponentInParent<Vehicle>() != car && !h.collider.GetComponentInParent<Player>()) best = h.distance; return r.GetPoint(best); }
}

public partial class Game
{
    public static void FlagPublic(Battle g, Npc n, int s) => Flag(g, n, s);
    /// <summary>日軍戰車會打誰。</summary>
    public static bool TankFoe(Actor a)
    {
        if (!a || a.dead || a.fac == Fac.Japan || a.fac >= Fac.Civil || a is Npc c && (c.captive > 0 || c.aboard || c.neutral)) return false; var g = I.battle;
        if (a.fac == Fac.Player) { if (I.allegiance == Fac.Japan || a is Player p && (p.Safe || p.boat)) return false; if (g != null && g.side >= 0 && (g.a == Fac.Japan || g.b == Fac.Japan)) return (g.side == 0 ? g.a : g.b) != Fac.Japan; return I.rel[(int)Fac.Japan] <= -20; }
        return AtWar(a.fac, Fac.Japan);
    }
    Vehicle NearTank(Vector3 p, float r) { Vehicle b = null; foreach (var v in Vehicle.All) if (v.tank && !v.wreck && (v.crew || v.driver)) { float d = Vector3.Distance(v.transform.position, p); if (d < r) { r = d; b = v; } } return b; }
    public Vehicle EnemyTank(Npc n, float r) { var v = NearTank(n.transform.position, r); return v && TankFoe(n) ? v : null; }

    /// <summary>派一名弟兄背炸藥包去炸戰車。</summary>
    public bool SendSapper()
    {
        var p = Player.I.transform.position; var t = NearTank(p, 90); if (!t || !TankFoe(Player.I)) { int was = HUD.Toasted; if (SendWall(p)) return true; if (HUD.Toasted == was) HUD.Toast("附近沒有敵人的戰車，也沒有能炸的城牆"); return false; }
        var n = party.Where(k => k && !k.dead && k.hero == null && !k.charge && !k.Mounted).OrderBy(k => Flat(k.transform.position, p)).FirstOrDefault(); if (!n) { HUD.Toast("身邊沒有步兵弟兄可以派"); return false; } n.Sapper(); HUD.Toast("一名弟兄背起炸藥包，衝向戰車！"); return true;
    }

    /// <summary>日軍參戰時帶戰車；對手則有反坦克砲和敢死隊。</summary>
    void ArmBattle(Battle g)
    {
        if (g.armed || !g.live) return; g.armed = true; Support(g); if (g.own || g.foe != null || g.a != Fac.Japan && g.b != Fac.Japan || g.site != null && g.b == Fac.Japan || g.site == null && World.DigAt(g.pos) != null) return; int n = g.site != null ? 1 : Mathf.Min(3, g.size); if (Chronicle.JapanWar) n++; if (n == 0) return; bool A = g.a == Fac.Japan; g.tanks = n;
        var at = Base(g, A); var fwd = A ? -g.dir : g.dir; var right = Vector3.Cross(Vector3.up, fwd);
        for (int i = 0; i < n; i++) { var p = at + right * ((i % 2 == 0 ? 1 : -1) * (15 + i / 2 * 6)) - fwd * 6; if (!World.OnNav(World.At(p.x, p.z), 12, out p)) continue; Vehicle.Panzer(p, Quaternion.LookRotation(fwd).eulerAngles.y, true).battle = g; }
        var foe = A ? g.b : g.a; if (foe != Fac.Player && g.site == null) for (int i = 0; i < n; i++) { var p = Base(g, !A) + right * ((i % 2 == 0 ? -13 : 13) * (1 + i / 2)) - fwd * -4; if (World.OnNav(World.At(p.x, p.z), 8, out p)) AtGun.Place(p, -fwd, foe, g, null); }
        int k = 0; foreach (var u in A ? g.ub : g.ua) if (k < n * 2 && u && !u.dead && !u.Mounted && !u.onWall && !u.posting && u.gun == null) { u.Sapper(); k++; } HUD.Toast($"日軍出動 {n} 輛戰車！槍打不穿，要用手雷、地雷、炸藥包或反坦克砲");
    }

    /// <summary>每秒：仗打完了戰車開走；離開日軍，領用的戰車就收回。</summary>
    void TankTick()
    {
        foreach (var v in Vehicle.All.ToArray())
        {
            if (!v.tank || v.wreck) continue;
            if (v.mine && allegiance != Fac.Japan) { if (Player.I.car == v) Player.I.ExitVehicle(); Destroy(v.gameObject); HUD.Toast("你不再是日軍的人，戰車被收回了"); }
            else if (v.crew && (v.battle == null || v.battle != battle || !v.battle.live) && (v.left += 1) > 20) Destroy(v.gameObject);
        }
    }
    public void IssueTank() { foreach (var v in Vehicle.All.ToArray()) if (v.tank && v.mine) { if (Player.I.car == v) Player.I.ExitVehicle(); Destroy(v.gameObject); } var p = Player.I.transform.position + Player.I.CamForward * 9; World.OnNav(World.At(p.x, p.z), 20, out p); Vehicle.Panzer(p, Player.I.transform.eulerAngles.y, false); }
    public bool HasTank => Vehicle.All.Any(v => v.tank && v.mine && !v.wreck);

    void BombShop(Npc n)
    {
        var p = Player.I; var o = new List<(string, Action)>(); for (int i = 0; i < 4; i++) { int k = i; foreach (int q in new[] { 1, 5 }) { int c = q; o.Add(($"{Player.BombName[k]} ×{c}　{Player.BombPrice[k] * c} 大洋", () => { if (Pay(Player.BombPrice[k] * c)) { p.bombs[k] += c; if (Coop.Guest) Coop.Bomb(k, c, Player.BombPrice[k] * c); Sfx.Play("coin", p.transform.position); } BombShop(n); })); } }
        o.Add(("返回", () => Talk(n))); HUD.Menu("爆破器材", $"大洋 {money}\n\n手榴彈（有 {p.bombs[0]}）　三秒爆炸，炸人最有用，炸戰車傷害小\n反坦克手雷（有 {p.bombs[1]}）　碰到就炸，三顆左右可以炸毀戰車\n反坦克地雷（有 {p.bombs[2]}）　埋在地上，戰車壓到才會炸\n炸藥包（有 {p.bombs[3]}）　派一名弟兄背去炸戰車，他回不來；攻城時可以炸開城牆\n\n手榴彈按住 Q 瞄準、放開丟出，按 Z 換一種。", o.ToArray()); HUD.back = () => Talk(n);
    }
}

public partial class Npc
{
    public AtGun gun; public bool charge; float bombCd = 1; bool popped;
    public void Sapper() { charge = true; maxHp *= 2; hp *= 2; var p = Art.Spawn("Satchel", body.position, 0, suit ? suit.Back : rig.bone[Rig.Torso]); pack = p; p.transform.position = body.TransformPoint(new Vector3(0, 1.1f, -.24f)); p.transform.rotation = body.rotation; Art.SetLayer(p, Art.ActorLayer); rends = GetComponentsInChildren<Renderer>(); }
    public void FuelTank() { var p = Art.Spawn("FuelTank", body.position, 0, suit ? suit.Back : rig.bone[Rig.Torso]); p.transform.position = body.TransformPoint(new Vector3(0, 1.03f, -.19f)); p.transform.localScale *= .72f; p.transform.rotation = body.rotation; Art.SetLayer(p, Art.ActorLayer); rends = GetComponentsInChildren<Renderer>(); }

    /// <summary>敢死隊：背著炸藥包衝到戰車旁引爆。</summary>
    bool SapperThink()
    {
        if (WallSap()) return true; if (!charge || onWall || posting) return false; var t = Game.I.EnemyTank(this, 70); if (!t) return false; think = .1f; target = null; var at = t.transform.position; if (Gap(at) < 3.4f) { charge = false; Boom.Blast(t.transform.position + Vector3.up * .9f, 4.5f, 120, 700, fac == Fac.Player ? (Actor)Player.I : null, a => a.fac == fac || !Game.TankFoe(a) && a.fac != Fac.Japan); Damage(9999, null, Chest, Vector3.up); return true; }
        if (World.OnNav(at, 5, out var p)) Go(p, 6.4f); return true;
    }
    /// <summary>砲手守在反坦克砲旁邊。</summary>
    bool GunThink() { if (!gun) return false; var s = gun.Seat(slotId % 2); if (Gap(s) > 1.4f) { target = null; Go(s, 4.6f); } else { Halt(); target = Search(22); } return true; }

    /// <summary>夥伴會看時機丟手榴彈，看到戰車就用反坦克手雷。</summary>
    void HeroBomb(float dt)
    {
        bombCd -= dt; if (bombCd <= 0 && !onWall && target is Npc tb && tb.bunker && !tb.bunker.Broken && w != null && !w.flame)      // 槍打不穿碉堡：靠近了就往射口丟手榴彈
        {
            var away = transform.position - tb.bunker.transform.position; away.y = 0; if (away.magnitude < 24 && away.magnitude > 7) { bombCd = Random.Range(8, 14f); Bomb.Throw(this, tb.bunker.transform.position + away.normalized * (tb.bunker.big ? 4.3f : 3.1f) + Vector3.up * .5f, false); return; }
        }
        if (hero == null || bombCd > 0 || onWall) return; var t = Game.I.EnemyTank(this, 22); if (t) { bombCd = 11; Bomb.Throw(this, t.transform.position + Vector3.up, true); return; }
        if (!target) return; float d = Vector3.Distance(target.transform.position, transform.position); if (d < 9 || d > 26) return; bombCd = Random.Range(12, 18f); Bomb.Throw(this, target.transform.position, false);
    }

    /// <summary>打中噴火兵背後的燃料罐：整個人爆炸，附近的人也被炸傷。</summary>
    bool FuelHit(Actor from, Vector3 point, Vector3 dir)
    {
        if (popped || w == null || !w.flame || from == null || Vector3.Dot(dir.normalized, transform.forward) < .3f || point.y < transform.position.y + .6f) return false; popped = true; var p = transform.position + Vector3.up * 1.1f - transform.forward * .3f;
        Art.Puff(p, new Color(1, .5f, .1f, .95f), 40, 1.8f, 6, .9f); Boom.Blast(p, 6.5f, 130, 60, from); if (from is Player) HUD.Toast("打爆燃料罐！"); return true;
    }
}

public abstract partial class Actor
{
    /// <summary>踩到地刺，暫時走不快。</summary>
    [NonSerialized] public float snag; public float Snag => Time.time < snag ? .45f : 1;

    /// <summary>噴火：短距離的一片火，前面的人都會燒到。</summary>
    void Flame(Vector3 target)
    {
        var o = Chest + Vector3.up * .05f; var dir = (target - o).normalized; Sfx.Play("flame", o, .5f); float reach = w.range; if (Physics.Raycast(o, dir, out var h, reach, Art.StaticMask)) reach = h.distance;
        for (float d = 1.2f; d < reach; d += 2.2f) Art.Puff(o + dir * d + Random.insideUnitSphere * d * .06f, new Color(1, Random.Range(.35f, .7f), .1f, .85f), 2, .25f + d * .06f, 1.6f, .35f);
        foreach (var a in All.ToArray())
        {
            if (a == this || a.dead || !(this is Player ? a.fac != Fac.Player : CanHit(a))) continue; var v = a.Chest - o; float d = v.magnitude; if (d > w.range || d > 1.5f && Vector3.Angle(dir, v) > 11 || Physics.Linecast(o, a.Chest, Art.StaticMask)) continue; a.Damage(w.dmg * dmgMul * (1.2f - d / w.range * .5f), this, a.Chest, dir);
        }
    }
}