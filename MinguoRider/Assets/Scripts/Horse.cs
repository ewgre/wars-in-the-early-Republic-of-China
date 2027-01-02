using System.Collections.Generic;
using UnityEngine;

/// <summary>可騎的馬：有慣性、轉彎半徑隨速度變大、會跳躍、有體力。</summary>
public partial class Horse : MonoBehaviour
{
    public static readonly List<Horse> All = new List<Horse>();
    public Npc led; public float calm; bool tow; public Player rider; public float hp = 160, maxHp = 220, top = 14.5f, tire = 1, speed, stamina = 100; public bool owned, dead, loose;     // loose：騎手已死的無主馬，騎走不算偷
    public int Space => steed != null ? steed.Space : Steed.Spaces[0]; public readonly List<int> bag = new List<int>();     // 馬鞍袋
    /// <summary>steed 是能力；登記過（id > 0）才是資產。lent：別人的馬，只能暫時騎。tamed：騎上過的野馬。young：還不能騎的小馬。</summary>
    public Steed steed; public bool lent, tamed, young; public int coat; public bool Wild => steed != null && steed.id == 0; public bool Mine => owned && !dead && (steed == null || steed.state == Steed.Out);
    float called = -1, fright, roam, calmTill, lag; Vector3 lastAt;
    CharacterController cc; HorseRig rig; Transform body; float vy, deadT, bob;
    public float goredAt; public bool Grounded => cc.isGrounded;
    public Vector3 Velocity => transform.forward * speed;
    public Quaternion SaddleRotation => body.rotation;
    public Vector3 Seat => body.position + body.up * ((.62f + bob) * body.localScale.y);

    public static readonly string[] Coats = { "Horse", "HorseBlack", "HorseGold", "HorseWhite" };
    public static string AnyCoat => Coats[Random.Range(0, 4)]; public Site site;

    public static Horse Make(Vector3 p, float yaw, bool owned, Steed steed = null, int coat = -1)
    {
        World.OnNav(p, 6, out p);
        var go = new GameObject("Horse"); go.transform.SetPositionAndRotation(p + Vector3.up * .1f, Quaternion.Euler(0, yaw, 0));
        var h = go.AddComponent<Horse>();
        h.owned = owned; h.steed = steed; h.coat = steed?.coat ?? (coat >= 0 ? coat : Random.Range(0, 4));
        h.body = Art.Spawn(Coats[h.coat], go.transform.position, yaw, go.transform).transform;
        Art.SetLayer(go, Art.VehicleLayer);
        h.rig = new HorseRig(h.body);
        h.cc = go.AddComponent<CharacterController>();
        h.cc.radius = .55f; h.cc.height = 2.1f; h.cc.center = Vector3.up * 1.13f; h.cc.slopeLimit = 48; h.cc.stepOffset = .5f;
        h.Fit(); if (owned) h.hp = h.maxHp; All.Add(h); h.Restyle();
        return h;
    }
    /// <summary>照品種和能力調整體力、速度、耐力和體型。</summary>
    public void Fit()
    {
        if (steed == null) return; float full = hp / maxHp; maxHp = steed.Life; hp = Wild ? maxHp : full * maxHp; top = steed.Top; tire = (1.6f - steed.sta * .012f) * (steed.Divine ? .3f : 1); young = steed.state == Steed.Foal; float k = young ? .62f : steed.breed == 5 ? .93f : Mathf.Lerp(.96f, 1.05f, steed.hp / 100f); body.localScale = Vector3.one * k; Kit.Tack(body, !Wild && !young);
    }
    public void Call() { called = Time.time; lag = 0; lastAt = transform.position; }
    void Run(Vector3 to, float want, float dt) { to.y = 0; speed = Mathf.MoveTowards(speed, want, dt * 9); if (to.sqrMagnitude > .1f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(to), dt * 170); }
    /// <summary>聽到哨聲跑向主人；卡住或太久就直接到身邊。</summary>
    void Come(float dt)
    {
        var p = Player.I; var to = p.transform.position - transform.position; to.y = 0; float d = to.magnitude; if (p.boat || p.car || p.horse || Game.I.InRing) { called = -1; return; }
        if (d < 3.4f) { called = -1; speed = Mathf.Min(speed, 2); return; } Run(to, Mathf.Min(top, 2 + d * 1.1f), dt); if ((lag += dt) > 1.5f) { bool stuck = (transform.position - lastAt).magnitude < 2; lastAt = transform.position; lag = 0; if (stuck || Time.time - called > 14) { JumpTo(p.transform.position + p.transform.right * 2.6f); called = -1; } }
    }
    /// <summary>野馬：低頭吃草、慢慢走；有人跑步、騎馬、開車靠近，或附近開槍，就會跑掉。</summary>
    void Graze(float dt)
    {
        var p = Player.I; var off = transform.position - p.transform.position; off.y = 0; float d = off.magnitude; bool loud = p.horse || p.car || new Vector2(p.velocity.x, p.velocity.z).magnitude > 5.4f;
        if (Time.time > calmTill && d < (loud ? 26 : 0)) { fright = 3.5f; } if (fright > 0) { fright -= dt; Run(off, top * .92f, dt); return; }
        if ((roam -= dt) < 0) { roam = Random.Range(3f, 8f); roamTo = Random.value < .45f ? Quaternion.Euler(0, Random.value * 360, 0) * Vector3.forward : Vector3.zero; } Run(roamTo, roamTo == Vector3.zero || d < 9 ? 0 : 1.3f, dt);
    }
    Vector3 roamTo; public void Scare() { if (Wild && !rider) { fright = 5; calmTill = 0; } } public void Settle() => calmTill = Time.time + 40; public bool Spooked => fright > 0;

    void OnDestroy() => All.Remove(this);
    /// <summary>牽馬的人死了或不見了：重新無主。</summary>
    public void Freed() { if (led) led.led = null; led = null; tow = false; loose = !owned; calm = 0; }
    void Follow(float dt)
    {
        tow = true; var to = led.transform.position - transform.position; to.y = 0; float d = to.magnitude; if (d > 30) { JumpTo(led.transform.position - led.transform.forward * 3); return; }
        speed = Mathf.MoveTowards(speed, d > 2.6f ? Mathf.Min(12, (d - 2.2f) * 2.5f) : 0, dt * 12); if (d > .5f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(to), dt * 160);
    }
    bool stowed;
    public void Stow(Transform ship, Vector3 at) { stowed = true; speed = vy = 0; cc.enabled = false; transform.SetParent(ship); transform.localPosition = at; transform.localRotation = Quaternion.identity; body.localRotation = Quaternion.identity; body.localPosition = Vector3.zero; }
    public void Unstow(Vector3 at) { stowed = false; transform.SetParent(null); transform.rotation = Quaternion.Euler(0, transform.eulerAngles.y, 0); JumpTo(at); }
    public void JumpTo(Vector3 p) { World.OnNav(p, 8, out p); cc.enabled = false; transform.position = p + Vector3.up * .1f; cc.enabled = true; speed = vy = 0; }

    // 連線：net 是朋友電腦上的替身，由房主決定牠在哪裡；friend 是借給朋友騎的，走遠了也不收掉
    public bool net, free, friend; public int netId; Vector3 netPos; float netYaw, netSpd; public bool Stowed => stowed;
    public void Net(int id, bool wild, bool foal) { net = true; netId = id; young = foal; cc.enabled = false; Kit.Tack(body, !wild && !foal); if (foal) body.localScale = Vector3.one * .62f; }
    public void NetMove(Vector3 p, float yaw, float spd) { if ((p - transform.position).sqrMagnitude > 400) transform.position = p; netPos = p; netYaw = yaw; netSpd = spd; }
    void NetTick(float dt) { transform.position = Vector3.Lerp(transform.position, netPos, 1 - Mathf.Exp(-dt * 9)); transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0, netYaw, 0), 1 - Mathf.Exp(-dt * 9)); speed = netSpd; bob = rig.Gait(speed, dt, transform.position); }

    public void Damage(float d, Actor from)
    {
        if (dead || net) return;
        hp -= d; Sfx.Play("hit", transform.position + Vector3.up, .8f);
        Art.Puff(transform.position + Vector3.up * 1.2f, new Color(.42f, .06f, .05f, .8f), 5, .15f, 1.5f, .4f);
        if (hp > 0) return;
        dead = true; All.Remove(this);
        if (rider) { HUD.Toast("你的馬倒下了！"); rider.Dismount(true); }
        if (bag.Count > 0) { foreach (int it in bag) { var c = Random.insideUnitCircle * 2.5f; Pickup.DropItem(it, transform.position + new Vector3(c.x, 0, c.y)); } bag.Clear(); HUD.Toast("馬鞍袋裡的東西散落一地"); }
        cc.enabled = false; Destroy(gameObject, 25); if (owned && steed != null && steed.id > 0) Game.I.SteedDown(steed);
    }

    /// <summary>神駒：在公路上會越跑越快，超過汽車。</summary>
    public bool Divine => top > 25; float road, roadT; bool onRoad;
    /// <summary>throttle -1..1、turn -1..1</summary>
    public void Drive(float throttle, float turn, bool gallop, bool jump, float dt)
    {
        bool can = gallop && stamina > 1 && throttle > 0; if (Divine) { if ((roadT -= dt) <= 0) { roadT = .2f; onRoad = World.RoadDist(transform.position.x, transform.position.z) < 6; } road = Mathf.MoveTowards(road, onRoad && can ? 1 : 0, dt * .8f); }
        stamina = Mathf.Clamp(stamina + (can && speed > 8 ? -7 * tire : 9) * dt, 0, 100);
        float target = throttle > 0 ? (can ? top + (Divine ? 25 * road : 0) : 8f) : throttle < 0 ? (speed > .5f ? 0 : -1.8f) : Mathf.MoveTowards(speed, 0, 1);
        bool water = transform.position.y < -.9f;
        if (water) target = Mathf.Min(target, 5);
        speed = Mathf.MoveTowards(speed, target, dt * (throttle < 0 ? 13 : target > speed ? 4.6f : 3.5f) * (Divine ? 2.4f : 1));
        transform.Rotate(0, turn * Mathf.Lerp(125, 62, Mathf.Abs(speed) / 14) * dt, 0);
        if (cc.isGrounded) { vy = Divine ? -Mathf.Max(3, speed * .45f) : -3; if (jump && speed > 3) vy = 6.4f; }
        if (speed > 4)
        {
            Trample(dt);
            if (!water && Random.value < dt * speed) Art.Puff(transform.position - transform.forward, new Color(.62f, .55f, .43f, .3f), 1, .5f, .5f, .9f);
            if (water && Random.value < dt * 14) Art.Puff(transform.position + Vector3.up * .5f, new Color(.8f, .88f, .9f, .4f), 2, .4f, 1.5f, .5f);
        }
    }

    readonly Dictionary<Actor, float> trampled = new Dictionary<Actor, float>();
    public int bumps;
    /// <summary>馬撞到人：對方踉蹌、馬會慢下來，但沒有傷害、也不算犯案。</summary>
    void Trample(float dt)
    {
        if (!rider) return;
        var p = transform.position + transform.forward * 1.2f;
        float travel = Mathf.Max(0, speed * dt);
        foreach (var a in Actor.All.ToArray())
        {
            if (a == rider || a.dead || a.Mounted) continue;
            var delta = a.transform.position - p;
            delta -= transform.forward * Mathf.Clamp(Vector3.Dot(delta, transform.forward), 0, travel);
            if (delta.sqrMagnitude > 1.1f) continue;
            if (trampled.TryGetValue(a, out float t) && Time.time - t < 1.2f) continue;
            if (a.fac == Fac.Player) continue;
            trampled[a] = Time.time;
            a.Stagger(); bumps++;
            speed *= .82f;
        }
    }

    void Update()
    {
        float dt = Time.deltaTime; if (Web.App) Restyle(); if (net) { NetTick(dt); return; } if (stowed && !dead) { rig.Gait(0, dt, transform.position); return; }
        if (dead)
        {
            deadT = Mathf.Min(1, deadT + dt * 1.6f);
            body.localRotation = Quaternion.Euler(0, 0, 86 * deadT); body.localPosition = Vector3.up * .25f * deadT;
            return;
        }
        float cam = Camera.main ? (Camera.main.transform.position - transform.position).sqrMagnitude : 0;
        if (!rider)
        {
            if (led) Follow(dt); else if (called >= 0) Come(dt); else if (Wild) { if (cam < 150 * 150) Graze(dt); } else { if (tow) { if (cam > 60 * 60) { Destroy(gameObject); return; } Freed(); } speed = Mathf.MoveTowards(speed, 0, dt * 6); }      // 牽走牠的部隊離開了，馬也跟著離開
            if (cam > 150 * 150) { if ((lent || loose) && !owned && !led && !Wild && called < 0 && !friend && Game.I.stray != this) Destroy(gameObject); return; }
        }
        vy -= 18 * dt;
        var before = transform.position;
        if (rider || speed > .1f || !cc.isGrounded) cc.Move((Velocity + Vector3.up * vy) * dt); if (rider is Player rp) rp.FallCheck(transform.position, cc.isGrounded);
        if (cc.isGrounded && vy < 0) vy = Divine ? -Mathf.Max(3, speed * .45f) : -3;
        if (rider && Mathf.Abs(speed) > 1 && dt > 0)     // 撞牆會停下
        {
            var m = transform.position - before; m.y = 0;
            if (m.magnitude / dt < Mathf.Abs(speed) * .35f) speed = Mathf.MoveTowards(speed, 0, dt * 30);
        }
        float b = rig.Gait(Mathf.Min(speed, 22), dt, transform.position);
        bob = b;
        var f = transform.forward * 1.1f;
        float slope = Mathf.Atan2(World.Ground(transform.position - f) - World.Ground(transform.position + f), 2.2f) * Mathf.Rad2Deg;
        body.localRotation = Quaternion.Slerp(body.localRotation, Quaternion.Euler(cc.isGrounded ? Mathf.Clamp(slope, -46, 46) : Mathf.Clamp(-vy * 1.5f, -35, 35), 0, 0), dt * 8);
        body.localPosition = Vector3.zero; rig.graze = Wild && speed < .1f && Time.time % 23 > 6 ? 1 : 0;
    }
}
