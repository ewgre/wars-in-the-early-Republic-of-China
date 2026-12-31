using System.Collections.Generic;
using UnityEngine;

/// <summary>汽車與軍用卡車：射線懸吊 + 側向抓地。AI 會沿道路行駛，玩家可以搶車。</summary>
public partial class Vehicle : MonoBehaviour
{
    public static readonly List<Vehicle> All = new List<Vehicle>();
    public Actor driver; public bool traffic, truck, cargo, wreck, used; public float hp = 320;
    public Rigidbody rb; Transform body; readonly Transform[] wheel = new Transform[4]; readonly Vector3[] wp = new Vector3[4]; readonly Quaternion[] wrest = new Quaternion[4];
    float radius, throttle, steer, steerNow, spin, stuck, reverse, honk; bool brake, grounded; int way; AudioSource eng;
    public float Speed => Led ? netSpd : Vector3.Dot(rb.linearVelocity, transform.forward);

    public string lastHit; bool onRoad; float roadT, fast; Vector2[] route; float blocked, still, wait, pass, shift; Vector3 mark, dry; public float Still => still;
    static readonly Dictionary<int, Vector2[]> routes = new Dictionary<int, Vector2[]>();
    static float Room(Vector2 p) { Site b = null; foreach (var s in World.Sites) if (b == null || (s.c - p).sqrMagnitude < (b.c - p).sqrMagnitude) b = s; return b.kind == SiteKind.Town ? 48 : b.r + 44; }
    /// <summary>第 k 條公路的環線：靠右行駛，兩端在城外迴轉，不進聚落。太短的路沒有車，回傳空的。</summary>
    public static Vector2[] Route(int k)
    {
        if (routes.TryGetValue(k, out var done)) return done;
        var l = World.Roads[k]; float all = 0; for (int i = 0; i + 1 < l.Length; i++) all += (l[i + 1] - l[i]).magnitude; float a = Room(l[0]), b = all - Room(l[l.Length - 1]); if (b - a < 90) return routes[k] = new Vector2[0];
        Vector2 On(float d) { for (int i = 0; i + 1 < l.Length; i++) { float m = (l[i + 1] - l[i]).magnitude; if (d <= m || i + 2 == l.Length) return Vector2.Lerp(l[i], l[i + 1], d / m); d -= m; } return l[l.Length - 1]; }
        int n = Mathf.CeilToInt((b - a) / 14); var right = new List<Vector2>(); var left = new List<Vector2>();
        for (int i = 0; i <= n; i++) { float d = Mathf.Lerp(a, b, i / (float)n); var c = On(d); var t = (On(d + 3) - On(d - 3)).normalized; var s = new Vector2(t.y, -t.x) * 1.7f; right.Add(c + s); left.Add(c - s); }
        void Turn(List<Vector2> r, Vector2 p, Vector2 q) { var c = (p + q) / 2; var s = (p - q).normalized; var f = new Vector2(-s.y, s.x); r.Add(c + f * 11 + s * 9); r.Add(c + f * 24); r.Add(c + f * 11 - s * 9); }
        var o = new List<Vector2>(right); Turn(o, right[n], left[n]); left.Reverse(); o.AddRange(left); Turn(o, left[n], right[0]); return routes[k] = o.ToArray();
    }
    public static void ClearRoutes() => routes.Clear();

    /// <summary>從第 k 條公路環線上的第 i 點出發。</summary>
    public static Vehicle Traffic(string model, int k, int i)
    {
        var r = Route(k); int next = (i + 1) % r.Length; var d = r[next] - r[i];
        var v = Make(model, new Vector3(r[i].x, 0, r[i].y), Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg, true); v.route = r; v.way = next; v.rb.linearVelocity = v.transform.forward * 6; v.mark = v.transform.position; return v;
    }
    public static Vehicle Make(string model, Vector3 p, float yaw, bool traffic, int startWay = 0)
    {
        p.y = World.H(p.x, p.z) + .4f;
        var go = new GameObject(model); go.transform.SetPositionAndRotation(p, Quaternion.Euler(0, yaw, 0));
        var v = go.AddComponent<Vehicle>();
        v.truck = model == "Truck"; v.traffic = traffic; v.way = startWay; if (v.truck) v.hp = 520; v.tank = model == "Tank"; if (v.tank) v.hp = TankHp;
        v.body = Art.Spawn(model, p, yaw, go.transform).transform;
        if (!v.truck && !v.tank && Kit.Has("Car")) { int c = v.paint = Random.Range(0, 5); Kit.Paint(v.body.gameObject, "Car", c, new[] { new Color(.045f, .047f, .05f), new Color(.24f, .035f, .032f), new Color(.035f, .06f, .13f), new Color(.045f, .10f, .065f), new Color(.40f, .33f, .22f) }[c]); }
        else if (!v.truck && !v.tank) Art.Tint(v.body.gameObject, new[] { Color.white, new Color(.5f, .9f, 1.2f), new Color(.35f, .4f, .4f), new Color(1, 1.7f, 1.2f) }[Random.Range(0, 4)]);
        v.radius = v.truck ? .45f : v.tank ? .2f : .38f;
        string[] n = { "WheelFL", "WheelFR", "WheelBL", "WheelBR" };
        for (int i = 0; i < 4; i++)
        {
            v.wheel[i] = Art.Find(v.body, n[i]);
            v.wp[i] = go.transform.InverseTransformPoint(v.wheel[i].position);
            v.wrest[i] = Quaternion.Inverse(go.transform.rotation) * v.wheel[i].rotation;
        }
        var lo = go.AddComponent<BoxCollider>();
        if (!v.tank) lo.excludeLayers = 1 << Art.ActorLayer;
        lo.size = v.truck ? new Vector3(1.9f, 1.5f, 5.2f) : new Vector3(1.55f, 1.15f, 3.7f);
        lo.center = v.truck ? new Vector3(0, 1.3f, -.15f) : new Vector3(0, 1.05f, 0);
        if (v.tank) { lo.size = new Vector3(2.45f, 1.5f, 4.5f); lo.center = new Vector3(0, 1.2f, 0); }
        lo.sharedMaterial = new PhysicsMaterial { dynamicFriction = .1f, staticFriction = .1f, frictionCombine = PhysicsMaterialCombine.Minimum };
        v.rb = go.AddComponent<Rigidbody>();
        v.rb.mass = v.truck ? 2200 : v.tank ? 6000 : 1200; v.rb.centerOfMass = new Vector3(0, .35f, 0); v.rb.angularDamping = 1.5f; v.rb.maxDepenetrationVelocity = 3; v.rb.interpolation = RigidbodyInterpolation.Interpolate;
        Art.SetLayer(go, Art.VehicleLayer);
        v.eng = go.AddComponent<AudioSource>(); v.eng.clip = Sfx.Get("engine"); v.eng.loop = true; v.eng.spatialBlend = 1; v.eng.minDistance = 4; v.eng.maxDistance = 70; v.eng.volume = .4f;
        All.Add(v); v.dry = p; return v;
    }

    void OnDestroy() => All.Remove(this);
    public void Input(float t, float s, bool b) { throttle = t; steer = s; brake = b; }

    public void Damage(float d, Actor from)
    {
        if (wreck) return; if (tank && !pierce) { if (from is Player) HUD.Toast("槍彈打不穿戰車！要用手雷、地雷或反坦克砲"); return; }
        if (net || lent) { Coop.Dent(this, d, pierce, from); return; }      // 在朋友的世界：車的耐久由房主算
        hp -= d;
        if (hp > 0) return;
        wreck = true; traffic = false; throttle = 0;
        var p = transform.position + Vector3.up;
        Sfx.Play("boom", p); Game.Noise(p);
        Art.Puff(p, new Color(1, .55f, .15f, .95f), 40, 2.2f, 7, .7f); Art.Puff(p, new Color(.15f, .14f, .13f, .7f), 40, 3, 4, 3);
        rb.AddForce(Vector3.up * rb.mass * 5, ForceMode.Impulse); rb.AddTorque(Random.onUnitSphere * rb.mass * 3, ForceMode.Impulse);
        Art.Tint(body.gameObject, new Color(.12f, .11f, .1f));
        if (driver is Player pl) { pl.ExitVehicle(); pl.Damage(70, from, pl.Chest, Vector3.up); }
        foreach (var a in Actor.All.ToArray())
        {
            float r = Vector3.Distance(a.transform.position, p);
            if (r < 7 && !a.dead) a.Damage((7 - r) * 22, from, a.Chest, Vector3.up);
        }
        foreach (var v in All.ToArray()) if (v != this && Vector3.Distance(v.transform.position, p) < 6) v.Damage(150, from);
        Destroy(gameObject, 40);
    }

    void AI()
    {
        if (route == null) return; var t = route[way]; var d = new Vector3(t.x, 0, t.y) - transform.position; d.y = 0;
        if (d.magnitude < 7) { way = (way + 1) % route.Length; return; }
        if (pass > 0)      // 繞過擋路的車：沿車道平移一個車身
        {
            pass -= Time.fixedDeltaTime; var a0 = route[(way + route.Length - 1) % route.Length]; var o = new Vector3(a0.x, 0, a0.y); var dir = (new Vector3(t.x, 0, t.y) - o).normalized; var me = new Vector3(transform.position.x, 0, transform.position.z);
            d = o + dir * (Vector3.Dot(me - o, dir) + 8) + new Vector3(dir.z, 0, -dir.x) * shift - me;
        }
        float ang = Vector3.SignedAngle(new Vector3(transform.forward.x, 0, transform.forward.z), d, Vector3.up);
        float want = Mathf.Lerp(9, 3.5f, Mathf.Abs(ang) / 50); bool block = false;
        if (d.magnitude < 16) want = Mathf.Min(want, 5);
        still += Time.fixedDeltaTime; if ((transform.position - mark).sqrMagnitude > 25) { mark = transform.position; still = 0; }
        bool people = false; foreach (var a in Actor.All) if (!a.dead && Ahead(a.transform.position, 7 + Mathf.Max(0, Speed), 1.5f, -3)) people = true;      // 越快越早煞車
        blocked = people ? blocked + Time.fixedDeltaTime : Mathf.Max(0, blocked - Time.fixedDeltaTime * 2);
        if (people) { if (blocked < 5) block = true; else { want = Mathf.Min(want, 2.4f); if (blocked > 12) blocked = 0; } }      // 有人擋路先等，等太久就慢慢開過去（這個速度不會撞傷人）
        Vehicle jam = null;
        foreach (var v in All)
        {
            if (v == this) continue; bool same = v.traffic && !v.wreck && Vector3.Dot(v.transform.forward, transform.forward) > .3f;      // 同向的車排隊跟著，其他的擋住了就繞
            if (same ? Ahead(v.transform.position, 14, 2.4f) : pass <= 0 && Ahead(v.transform.position, 14, 2)) { block = true; if (!same) jam = v; }
        }
        wait = jam ? wait + Time.fixedDeltaTime : 0;
        if (wait > 2) { wait = 0; pass = 8; bool facing = jam.traffic && !jam.wreck; shift = facing || transform.InverseTransformPoint(jam.transform.position).x < 0 ? 3.2f : -3.4f; }
        if (pass > 0) want = Mathf.Min(want, 3.5f);
        if (block) { want = 0; honk -= Time.fixedDeltaTime; if (honk < 0) { honk = Random.Range(3f, 6f); Sfx.Play("horn", transform.position, .6f); } }
        if (reverse > 0) { reverse -= Time.fixedDeltaTime; Input(-.6f, -Mathf.Sign(ang) * .6f, false); return; }
        stuck = !block && Mathf.Abs(Speed) < .5f ? stuck + Time.fixedDeltaTime : 0;
        if (stuck > 3) { stuck = 0; reverse = 1.8f; }
        Input(Mathf.Clamp((want - Speed) * .5f, -1, 1), Mathf.Clamp(ang / 32, -1, 1), want < .1f);
    }

    bool Ahead(Vector3 p, float dist, float half = 1.5f, float near = 1.5f)
    {
        var l = transform.InverseTransformPoint(p);
        return l.z > near && l.z < dist && Mathf.Abs(l.x) < half && Mathf.Abs(l.y) < 3;
    }

    // 沿用懸吊射線，水花只從接地的輪胎發出。
    readonly Vector3[] contacts = new Vector3[4];
    int contactMask;
    internal bool WheelContact(int i, out Vector3 point)
    {
        point = contacts[i];
        return (contactMask & (1 << i)) != 0;
    }

    void FixedUpdate()
    {
        contactMask = 0;
        if (Led) return; var pl = Player.I;
        bool far = pl && (pl.transform.position - transform.position).sqrMagnitude > 260 * 260;
        if (tank) TankTick(Time.fixedDeltaTime);
        if (coming && !wreck) Fetch(); else if (!driver && !traffic && !crew) { throttle = 0; steer = 0; brake = true; }
        else if (traffic) AI();
        float dt = Time.fixedDeltaTime, v = Speed;
        if (driver && (roadT -= dt) <= 0) { roadT = .2f; onRoad = World.RoadDist(transform.position.x, transform.position.z) < 6; }
        fast = Mathf.MoveTowards(fast, driver && onRoad ? 1 : 0, dt * .8f); if (grounded && driver) rb.AddForce(-transform.up * (Mathf.Min(v * v, 1800) * .003f * rb.mass));      // 下壓力，高速過坡不會飛起來
        steerNow = Mathf.MoveTowards(steerNow, steer * (Mathf.Abs(v) < 22 ? Mathf.Lerp(34, 11, Mathf.Abs(v) / 22) : Mathf.Lerp(11, 4.5f, (Mathf.Abs(v) - 22) / 26)), dt * 110);
        if (tank) { steerNow = 0; if (grounded && !wreck && (driver || crew)) { var av = rb.angularVelocity; rb.angularVelocity = new Vector3(av.x, steer * .95f, av.z); } }      // 履帶車原地就能轉
        grounded = false;
        float load = rb.mass * 9.81f / 4, K = load / .15f, D = 2 * Mathf.Sqrt(K * rb.mass / 4) * .55f;
        for (int i = 0; i < 4; i++)
        {
            var o = transform.TransformPoint(wp[i] + Vector3.up * .3f);
            float full = .3f + radius + .15f, comp = 0;
            if (Physics.Raycast(o, -transform.up, out var h, full, Art.StaticMask))
            {
                contacts[i] = h.point; contactMask |= 1 << i;
                grounded = true; comp = full - h.distance;
                var pv = rb.GetPointVelocity(h.point);
                float up = Mathf.Clamp(comp * K - Vector3.Dot(pv, transform.up) * D, 0, load * 4);
                rb.AddForceAtPosition(h.normal * up, o);
                var dir = i < 2 ? Quaternion.AngleAxis(steerNow, transform.up) * transform.forward : transform.forward;
                dir = Vector3.ProjectOnPlane(dir, h.normal).normalized;
                var side = Vector3.Cross(h.normal, dir);
                float grip = i >= 2 && brake && driver ? .55f : Mathf.Lerp(1.15f, 2, fast);
                float lat = Mathf.Clamp(-Vector3.Dot(pv, side) * rb.mass / 4 / dt * .35f, -load * grip, load * grip);
                float top = tank ? 8.5f : truck ? Mathf.Lerp(20, 40, fast) : Mathf.Lerp(26, 54, fast), f = wreck ? 0 : throttle * load * (tank ? .95f : Mathf.Lerp(.55f, .8f, fast)) *      // 走公路快一倍以上，跨省省時間
                     (throttle > 0 ? Mathf.Clamp01(1 - v / top) * 1.5f : v > 1 ? 1.4f : Mathf.Clamp01(1 + v / 6));
                float roll = -Vector3.Dot(pv, dir) * rb.mass / 4 * (brake || wreck ? 6 : Mathf.Lerp(.12f, .04f, fast));
                if (!driver && !traffic && !crew && !coming) roll = Mathf.Clamp(-Vector3.Dot(pv, dir) * rb.mass / 4 / dt * .3f, -load, load);
                rb.AddForceAtPosition(side * lat + dir * (f + Mathf.Clamp(roll, -load, load)), h.point + transform.up * .25f);
            }
            wheel[i].position = Vector3.Lerp(wheel[i].position, transform.TransformPoint(wp[i] + Vector3.up * (comp - .15f)), .6f);
            wheel[i].rotation = transform.rotation * Quaternion.Euler(0, i < 2 ? steerNow : 0, 0) * Quaternion.Euler(spin, 0, 0) * wrest[i];
        }
        spin = Mathf.Repeat(spin + v * dt / radius * Mathf.Rad2Deg, 360);
        if (Vector3.Dot(transform.up, Vector3.up) < .3f && !wreck && rb.linearVelocity.sqrMagnitude < 4)   // 翻車自動扶正
            transform.SetPositionAndRotation(transform.position + Vector3.up, Quaternion.Euler(0, transform.eulerAngles.y, 0));
        if (transform.position.y < -40) { transform.position = World.At(transform.position.x, transform.position.z) + Vector3.up; rb.linearVelocity = Vector3.zero; }
        if (World.Drown(transform.position)) { transform.position = dry + Vector3.up * .3f; rb.linearVelocity = Vector3.zero; } else if (grounded) dry = transform.position;      // 不能開進海裡
        if (Mathf.Abs(v) > 3.5f && !coming) RunOver(v);
        bool on = (driver || traffic || coming || crew && !wreck) && !far;
        if (on != eng.isPlaying) { if (on) eng.Play(); else eng.Stop(); }
        eng.pitch = .8f + 2.1f * (1 - Mathf.Exp(-Mathf.Abs(v) / 20)) + Mathf.Abs(throttle) * .15f;
        if (hp < 120 && !wreck && Random.value < dt * 8) Art.Puff(transform.TransformPoint(0, 1.2f, 1.4f), new Color(.2f, .2f, .2f, .5f), 1, .6f, 1, 1.4f);
    }

    readonly Dictionary<Actor, float> hitAt = new Dictionary<Actor, float>();
    /// <summary>正在處理車輛撞人：有傷害，但不增加通緝、不結仇。</summary>
    public static bool bumping;
    readonly Dictionary<Horse, float> horseHit = new Dictionary<Horse, float>();
    void RunOver(float v)
    {
        if (Coop.Guest) return;
        if (!tank)
        {
            foreach (var h in Horse.All)
            {
                if (!h || (h.transform.position - transform.position).sqrMagnitude > 100) continue;
                var cc = h.GetComponent<CharacterController>();
                if (cc && cc.enabled) Physics.IgnoreCollision(GetComponent<BoxCollider>(), cc);
                var pos = transform.InverseTransformPoint(h.transform.position + Vector3.up);
                if (Mathf.Abs(pos.x) > (truck ? 1.4f : 1.2f) || Mathf.Abs(pos.z) > (truck ? 3 : 2.3f) || pos.y < -.5f || pos.y > 2.4f) continue;
                if (horseHit.TryGetValue(h, out float last) && Time.time - last < 1) continue;
                horseHit[h] = Time.time;
                if (h.hp > 1) h.Damage(Mathf.Min(12, Mathf.Abs(v), (h.hp - 1) * .5f), driver);
            }
        }
        foreach (var a in Actor.All.ToArray())
        {
            if (a == driver || a.dead || driver is Player && a.fac == Fac.Player || tank && !Game.TankFoe(a) && !(driver is Player)) continue;      // 自己開車撞到自己人不會受傷
            var l = transform.InverseTransformPoint(a.transform.position + Vector3.up);
            if (Mathf.Abs(l.x) > (truck ? 1.2f : 1) || Mathf.Abs(l.z) > (truck ? 3 : 2.3f) || l.y < -.5f || l.y > 2.4f) continue;
            if (hitAt.TryGetValue(a, out float t) && Time.time - t < 1) continue;
            hitAt[a] = Time.time;
            // 車輛穿過行人，保留原有的非致命擦傷。
            float d = Mathf.Min(Mathf.Abs(v), 12, (a.hp - 1) * .5f); if (tank) { a.Damage(45, driver, a.Chest, rb.linearVelocity.normalized); continue; } if (d > 0) { bumping = true; try { a.Damage(d, driver, a.Chest, rb.linearVelocity.normalized); } finally { bumping = false; } }

        }
    }

    void OnCollisionEnter(Collision c)
    {
        if (tank || Led || c.collider.GetComponentInParent<Horse>() || c.collider.GetComponentInParent<Actor>()) return;
        float i = Mathf.Abs(Vector3.Dot(c.relativeVelocity, c.GetContact(0).normal));      // 只算正面撞擊，擦到地面或欄杆不算
        if (i < (c.GetContact(0).normal.y > .6f ? 13 : 6)) return;
        Sfx.Play("hit", transform.position, 1); lastHit = $"{c.collider.name}/{c.collider.transform.root.name} 力 {i:0} 法線 {c.GetContact(0).normal:0.0} 車速 {c.relativeVelocity.magnitude:0}";
        Damage((i - 5) * 5, null);
    }
}
