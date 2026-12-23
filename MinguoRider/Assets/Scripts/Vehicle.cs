using System.Collections.Generic;
using UnityEngine;

/// <summary>汽車與軍用卡車：射線懸吊 + 側向抓地。AI 會沿道路行駛，玩家可以搶車。</summary>
public class Vehicle : MonoBehaviour
{
    public static readonly List<Vehicle> All = new List<Vehicle>();
    public Actor driver; public bool traffic, truck, cargo, wreck, used; public float hp = 320;
    public Rigidbody rb; Transform body; readonly Transform[] wheel = new Transform[4]; readonly Vector3[] wp = new Vector3[4]; readonly Quaternion[] wrest = new Quaternion[4];
    float radius, throttle, steer, steerNow, spin, stuck, reverse, honk; bool brake, grounded; int way; AudioSource eng;
    public float Speed => Vector3.Dot(rb.linearVelocity, transform.forward);

    Vector2[] route;
    /// <summary>沿著東西向公路來回行駛的車流。</summary>
    public static Vehicle Traffic(string model, Vector3 at, bool east, float z)
    {
        var v = Make(model, at, east ? 90 : -90, true); var r = new List<Vector2>();
        for (float x = -600; x <= 600; x += 60) r.Add(new Vector2(x, z - 1.7f));
        for (float x = 600; x >= -600; x -= 60) r.Add(new Vector2(x, z + 1.7f));
        v.route = r.ToArray(); v.way = r.FindIndex(p => east ? p.y < z && p.x > at.x + 8 : p.y > z && p.x < at.x - 8); v.rb.linearVelocity = v.transform.forward * 6; return v;
    }
    public static Vehicle Make(string model, Vector3 p, float yaw, bool traffic, int startWay = 0)
    {
        p.y = World.H(p.x, p.z) + .4f;
        var go = new GameObject(model); go.transform.SetPositionAndRotation(p, Quaternion.Euler(0, yaw, 0));
        var v = go.AddComponent<Vehicle>();
        v.truck = model == "Truck"; v.traffic = traffic; v.way = startWay; if (v.truck) v.hp = 520;
        v.body = Art.Spawn(model, p, yaw, go.transform).transform;
        if (!v.truck) Art.Tint(v.body.gameObject, new[] { Color.white, new Color(.5f, .9f, 1.2f), new Color(.35f, .4f, .4f), new Color(1, 1.7f, 1.2f) }[Random.Range(0, 4)]);
        v.radius = v.truck ? .45f : .38f;
        string[] n = { "WheelFL", "WheelFR", "WheelBL", "WheelBR" };
        for (int i = 0; i < 4; i++)
        {
            v.wheel[i] = Art.Find(v.body, n[i]);
            v.wp[i] = go.transform.InverseTransformPoint(v.wheel[i].position);
            v.wrest[i] = Quaternion.Inverse(go.transform.rotation) * v.wheel[i].rotation;
        }
        var lo = go.AddComponent<BoxCollider>();
        lo.size = v.truck ? new Vector3(1.9f, 1.5f, 5.2f) : new Vector3(1.55f, 1.15f, 3.7f);
        lo.center = v.truck ? new Vector3(0, 1.3f, -.15f) : new Vector3(0, 1.05f, 0);
        lo.sharedMaterial = new PhysicsMaterial { dynamicFriction = .1f, staticFriction = .1f, frictionCombine = PhysicsMaterialCombine.Minimum };
        v.rb = go.AddComponent<Rigidbody>();
        v.rb.mass = v.truck ? 2200 : 1200; v.rb.centerOfMass = new Vector3(0, .35f, 0); v.rb.angularDamping = 1.5f; v.rb.interpolation = RigidbodyInterpolation.Interpolate;
        Art.SetLayer(go, Art.VehicleLayer);
        v.eng = go.AddComponent<AudioSource>(); v.eng.clip = Sfx.Get("engine"); v.eng.loop = true; v.eng.spatialBlend = 1; v.eng.minDistance = 4; v.eng.maxDistance = 70; v.eng.volume = .4f;
        All.Add(v);
        return v;
    }

    void OnDestroy() => All.Remove(this);
    public void Input(float t, float s, bool b) { throttle = t; steer = s; brake = b; }

    public void Damage(float d, Actor from)
    {
        if (wreck) return;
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
        float ang = Vector3.SignedAngle(new Vector3(transform.forward.x, 0, transform.forward.z), d, Vector3.up);
        float want = Mathf.Lerp(9, 3.5f, Mathf.Abs(ang) / 50); bool block = false;
        if (d.magnitude < 16) want = Mathf.Min(want, 5);
        foreach (var a in Actor.All) if (!a.dead && Ahead(a.transform.position, 9)) block = true;
        foreach (var v in All) if (v != this && Ahead(v.transform.position, 14, 2.4f)) block = true;
        if (block) { want = 0; honk -= Time.fixedDeltaTime; if (honk < 0) { honk = Random.Range(3f, 6f); Sfx.Play("horn", transform.position, .6f); } }
        if (reverse > 0) { reverse -= Time.fixedDeltaTime; Input(-.6f, -Mathf.Sign(ang) * .6f, false); return; }
        stuck = !block && Mathf.Abs(Speed) < .5f ? stuck + Time.fixedDeltaTime : 0;
        if (stuck > 3) { stuck = 0; reverse = 1.8f; }
        Input(Mathf.Clamp((want - Speed) * .5f, -1, 1), Mathf.Clamp(ang / 32, -1, 1), want < .1f);
    }

    bool Ahead(Vector3 p, float dist, float half = 1.5f)
    {
        var l = transform.InverseTransformPoint(p);
        return l.z > 1.5f && l.z < dist && Mathf.Abs(l.x) < half && Mathf.Abs(l.y) < 3;
    }

    void FixedUpdate()
    {
        var pl = Player.I;
        bool far = pl && (pl.transform.position - transform.position).sqrMagnitude > 260 * 260;
        if (!driver && !traffic) { throttle = 0; steer = 0; brake = true; }
        else if (traffic) AI();
        float dt = Time.fixedDeltaTime, v = Speed;
        steerNow = Mathf.MoveTowards(steerNow, steer * Mathf.Lerp(34, 11, Mathf.Abs(v) / 22), dt * 110);
        grounded = false;
        float load = rb.mass * 9.81f / 4, K = load / .15f, D = 2 * Mathf.Sqrt(K * rb.mass / 4) * .55f;
        for (int i = 0; i < 4; i++)
        {
            var o = transform.TransformPoint(wp[i] + Vector3.up * .3f);
            float full = .3f + radius + .15f, comp = 0;
            if (Physics.Raycast(o, -transform.up, out var h, full, Art.StaticMask))
            {
                grounded = true; comp = full - h.distance;
                var pv = rb.GetPointVelocity(h.point);
                float up = Mathf.Clamp(comp * K - Vector3.Dot(pv, transform.up) * D, 0, load * 4);
                rb.AddForceAtPosition(h.normal * up, o);
                var dir = i < 2 ? Quaternion.AngleAxis(steerNow, transform.up) * transform.forward : transform.forward;
                dir = Vector3.ProjectOnPlane(dir, h.normal).normalized;
                var side = Vector3.Cross(h.normal, dir);
                float grip = i >= 2 && brake && driver ? .55f : 1.15f;
                float lat = Mathf.Clamp(-Vector3.Dot(pv, side) * rb.mass / 4 / dt * .35f, -load * grip, load * grip);
                float top = truck ? 17 : 23, f = wreck ? 0 : throttle * load * .55f * (throttle > 0 ? Mathf.Clamp01(1 - v / top) * 1.5f : v > 1 ? 1.4f : Mathf.Clamp01(1 + v / 6));
                float roll = -Vector3.Dot(pv, dir) * rb.mass / 4 * (brake || wreck ? 6 : .12f);
                if (!driver && !traffic) roll = Mathf.Clamp(-Vector3.Dot(pv, dir) * rb.mass / 4 / dt * .3f, -load, load);
                rb.AddForceAtPosition(side * lat + dir * (f + Mathf.Clamp(roll, -load, load)), h.point + transform.up * .25f);
            }
            wheel[i].position = Vector3.Lerp(wheel[i].position, transform.TransformPoint(wp[i] + Vector3.up * (comp - .15f)), .6f);
            wheel[i].rotation = transform.rotation * Quaternion.Euler(0, i < 2 ? steerNow : 0, 0) * Quaternion.Euler(spin, 0, 0) * wrest[i];
        }
        spin = Mathf.Repeat(spin + v * dt / radius * Mathf.Rad2Deg, 360);
        if (Vector3.Dot(transform.up, Vector3.up) < .3f && !wreck && rb.linearVelocity.sqrMagnitude < 4)   // 翻車自動扶正
            transform.SetPositionAndRotation(transform.position + Vector3.up, Quaternion.Euler(0, transform.eulerAngles.y, 0));
        if (transform.position.y < -40) { transform.position = World.At(0, 20) + Vector3.up; rb.linearVelocity = Vector3.zero; }
        if (Mathf.Abs(v) > 3.5f) RunOver(v);
        bool on = (driver || traffic) && !far;
        if (on != eng.isPlaying) { if (on) eng.Play(); else eng.Stop(); }
        eng.pitch = .8f + Mathf.Abs(v) / 13 + Mathf.Abs(throttle) * .15f;
        if (hp < 120 && !wreck && Random.value < dt * 8) Art.Puff(transform.TransformPoint(0, 1.2f, 1.4f), new Color(.2f, .2f, .2f, .5f), 1, .6f, 1, 1.4f);
    }

    readonly Dictionary<Actor, float> hitAt = new Dictionary<Actor, float>();
    void RunOver(float v)
    {
        foreach (var a in Actor.All.ToArray())
        {
            if (a == driver || a.dead) continue;
            var l = transform.InverseTransformPoint(a.transform.position + Vector3.up);
            if (Mathf.Abs(l.x) > (truck ? 1.2f : 1) || Mathf.Abs(l.z) > (truck ? 3 : 2.3f) || l.y < -.5f || l.y > 2.4f) continue;
            if (hitAt.TryGetValue(a, out float t) && Time.time - t < 1) continue;
            hitAt[a] = Time.time;
            a.Damage(Mathf.Abs(v) * 9, driver, a.Chest, rb.linearVelocity.normalized);
            hp -= 4;
        }
    }

    void OnCollisionEnter(Collision c)
    {
        float i = c.relativeVelocity.magnitude;
        if (i < 6) return;
        Sfx.Play("hit", transform.position, 1);
        Damage((i - 5) * 5, null);
    }
}
